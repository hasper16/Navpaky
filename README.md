<p align="center">
  <img src="docs/design/icons/app/navpaky.svg" width="120" height="120" alt="Navpaky logo: a Q key and a Й key joined by arrows">
</p>

<h1 align="center">Navpaky</h1>

<p align="center"><b>Type away, we'll fix it.</b></p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9PNPWHJKJ4CT"><img src="https://get.microsoft.com/images/en-us%20dark.svg" height="48" alt="Get it from Microsoft"></a>
  &nbsp;&nbsp;
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/badge/Download-NavpakySetup.exe-4C86F0?style=for-the-badge&amp;logo=github" height="48" alt="Download NavpakySetup.exe"></a>
</p>

<p align="center">
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/github/v/release/hasper16/Navpaky?color=4C86F0" alt="Latest release"></a>
  <a href="https://github.com/hasper16/Navpaky/releases"><img src="https://img.shields.io/github/downloads/hasper16/Navpaky/total?color=4C86F0" alt="Downloads"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPL--3.0--or--later-4C86F0" alt="Licence: GPL-3.0-or-later"></a>
</p>

<p align="center">
  <b>English</b> |
  <a href="README.uk.md">Українська</a> |
  <a href="README.cs.md">Čeština</a> |
  <a href="README.de.md">Deutsch</a> |
  <a href="README.es.md">Español</a> |
  <a href="README.fr.md">Français</a> |
  <a href="README.it.md">Italiano</a> |
  <a href="README.pl.md">Polski</a> |
  <a href="README.pt.md">Português</a> |
  <a href="README.tr.md">Türkçe</a> |
  <a href="README.el.md">Ελληνικά</a> |
  <a href="README.bg.md">Български</a> |
  <a href="README.kk.md">Қазақ тілі</a>
</p>

Typed a whole word before noticing the wrong keyboard layout was on? Navpaky (Ukrainian «навпаки»,
"vice versa") fixes it for you: `ghbdtn` becomes `привет`, and the layout switches so you can keep
typing. It sits quietly in the Windows notification area and works in the background.

It corrects between 22 languages: English, Russian, Ukrainian, Belarusian, Bulgarian, Kazakh,
Georgian, Armenian, Hebrew, Greek, Polish, Czech, Slovak, German, Spanish, French, Italian,
Portuguese, Turkish, Hungarian, Romanian and Lithuanian. Its own windows and the installer speak 13
languages: English, Ukrainian, Czech, German, Spanish, French, Italian, Polish, Portuguese, Turkish,
Greek, Bulgarian and Kazakh.

## Install

Pick one:

- **[Microsoft Store](https://apps.microsoft.com/detail/9PNPWHJKJ4CT):** the Store installs Navpaky
  and keeps it updated.

- **Direct download:** get `NavpakySetup.exe` from the
  [latest release](https://github.com/hasper16/Navpaky/releases/latest) and run it. It installs
  Navpaky for your account, with no administrator rights.

If Windows SmartScreen says "Windows protected your PC", choose **More info**, then **Run anyway**.
The [user guide](docs/user-guide.md#installing) walks through the installer's pages and explains how
to check the download. The release page lists the other downloads: the installer as a zip for work
PCs that block programs in temporary folders, and a portable copy that runs without installing. With
administrator rights, `NavpakySetup.exe` can also install for all users.

Use one or the other: Navpaky allows one installed copy per user. The installer refuses while the
Store copy is installed, and uninstalling the Store copy
[deletes its settings, word lists and statistics](docs/privacy.md#microsoft-store-copy). The Store
copy offers to bring over the settings, word lists and statistics of a copy installed from GitHub.

## Set it up

1. **Go through the Welcome.** The first start opens a short Welcome window: what Navpaky does, a
   field to try it, and your first choices.
   [More about it](docs/user-guide.md#first-start-the-welcome-window); reopen it any time with
   **First steps** in the tray menu.
2. **Check your layouts.** Navpaky corrects between the keyboard layouts of these nine languages
   installed in Windows and needs layouts of at least two of them; [languages and
   layouts](docs/user-guide.md#languages-and-keyboard-layouts) explains how.
3. **Find the icon.** Navpaky shows a small key in the notification area with the language you type
   in, such as "EN". Windows 11 may hide it under the arrow;
   [the user guide](docs/user-guide.md#the-tray-icon) shows how to keep it in sight.
4. **Open Settings.** Click the icon and choose **Settings**. Every change applies at once,
   including the interface language under **General**.
5. **Choose how it corrects.** Under **Correction**, turn automatic correction on or off and pick a
   Sensitivity: Balanced, Cautious or Aggressive.
6. **Pick your Hotkey.** Under **Hotkey**, choose a double tap of Shift, Ctrl or Alt, Ctrl+Space,
   Win+Space, or your own combination.
7. **Leave some apps alone.** Under **Apps and words**, list the apps where Navpaky stays off.

[Settings in the user guide](docs/user-guide.md#settings) explains every option.

## Everyday use

- **You mistype in the wrong layout:** Navpaky corrects the word when you finish it with Space,
  Enter or Tab (choose which under **Settings → Correction**).
- **It got it wrong:** press Ctrl+Z (or the Hotkey) right after, unless Enter triggered the
  correction: that one can't be undone. Your text comes back, and Navpaky leaves that word alone
  from then on if it has 3 letters or more.
- **It missed a word:** press the Hotkey to convert it. If Navpaky didn't know the word, it learns
  it for next time.
- **Convert a selection:** select the text and press the Hotkey.
- **Take a break:** click the tray icon to pause Navpaky for a while, turn Auto Correction off, or
  turn Navpaky off in the app you were just typing in.

[Teaching Navpaky](docs/user-guide.md#teaching-navpaky) explains how it learns, and
[Statistics and diagnostics](docs/user-guide.md#statistics-and-diagnostics) shows what it counts.

## Help and privacy

- **How-to:** the [user guide](docs/user-guide.md).
- **Privacy:** what you type stays on your PC and is never sent. A copy installed from GitHub checks
  GitHub for updates (turn that off under **Settings → General**); anything else is sent only if you
  agree: [what Navpaky sends](docs/privacy.md).
- **Security:** to report a vulnerability, see [SECURITY.md](SECURITY.md).
- **Problems and ideas:** [open an issue](https://github.com/hasper16/Navpaky/issues).

Most translations have not been checked by native speakers yet; corrections are welcome
([docs/translation.md](docs/translation.md)).

## For developers

Navpaky is a Windows analog of the macOS app Rekey, written from scratch in C# / .NET 11 and WPF. To
build it and find your way around, start with [docs/development.md](docs/development.md); the plan
is in [docs/roadmap.md](docs/roadmap.md).

## Licence

The code is licensed under GPL-3.0-or-later (see [LICENSE](LICENSE)). Language data (the Language
Profiles in `src/Navpaky.Core/Profiles`, built from `data/sources`) is licensed under CC BY-SA 4.0,
with its sources and attribution in [data/sources/SOURCES.md](data/sources/SOURCES.md).
