//! The privileged helper: holds the keyboards, passes keys on and replays a corrected Word.
//!
//! Keystrokes never leave this process. The session part gets one byte, a request number, and
//! answers with the same number and 1 or 0.

#[cfg(target_os = "linux")]
fn main() {
    if let Err(error) = linux::run() {
        // Only errors of the kernel and the file system get here; none carries typed text.
        eprintln!("navpaky-keys: {error}");
        std::process::exit(1);
    }
}

#[cfg(not(target_os = "linux"))]
fn main() {}

#[cfg(target_os = "linux")]
mod linux {
    use std::io::{self, Read, Write};
    use std::net::Shutdown;
    use std::os::fd::AsRawFd;
    use std::os::unix::fs::PermissionsExt;
    use std::os::unix::net::{UnixDatagram, UnixListener, UnixStream};
    use std::sync::mpsc::{self, RecvTimeoutError, Sender};
    use std::thread;
    use std::time::{Duration, Instant};

    use evdev::uinput::VirtualDevice;
    use evdev::{AttributeSet, Device, EventType, InputEvent, KeyCode};
    use navpaky_linux::correction::{Action, Corrector, Keystroke};

    /// Design decision of `layout-management`: a Layout Switch counts only within this time.
    const SWITCH_LIMIT: Duration = Duration::from_millis(500);
    const WATCHDOG_PING: Duration = Duration::from_millis(500);
    /// A reader's kernel buffer holds 64 events, and a replay can be longer. This lets the desktop
    /// keep up.
    const PAUSE_AFTER_REPLAYED_KEY: Duration = Duration::from_millis(1);
    /// The desktop needs a moment to open a new keyboard; keys sent before that are lost.
    const DESKTOP_OPENS_KEYBOARD: Duration = Duration::from_secs(1);

    enum Event {
        Key { code: u16, value: i32 },
        Session(UnixStream),
        Answer { request: u8, switched: bool },
    }

    pub fn run() -> io::Result<()> {
        let uid = argument("--uid")?
            .parse::<u32>()
            .map_err(|_| io::Error::other("--uid needs a number"))?;
        let socket = argument("--socket")?;

        let keyboards: Vec<Device> = evdev::enumerate()
            .map(|(_, device)| device)
            .filter(is_keyboard)
            .collect();
        if keyboards.is_empty() {
            return Err(io::Error::other("no keyboard can be read"));
        }
        let output = virtual_keyboard(&keyboards)?;
        thread::sleep(DESKTOP_OPENS_KEYBOARD);

        let (sender, events) = mpsc::channel();
        listen(&socket, uid, sender.clone())?;
        println!("keyboards: {}", keyboards.len());
        for keyboard in keyboards {
            hold(keyboard, sender.clone())?;
        }
        notify("READY=1");
        Helper {
            output,
            session: None,
            request: 0,
            asked: None,
        }
        .serve(&events)
    }

    fn argument(name: &str) -> io::Result<String> {
        let mut arguments = std::env::args().skip_while(|a| a != name);
        arguments
            .nth(1)
            .ok_or_else(|| io::Error::other(format!("{name} is missing")))
    }

    fn is_keyboard(device: &Device) -> bool {
        let types = device.supported_events();
        !types.contains(EventType::RELATIVE)
            && !types.contains(EventType::ABSOLUTE)
            && device.supported_keys().is_some_and(|keys| {
                [KeyCode::KEY_A, KeyCode::KEY_Z, KeyCode::KEY_SPACE]
                    .iter()
                    .all(|&key| keys.contains(key))
            })
    }

    fn virtual_keyboard(keyboards: &[Device]) -> io::Result<VirtualDevice> {
        // The kernel drops a key that the virtual keyboard did not announce.
        let keys: AttributeSet<KeyCode> = keyboards
            .iter()
            .filter_map(Device::supported_keys)
            .flat_map(|keys| keys.iter())
            .collect();
        VirtualDevice::builder()?
            .name("Navpaky virtual keyboard")
            .with_keys(&keys)?
            .build()
    }

    /// Takes the keyboard once no key on it is down, or the desktop would miss a release.
    fn hold(mut keyboard: Device, sender: Sender<Event>) -> io::Result<()> {
        while keyboard.get_key_state()?.iter().next().is_some() {
            thread::sleep(Duration::from_millis(10));
        }
        keyboard.grab()?;
        thread::spawn(move || {
            loop {
                let Ok(events) = keyboard.fetch_events() else {
                    return; // unplugged
                };
                for event in events.filter(|e| e.event_type() == EventType::KEY) {
                    let (code, value) = (event.code(), event.value());
                    if sender.send(Event::Key { code, value }).is_err() {
                        return;
                    }
                }
            }
        });
        Ok(())
    }

    fn listen(path: &str, uid: u32, sender: Sender<Event>) -> io::Result<()> {
        let _ = std::fs::remove_file(path);
        let listener = UnixListener::bind(path)?;
        // Anyone may knock; only `uid` stays connected.
        std::fs::set_permissions(path, std::fs::Permissions::from_mode(0o666))?;
        thread::spawn(move || {
            for stream in listener.incoming().flatten() {
                // Others are dropped at once: waiting in the queue, they would block the session.
                if peer_uid(&stream).ok() == Some(uid) {
                    let sender = sender.clone();
                    thread::spawn(move || receive_answers(stream, &sender));
                }
            }
        });
        Ok(())
    }

