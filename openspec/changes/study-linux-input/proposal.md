# Proposal

## Why

The owner decided on 2027-01-01 to start a Linux version (Rust and GTK4, the engine shared as a native library). On a Wayland desktop an ordinary program can neither see keys typed into other windows nor switch the Layout, and GNOME 50 and Plasma 6.8 no longer have an X11 session to fall back to. Until one route is shown to work, nothing else of the Linux version is worth building.

## What Changes

- A study of the ways to read keys, replace the last Word and switch the Layout on GNOME and KDE: `linux/docs/input-routes.md`. Every claim names the source and version it was read in, and says whether it was only read or also run.
- A recommended route: a small privileged helper that holds the keyboards through evdev and types through uinput, and a session part without privileges that switches the Layout through the desktop.
- The smallest Rust prototype of that route under `linux/`. It corrects one invented Word.
- A CI workflow that runs the prototype in real GNOME and Plasma Wayland sessions inside a virtual machine, with the keys coming from the machine's own keyboard. The checks are written so that the route can fail them.
- An ADR draft with the decision, the evidence and what stays open.

Not in this change: GTK4 windows, the tray icon, the connection to `Navpaky.Core`, packaging, and any file under `src/`.

## Capabilities

### New Capabilities

None. This is a study: the prototype is not shipped, so it declares `skip_specs`. The Linux capabilities get their specs in the changes that build them.

### Modified Capabilities

None.

## Impact

- New: `linux/`, `.github/workflows/linux.yml`, one ADR. The Windows build and its workflows do not change.
- The prototype reads every key of the machine it runs on, so it runs only in the CI virtual machine. It writes no typed text anywhere.
- New Rust dependencies, used by the prototype only: `evdev`, `zbus`, `serde`, `libc`. The versions are in `linux/Cargo.lock`.
