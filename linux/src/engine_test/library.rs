//! The functions of `navpaky_engine.h` that a Correction needs.

use std::ffi::{CStr, c_void};
use std::{mem, ptr, slice};

use nix::libc;

const PATH: &CStr = c"/usr/local/lib/navpaky/libnavpaky_engine.so";
/// `NAVPAKY_ENGINE_VERSION` of the header.
const VERSION: i32 = 1;
/// `NAVPAKY_ENGINE_OK` of the header.
const OK: i32 = 0;

type Version = unsafe extern "C" fn() -> i32;
type Create = unsafe extern "C" fn(*const u8, i32, *mut u64) -> i32;
type Handle = unsafe extern "C" fn(u64, *const u8, i32, *mut *mut u8, *mut i32) -> i32;
type Free = unsafe extern "C" fn(*mut u8);

/// An engine of the library, which stays loaded until the process ends.
pub struct Engine {
    number: u64,
    handle: Handle,
    free: Free,
}

impl Engine {
    /// Loads the library and creates an engine from a start message.
    pub fn start(message: &str) -> Result<Self, String> {
        // SAFETY: the start code of the library needs nothing from the process that loads it.
        let library = unsafe { libc::dlopen(PATH.as_ptr(), libc::RTLD_NOW) };
        if library.is_null() {
            return Err(last_error());
        }
        let version = find(library, c"navpaky_engine_version")?;
        let create = find(library, c"navpaky_engine_create")?;
        let handle = find(library, c"navpaky_engine_handle")?;
        let free = find(library, c"navpaky_engine_free")?;
        // SAFETY: the header declares the four functions with these types.
        let (version, create, handle, free) = unsafe {
            (
                mem::transmute::<*mut c_void, Version>(version),
                mem::transmute::<*mut c_void, Create>(create),
                mem::transmute::<*mut c_void, Handle>(handle),
                mem::transmute::<*mut c_void, Free>(free),
            )
        };

        // SAFETY: the function takes nothing and only returns a number.
        let version = unsafe { version() };
        if version != VERSION {
            return Err(format!(
                "the library has version {version} of the interface"
            ));
        }
        let length = byte_count(message)?;
        let mut number = 0;
        // SAFETY: the message and the place for the number live until the call returns.
        let status = unsafe { create(message.as_ptr(), length, &raw mut number) };
        if status != OK {
            return Err(format!("no engine, status {status}"));
        }
        Ok(Self {
            number,
            handle,
            free,
        })
    }

    /// The engine's answer to one event.
    pub fn handle(&self, message: &str) -> Result<String, String> {
        let message_length = byte_count(message)?;
        let mut answer = ptr::null_mut();
        let mut length = 0;
        // SAFETY: the message and the places for the answer live until the call returns.
        let status = unsafe {
            (self.handle)(
                self.number,
                message.as_ptr(),
                message_length,
                &raw mut answer,
                &raw mut length,
            )
        };
        if status != OK {
            return Err(format!("no answer, status {status}"));
        }
        let length = usize::try_from(length).unwrap_or_default();
        // SAFETY: with status 0 the answer has this many bytes, and they stay until it is freed.
        let bytes = unsafe { slice::from_raw_parts(answer, length) };
        let text = String::from_utf8_lossy(bytes).into_owned();
        // SAFETY: the library made this answer, and nothing uses it any more.
        unsafe { (self.free)(answer) };
        Ok(text)
    }
}

fn find(library: *mut c_void, name: &CStr) -> Result<*mut c_void, String> {
    // SAFETY: the library is open, and the name ends with a zero.
    let address = unsafe { libc::dlsym(library, name.as_ptr()) };
    if address.is_null() {
        return Err(last_error());
    }
    Ok(address)
}

/// Why the loader failed. To be called only after a failure.
fn last_error() -> String {
    // SAFETY: after a failure `dlerror` gives a text that ends with a zero. It stays until the
    // next call of the loader, and no other thread here calls it.
    let text = unsafe { CStr::from_ptr(libc::dlerror()) };
    text.to_string_lossy().into_owned()
}

fn byte_count(message: &str) -> Result<i32, String> {
    i32::try_from(message.len()).map_err(|_| "a message is too long".to_owned())
}