    fn receive_answers(mut stream: UnixStream, sender: &Sender<Event>) -> io::Result<()> {
        let lost = |_| io::Error::other("the helper is ending");
        sender
            .send(Event::Session(stream.try_clone()?))
            .map_err(lost)?;
        let mut answer = [0; 2];
        loop {
            stream.read_exact(&mut answer)?;
            let event = Event::Answer {
                request: answer[0],
                switched: answer[1] == 1,
            };
            sender.send(event).map_err(lost)?;
        }
    }

    fn peer_uid(stream: &UnixStream) -> io::Result<u32> {
        let mut peer = libc::ucred {
            pid: 0,
            uid: 0,
            gid: 0,
        };
        let mut size = size_of::<libc::ucred>() as libc::socklen_t;
        // SAFETY: `peer` and `size` are valid for writes, and `size` is the size of `peer`.
        let result = unsafe {
            libc::getsockopt(
                stream.as_raw_fd(),
                libc::SOL_SOCKET,
                libc::SO_PEERCRED,
                (&raw mut peer).cast(),
                &raw mut size,
            )
        };
        if result == 0 {
            Ok(peer.uid)
        } else {
            Err(io::Error::last_os_error())
        }
    }

    /// Tells systemd that the helper is ready or still answers. Without systemd nothing happens.
    fn notify(state: &str) {
        if let Some(path) = std::env::var_os("NOTIFY_SOCKET")
            && let Ok(socket) = UnixDatagram::unbound()
        {
            let _ = socket.send_to(state.as_bytes(), path);
        }
    }

    /// The only owner of the virtual keyboard and, in `serve`, of the Word (design D7).
    struct Helper {
        output: VirtualDevice,
        session: Option<UnixStream>,
        request: u8,
        asked: Option<Instant>,
    }

    impl Helper {
        fn serve(mut self, events: &mpsc::Receiver<Event>) -> io::Result<()> {
            let mut corrector = Corrector::new(wrong_words());
            let mut pinged = Instant::now();
            loop {
                let wait = match self.asked {
                    Some(asked) => SWITCH_LIMIT.saturating_sub(asked.elapsed()),
                    None => WATCHDOG_PING,
                };
                match events.recv_timeout(wait) {
                    Ok(Event::Key { value: 2, .. }) => corrector.repeated(),
                    Ok(Event::Key { code, value }) => {
                        let actions = corrector.key(code, value == 1);
                        self.perform(&mut corrector, actions)?;
                    }
                    Ok(Event::Session(stream)) => {
                        stream.set_write_timeout(Some(SWITCH_LIMIT))?;
                        // One connection at a time. Shutting the old one down ends its thread.
                        if let Some(old) = self.session.replace(stream) {
                            let _ = old.shutdown(Shutdown::Both);
                        }
                    }
                    Ok(Event::Answer { request, switched }) => {
                        // A late answer belongs to a request that was given up.
                        if self.asked.is_some() && request == self.request {
                            self.finish(&mut corrector, switched)?;
                        }
                    }
                    Err(RecvTimeoutError::Timeout) if self.asked.is_some() => {
                        self.finish(&mut corrector, false)?;
                    }
                    Err(RecvTimeoutError::Timeout) => {}
                    Err(RecvTimeoutError::Disconnected) => {
                        return Err(io::Error::other("every keyboard is gone"));
                    }
                }
                if pinged.elapsed() >= WATCHDOG_PING {
                    notify("WATCHDOG=1");
                    pinged = Instant::now();
                }
            }
        }

        fn finish(&mut self, corrector: &mut Corrector, switched: bool) -> io::Result<()> {
            let waited = self.asked.take().map_or(Duration::ZERO, |a| a.elapsed());
            let actions = corrector.switched(switched);
            self.perform(corrector, actions)?;
            println!(
                "switched: {switched}, answer after {} ms",
                waited.as_millis()
            );
            Ok(())
        }

        fn perform(&mut self, corrector: &mut Corrector, actions: Vec<Action>) -> io::Result<()> {
            let replay = actions.len() > 1;
            for action in actions {
                match action {
                    Action::Key { code, down } => {
                        let event = InputEvent::new(EventType::KEY.0, code, i32::from(down));
                        self.output.emit(&[event])?;
                        if replay && !down {
                            thread::sleep(PAUSE_AFTER_REPLAYED_KEY);
                        }
                    }
                    Action::RequestSwitch => {
                        self.request = self.request.wrapping_add(1);
                        self.asked = Some(Instant::now());
                        let request = [self.request];
                        let sent = self.session.as_mut().map(|s| s.write_all(&request));
                        if !matches!(sent, Some(Ok(()))) {
                            println!("no session part");
                            self.session = None;
                            self.finish(corrector, false)?;
                        }
                    }
                }
            }
            Ok(())
        }
    }

    /// Two invented Words, as the keys they are typed with (see `vm/check.py`).
    fn wrong_words() -> Vec<Vec<Keystroke>> {
        const SHORT: [u16; 6] = [34, 37, 52, 47, 51, 33];
        const LONG: [u16; 20] = [
            51, 18, 35, 47, 36, 37, 31, 49, 33, 26, 33, 21, 20, 19, 36, 34, 37, 52, 32, 33,
        ];
        let strokes = |codes: &[u16], capital: bool| {
            let stroke = |(at, &code)| Keystroke {
                code,
                shift: capital && at == 0,
            };
            codes.iter().enumerate().map(stroke).collect()
        };
        vec![strokes(&SHORT, true), strokes(&LONG, false)]
    }
}
