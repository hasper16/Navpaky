# On Linux a privileged Helper holds the keyboards

The owner agreed to this route on 2027-01-01, to be tried first on Ubuntu 26.04 with GNOME and then with KDE. The prototype of the OpenSpec change `study-linux-input` has met every limit of its design on both since 2027-01-02.

On Wayland an ordinary program cannot see keys typed into other windows, and GNOME 50 and Plasma 6.8 have no X11 session left. So on Linux Navpaky is split in two. A small Helper runs as its own system user. It takes the keyboards from the kernel (evdev, `EVIOCGRAB`), passes the keys on through a virtual keyboard (uinput), and corrects a Word by pressing Backspace and then the same keys again after the Layout Switch. A part in the user's session, without privileges, switches the Layout: through `org.kde.keyboard` on KDE and through a small Shell extension of ours on GNOME. It also tells the Helper whether the focus is in a Password Field.

Keystrokes never leave the Helper, so the engine library of ADR 0007 runs inside it. Putting the user in the `input` group, or sending keys to the session over a socket, would let every program of the user read every key.

The evidence is in `linux/docs/input-routes.md`. In a CI virtual machine with Ubuntu 26.04, in real Wayland sessions of GNOME 50.1 and Plasma 6.6.7, the prototype corrected every Word: 50 in a row, with keys typed during the Correction, with Enter, in terminals, in Qt, and in large pages of Firefox and Chromium. Of Password Fields in GTK 4, Qt, Firefox and Chromium it kept nothing after 300 ms. Over all runs an ordinary key was delayed by 0.1 to 0.25 ms at the median, and the keyboard came back after the Helper was killed or frozen. The engine library ran in a test program under the Helper's systemd unit as it is, which forbids memory both writable and executable, and answered a Trigger Key in about 0.2 ms.

Newer versions, other distributions, real keyboards, apps made with Electron, Flutter or Java and apps from Flatpak have not been tried, nor has the engine library in the process that holds the keyboards. Two things were seen and not explained: Firefox sometimes answers too late on a large page, and a Word there then stays uncorrected; and in one early run 2 of 10 Words in KDE's terminal were wrong. Whether GNOME's `keymap-changed` signal has to be awaited is not proven either.

Consequences:

- Navpaky for Linux needs an installation with administrator rights. `.deb` and `.rpm` can do it; Flatpak and a plain AppImage cannot.
- If the Helper hangs, the keyboard stops until systemd's watchdog ends it. Its code has to stay small.
- The Helper also holds the settings and the word lists, which the engine needs. The app in the session sends it the focused app, the Layouts and the Password Field state.
- uinput presses keys and cannot send characters. The Layout has to be switched before the text is replaced, the other way round than on Windows, and a Typo Correction needs a table from characters to keys.
- On GNOME Navpaky depends on internal parts of GNOME Shell, which have to be checked for every GNOME release.
- On both desktops Navpaky has to switch on the accessibility bus for the whole session, in every app: on KDE nothing else names a Password Field, and on GNOME both the bus and GNOME Shell have to call a control ordinary. Any program of the user can then read there what the apps show. The owner agreed on 2027-01-01 for KDE and on 2027-01-02 for GNOME, on the condition that the product asks the user first. Without that consent Navpaky corrects nothing.
- An app that is not on the accessibility bus gets no Corrections. Neither does one from Flatpak, as far as we read: on the bus only the process whose window has the keyboard is believed, and there such an app appears with the process of its D-Bus proxy. The product has to solve that.
- The Helper types a Correction into whichever window has the keyboard by then. The product has to end it when the focus moves during the Layout Switch. And since another program of the user can take the Session Part's place, it could have a Word typed into its own window; the product needs an answer to that.
- The Helper receives passwords like any other keys. It asks the desktop at the start and the end of each Word and keeps nothing from a Password Field. But an app may describe a field without saying that it hides its text, as a terminal does at a password prompt, and then its Keystrokes are kept like ordinary text. This is weaker than on Windows. The owner accepted it on 2027-01-01 for the prototype only, which runs in the CI virtual machine; the product needs its own decision.
- A Word has to end on a click and on a focus change, as on Windows. The prototype ends it when the focus is reported to have moved: by the Shell on GNOME, by the app on the accessibility bus on KDE. Where nobody reports it, a user name, a click into the password box and the next keys are one Word if no pause between them is longer than 2 seconds, and then the Helper holds the beginning of the password. The prototype does not see clicks at all. That would need the mice as well, and a tap on a touchpad is not a button event in evdev. The product has to close both gaps. On KDE the prototype also believes every app on the bus, so one in the background can cut a Word in two, or learn when each key is pressed; the product has to take these reports only from the app that has the keyboard.
- The Helper reads the keys of the whole machine, also those typed at the lock screen and in the sessions of other users, while the Session Part goes on answering for its own session. So the Helper must keep and correct nothing while that session is locked or is not the active one. The lock screens of GNOME and KDE belong to the session, which stays the active one.

Considered:

- An input method engine for IBus or Fcitx5. It needs no privileges and knows Password Fields, but works only in apps connected to the input method, and takes the one place a user's own input method needs. It is the fallback if a privileged Helper is not acceptable.
- The XDG portals: `InputCapture` starts only at a screen edge, and `RemoteDesktop` only types.
- The accessibility keyboard monitor: reserved for the Orca screen reader.
- A GNOME extension or KWin script alone: neither sees keys typed into apps.
- Listening without holding the keyboards: Enter would reach a chat before the Word is corrected.
- On GNOME, asking GNOME Shell alone about Password Fields: Firefox calls one ordinary when it has the focus as the page opens.
- On GNOME, asking the accessibility bus only in programs with Firefox's engine: it met the limits too, but everywhere else it trusts GNOME Shell alone, and Flutter, by its source code, gives the Shell no sign of a Password Field.
