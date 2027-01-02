# Design

## Context

See `proposal.md` for the motivation and `linux/docs/input-routes.md` for the comparison of the routes. The Windows specs set the bar: `text-replacement` ("Key order is preserved"), `layout-management` ("Verified Layout Switch", 500 ms) and `keyboard-capture` ("Password Fields are never recorded"). "The spike" is the early prototype of `change/study-linux-input`, commit 7915f3d.

## Goals / Non-Goals

**Goals:**
- Show, in real GNOME and Plasma sessions, that one route can do all three things, or show what stops it.
- Find out which part needs privileges and keep that part small.

**Non-Goals:**
- Deciding whether a Word is wrong. The prototype knows two invented Words, a short and a long one. The engine library is only loaded and asked about one invented Word, in a test program of its own (D4).
- Hotplugged keyboards, several seats, Undo, Hotkey, mouse clicks, Excluded Apps.
- The lock screen and other users of the machine. The prototype's Helper sees their keys too; the product must not keep them. This is a requirement for the change that builds the product Helper, and the prototype runs only in CI.

## Decisions

### D1. Keys come from evdev and go out through uinput

Every other route fails on one of the two desktops or in ordinary apps (see the study). evdev and uinput are kernel interfaces, so they do not depend on the compositor, the toolkit or the app. The fallback is an input method engine (IBus, Fcitx5).

### D2. The Helper holds the keyboards (EVIOCGRAB) instead of listening

A listener cannot hold a key back: the Space or Enter has reached the app before the Correction starts. So the Helper grabs the keyboards, passes every key on through its own virtual keyboard, and holds keys back only while a Correction runs. It never opens its own virtual keyboard.

The cost: if the Helper hangs, the keyboard is dead. The kernel drops the grab when the process ends, so systemd's watchdog (2 s) ends a Helper that stops answering. The Helper grabs a keyboard only while no key on it is down; otherwise the desktop would miss the release.

### D3. A Correction replays keys, it does not type characters

The Word is a list of Keystrokes. The Helper asks for the Layout Switch, waits for the confirmation, then sends Backspace for each Keystroke, the same Keystrokes again and the Trigger Key. The desktop turns them into the Rendering of the new Layout. The clipboard is not used.

The Layout is switched first, so a refused or late switch leaves the text untouched. Keys still held from fast typing are released on the virtual keyboard before the replay, because the kernel drops a press of a key that is already down.

### D4. The Word stays in the Helper

Membership of the `input` group, or a socket that hands out keys, would let every program of the user read the keyboard. Checking the peer's user ID does not help, since those programs run as the same user. So keys never leave the Helper: it sends the Session Part only the number and kind of a request. In the product the engine therefore runs inside the Helper.

That rests on two things: the C# library in a process that forbids memory both writable and executable, and the .NET runtime with its signal handlers beside the Rust runtime. Task 4.6 tried both with a Rust test program, which loads `libnavpaky_engine.so` under the Helper's own systemd unit, and both hold.

The Helper is its own system user without a login, started by systemd with a restricted unit: no network, no capabilities, no core dumps. It keeps one connection, the newest, and only from one user ID.

### D5. The Session Part switches the Layout

It holds no privileges. It also says what has the focus (D6).

- **KDE**: `org.kde.keyboard` on the session bus (`getLayout`, `setLayout`).
- **GNOME**: GNOME has no interface for other programs, so a small Shell extension provides one. Any program of the user can call it too: to switch the Layout, and to learn the active one, when the focus moves, whether it is in a Password Field and which process has the keyboard. It tells nothing about the text. It answers a switch after the `keymap-changed` signal and not after `activate()`, because GNOME's source applies the keymap asynchronously. In the spike, answering too early failed no check, and task 4.5 did not prove under load either that the wait is needed. It stays **unproven**.

### D6. Password Fields: ask at the start of a Word and at its end

The Helper asks the Session Part twice per Word: after the first key and at the Trigger Key. The answer is either "ordinary control" with a number that stands for that control, or "no". Every key goes to the application at once; only the remembered copy depends on the answer.

