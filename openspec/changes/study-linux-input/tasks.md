# Tasks

## 1. Study

- [x] 1.1 Find out what an Ubuntu runner allows (KVM, uinput, evdev). Verify: the study names what the probe found and links its run
- [x] 1.2 Write `linux/docs/input-routes.md`: the routes, Layouts, tray, Password Fields and packaging, each claim with its source and version. Verify: every row says "read" or "run"

## 2. The Correction as pure logic

- [x] 2.1 Failing tests first, then the smallest code: a Word followed by a Trigger Key asks for a switch; the confirmed switch gives Backspaces, the Keystrokes and the Trigger Key; a refused one gives only the Trigger Key. Verify: `cargo test` passes in CI
- [x] 2.2 The same for keys pressed while waiting, keys still held, Shift, shortcuts, Backspace and key repeat. Verify: `cargo test` passes

## 3. Adapters

- [x] 3.1 Helper: grab, virtual keyboard, socket, watchdog, systemd unit. Verify: it builds without warnings under clippy, and the checks of group 4 pass
- [x] 3.2 Session part: KDE over D-Bus with AT-SPI for Password Fields; GNOME through the extension. Verify: as in 3.1

## 4. Evidence from real sessions

- [x] 4.1 CI job that starts a GNOME and a Plasma session in a virtual machine and runs the checks of design D6. Verify: both jobs are green, and each prints its desktop version and its results
- [x] 4.2 Show that the checks can fail: run them with a deliberately broken prototype. Verify: the failing run is linked in the study

## 5. Decision

- [x] 5.1 ADR draft with the decision, the evidence and the open points. Verify: every claim in it is in the study
- [x] 5.2 Security review in guidance mode. Verify: recorded in the PR body
- [x] 5.3 `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`. Verify: both pass at the last commit that changes code
