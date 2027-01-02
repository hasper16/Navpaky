# How Navpaky can read keys, correct a Word and switch the Layout on Linux

Study for the OpenSpec change `study-linux-input`, written on 2027-01-01, with the prototype's results of 2027-01-02. The decision is in the ADR; this page holds the evidence.

- **Read**: taken from source code or documentation of the version named, and not tried. It is unproven.
- **Spike**: seen once in the CI virtual machine, with a first prototype written before the specification ([run 53164507625](https://github.com/hasper16/Navpaky/actions/runs/53164507625)). It is parked at commit [7915f3d](https://github.com/hasper16/Navpaky/tree/7915f3d50ecb766e482608e441e4c1b1ab0b7a27/linux) and will not be merged.
- **Measured**: checked with the prototype of this change in the CI virtual machine, against the limits in the design. Where no run is named, it is [run 53316491872](https://github.com/hasper16/Navpaky/actions/runs/53316491872), commit bf98d7d. Totals over several runs end with that one.

The route met every limit, on GNOME Shell 50.1 and on KWin 6.6.7. The engine library works under the Helper's systemd unit, so far in a test program that holds no keyboard. What is still open stands under "Not proven".

## The desktops

| | Version | Where it is used here |
|---|---|---|
| GNOME Shell and Mutter | 50.1 | Ubuntu 26.04 LTS; measured |
| GNOME Shell and Mutter | 51.2 | the current release; read |
| KWin and Plasma | 6.6.7 | Ubuntu 26.04 LTS; measured |
| KWin and Plasma | 6.8.4 | the current release; read |

There is no X11 session to fall back to: GNOME removed it in 50 ([The Register](https://www.theregister.com/2026/03/19/gnome_50/)) and Plasma in 6.8 ([KDE](https://blogs.kde.org/2025/11/26/going-all-in-on-a-wayland-future/)). Ubuntu 26.04 offers GNOME on Wayland only. X11 apps still run in Xwayland windows.

## The routes

| Route | Reads keys everywhere | Types into every app | GNOME | KDE | The user has to |
|---|---|---|---|---|---|
| **evdev and uinput in a Helper** | yes | yes | measured | measured | install a package that adds a system service |
| Input method (IBus, Fcitx5) | only in apps that talk to the input method | partly | read | read | make Navpaky or its framework the input method, and give up the usual Layout list |
| Portals and libei | no | yes, after a dialog | read | read | accept a remote-control dialog |
| Accessibility keyboard monitor | yes | no | read | read | nothing, but it is reserved for the Orca screen reader |
| Shell extension or KWin script alone | no | GNOME only | read | read | enable the extension |

### evdev and uinput

The kernel gives every key event of `/dev/input/event*` to a program that may open the file, and `/dev/uinput` lets a program create a keyboard. Neither asks the desktop, so the route is the same on GNOME, KDE, other Wayland desktops, X11 and in every app.

- **Access.** systemd gives the event files to the group `input` ([50-udev-default.rules](https://github.com/systemd/systemd/blob/v263/rules.d/50-udev-default.rules.in)). If the user joins that group, as many guides advise, every program of the user can read all keys, passwords included. The `uaccess` tag has the same effect. So the keyboards must belong to a separate system user, and that user's process must not hand the keys on. See "What the Helper protects".
- **Holding keys back.** With `EVIOCGRAB` only the Helper receives the keyboard's events, until it lets go or its process ends (`evdev.c`, `evdev_release`). Programs such as [keyd](https://github.com/rvaiya/keyd) work this way.
- **Long Words.** A reader's buffer holds 64 events (`evdev.c`, `EVDEV_MIN_BUFFER_SIZE`), and one key press with its release takes 4. Replaying a Word of 20 letters is about 160 events, so the Helper pauses for 1 ms after each key.
- **Password Fields.** The kernel does not know them. The desktop has to say so; see below.

### Input method: IBus and Fcitx5

An engine gets the keys of the focused text field before the app and can change the text.

- **Replacing the Word** with `delete_surrounding_text` needs the app's support. The GNOME terminal has none: both functions are empty in VTE ([vte.cc](https://gitlab.gnome.org/GNOME/vte/-/blob/master/src/vte.cc), `im_delete_surrounding`, bug 726191). GNOME Shell drops the request when the app reported no surrounding text (`inputMethod.js`, `_onDeleteSurroundingText`). Byte and character offsets were mixed up several times ([mutter#3102](https://gitlab.gnome.org/GNOME/mutter/-/issues/3102), [WebKit 326818](https://bugs.webkit.org/show_bug.cgi?id=326818)). An engine can send Backspace keys instead, which would avoid this; that was not tried.
- **GNOME** has IBus built in, but an engine is one entry of the Layout list, next to "English" and "Ukrainian". Navpaky would be active only while the user has chosen Navpaky, and would have to produce the characters of every Layout itself.
- **KDE** lets the user choose one input method program for Wayland apps, off by default ([Fcitx wiki](https://fcitx-im.org/wiki/Using_Fcitx_5_on_Wayland)). Users who already use Fcitx5 for Chinese or Japanese could not choose Navpaky too, except as an add-on to Fcitx5.
- **Reach.** Apps without an input method connection are not covered. Chromium and Electron needed command-line switches according to the same page, which says that part may be out of date.
- **For it:** no privileges, and the input method is told about Password Fields.

It stays the fallback if the Helper is not accepted.

### Portals and libei

- `InputCapture` starts only when the pointer crosses a screen edge. Its documentation says: "There is currently no way for an application to activate immediate input capture" ([xdg-desktop-portal 1.22.2](https://github.com/flatpak/xdg-desktop-portal/blob/1.22.2/data/org.freedesktop.portal.InputCapture.xml)).
- `RemoteDesktop` can type keys, after a dialog, and can remember the permission. It could replace uinput but not evdev, so the Helper would still be needed.
- `GlobalShortcuts` reports shortcuts the user bound. It could serve the Hotkey as a key combination, not typing.

### Accessibility keyboard monitor

Mutter and KWin offer `org.freedesktop.a11y.KeyboardMonitor`, which reports every key. Both answer only the owner of the bus name `org.gnome.Orca.KeyboardMonitor` (`meta-a11y-manager.c` in 50.0 and 51.2; `a11ykeyboardmonitor.cpp` in KWin 6.6.4, `a11ymanager.cpp` in 6.8.4). Taking a screen reader's name to get past the check is not an option: it would break Orca and misuse its permission.

### Extension or script alone

- **GNOME**: Mutter's own event filter runs before any filter an extension adds, and stops the event once it is meant for a Wayland window (`clutter-event.c`, `_clutter_event_process_filters`; `events.c`, `meta_display_handle_event`; 50.0). So an extension does not see what is typed into apps. It could type, through a virtual device.
- **KDE**: the scripting interface of KWin covers windows, desktops, shortcuts and D-Bus calls, and has no key events (`src/scripting`, 6.6.4).

## Switching and reading the Layout

| | GNOME | KDE |
|---|---|---|
| Interface for other programs | none. `org.gnome.desktop.input-sources current` is "deprecated and ignored", and `mru-sources` is written only after a switch by the user | D-Bus `org.kde.keyboard`, `/Layouts`: `getLayout`, `setLayout`, `getLayoutsList`, signal `layoutChanged` |
| What Navpaky needs | a small Shell extension of its own, or pressing the user's own switch shortcut through uinput, which was not tried | nothing |
| When the switch counts | after the `keymap-changed` signal. `activate()` returns earlier, because the keymap is set asynchronously (`keyboardManager.js`, `_doApply`). That the wait is needed is not proven, see "Evidence" | when `setLayout` returns |
| More than three Layouts | GNOME Shell splits them into keymaps of three, so a switch can load another keymap | one keymap, at most four Layouts (XKB) |

An extension must name the GNOME versions it supports, so it needs at least a check for every GNOME release, twice a year. It uses `getInputSourceManager` and `getKeyboardManager`, which are GNOME Shell's internal modules, and a private field of its input method object (see "Password Fields"). The files of both modules are almost unchanged between 50.0 and 51.2.

## Password Fields

Every key goes to the app at once. What the Helper remembers depends on the desktop, which is asked after the first key of a Word and at its Trigger Key (design D6). Each source says this of the focused control:

| Control | GNOME Shell: input purpose and hints | Accessibility bus: role "password text" | State |
|---|---|---|---|
| GTK 4 password entry | Password Field | Password Field | measured |
| GTK 4 entry for a PIN | Password Field, by its hints | Password Field | Shell: read; bus: measured |
| Password dialog in Qt (`kdialog`) | Password Field, by its hints | Password Field | measured |
| Firefox, the field has the focus when the page opens | **ordinary** | Password Field | measured |
| Firefox, the field is reached with Tab | Password Field | Password Field | measured |
| Chromium | Password Field | Password Field | measured |
| Flutter | no sign of it | Password Field | read |
| GTK 4 entry that only hides its text | **ordinary** | **ordinary** | measured |
| Password prompt in a terminal | **ordinary** | **ordinary** | measured |

What each source said on its own was printed in [run 53216270004](https://github.com/hasper16/Navpaky/actions/runs/53216270004), part `measure-every-program`, of a build made for that comparison. For the PIN and the last two rows it follows from the final run: KDE asks only the bus, and GNOME keeps a Word only when both sources call the control ordinary.

**GNOME needs both sources, KDE has only the bus.** KWin knows the input purpose but gives it only to the chosen input method (`inputmethod.cpp`). On GNOME a control counts as ordinary when both call it so. Asking the bus only in programs with Firefox's engine met the limits too (same run), but everywhere else it trusts GNOME Shell alone, and Flutter gives the Shell no sign of a Password Field (`fl_text_input_handler.cc`, master on 2027-01-02). The owner chose the bus in every program.

How the bus is asked:

- **Not by following focus events.** In the spike every field of a new GTK 4 window was refused that way: a GTK app asks who listens only after it has registered on the bus (`gtkatspiroot.c`, 4.22), and by then the first field has the focus. So the Session Part asks the active window for its focused elements. On KDE such an event only ends the Word being typed, as the Shell's own report does on GNOME. But on KDE it may come from any app, also from one in the background. The letters after it are then a Word of their own, and the engine could correct only the end of a word. The product has to take these events only from the app that has the keyboard (read in our code, not tried).
- **Only the process that has the keyboard is believed.** The desktop names it. Its windows marked as active count, or all of its windows when no app marks one. When only other processes mark theirs, there is no clear answer. So a window that wrongly stays active cannot speak for an app that describes nothing (unit tests in `linux/src/session/accessibility.rs`). The price: apps from Flatpak get no Corrections, because on the bus they appear with the process of their D-Bus proxy (`flatpak-run-dbus.c` in Flatpak 1.18.6, `flatpak-proxy.c` in xdg-dbus-proxy 0.1.9; read, not tried).
- **One Password Field among them is enough.** GTK marks one element as focused, Qt marks several: 8 in Konsole, and 3 in KDE's password dialog, where the password field was only one of them (spike). An app that marks only the wrong element is not caught.
- **Firefox searches its own page.** GTK 4.22 and Qt before 6.11 cannot (read), so each of their elements is asked, all of one level at once. In Konsole the slowest answer fell from 159 ms to between 22 and 58 ms with that.
- **Chromium needs three things.** It does not mark its window as active, so all windows of its process count. It describes only its window until someone asks for the window's attributes, as a screen reader does. And its search of a page with 5,000 elements does not end within 200 ms ([run 53203923486](https://github.com/hasper16/Navpaky/actions/runs/53203923486)), so its own focus events name the field.

On GNOME the Shell's part comes from Clutter's input method: a password purpose, or one of the hints "hidden text" and "sensitive data". GNOME Shell keeps copies of both values and clears them when ibus stops, also in a focused Password Field, so the copies are not used. When the focus moves is a private field of the Shell (`Main.inputMethod._currentFocus`).

### What is kept when nobody says "Password Field"

The owner accepted on 2027-01-01, for the prototype only, that a control counts as ordinary text when the desktop does not say that it hides its text. For the decision about the product:

| Control | GNOME | KDE |
|---|---|---|
| App that is not on the accessibility bus (a GTK 4 entry) | nothing; no Correction, 10 of 10 | nothing; no Correction, 10 of 10 |
| Qt under Xwayland | nothing; no Correction ([run 53211003902](https://github.com/hasper16/Navpaky/actions/runs/53211003902)) | not tried |
| No answer within 300 ms | nothing; no Correction | nothing; no Correction |
| GTK 4 entry that only hides its text | all 6 Keystrokes, 3 times of 3 | all 6 Keystrokes, 3 times of 3 |
| Password prompt in the desktop's terminal | all 6 Keystrokes, 3 times of 3 | all 6 Keystrokes, 3 times of 3 |

So silence is safe, and a wrong description is not. What is kept in the last two rows stays in the Helper until the Trigger Key, or for 2 seconds after the last key. The prototype changes only its two invented Words; the engine would judge such a password like any other Word and could change it before Enter.

### Weaker than on Windows

- The Helper receives the keys of a password before anyone can say that it is one. It holds them for at most 300 ms.
- When the focus moves inside a Word and nobody reports it, the Keystrokes stay until the Word ends, or for 2 seconds after the last key. In a GTK 4 window both desktops reported it (measured): of a name and the password typed right after it, nothing was kept after 300 ms. On KDE the report is a focus event of the app on the accessibility bus. Before the prototype used these events, KDE corrected 10 of 10 Words in a field where they had not begun, because the focus had moved at the first letter ([run 53313577291](https://github.com/hasper16/Navpaky/actions/runs/53313577291)).
- Some Password Fields are not described as such, see the table above.

## Tray

Both desktops use the `StatusNotifierItem` protocol. Plasma has it built in. GNOME has no support in 50 or 51 (no `StatusNotifier` in `main.js`); it comes from the extension [AppIndicator and KStatusNotifierItem Support](https://github.com/ubuntu/gnome-shell-extension-appindicator). Ubuntu ships that extension turned on, and Fedora only packages it. Since Navpaky needs its own extension on GNOME anyway, the icon can come from there. Read, not run.

## Packaging

| Format | Can it bring the Helper? |
|---|---|
| `.deb`, `.rpm` | Yes: a system user, a systemd unit, a udev rule, and the GNOME extension for all users. First choice |
| AppImage | No. It has no installation step, so it would have to ask for administrator rights and write the unit itself |
| Flatpak | No. A sandboxed app cannot install a system service. `--device=input` gives access only to what the user can open anyway |

## What the Helper protects

- Keystrokes stay in the Helper's memory and leave it only as key presses on the virtual keyboard. A request to the Session Part holds a number and its kind: "focus" or "switch".
- The Helper has its own user, no network, no capabilities and no core dumps. The user's own programs cannot open the keyboards or uinput (measured).
- It accepts one connection, from one user ID. Another user is disconnected (`linux/tests/helper.rs`, run with the kernel's input devices on the CI runner).
- The Helper's log holds counters, times and "yes" or "no" (measured). Of an app's error the Session Part writes the name and not the text, which could hold anything (unit test in `linux/src/session/main.rs`).

What remains:

- A program of the same user can take the Session Part's place. It then learns when each Word begins and ends. If it reports a focus change after each answer, it even learns when each key is pressed, because the next key then begins a new Word. It can call a Password Field ordinary, so that the Helper keeps those Keystrokes, and it can refuse or fake a switch. No key is sent to it, but it can open a window of its own before it confirms the switch, and the Helper then types that Word into the window. Read in our code, not tried.
- The same can happen by accident. The focus is not asked again after the switch, so a window that gets the keyboard during that wait receives the Backspaces and the Word. The wait may last 500 ms; the slowest switch over all runs took 181 ms. The product has to end the Correction when the focus moves, or ask once more. Neither stops a program in the Session Part's place, which gives that answer too. Read in our code, not tried.
- Such a program can also flood the Helper with answers, and on KDE any program on the accessibility bus can do it with focus events. They wait in the same queue as the keys, and the queue has no limit, so the keyboard would lag for everyone at the machine. The product has to limit them. Read in our code, not tried.
- Each question goes to every app on the accessibility bus, because any of them may have the active window. So each of these apps learns when a Word begins and ends, whoever has the keyboard; only where GNOME Shell itself names a Password Field is the bus not asked. On KDE it can also send a focus event after each question; the next key then begins a new Word, and the app learns when each key is pressed, in Password Fields too. The product has to take focus events only from the app that has the keyboard, and to ask as few of the others as it can. Read in our code, not tried.
- An app that hangs on the accessibility bus costs 200 ms of every answer. Slow answers, such as Firefox's on a large page, then come too late, and with two such apps every answer does: nothing is corrected anywhere until they answer again. Read in our code, not tried.
- The Helper sees every key of the machine, including those typed at the lock screen and by other users who sign in on the same seat. The Session Part does not look whether its session is in front and goes on answering, so their Words could be kept and corrected (read in our code, not tried). The product must keep nothing while the user's session is locked or is not the active one. Both has to be asked: GNOME and KDE lock the screen inside the session and only mark it with `SetLockedHint` of systemd-logind (`screenShield.js` in GNOME Shell 50.1, `logind.cpp` in kscreenlocker 6.6.7; read).
- The accessibility bus is on for the whole session, on both desktops. Any program of the user can read there what the apps show, in browsers the pages too. Users without a screen reader do not have this exposure today.
- Any program of the user can ask the GNOME extension for the active Layout, or switch it. It also learns when the focus moves, whether it is in a Password Field and which process has the keyboard.
- The prototype logs each answer, so its log shows when each Word began and ended. The product must not write that.

## What the engine library means for this route

ADR 0007 gives the apps the C# engine as a native library. The engine must run in the Helper, because it needs every key. So a Rust test program took the Helper's place under the Helper's own systemd unit, which stayed as it is. It loaded `libnavpaky_engine.so` (commit 49b0910 of `add-engine-library`) and had an invented Word corrected 1,001 times:

| | GNOME's machine | KDE's machine |
|---|---|---|
| Library loaded, with two Language Profiles | 66 ms | 104 ms |
| The engine's answer to the first Trigger Key | 0.23 ms | 0.23 ms |
| 1,000 more Words, 12 messages each | 67 ms | 135 ms |
| Memory both writable and executable, asked for by the program | refused by the unit | refused by the unit |
| Frozen after the Corrections | ended by the watchdog within 5 s, then started and ready again | the same |
| `systemctl stop` | ended normally in less than 0.1 s | the same |

The .NET runtime adds handlers for two signals, SIGFPE and the first real-time signal. The Helper has three without it: SIGSEGV and SIGBUS, and one of glibc's own. SIGTERM has none in either, so stopping works as before.

Read in `docs/engine-library.md`, not run:

- The Helper then also holds the settings, Excluded Apps and word lists, and a library of about 39 MB. The Session Part has to send it the focused app, the Password Field state and the Layouts. That is the harmless direction: into the Helper.
- `replaceText` carries text and comes before `switchLayout`. uinput presses keys and cannot send characters, so on Linux the switch has to come first and the text has to become keys of the new Layout. A plain Correction can press the same keys again, as the prototype does. But `replaceText` does not say which Layout that is. Until it does, the Helper can look for the Layout in which the same keys give the replacement. A Typo Correction or a Selection needs a table from characters to keys, which libxkbcommon can build from the Layout.
- Each key says whether the host has made sure that the control is not a Password Field. On Linux that is known up to 300 ms later. So the Helper has to keep its copy of the first keys back, as the prototype does, and give them to the engine after the answer.
- The engine wants the text before the caret compared with the expected one, where possible. The Helper cannot read it, so `mustMatch` corrections need the accessibility bus or must be left out.

## Evidence

The CI job starts an Ubuntu 26.04 virtual machine, signs a user in to a Wayland session and presses keys on the machine's own keyboard through QEMU. What the runner allows was probed first ([run 53149395553](https://github.com/hasper16/Navpaky/actions/runs/53149395553)): `ubuntu-26.04` has `/dev/kvm`, `/dev/uinput` and evdev. GNOME's headless mode would have been simpler but opens no input devices, so it cannot test this route.

Without Navpaky the wrong text stays, on both desktops. With it (what each row has to show is in the design, "Pass and fail"):

| Check | GNOME Shell 50.1 | KWin 6.6.7 |
|---|---|---|
| Word and Space, 50 times, 5 to 20 ms between key events | 50 of 50 | 50 of 50 |
| Keys typed during the Correction, 30 times | 30 of 30 | 30 of 30 |
| Overlapping keys; Enter; terminal, 10 times each | 10 of 10 each | 10 of 10 each |
| Four Layouts, 50 times | 50 of 50 | – |
| Four Layouts on a busy computer, 50 times | 50 of 50 | – |
| Slowest Layout Switch (limit 500 ms) | 35 ms, 89 ms on a busy computer | 8 ms |
| Delay of 1,000 ordinary keys (limits 1 ms and 5 ms) | median 0.15 ms, 99% within 1.08 ms | median 0.17 ms, 99% within 1.07 ms |
| Password Field in GTK 4; for a PIN; in Qt, 10 times each | 10 of 10 each | 10 of 10 each |
| Password Field in GTK 4 after ibus stopped, 10 times | 10 of 10 | – |
| Password Field in Firefox; in a new Firefox each time; in a sign-in form, 10 times each | 10 of 10 each | 10 of 10 each |
| Password Field in Chromium; in its second window, 10 times each | 10 of 10 each | 10 of 10 each |
| App that is not on the accessibility bus, 10 times | 10 of 10 | 10 of 10 |
| Word in two fields, because the app moves the focus: after the third letter; at the first letter; into a Password Field, 10 times each | 10 of 10 each | 10 of 10 each |
| Text field in Qt, 10 times | 10 of 10 | 10 of 10 |
| Text field in a page with 5,000 elements, 10 times: Firefox | 10 of 10, slowest answer 106 ms | 10 of 10, slowest answer 256 ms |
| The same: Chromium | 10 of 10, slowest answer 13 ms | 10 of 10, slowest answer 28 ms |
| The user's own access to keyboards and uinput | refused | refused |
| Helper killed; Helper frozen | keys arrive after 0.5 s; 5 s | keys arrive after 0.5 s; 5 s |
| Engine library under the Helper's unit | 1,001 of 1,001 Words corrected, stop and watchdog within the limits | the same |

### The checks can fail

Each row was run once with a fault planted for it, on GNOME, in the parts [`faults-typing`](https://github.com/hasper16/Navpaky/actions/runs/53316491872/job/165115861946) and [`faults-browsers`](https://github.com/hasper16/Navpaky/actions/runs/53316491872/job/165115861735) of the same run, and on KDE in the part [`typing`](https://github.com/hasper16/Navpaky/actions/runs/53316491872/job/165115861951) where KDE has a way of its own. All 27 faults were caught, each by every row named for it. Four of them were planted twice, so the table has 23 lines:

| Planted fault | Row that failed |
|---|---|
| The switch counts before it happened | word and Space |
| The switch takes longer than the limit | word and Space |
| Keys typed during the Correction are not held back | keys typed during the Correction |
| Keys still held are not released | overlapping keys |
| Enter goes out before the Word is corrected | Enter |
| One Backspace is missing | terminal; text field in Qt |
| The wrong Layout is the target | four Layouts, also on a busy computer |
| Each key waits 2 ms | delay of ordinary keys |
| Neither source recognises a Password Field | Password Field in GTK 4, for a PIN, in Qt, and every one in Firefox and Chromium |
| The accessibility bus is not asked | Firefox's Password Field and a new Firefox each time; app that is not on the accessibility bus |
| The hints are ignored, and the bus is not asked | Password Field in Qt |
| GNOME Shell's own copy of the purpose is used, and the bus is not asked | Password Field after ibus stopped |
| Every control gets the same number, on GNOME and on KDE | Word in two fields, in all three forms |
| The Session Part does not report that the focus moved, on GNOME and on KDE | Word in two fields: into a Password Field, and on KDE also at the first letter |
| The answer about the focus takes 350 ms | text fields in Firefox and Chromium |
| The keyboard is held for 8 seconds after the Helper ended | Helper killed |
| No watchdog | Helper frozen; engine library |
| The engine gets the keys of another Word | engine library |
| The unit hides the library | engine library |
| The unit allows memory both writable and executable | engine library |
| The signal to stop has no effect | engine library |
| The devices are open to everyone | the user's own access |
| A key is written to the log | log without text |

Both sources recognise most Password Fields, so a fault in one of them shows only while the other is not asked. In no row does GNOME Shell alone catch a Password Field that the bus misses: KDE asks only the bus and keeps nothing of the same fields.

On KDE only the two faults about the focus that moves were planted into this prototype. There the spike's checks failed with planted faults ([run 53156402772](https://github.com/hasper16/Navpaky/actions/runs/53156402772)), and two rows of this change failed on their own, the terminal and Chromium's text field ([run 53197152254](https://github.com/hasper16/Navpaky/actions/runs/53197152254)). The counter of kept Keystrokes does rise there: it shows all 6 for a field that only hides its text. So its 0 in the Password Field rows is a measurement.

### Is the wait for `keymap-changed` needed?

Not proven. On a busy computer with four Layouts, 1 Word of 350 was wrong without the wait (runs [53199894371](https://github.com/hasper16/Navpaky/actions/runs/53199894371), [53202242356](https://github.com/hasper16/Navpaky/actions/runs/53202242356) and [53203923486](https://github.com/hasper16/Navpaky/actions/runs/53203923486)) and none of 850 with it. One Word is too few to tell. The wait stays, because GNOME's source sets the keymap asynchronously.

## Not proven

Seen in the virtual machine and not explained:

- **Firefox on a large page.** One call on the accessibility bus may take 200 ms, and Firefox sometimes needs longer. The answer is then "no": a password stays safe, a Word stays uncorrected. Over all runs, 4 of 360 answers for the text field were such a "no" on KDE and 1 of 240 on GNOME, and 2 of 90 on GNOME in the build that asked the bus only in Firefox. All of them hit the extra question that each attempt of this row asks besides its Word, so the rows passed. The likely cause is the shared CI machine.
- **A Firefox that has only just started.** On 3 of 10 machines the bus gave no clear answer for its Password Field, 24 times in all, and on the other 7 it always did. Nothing was kept. The reasons are not known: the checks only counted these answers. They print the reasons now.
- **Terminal on KDE.** 2 of 10 Words were wrong in [run 53197152254](https://github.com/hasper16/Navpaky/actions/runs/53197152254) and none of 120 in the runs after it, the first of which had no change to it.
- **The wait for `keymap-changed`**, see above.

Not tried:

- The engine library in the process that holds the keyboards, and so the delay of ordinary keys with it. Nor a crash of Rust code, which the .NET runtime's own handler for SIGSEGV then sees first.
- Apps made with Electron, Flutter or Java, LibreOffice, games, and Xwayland windows apart from Qt on GNOME.
- Apps from Flatpak. By the code they get no Corrections, see "How the bus is asked". The product has to solve that.
- The desktop's own text fields, such as the search of GNOME Shell or KRunner.
- The desktop's own password dialogs, such as the one for administrator rights.
- A PIN field of an app that sends the purpose "PIN" and no hints. mutter 50.1 does not pass this purpose on, so only the bus could recognise it (read).
- What the accessibility bus costs the apps in speed, above all the browsers.
- GNOME 51, Plasma 6.8, Fedora and any desktop other than the two above.
- Real keyboards: laptops, Bluetooth, several keyboards at once (if a key is held on one while the Helper starts, those it took before have to wait for it; read in our code), unplugging, sleep, the Caps Lock light (the desktop now sets it on the virtual keyboard). The steps by hand are in `docs/manual-tests/deferred-by-hand.md`.
- A focus that moves inside a Word in Qt, Firefox or Chromium. Each app has to report it itself.
- Clicks. One that only moves the caret is no focus change, and a tap on a touchpad is not a button event in evdev, so the product has to treat touches as clicks.
- Keys above 248, such as a laptop's touchpad switch. The virtual keyboard announces every key of the real ones, but the virtual machine cannot press these.
- Running next to another program that holds the keyboard, such as keyd.