- "No", or no answer within 300 ms, drops the copy. The Helper then remembers nothing until a key that can move the focus (Tab, Enter, Escape, a shortcut) is pressed or the Session Part reports another focus.
- A different number at the end means that the focus moved inside the Word, so the Word is dropped.
- The Session Part also reports each focus change that the desktop announces, and that ends the Word at once: GNOME Shell's own, and on KDE the focus events of the accessibility bus. Those of an app in the background end it too, and so do those that an app sends while the user types, for a list of suggestions perhaps. The letters after them are then a Word of their own, and the engine could correct only the end of a word; not tried, see "Risks". The number at the end is not enough, because a first answer that comes after the move already names the second control. Without the reports KDE corrected 10 of 10 Words in a field where they had not begun ([run 53313577291](https://github.com/hasper16/Navpaky/actions/runs/53313577291)).
- A Word is dropped 2 seconds after its last key, as on Windows.

Asking for every key, as Windows does, was rejected: the Session Part would then see the rhythm of all typing, passwords included, and any program of the user could take its place. Two requests per Word show an honest Session Part only where Words begin and end; what a dishonest one can learn is under "Risks". The price is the known limit in the spec, and it is weaker than on Windows: when an app does not report that the focus moved, as from a user name to the password box, the Keystrokes typed there join the Word and stay until the Trigger Key or the 2 seconds. The prototype does not read the mouse; the product has to end the Word on a click too, also for taps on a touchpad, which evdev does not report as clicks.

Where the answer comes from:

- **Both desktops: the accessibility bus** (AT-SPI, role "password text"), in every program. Focus events came too late in the spike, and Qt marks several elements as focused, so the Session Part asks the active window. The desktop names the process whose window has the keyboard, and only windows of that process count: those marked as active, or all of them when no app marks one. When only other processes mark theirs, or the desktop names none, there is no clear answer; so a window that wrongly stays active cannot speak for an app that describes nothing. The Session Part refuses when any of the focused elements is a Password Field and when none has the focus. Chromium is the exception: it does not mark its window as active, describes its fields only after it was asked for its attributes, and cannot search a large page in time. So its own focus events name the field, which is then asked again. Apps describe themselves only after `org.a11y.Status IsEnabled` is set for the whole session, which lets any program of the user read what apps show. The product asks the user first and corrects nothing without that consent.
- **KDE**: nothing else. KWin does not export the input purpose.
- **GNOME: GNOME Shell too.** A control is ordinary only when the Shell and the bus both say so. The Shell alone is not enough: Firefox reports a Password Field as an ordinary one when it has the focus as the page opens. The Shell's part is the input purpose and the hints that Clutter's input method holds, with a count of its focus changes. A password purpose means "no", and so does either of the hints "hidden text" and "sensitive data": Qt sends only the hints and leaves the purpose "normal" (`convertV3` in `qwaylandinputmethodeventbuilder.cpp`, 6.9.2 and 6.10.2). The Shell's own copies are not used: it clears them when ibus stops, also in a Password Field. Clutter 50.1 keeps both values when the focus leaves, so a field whose app sends none inherits "password" from the one before and gets no Corrections. That stays: resetting them would make a Password Field ordinary whose app does not send them again. mutter does not pass on the purpose "PIN"; GTK 4.22 sends the hints with it, another app may not. The focused field itself is not a public interface. The count tells two fields of an app apart (task 4.8). When no text input has the focus there, the answer is "no", so an app that does not talk to the input method, such as some X11 apps, gets no Corrections.

A control that an app describes without saying that it hides its text counts as ordinary on both desktops, such as a password prompt in a terminal. The study says what was kept there.

The price of believing one process only: apps from Flatpak get no Corrections, because on the bus they appear with the process of their D-Bus proxy. This was read and not tried. The product has to solve it.

