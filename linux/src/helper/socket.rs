//! The connection to the session part.

use std::fs::{self, Permissions};
use std::io::{self, Read};
use std::os::unix::fs::PermissionsExt;
use std::os::unix::net::{UnixListener, UnixStream};
use std::sync::mpsc::Sender;
use std::thread;

use navpaky_linux::messages::Answer;
use nix::sys::socket::{getsockopt, sockopt::PeerCredentials};

use crate::Event;

/// Takes connections of this user only.
pub fn listen(path: &str, uid: u32, sender: Sender<Event>) -> io::Result<()> {
    // Left over from a helper that was killed.
    let _ = fs::remove_file(path);
    let listener = UnixListener::bind(path)?;
    // Anyone may knock. Others are dropped at once, or they would fill the queue.
    fs::set_permissions(path, Permissions::from_mode(0o666))?;
    thread::spawn(move || {
        for stream in listener.incoming().flatten() {
            if getsockopt(&stream, PeerCredentials).is_ok_and(|peer| peer.uid() == uid) {
                let sender = sender.clone();
                thread::spawn(move || read_answers(stream, &sender));
            }
        }
    });
    Ok(())
}

/// Ends when the connection does, or at the first answer that makes no sense.
fn read_answers(mut stream: UnixStream, sender: &Sender<Event>) {
    let Ok(writer) = stream.try_clone() else {
        return;
    };
    if sender.send(Event::Connected(writer)).is_err() {
        return;
    }
    let mut bytes = [0; Answer::LENGTH];
    while stream.read_exact(&mut bytes).is_ok() {
        let Some(answer) = Answer::from_bytes(bytes) else {
            return;
        };
        if sender.send(Event::Answered(answer)).is_err() {
            return;
        }
    }
}
