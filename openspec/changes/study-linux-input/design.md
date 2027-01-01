# Design

## Context

See `proposal.md` for the motivation and `linux/docs/input-routes.md` for the comparison of the routes. The specs of the Windows version set the bar: `text-replacement` ("Key order is preserved") and `layout-management` ("Verified Layout Switch", 500 ms). The Linux route has to be able to meet them.

## Goals / Non-Goals

**Goals:**
- Show, in real GNOME and Plasma sessions, that one route can do all three things, or show what stops it.
- Find out which part needs privileges and keep that part small.

**Non-Goals:**
- Deciding whether a Word is wrong. The prototype knows two invented Words, a short and a long one.
- Hotplugged keyboards, several seats, Undo, Hotkey, mouse clicks, Excluded Apps.

## Decisions

### D1. Keys come from evdev and go out through uinput

Every other route fails on one of the two desktops or in ordinary apps (see the study). evdev and uinput are kernel interfaces, so they do not depend on the compositor, the toolkit or the app.

### D2. The helper holds the keyboards (EVIOCGRAB) instead of listening

`text-replacement` requires that the Trigger Key and keys pressed during a Correction arrive after the corrected text. A listener cannot hold a key back: the Space or Enter has reached the app before the Correction starts. So the helper grabs the keyboards, passes every key on through its own virtual keyboard, and holds keys back only while a Correction runs.

The cost: if the helper hangs, the keyboard is dead. The kernel drops the grab when the process ends, so systemd's watchdog ends a helper that stops answering. The helper grabs a keyboard only while no key on it is down; otherwise the desktop would miss the release.

### D3. A Correction replays keys, it does not type characters

The Word is a list of Keystrokes. The helper asks for the Layout Switch, waits for the confirmation, then sends Backspace for each Keystroke, the same Keystrokes again and the Trigger Key. The desktop turns them into the Rendering of the new Layout. No character ever has to be typed by code point, and the clipboard is not used.

The Layout is switched first, so a refused or late switch (500 ms) leaves the text untouched. Keys still held from fast typing are released on the virtual keyboard before the replay, because the kernel drops a press of a key that is already down.

### D4. The Word stays in the helper

Both `input` group membership and a socket that hands out keys would let every program of the user read the keyboard. A check of the peer's user ID does not help, since those programs run as the same user. So the keys never leave the helper. It sends the session part one byte, the number of the request, and gets that number and yes or no back. In the product the engine therefore runs inside the helper.

The helper runs as its own system user without a login, started by systemd with a restricted unit. It keeps one connection, the newest, and only from one user ID; others are dropped at once.

### D5. The session part switches the Layout and refuses in a Password Field

It holds no privileges. It switches only if the expected Layout is active and the focus is not in a Password Field, so both are checked at the moment of the Correction.

- **KDE**: `org.kde.keyboard` on the session bus (`getLayout`, `setLayout`). KWin does not export the input purpose, so the Password Field comes from the accessibility bus (AT-SPI, role "password text"). The session part asks for the focused element at that moment; focus events are not reliable, and Qt marks several elements as focused, so one password field among them is enough to refuse (see the study).
- **GNOME**: GNOME has no interface for other programs, so a small Shell extension provides one. It answers after the `keymap-changed` signal and not after `activate()`, because GNOME Shell applies the keymap asynchronously. It reads the input purpose from the Shell's input method object, which is not a public interface.

### D6. Evidence comes from virtual machines, not from a headless compositor

GNOME's headless mode does not open input devices (`META_SEAT_NATIVE_FLAG_NO_LIBINPUT`), so it cannot test this route. The CI job starts an Ubuntu 26.04 cloud image with KVM, installs GNOME or Plasma, signs a user in, and presses keys through QEMU's QMP interface. To the guest they come from a hardware keyboard, independent of the prototype's own uinput code. A small GTK window and a terminal receive the text, and the check compares what they received.

| Check | What would disprove the route |
|---|---|
| Word and Space, repeated | the switch and the replay race |
| Enter as the Trigger Key | the app gets Enter before the corrected text |
| keys typed during the Correction | keys lost, or out of order |
| keys overlapping as in fast typing | letters missing in the replay |
| terminal | the route depends on the toolkit |
| password entry, and a Qt password dialog on KDE | Navpaky changes a password |
| four Layouts | on GNOME the fourth is in another keymap |
| helper killed, helper stopped | the keyboard stays dead |
| the user's own access | the user can read `/dev/input` |

### D7. Threads

One thread per keyboard reads events and one thread per connection reads the session part's answers. All of them only send to one channel. The main thread is the only owner of the Word and the virtual keyboard, and the only one that writes to either.

## Risks / Trade-offs

- [A privileged service is a hard sell and rules out Flatpak] → the unit is restricted, and the ADR says what remains exposed.
- [A GNOME extension needs an update for most GNOME releases] → it is small, and the ADR names the private parts it uses.
- [Confirming the GNOME switch too early failed no check] → the wait for `keymap-changed` rests on GNOME's source alone; the study says so.
- [A virtual machine is not a laptop] → real keyboards, sleep, hotplug and other desktops' versions are listed as not proven.
