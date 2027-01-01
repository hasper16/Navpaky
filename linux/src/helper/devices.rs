//! The keyboards of the machine and the virtual keyboard that stands in for them.

use std::io;
use std::sync::mpsc::Sender;
use std::thread;
use std::time::Duration;

use evdev::uinput::VirtualDevice;
use evdev::{AttributeSet, Device, EventType, KeyCode};

use crate::Event;

pub fn keyboards() -> Vec<Device> {
    evdev::enumerate()
        .map(|(_, device)| device)
        .filter(is_keyboard)
        .collect()
}

/// A device that also moves the pointer is left alone: the virtual keyboard has no pointer.
fn is_keyboard(device: &Device) -> bool {
    let types = device.supported_events();
    let letters = [KeyCode::KEY_A, KeyCode::KEY_Z, KeyCode::KEY_SPACE];
    !types.contains(EventType::RELATIVE)
        && !types.contains(EventType::ABSOLUTE)
        && device
            .supported_keys()
            .is_some_and(|keys| letters.iter().all(|&key| keys.contains(key)))
}

/// Has every key of the given keyboards, because the kernel drops a key that was not announced.
pub fn virtual_keyboard(keyboards: &[Device]) -> io::Result<VirtualDevice> {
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
pub fn hold(mut keyboard: Device, sender: Sender<Event>) -> io::Result<()> {
    while keyboard.get_key_state()?.iter().next().is_some() {
        thread::sleep(Duration::from_millis(10));
    }
    keyboard.grab()?;
    thread::spawn(move || {
        // An error means that the keyboard was unplugged.
        while let Ok(events) = keyboard.fetch_events() {
            for event in events.filter(|event| event.event_type() == EventType::KEY) {
                let key = Event::Key {
                    code: event.code(),
                    value: event.value(),
                    at: event.timestamp(),
                };
                if sender.send(key).is_err() {
                    return;
                }
            }
        }
    });
    Ok(())
}
