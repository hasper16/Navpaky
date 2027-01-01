//! Tells systemd that the helper is ready or still answers.

use std::os::unix::net::UnixDatagram;

/// Without systemd nothing happens.
pub fn notify(state: &str) {
    if let Some(path) = std::env::var_os("NOTIFY_SOCKET")
        && let Ok(socket) = UnixDatagram::unbound()
        // The keyboard must not wait for systemd.
        && socket.set_nonblocking(true).is_ok()
    {
        // A lost message only makes systemd restart the helper.
        let _ = socket.send_to(state.as_bytes(), path);
    }
}
