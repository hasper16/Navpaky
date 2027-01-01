# How Navpaky can read keys, correct a Word and switch the Layout on Linux

Study for the OpenSpec change `study-linux-input`, written on 2027-01-01. The decision is in the ADR; this page holds the evidence.

**Read** means it was taken from source code or documentation of the version named, and not tried. It is unproven. **Spike** means it was seen once in the CI virtual machine, with a first prototype written before the specification. The spike is parked at commit [7915f3d](https://github.com/hasper16/Navpaky/tree/7915f3d50ecb766e482608e441e4c1b1ab0b7a27/linux) and will not be merged. The evidence that decides comes from the prototype of the tasks, against the limits in the design.

## The desktops

| | Version | Where it is used here |
|---|---|---|
| GNOME Shell and Mutter | 50.1 | Ubuntu 26.04 LTS; spike |
| GNOME Shell and Mutter | 51.2 | the current release; read |
| KWin and Plasma | 6.6.7 | Ubuntu 26.04 LTS; spike |
| KWin and Plasma | 6.8.4 | the current release; read |

There is no X11 session to fall back to: GNOME removed it in 50 ([The Register](https://www.theregister.com/2026/03/19/gnome_50/)) and Plasma in 6.8 ([KDE](https://blogs.kde.org/2025/11/26/going-all-in-on-a-wayland-future/)). Ubuntu 26.04 offers GNOME on Wayland only. X11 apps still run in Xwayland windows.

## The routes

| Route | Reads keys everywhere | Types into every app | GNOME | KDE | The user has to |
|---|---|---|---|---|---|
| **evdev and uinput in a helper** | yes | yes | spike | spike | install a package that adds a system service |
| Input method (IBus, Fcitx5) | only in apps that talk to the input method | partly | read | read | make Navpaky or its framework the input method, and give up the usual Layout list |
| Portals and libei | no | yes, after a dialog | read | read | accept a remote-control dialog |
| Accessibility keyboard monitor | yes | no | read | read | nothing, but it is reserved for the Orca screen reader |
| Shell extension or KWin script alone | no | GNOME only | read | read | enable the extension |

### evdev and uinput

The kernel gives every key event of `/dev/input/event*` to a program that may open the file, and `/dev/uinput` lets a program create a keyboard. Neither asks the desktop, so the route is the same on GNOME, KDE, other Wayland desktops, X11 and in every app.

- **Access.** systemd gives the event files to the group `input` ([50-udev-default.rules](https://github.com/systemd/systemd/blob/v263/rules.d/50-udev-default.rules.in)). If the user joins that group, as many guides advise, every program of the user can read all keys, passwords included. The `uaccess` tag has the same effect. So the keyboards must belong to a separate system user, and that user's process must not hand the keys on. See "What the helper protects".
- **Holding keys back.** With `EVIOCGRAB` only the helper receives the keyboard's events, until it lets go or its process ends (`evdev.c`, `evdev_release`). Programs such as [keyd](https://github.com/rvaiya/keyd) work this way.
- **Long Words.** A reader's buffer holds 64 events (`evdev.c`, `EVDEV_MIN_BUFFER_SIZE`), and one key press with its release takes 4. Replaying a Word of 20 letters is about 160 events, so the helper pauses for 1 ms after each key.
- **Password Fields.** The kernel does not know them. The desktop has to say so; see below.

### Input method: IBus and Fcitx5

An engine gets the keys of the focused text field before the app and can change the text.

- **Replacing the Word** with `delete_surrounding_text` needs the app's support. The GNOME terminal has none: both functions are empty in VTE ([vte.cc](https://gitlab.gnome.org/GNOME/vte/-/blob/master/src/vte.cc), `im_delete_surrounding`, bug 726191). GNOME Shell drops the request when the app reported no surrounding text (`inputMethod.js`, `_onDeleteSurroundingText`). Byte and character offsets were mixed up several times ([mutter#3102](https://gitlab.gnome.org/GNOME/mutter/-/issues/3102), [WebKit 326818](https://bugs.webkit.org/show_bug.cgi?id=326818)). An engine can send Backspace keys instead, which would avoid this; that was not tried.
- **GNOME** has IBus built in, but an engine is one entry of the Layout list, next to "English" and "Ukrainian". Navpaky would be active only while the user has chosen Navpaky, and would have to produce the characters of every Layout itself.
- **KDE** lets the user choose one input method program for Wayland apps, off by default ([Fcitx wiki](https://fcitx-im.org/wiki/Using_Fcitx_5_on_Wayland)). Users who already use Fcitx5 for Chinese or Japanese could not choose Navpaky too, except as an add-on to Fcitx5.
- **Reach.** Apps without an input method connection are not covered. Chromium and Electron needed command-line switches according to the same page, which says that part may be out of date.
- **For it:** no privileges, and the input method is told about Password Fields.

It stays the fallback if the helper is not accepted.

### Portals and libei

- `InputCapture` starts only when the pointer crosses a screen edge. Its documentation says: "There is currently no way for an application to activate immediate input capture" ([xdg-desktop-portal 1.22.2](https://github.com/flatpak/xdg-desktop-portal/blob/1.22.2/data/org.freedesktop.portal.InputCapture.xml)).
- `RemoteDesktop` can type keys, after a dialog, and can remember the permission. It could replace uinput but not evdev, so the helper would still be needed.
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
| When the switch counts | after the `keymap-changed` signal. `activate()` returns earlier, because the keymap is set asynchronously (`keyboardManager.js`, `_doApply`) | when `setLayout` returns |
| More than three Layouts | GNOME Shell splits them into keymaps of three, so a switch can load another keymap | one keymap, at most four Layouts (XKB) |

An extension must name the GNOME versions it supports, so it needs at least a check for every GNOME release, twice a year. It uses `getInputSourceManager` and `getKeyboardManager`, which are GNOME Shell's internal modules. Both files are almost unchanged between 50.0 and 51.2.

## Password Fields

| | Source | State |
|---|---|---|
| GNOME | the input purpose that GNOME Shell passes on to IBus. The extension reads it from a private field, `Main.inputMethod._purpose` | spike, with a GTK 4 password entry |
| KDE | KWin knows the input purpose but gives it only to the chosen input method (`inputmethod.cpp`). The accessibility bus (AT-SPI) gives the role of the focused field, "password text" among them | spike, with a GTK 4 password entry and the Qt password dialog of KDE |

On KDE, following focus events was tried first and failed: every field of a new GTK 4 window was refused. A GTK app asks who listens only after it has registered on the accessibility bus (`gtkatspiroot.c`, 4.22), and by then the first field has the focus already. So the spike asks the active window for its focused element when a Word is about to be corrected. It refuses when any focused element is a password field, when none is focused, or when an app does not answer within 300 ms.

"Any" matters. GTK marks one element as focused, but Qt marks several: 8 in Konsole, and 3 in KDE's password dialog, where the password field was only one of them. An earlier version took the first and could have missed it. An app that marks the wrong element only is not caught at all.

Qt apps describe their widgets only after the session part sets `org.a11y.Status IsEnabled`. That holds for the whole session: from then on any program of the user can read from the accessibility bus what the apps show. Users without a screen reader do not have this exposure today.

Both are weaker than on Windows:

- The helper receives the keys of a password before anyone can say that it is one. It can only forget them. The spike kept them until the Trigger Key and then left the text alone, which is not enough: the Windows spec keeps none. Design D6 asks at the start of a Word instead. That is unproven.
- An app that describes its fields to neither the input method nor the accessibility bus looks like an ordinary window. A password prompt inside a terminal (`sudo`) is not marked at all.

## Tray

Both desktops use the `StatusNotifierItem` protocol. Plasma has it built in. GNOME has no support in 50 or 51 (no `StatusNotifier` in `main.js`); it comes from the extension [AppIndicator and KStatusNotifierItem Support](https://github.com/ubuntu/gnome-shell-extension-appindicator). Ubuntu ships that extension turned on, and Fedora only packages it. Since Navpaky needs its own extension on GNOME anyway, the icon can come from there. Read, not run.

## Packaging

| Format | Can it bring the helper? |
|---|---|
| `.deb`, `.rpm` | Yes: a system user, a systemd unit, a udev rule, and the GNOME extension for all users. First choice |
| AppImage | No. It has no installation step, so it would have to ask for administrator rights and write the unit itself |
| Flatpak | No. A sandboxed app cannot install a system service. `--device=input` gives access only to what the user can open anyway |

## What the helper protects

This is how the route is designed; the spike worked this way.

- Keystrokes stay in the helper's memory. The session part learns only that a switch is wanted.
- The helper has its own user, no network, no capabilities and no core dumps.
- It accepts one connection, from one user ID.

What remains:

- A program of the same user can take the session part's place. It then learns when a Correction happens and can refuse or fake the switch. It cannot read keys.
- The helper sees every key of the machine, including those typed at the lock screen and by other users who sign in on the same seat. The product must stop listening when the signed-in user's session is not the active one.
- On KDE the accessibility bus is switched on for every app (see Password Fields).
- Any program of the user can ask the GNOME extension for the active Layout, or switch it.

## What the engine library means for this route

ADR 0007 gives the apps the C# engine as a native library. Read in the draft of its messages on 2027-01-01, not run:

- The engine must run in the helper, because it needs every key. The helper then also holds the settings, Excluded Apps and word lists, and a library of about 39 MB. The session part has to send it the focused app, the Password Field state and the Layouts. That is the harmless direction: into the helper.
- `replaceText` carries text and comes before `switchLayout`. uinput presses keys and cannot send characters, so on Linux the switch has to come first and the text has to become keys of the new Layout. A plain Correction can press the same keys again, as the spike does. A Typo Correction or a Selection needs a table from characters to keys, which libxkbcommon can build from the Layout.
- The engine wants the text before the caret compared with the expected one, where possible. The helper cannot read it, so `mustMatch` corrections need the accessibility bus or must be left out.

## Evidence from the spike

The CI job starts an Ubuntu 26.04 virtual machine, signs a user in to a Wayland session and presses keys on the machine's own keyboard through QEMU. Run [53164507625](https://github.com/hasper16/Navpaky/actions/runs/53164507625), commit 7915f3d:

| Check | GNOME Shell 50.1 | KWin 6.6.7 |
|---|---|---|
| Without Navpaky the wrong text stays | pass | pass |
| Word and Space, 20 times, 5 to 20 ms between key events | pass | pass |
| Keys typed during the Correction, 10 times | pass | pass |
| Keys that overlap, as in fast typing | pass | pass |
| Enter as the Trigger Key: the app gets it after the corrected Word | pass | pass |
| Terminal (GNOME Terminal, Konsole) | pass | pass |
| GTK 4 password entry: the text and the Layout stay, and the session part refused | pass | pass |
| KDE password dialog (Qt): the same | – | pass |
| The user can open no keyboard and no uinput; another user is disconnected | pass | pass |
| Helper killed: the keyboard works after 0.5 s | pass | pass |
| Helper frozen: the keyboard works after 5 s (watchdog limit 2 s) | pass | pass |
| The first two again with four Layouts, the target in another keymap | pass | not run |
| Switch confirmed, from request to answer | 63 of 63, 18 ms on average, 32 ms at most | 33 of 33, 13 ms on average, 131 ms at most |

The time on KDE includes the question for the focused element, mostly in a window with one field. A browser window has thousands of elements and was not tried.

**The checks can fail.** Faults were planted on purpose and reverted:

| Fault | Result |
|---|---|
| Password Fields ignored | the password entry check fails on [KDE](https://github.com/hasper16/Navpaky/actions/runs/53156402772) and [GNOME](https://github.com/hasper16/Navpaky/actions/runs/53158108957) |
| Keys typed during a Correction dropped | that check fails 10 times of 10 ([KDE](https://github.com/hasper16/Navpaky/actions/runs/53156402772)) |
| No watchdog | the keyboard stays dead after the helper freezes ([KDE](https://github.com/hasper16/Navpaky/actions/runs/53156402772)) |
| GNOME: the switch confirmed without waiting for `keymap-changed` | **no check fails** ([GNOME](https://github.com/hasper16/Navpaky/actions/runs/53158108957)) |

So these checks do not show that the wait for `keymap-changed` is needed. It stays because GNOME's source sets the keymap asynchronously, and a slower or busier machine may show it.

What the CI runner allows was probed first (run [53149395553](https://github.com/hasper16/Navpaky/actions/runs/53149395553)): `ubuntu-26.04` has `/dev/kvm`, `/dev/uinput` and evdev. GNOME's headless mode would have been simpler but opens no input devices, so it cannot test this route.

## Not proven

- That no Keystroke of a password is kept. The checks above saw only the text and the Layout.
- The delay that the helper adds to ordinary keys. It was not measured.
- GNOME 51, Plasma 6.8, Fedora and any desktop other than the two above.
- Real keyboards: laptops, Bluetooth, several keyboards at once, unplugging, sleep, the Caps Lock light (the desktop now sets it on the virtual keyboard).
- Clicks and focus changes that move the caret. A tap on a touchpad is not a button event in evdev, so the product needs focus changes from the desktop and has to treat touches as clicks.
- Apps other than a GTK 4 window and the desktop's terminal: browsers, Electron, LibreOffice, games and Xwayland windows.
- Password Fields in other apps than a GTK 4 entry and, on KDE, one Qt dialog. Browsers above all.
- Keys above 248, such as a laptop's touchpad switch. The virtual keyboard announces every key of the real ones, but the virtual machine cannot press these.
- Running next to another program that holds the keyboard, such as keyd.
