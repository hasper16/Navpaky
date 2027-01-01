# On Linux a privileged helper holds the keyboards

Status: draft, waiting for the owner's decision.

On Wayland an ordinary program cannot see keys typed into other windows, and GNOME 50 and Plasma 6.8 have no X11 session left. So on Linux Navpaky is split in two. A small helper runs as its own system user. It takes the keyboards from the kernel (evdev, `EVIOCGRAB`), passes the keys on through a virtual keyboard (uinput), and corrects a Word by pressing Backspace and then the same keys again after the Layout Switch. A part in the user's session, without privileges, switches the Layout: through `org.kde.keyboard` on KDE and through a small Shell extension of ours on GNOME.

Keystrokes never leave the helper, so the engine library of ADR 0007 runs inside it. Putting the user in the `input` group, or sending keys to the session over a socket, would let every program of the user read every key.

The evidence is in `linux/docs/input-routes.md`. A prototype corrected every Word in real Wayland sessions of GNOME 50.1 and Plasma 6.6.7 on Ubuntu 26.04, in a CI virtual machine: repeated Words, keys typed during the Correction, Enter, terminals. It left a GTK 4 password entry alone, and on Plasma a Qt password dialog, and the keyboard came back after the helper was killed or frozen. Newer versions, other distributions, real keyboards, browsers and the C# engine inside the helper have not been tried.

Consequences:

- Navpaky for Linux needs an installation with administrator rights. `.deb` and `.rpm` can do it; Flatpak and a plain AppImage cannot.
- If the helper hangs, the keyboard stops until systemd's watchdog ends it. Its code has to stay small.
- The helper also holds the settings and the word lists, which the engine needs. The app in the session sends it the focused app, the Layouts and the Password Field state.
- uinput presses keys and cannot send characters. The Layout has to be switched before the text is replaced, the other way round than on Windows, and a Typo Correction needs a table from characters to keys.
- On GNOME Navpaky depends on internal modules of GNOME Shell, which have to be checked for every GNOME release.
- On KDE the Password Field is known only from the accessibility bus, which Navpaky has to switch on for the whole session. Any program of the user can then read there what the apps show.
- The helper receives passwords like any other keys. It must drop them as soon as the desktop reports a Password Field, and the desktop does not report every one. This is weaker than on Windows, and it is the main open point for the owner.

Considered:

- An input method engine for IBus or Fcitx5. It needs no privileges and knows Password Fields, but works only in apps connected to the input method, and takes the one place a user's own input method needs. It is the fallback if a privileged helper is not acceptable.
- The XDG portals: `InputCapture` starts only at a screen edge, and `RemoteDesktop` only types.
- The accessibility keyboard monitor: reserved for the Orca screen reader.
- A GNOME extension or KWin script alone: neither sees keys typed into apps.
- Listening without holding the keyboards: Enter would reach a chat before the Word is corrected.