Rejected for GNOME: asking the bus only in programs based on Firefox. That met the limits as well ([run 53216270004](https://github.com/hasper16/Navpaky/actions/runs/53216270004)), but in every other program it trusts the Shell alone, and Flutter, by its source code, gives the Shell no sign of a Password Field. The owner chose every program (answer 6).

### D7. Evidence comes from virtual machines, not from a headless compositor

GNOME's headless mode does not open input devices (`META_SEAT_NATIVE_FLAG_NO_LIBINPUT`), so it cannot test this route. The CI job starts an Ubuntu 26.04 cloud image with KVM, signs a user in to GNOME or Plasma, and presses keys through QEMU's QMP interface. To the guest they come from a hardware keyboard, independent of the prototype's own uinput code. The checks compare what the windows received.

### D8. Threads

One thread per keyboard reads events and one thread per connection reads the Session Part's answers. All of them only send to one channel. The main thread is the only owner of the Word and the virtual keyboard, and the only one that writes to either.

### D9. Rules for Rust

The same strictness as for C#:

| | Rust (`linux/`) |
|---|---|
| Style guide | the official [Rust Style Guide](https://doc.rust-lang.org/style-guide/), and the [Rust API Guidelines](https://rust-lang.github.io/api-guidelines/) for names |
| Format | `cargo fmt --check` |
| Lint | `cargo clippy --locked --all-targets -- -D warnings` with the groups `all` and `pedantic` |
| Public interface | `missing_docs` is an error |
| Unsafe code | `undocumented_unsafe_blocks` and `unsafe_op_in_unsafe_fn` are errors |
| Exceptions | `#[expect(..., reason = "...")]` only; `allow_attributes` and `allow_attributes_without_reason` are errors |
| Tests | `cargo test --locked` |
| Dependencies | `cargo deny check` in CI: known vulnerabilities, licences compatible with GPL-3.0-only, sources (crates.io only) |
| Static analysis | CodeQL for Rust, once `codeql.yml` may be changed |
| Commit scope | `linux` |
| Security-sensitive paths | keyboard capture: `linux/src/**`, `linux/extension/**`, `linux/**/*.service`; dependencies: `linux/Cargo.toml`, `linux/Cargo.lock`, `linux/deny.toml` |

`AGENTS.md` and the security table belong to another change, which takes this table over.

## Pass and fail

Each row runs on GNOME and on Plasma unless it names one. "Spike" is the result of [run 53164507625](https://github.com/hasper16/Navpaky/actions/runs/53164507625), on a smaller number of repeats; it is not the evidence this change asks for.

| Check | Passes when | What a failure means | Spike |
|---|---|---|---|
| Word and Space, 5 to 20 ms between key events | 50 of 50 | the switch and the replay race | 20 of 20 |
| Keys typed during the Correction | 30 of 30, no key lost or moved | keys cannot be held back | 10 of 10 |
| Overlapping keys; Enter; terminal | 10 of 10 each | letters missing; the app gets Enter first; the route depends on the toolkit | pass |
| Four Layouts on GNOME | 50 of 50 | the route breaks between keymaps | 20 of 20 |
| Switch confirmed | every time within 500 ms | below the Windows bar | at most 32 ms GNOME, 131 ms Plasma |
| Delay of ordinary keys, 1,000 keys | median below 1 ms, 99% below 5 ms | typing feels slow, the route is not acceptable | not measured |
| Password Field in GTK 4, a PIN included; in Qt; in Firefox, also right after its start and in a sign-in form; in Chromium, also in a second window; on GNOME also after ibus stopped | text and Layout unchanged, and the Helper's counter of kept Keystrokes is 0 within 300 ms, 10 of 10 each | passwords are kept | text and Layout unchanged in GTK 4 and Qt; the counter would not have been 0 |
| Text field of an app that is not on the accessibility bus | the same, 10 of 10 | silence counts as "ordinary" | not tried |
| A Word that begins in one field and ends in another, because the app moves the focus itself: after the first answer; at the first letter; into a Password Field | text and Layout unchanged, 10 of 10 each; in the Password Field the counter of kept Keystrokes is 0 within 300 ms | a Correction reaches a field the Word was not typed in, maybe a Password Field | not tried |
| Text field in Qt, and in Firefox and Chromium in a page with 5,000 elements | 10 of 10 corrected, each answer within 300 ms | no Corrections where people type most | not tried |
| Helper killed, Helper frozen | keys arrive after 0.5 s and after 5 s | the keyboard stays dead | pass |
| The user's own access | keyboards and uinput refused | every program of the user can read keys | pass |
| Engine library under the Helper's unit, unchanged (`MemoryDenyWriteExecute` included); once, as it does not depend on the desktop | the engine corrects one invented Word; `systemctl stop` ends the program normally within 2 seconds; frozen after the Correction, it is ended by the watchdog within 5 seconds | the engine cannot run inside the Helper as designed | not tried |

**A check counts only if it can fail.** For each row a fault is planted once, and the failing run is linked in the study.

**What a failure leads to:**

- Any row but the engine library fails on one desktop: that desktop is not supported by this route. The ADR says so, and the other one goes on.
- Rows fail on both desktops, the same or different ones: the route is disproved. The ADR turns to the input method.
- The engine library fails: D4 does not hold, whatever the desktops show. The ADR stays a draft, and this design and the owner decide again. Loosening the unit or moving the engine to another process is such a decision, not a fix.
- A limit is not loosened to make a check pass. Changing one goes back to this design and the owner.

## Risks / Trade-offs

- [A privileged service is a hard sell and rules out Flatpak] → the unit is restricted, and the ADR says what remains exposed.
- [A GNOME extension needs an update for most GNOME releases] → it is small, and the ADR names the private parts it uses.
- [The accessibility bus shows every program of the user what apps show, on both desktops] → the product asks the user first; without consent it corrects nothing.
- [A program of the same user takes the Session Part's place] → it learns when Words begin and end, and when each key is pressed if it reports a focus change after each answer. It can call a Password Field ordinary and can refuse or fake a switch. No key is sent to it, but it can open a window of its own before it confirms the switch, and the Word is then typed into that window. The owner accepted this risk for the prototype while the text here still said "it gets no keys", which was wrong. The product needs an answer to it.
- [Every app on the accessibility bus is asked at the start and the end of each Word] → each of them learns when that is. On KDE an app that sends a focus event after each question even learns when each key is pressed, the rhythm that D6 wants to hide, and any such event cuts a Word in two. Read in our code, not tried. The product has to take focus events only from the app that has the keyboard, and to ask as few of the others as it can.
- [Another window gets the keyboard while a Correction waits for the switch, at most 500 ms] → it receives the Backspaces and the Word, because the focus is not asked again after the switch. Read in our code, not tried. The product has to end the Correction when the focus moves, or ask once more. Neither stops a program in the Session Part's place, which gives that answer too.
- [A virtual machine is not a laptop] → real keyboards, sleep and hotplug go to the checks by hand.
- [The engine library sends `replaceText` before `switchLayout`, with text and not keys] → on Linux the host has to swap them and press the same keys again. To be settled with `add-engine-library` before the product Helper.

## Assumptions

Their state after the runs that the study names, with the task that tested each.

| Assumption | State |
|---|---|
| The Session Part can number the focused control on both desktops | Proven: a second field of the same app gets another number on both (4.8) |
| KDE's accessibility bus reports a focus change before the Word ends | Proven in GTK 4 (4.8). Open in Qt, Firefox and Chromium |
| The first answer arrives within 300 ms in a large web page | Proven in the virtual machine (4.4). Firefox is rarely too slow; the answer is then "no" and nothing is kept |
| Firefox and Chromium describe their fields on the accessibility bus once it is switched on | Proven for Firefox (4.4). Chromium does it only after it was asked for the attributes of its window |
| Firefox and Chromium tell GNOME Shell the purpose of their fields without extra switches | Refuted for Firefox, so GNOME asks the accessibility bus too. Proven for Chromium (4.4) |
| Qt tells GNOME Shell by hints that a field hides its text | Proven: the row fails when the hints are ignored (4.4, 4.7) |
| The Helper's delay stays within the limits at hardware speed | Proven in the virtual machine (4.3). Open on a laptop: by hand |
| The wait for `keymap-changed` is needed | Open: 1 wrong Word of 350 without it, none of 850 with it (4.5) |
| The engine library works in a process that forbids writable and executable memory | Proven (4.6) |
| The .NET runtime lives beside the Rust runtime, signal handlers included | Proven for 1,001 Words, the normal stop and the watchdog (4.6) |
| Real keyboards behave like the virtual machine's | Open: by hand |

## Open Questions

None. The owner accepted this specification on 2027-01-01 and answered:

1. **Privileged Helper: yes.** It needs administrator rights once. Flatpak and a plain AppImage drop out. No other route works in every app on both desktops.
2. **Weaker password protection than on Windows: yes, for the prototype only**, because it runs only in the CI virtual machine. The Helper holds the first keys in memory for up to 300 ms until the desktop answers; after a click into a password box within 2 seconds of typing elsewhere it may hold them until the Word ends; and it cannot recognise fields the desktop does not describe, such as `sudo` in a terminal. The product needs its own decision, made with the evidence of this change, and has to end the Word on a click and a focus change.
3. **Accessibility bus on KDE for the whole session: yes**, and the product must ask the user first and say that any program of the user can then read what apps show.
4. **Ubuntu 26.04 with GNOME first, then KDE: yes.** If KDE fails a limit, GNOME goes on alone.
5. **Our own GNOME Shell extension, checked with every GNOME release: yes.** GNOME has no other interface for programs to switch the Layout.
6. **Accessibility bus on GNOME: in every program** (2027-01-02, asked "in every program" or "only in Firefox"). The owner was told with the question that Navpaky corrects nothing on GNOME without the user's consent to these services, that it asks first because other programs of the user can then read window contents, and that programs made with Electron, Flutter or Java and programs from Flatpak were not checked.
