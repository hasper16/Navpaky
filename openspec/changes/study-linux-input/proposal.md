# Proposal

## Why

The owner decided on 2027-01-01 to start a Linux version (Rust and GTK4, the engine shared as a native library). On a Wayland desktop an ordinary program can neither see keys typed into other windows nor switch the Layout, and GNOME 50 and Plasma 6.8 no longer have an X11 session to fall back to. Until one route is shown to work, nothing else of the Linux version is worth building.

## What Changes

- A study of the ways to read keys, replace the last Word and switch the Layout on GNOME and KDE: `linux/docs/input-routes.md`. Every claim names its source and version, and says whether it was only read or also run.
- A recommended route: a small privileged helper that holds the keyboards through evdev and types through uinput, and a session part without privileges that switches the Layout through the desktop and asks it whether the focus is in a Password Field: the accessibility bus on both desktops, and GNOME Shell as well on GNOME.
- The smallest Rust prototype of that route under `linux/`. It corrects two invented Words, a short and a long one.
- A small test program that loads the engine library (`add-engine-library`) under the restrictions of the helper. The prototype itself does not use the engine.
- A CI workflow that runs the prototype in real GNOME and Plasma Wayland sessions inside a virtual machine, with measurable limits (design, "Pass and fail") that can disprove the route.
- An ADR that stays a draft until the prototype built from this specification has met those limits.

Not in this change: GTK4 windows, the tray icon, the use of the engine for typing, packaging, and any file under `src/`.

## Capabilities

### New Capabilities

- `linux-typing`: reading keys, replacing a Word and switching the Layout on a Wayland desktop, and what the privileged part may keep and pass on.

### Modified Capabilities

None.

## Impact

- New: `linux/`, `.github/workflows/linux.yml`, ADR 0008, a section in `docs/manual-tests/deferred-by-hand.md`. The Windows build and the existing workflows do not change.
- The prototype reads every key of the machine it runs on, so it runs only in the CI virtual machine.
- The accessibility bus has to be on for the whole session, on GNOME too. The product asks the user first, and without that consent it corrects nothing.
- New Rust dependencies, used by the prototype only: `evdev`, `zbus`, `nix`, `futures-util`.
- The owner allowed the code to start before `v1.1.0` is tagged; nothing merges before the tag.

## What was known before the prototype

A first prototype, called the spike here, was written before the order "specs first" arrived. It is parked on `change/study-linux-input` ([hasper16/Navpaky#139](https://github.com/hasper16/Navpaky/pull/139)) and is never merged. Its code does not count as done: the tasks build the prototype again, test first. Its results shaped this specification; what the prototype of the tasks showed is in `linux/docs/input-routes.md`:

| | State |
|---|---|
| A Word is corrected on GNOME 50.1 and Plasma 6.6.7 (Ubuntu 26.04, virtual machine) | seen in the spike |
| The keyboard returns when the helper is killed or frozen | seen in the spike |
| Keystrokes of a password are not kept | **not met by the spike**: it kept them until the Trigger Key and then left the text alone |
| The helper adds no delay a typist notices | unproven, not measured |
| The engine library works under the restrictions of the helper, beside the Rust runtime | unproven |
| Browsers, above all on KDE | unproven |
| GNOME 51, Plasma 6.8, other distributions, real keyboards | unproven, only read |
| Input methods, portals, tray, packaging | unproven, only read |
