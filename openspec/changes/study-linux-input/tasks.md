# Tasks

Group 1 is done with the documents. The owner accepted this specification on 2027-01-01 and allowed the start before the `v1.1.0` tag; merging still waits for the tag. The code is written again, test first; commits of the spike are neither merged nor cherry-picked.

## 1. Study

- [x] 1.1 Find out what an Ubuntu runner allows (KVM, uinput, evdev). Verify: the study names what the probe found and links its run
- [x] 1.2 Write `linux/docs/input-routes.md`: the routes, Layouts, tray, Password Fields and packaging, each claim with its source and version. Verify: every row says "read" or "spike"

## 2. Package and pure logic

- [x] 2.1 `linux/` package with the rules of D9 and `.github/workflows/linux.yml` (format, lint, test, `cargo deny check`). Verify: a wrong format, an undocumented public item, a suppression without a reason and a forbidden licence each fail the job once
- [x] 2.2 Keystrokes, requests and answers as types. Verify: a test that a request holds only a number and a kind
- [x] 2.3 A Word and a Trigger Key: ask, then Backspaces, Keystrokes and Trigger Key after a confirmed switch; only the Trigger Key after a refused or late one. Verify: `cargo test`, each rule red first
- [x] 2.4 Keys pressed while waiting, keys still held, Shift, shortcuts, Backspace, key repeat. Verify: `cargo test`, each rule red first
- [x] 2.5 Password Fields (D6): unconfirmed Keystrokes, the 300 ms limit, another control at the end, the 2 second gap. Verify: `cargo test` with a stand-in clock; the count of kept Keystrokes is 0 after "no" and after the limit

## 3. Adapters

- [x] 3.1 Helper: grab, virtual keyboard, counters of delay and kept Keystrokes. Verify: a test through uinput on the runner that keys pass in order and the Helper's own keyboard is not opened
- [x] 3.2 Helper: socket, watchdog, systemd unit. Verify: another user is disconnected, and a log of a Correction holds none of the typed or corrected text
- [x] 3.3 Session Part for KDE: Layouts over D-Bus, focus over AT-SPI. Verify: the Plasma session of 4.1 answers with a number for an ordinary field and "no" for a Password Field
- [x] 3.4 GNOME extension: Layouts and focus. Verify: the same in the GNOME session
- [x] 3.5 GNOME: the accessibility bus as the second source in every program (D6), as the only path; the measurement of the alternatives is removed. Verify: every GNOME row passes, and the row of Firefox's Password Field fails when the second source is taken away
- [x] 3.6 Both desktops: on the accessibility bus only windows of the process that has the keyboard count (D6). Verify: unit tests of the choice, red first; every row passes with it

## 4. Evidence from real sessions

- [x] 4.1 CI job that starts a GNOME and a Plasma session in a virtual machine. Verify: each prints its desktop version, and without Navpaky the wrong text stays
- [x] 4.2 The rows of "Pass and fail" on Words, held keys, switches, recovery and access. Verify: the limits are met, or the failure is recorded
- [x] 4.3 The delay of ordinary keys. Verify: median and 99% in the job's log against the limits
- [x] 4.4 Password Fields and browsers. Verify: the limits are met in GTK 4, Qt, Firefox and Chromium, or the failure is recorded
- [x] 4.5 GNOME under load with four Layouts, with and without the wait for `keymap-changed`. Verify: a check fails without the wait, or the study says that the wait stays unproven
- [x] 4.6 With `add-engine-library` merged into this branch: a Rust test program loads `libnavpaky_engine.so` under the Helper's systemd unit in the virtual machine, and the engine corrects one invented Word. Verify: the Correction, the normal stop and the watchdog meet the limits, or the failure is recorded; no typed text in the log
- [x] 4.7 One planted fault per row. Verify: each failing run is linked in the study
- [x] 4.8 Together with 4.6: a Word that begins in one field and ends in another, where the app moves the focus itself. Until now only unit tests with invented numbers show that it is dropped. Verify: no Correction on either desktop, and the row fails when the Session Part always answers with the same number. Also when the focus moves at the first letter, where KDE first corrected 10 of 10, and into a Password Field, where nothing may be kept; both rows fail when the Session Part reports no focus change

## 5. Decision

- [x] 5.1 Section `study-linux-input` in `docs/manual-tests/deferred-by-hand.md`: a laptop keyboard with its special keys, Bluetooth, unplugging, sleep, the Caps Lock light, and the delay a typist feels. Verify: every "by hand" of the design has a step
- [x] 5.2 Study and ADR brought to the new evidence; the ADR recommends, limits or drops the route by the rules of the design. Verify: every claim in the ADR is in the study, and every assumption is proven, refuted or named as open
- [x] 5.3 `/ponytail-review branch` and the security review in guidance mode. Verify: recorded in the PR body
- [x] 5.4 `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`. Verify: both pass at the head commit
