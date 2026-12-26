# Submitting Navpaky to the Microsoft Store

Navpaky's second channel beside GitHub Releases (`add-store-package`). The release workflow builds `Navpaky.msix`, unsigned; the Store signs it when the owner submits it. Nothing in the workflow talks to Partner Center: every step below is the owner's. Steps 1–3 are done (2026-12-17).

## Owner steps

1. **Developer account.** Create the Partner Center developer account (individual is enough).
2. **Name.** Reserve the app name "Navpaky" in Partner Center.
3. **Identity values.** In Partner Center, Product management → Product identity, copy `Package/Identity/Name`, `Package/Identity/Publisher` and `Package/Properties/PublisherDisplayName` into [`packaging/store/identity.json`](../packaging/store/identity.json) as `name`, `publisher` and `publisherDisplayName`. They are public values, not secrets. While any of them is empty, the workflow's "Store package" step fails on its own and the rest of the release goes on.
4. **Privacy policy URL.** Give the GitHub URL of [`docs/privacy.md`](privacy.md) on `main`.
5. **Listing.** Use the listing text below. The package declares the 13 interface languages (Portuguese for Brazil and for Portugal), so Partner Center offers a listing for each. One listing is enough: keep English and Ukrainian, and remove the other languages from the submission or write a listing for them.
6. **Package.** Run a tag release, or a dry run of **Release** with the same version, and download the `store-<version>` run artifact; it holds `Navpaky.msix`. A pre-release version (`0.5.0-rc.1`) builds no Store package: the Store takes numeric versions only. Upload `Navpaky.msix` to the submission.
7. **Certification note.** Paste the note below into "Notes for certification".

## Listing text

> Navpaky fixes a word typed in the wrong keyboard layout ("ghbdtn" becomes "привет") and switches the layout for you. It runs in the notification area, works in the apps you already use, and keeps typed text on your PC.
>
> It corrects between English, Russian, Ukrainian, Belarusian, Bulgarian, Kazakh, Georgian, Armenian, Hebrew, Greek, Polish, Czech, Slovak, German, Spanish, French, Italian, Portuguese, Turkish, Hungarian, Romanian and Lithuanian.
>
> It can also fix some typos: swapped letters in 20 of these languages and, as an experiment, a letter from a neighbouring key in English and Ukrainian and "е" and "и" mixed up in Ukrainian. These switches are off until you turn them on.
>
> Navpaky can have one installed copy per user: if you installed it from GitHub before, the Store copy offers to bring your settings and word lists over and to remove the GitHub copy.
>
> Uninstalling the Store copy removes its settings, word lists and statistics with it.

## Certification note

> Navpaky is a desktop keyboard-layout corrector. It needs full trust for a low-level keyboard hook and SendInput, so that it can retype a word typed in the wrong layout in the user's foreground app and switch the layout. Typed text never leaves the PC. The app keeps the user's word lists (Protected Words they chose, for example by undoing a Correction, and Learned Words) in its own data folder, and writes them to another file only when the user exports them to a file they pick; other Words are written to disk only if the user turns on the word-analysis log, which stays in the data folder. The app sends none of these files anywhere. This version sends no telemetry.

## What the package is

- Built by [`tools/store/New-StorePackage.ps1`](../tools/store/New-StorePackage.ps1) from the release's Store publish (`Navpaky.App` built with `-p:StoreBuild=true`, the only build with the Windows SDK projection), with the manifest [`packaging/store/AppxManifest.template.xml`](../packaging/store/AppxManifest.template.xml) and the logos in `packaging/store/Assets` (rendered by `docs/design/icons/tools/build_icons.py`). GitHub copies and the install wizard recognise the Store copy by the package family name derived from `identity.json`, which every build embeds, so it must keep the values Partner Center shows.
- Version `x.y.z.0`; full trust at medium integrity (`runFullTrust` is its only capability); a startup task `NavpakyStartup` for launch at sign-in, declared off in the manifest; Welcome's launch-at-sign-in choice, on by default, turns it on at first launch, and the user can turn it off in Settings or Task Manager.
- The Store copy updates through the Store: it has no "Check for updates" item, and its data lives in its package folder (`%LOCALAPPDATA%\Packages\<package family>\RoamingState` and `LocalState`), which Windows deletes with it.
