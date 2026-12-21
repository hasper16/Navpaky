# Proposal

## Why

Navpaky v1.0.0 is on GitHub and is being submitted to the Microsoft Store (Store ID `9PNPWHJKJ4CT`). Few people know the repository, so the owner wants the Store link, with Microsoft's official "Get it from Microsoft" badge, on the README and in every release's notes now, ahead of the public listing (owner request, 2026-12-21). The README also still says Navpaky "does not correct text yet", which is false since the product changes 1–15 landed, and it mixes install internals and build steps into what a user reads first. The owner asked for a friendlier README that tells users how to install and set up Navpaky and links to the docs for details (owner request, 2026-12-21).

## What Changes

- **Release notes.** `tools/signing/New-ReleaseNotes.ps1` puts the badge, linked to `https://apps.microsoft.com/detail/9PNPWHJKJ4CT`, above `## Downloads`. The rest of the notes, including the SHA-256 table and the SmartScreen note, is unchanged.
- **README.** Rewritten for users: what Navpaky does, Install (the Store badge or `NavpakySetup.exe` from the latest release, the SmartScreen step), Set it up, Everyday use, Help and privacy, a one-line pointer for developers, and the licence. Every step is taken from `docs/user-guide.md` or the release notes and links to its section. Install internals, update signing and the one-copy rules are left to the docs.
- **Look and languages.** Both READMEs open with a centred header: the app icon (`docs/design/icons/app/navpaky.svg`), the name, the app's own tagline, the Store badge and a Download button for the latest release, and three shields.io badges (release, downloads, licence) in the brand accent `#4C86F0`. `README.uk.md` is the same README in Ukrainian, with menu and setting names from `Strings.uk.resx` and Microsoft's Ukrainian badge; a language switcher links the two.
- **Developer docs.** The README's build, Git hooks and project layout sections move unchanged to a new `docs/development.md`.
- **v1.0.0.** After merge, the existing v1.0.0 release body gets the same badge at the top, the rest byte-for-byte unchanged (a one-off `gh release edit`, no code).
- `docs/roadmap.md` gets a row.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `auto-update`: a new requirement, "Store badge in release notes".

## Impact

- `tools/signing/New-ReleaseNotes.ps1`, `README.md`, `README.uk.md` (new), `docs/development.md` (new), `docs/roadmap.md`. `.github/workflows/release.yml` is unchanged: it already calls the script.
- The badge image is Microsoft's, served from `https://get.microsoft.com/images/en-us%20dark.svg` (the file Microsoft's badge generator uses); nothing is copied into the repository. Microsoft's licence to its marks applies while the product is listed in the Store, so the badge is meant to match a live listing; the owner chose to add it ahead of the public listing.
- No app code, no stored data, no new dependencies.
