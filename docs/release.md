# Releasing Navpaky

Navpaky ships as a Velopack installer on the GitHub Releases of `hasper16/Navpaky`. Installed copies check that feed and download a newer full package. They apply it only when its checksum matches the feed **and** its release signature (`<package>.sig`, an ECDSA P-384 signature over the package's SHA-256, id and version) verifies against the public key built into the app. Once a code-signing certificate exists and its publisher is pinned in `NavpakyPublisher.Pin`, every executable and library must also carry a valid Authenticode signature: Navpaky's own files from that publisher, the .NET runtime's from it or a Microsoft signer in `NavpakyPublisher.ThirdParty`. See spec `auto-update` and the designs of `add-auto-update-and-installer`, `publish-as-folder`, `release-without-code-signing` and `move-update-key-to-p384`.

Copies v0.1.0–v0.2.2 trust the previous P-256 key instead. Every release therefore signs twice, and its `.sig` holds two lines: first a legacy P-256 line in the form those copies check, then the P-384 line. See [Key rotation](#key-rotation).

Releases ship without a certificate for now (owner decision, 2026-12-15). The downloads are unsigned, Windows SmartScreen warns about them, and the release notes explain "More info → Run anyway" and list every download's SHA-256 hash.

## One-time setup

1. **Release key.** On your own PC, in PowerShell 7 (`pwsh`), in a folder outside the repository, run:
   ```powershell
   $key = [Security.Cryptography.ECDsa]::Create([Security.Cryptography.ECCurve+NamedCurves]::nistP384)
   Set-Content -NoNewline -Path navpaky-update-key-p384.private.pem -Value $key.ExportPkcs8PrivateKeyPem()
   Set-Content -NoNewline -Path update-key.pub -Value $key.ExportSubjectPublicKeyInfoPem()
   Get-Content -Raw navpaky-update-key-p384.private.pem | gh secret set NAVPAKY_UPDATE_KEY_P384 --env release --repo hasper16/Navpaky
   # Store navpaky-update-key-p384.private.pem in your password manager now, then:
   Remove-Item navpaky-update-key-p384.private.pem
   ```
   The legacy P-256 secret `NAVPAKY_UPDATE_KEY` stays as it is. Its public key is committed as `tools/Navpaky.ReleaseSigning/legacy-update-key-p256.pub`, which only `release.yml` reads; the app never embeds it.
   The `release` environment must exist first (step 2). PowerShell has no `<` input redirection, so the key goes through a pipe. The password-manager copy is the only backup: without it, no later release can be signed for the copies already installed.

   Hand over only `update-key.pub`. A small PR commits it as `src/Navpaky.App/Updates/update-key.pub` before the first tag; the app embeds it, and `release.yml` checks every signature against it. Until it is committed, every build refuses updates (`NoReleaseKey`) and every tag fails at "Sign the update package". Never commit the private key: `.githooks/pre-commit` blocks `.pem` files and private-key blocks.

   - **Lost key:** installed copies can no longer update; users reinstall from the release page. Generate a new pair and commit the new `update-key.pub`.
   - **Leaked key:** treat it as an incident. Remove the secret, generate a new pair, and publish a release signed with the old key that ships the new `update-key.pub`; later releases are signed with the new key. Tell users in the release notes.
2. **Release environment.** In the repository settings create the environment `release`, limit its deployment tags to `v*`, and optionally require a reviewer. It holds `NAVPAKY_UPDATE_KEY_P384` (step 1), the legacy `NAVPAKY_UPDATE_KEY` (see Key rotation) and, later, `VPK_SIGN_PARAMS` (below). Pull-request workflows never see them: `release.yml` has no `pull_request` trigger, and only tag runs enter the environment.

### Key rotation

v0.2.3 moved the release key from P-256 to P-384 (`move-update-key-to-p384`, owner decision 2026-12-20). From v0.2.3 the app embeds only the P-384 key and refuses a package signed only with P-256. Copies v0.1.0–v0.2.2 embed only the P-256 key, so every release keeps a legacy P-256 line, signed with `NAVPAKY_UPDATE_KEY` and checked against `legacy-update-key-p256.pub` before publishing. Velopack updates a copy straight to the newest release, so only the newest release needs that line.

**Dropping the legacy line** strands every copy still at v0.2.2 or older: its users must reinstall from the release page. It is the owner's decision, made only when both hold (design decision):
- at least 6 months have passed since v0.2.3 was published;
- the notes of an earlier release announced the drop.

It is done in its own OpenSpec change, which removes the secret `NAVPAKY_UPDATE_KEY`, `tools/Navpaky.ReleaseSigning/legacy-update-key-p256.pub` and `LegacySignature`.

**Lost or withdrawn legacy key.** While the legacy line ships, a tag fails without `NAVPAKY_UPDATE_KEY`, so it also blocks updates for P-384 copies. Restore it from the password-manager backup. If that is impossible (lost, or leaked and withdrawn), drop the legacy line early in its own change: P-384 copies keep updating, and copies at v0.2.2 or older reinstall from the release page; say so in the release notes.

**Reverting this rotation** is safe only before v0.2.3 is published. Afterwards, copies at v0.2.3 or later trust only the P-384 key, so every later release must keep the P-384 line.

### Optional: Authenticode

When a code-signing certificate exists (V3, `add-code-signing`), it adds to the release signature and replaces nothing:

1. **Certificate.** Choose one whose key stays in hardware or a cloud signing service. Never commit a certificate, key or password; `.githooks/pre-commit` blocks `.pfx`, `.pem` and `.key` files.
2. **Publisher pin.** Read the subject and the issuing CA of a file signed with that certificate:
   ```powershell
   $sig = Get-AuthenticodeSignature .\signed-file.exe
   $sig.SignerCertificate.Subject
   $chain = [Security.Cryptography.X509Certificates.X509Chain]::new()
   $null = $chain.Build($sig.SignerCertificate)
   $chain.ChainElements[1].Certificate.Thumbprint
   ```
   Put both into `NavpakyPublisher.Pin` in `src/Navpaky.App/Updates/NavpakyPublisher.cs` (an OpenSpec change, since it decides which updates users accept). List every CA thumbprint the provider may issue from; renewing with another CA needs a release that adds it first. From then on, updates need both the release signature and the Authenticode signature.

   The same file lists the third-party signers (`ThirdParty`) that `vpk` leaves on the .NET runtime's files; `tools/signing/Assert-PackageSigners.ps1` holds the same pairs, and a unit test keeps the two equal. When a new runtime is signed by another Microsoft CA, the tag release fails at "Check the package's signers" and names the files; add the new subject and CA thumbprint to both, in an OpenSpec change.
3. **Secret.** Add `VPK_SIGN_PARAMS` to the `release` environment: the signtool arguments `vpk pack --signParams` passes, such as `/fd sha256 /tr http://timestamp.digicert.com /td sha256 /sha1 <thumbprint>`, or the `/dlib` and `/dmdf` arguments of a cloud signing client. A provider that needs a client library or a sign-in step adds that step to `release.yml` before "Pack". Set the pin and the secret in the same change: a pin without signed releases refuses every update.

## Publishing a release

1. Merge everything into `main` and wait for CI.
2. Tag the commit and push the tag (the owner does this):
   ```bash
   git tag v0.2.0
   git push origin v0.2.0
   ```
3. `release.yml` builds, tests, publishes a self-contained `win-x64` folder with ReadyToRun, and packs it with `vpk pack` (Start-menu shortcut only: the desktop shortcut is the user's choice). The folder build runs from its install folder; the former single-file build extracted itself to `%TEMP%\.net\Navpaky.App\` at every first start, which application control often blocks (`publish-as-folder`). `vpk pack` also produces Velopack's portable zip from that folder layout, which the workflow renames to `Navpaky-Portable.zip`.

   "Sign the update package" then signs `navpaky-app-<version>-full.nupkg` through `tools/Navpaky.ReleaseSigning`: with `NAVPAKY_UPDATE_KEY` (legacy P-256 line) and `NAVPAKY_UPDATE_KEY_P384` (P-384 line). It checks the P-384 line against the committed `update-key.pub` and the legacy line against `legacy-update-key-p256.pub`. A missing secret, a key on the wrong curve, a missing public key or a mismatch fails the run.

   It publishes the install wizard twice:
   - `NavpakySetup.exe`, one file with that release's `navpaky-app-win-Setup.exe` inside (`-p:EmbeddedSetupPath`). It still extracts itself to `%TEMP%` at start, because WPF's mixed-mode assemblies cannot load from inside a bundle (dotnet/wpf#11842).
   - `NavpakySetup.zip`, the wizard as a folder `NavpakySetup\` with the setup as `payload\Setup.exe`, which runs nothing from `%TEMP%` and installs only for the current user (design D7 of publish-as-folder). The step fails when the setup is missing or still embedded.

   With `VPK_SIGN_PARAMS` set, `vpk` signs the packed files (only those without a trusted signature, so the runtime keeps Microsoft's), the workflow signs both wizards with the same parameters, and the run stops before publishing unless every packed file, the portable zip's binaries, both wizards and the setup pass the signer checks. Without it, these steps are skipped and everything ships unsigned.

   "Store package" publishes `Navpaky.App` again with `-p:StoreBuild=true` into `publish-store`, the only build with the Windows SDK projection its startup task needs, and builds `Navpaky.msix` for the Microsoft Store from it with `tools/store/New-StorePackage.ps1` and keeps it as the run artifact `store-<version>`; it is never a release asset. While `packaging/store/identity.json` is empty, or for a pre-release version, that step fails on its own and the run goes on. Submitting the package is the owner's: [store-submission.md](store-submission.md).

   `tools/signing/New-ReleaseNotes.ps1` writes the release notes: which download to pick, the SmartScreen step while unsigned, and the SHA-256 of every downloadable asset. `vpk upload github` creates the release as a draft; `gh release upload` adds the wizards, `Navpaky-Portable.zip` and the `.sig` file; `gh release edit --draft=false` publishes it with the notes last, so installed copies never see a release without its signature. A version with a suffix (`v0.2.0-beta.1`) becomes a pre-release, which installed copies ignore.
4. Check the release has `NavpakySetup.exe` (the download for users), `NavpakySetup.zip` (the same wizard for managed PCs), `Navpaky-Portable.zip` (to run without installing), `navpaky-app-<version>-full.nupkg`, `navpaky-app-<version>-full.nupkg.sig` and `releases.win.json`, and that the notes list a hash for each download. Velopack's standalone `navpaky-app-win-Setup.exe` is not an asset: it would install without the wizard's checks, and updates read only `releases.win.json` and the packages. It stays in `releases/` as the wizards' payload.

## Dry run

From the Actions tab run **Release** with **Run workflow** and a version. It never enters the `release` environment: it signs both lines of the update package with throwaway keys and checks them, packs without Authenticode, publishes nothing, and keeps the packages with their `.sig`, the unsigned `NavpakySetup.exe`, `NavpakySetup.zip`, `Navpaky-Portable.zip` and `release-notes.md` as a run artifact. The Authenticode steps show as skipped. Use it to check the pipeline, and to see that a run outside the environment gets no secret.

## Local test build

For the by-hand checks in `docs/manual-tests/deferred-by-hand.md`. Install the packer once: `dotnet tool install vpk --version 1.2.161 --tool-path .tools`.

1. Create test release keys in a folder outside the repository (here `%USERPROFILE%\NavpakyTestKey`). They sign only your test feed; never use them for a release:
   ```powershell
   Set-Location $env:USERPROFILE\NavpakyTestKey
   $key = [Security.Cryptography.ECDsa]::Create([Security.Cryptography.ECCurve+NamedCurves]::nistP384)
   Set-Content -NoNewline -Path navpaky-update-key-p384.private.pem -Value $key.ExportPkcs8PrivateKeyPem()
   Set-Content -NoNewline -Path update-key.pub -Value $key.ExportSubjectPublicKeyInfoPem()
   $legacy = [Security.Cryptography.ECDsa]::Create([Security.Cryptography.ECCurve+NamedCurves]::nistP256)
   Set-Content -NoNewline -Path navpaky-update-key.private.pem -Value $legacy.ExportPkcs8PrivateKeyPem()
   Set-Content -NoNewline -Path legacy-update-key-p256.pub -Value $legacy.ExportSubjectPublicKeyInfoPem()
   ```
2. Publish and pack a Debug build into one feed folder (here `%USERPROFILE%\NavpakyFeed`: any folder your account can write works, but not the `C:\` root, which a standard user cannot write). Delete the `publish` folder before each version, so the second pack holds no files of the first:
   ```powershell
   dotnet publish src/Navpaky.App -c Debug -r win-x64 --self-contained -p:Version=0.1.0 -o publish
   .tools\vpk pack --packId navpaky-app --packVersion 0.1.0 --packDir publish --mainExe Navpaky.App.exe --packTitle Navpaky --packAuthors 'Pavlo Yeremenko' --icon src\Navpaky.App\Navpaky.ico --runtime win-x64 --shortcuts StartMenuRoot --delta None --outputDir $env:USERPROFILE\NavpakyFeed
   ```
   Repeat with `0.2.0` for an update, and sign it with the test key:
   ```powershell
   $env:NAVPAKY_UPDATE_KEY = Get-Content -Raw $env:USERPROFILE\NavpakyTestKey\navpaky-update-key.private.pem
   $env:NAVPAKY_UPDATE_KEY_P384 = Get-Content -Raw $env:USERPROFILE\NavpakyTestKey\navpaky-update-key-p384.private.pem
   dotnet run --project tools/Navpaky.ReleaseSigning -- sign $env:USERPROFILE\NavpakyFeed\navpaky-app-0.2.0-full.nupkg 0.2.0
   Remove-Item Env:NAVPAKY_UPDATE_KEY, Env:NAVPAKY_UPDATE_KEY_P384
   ```
3. Publish the wizard around the 0.1.0 setup:
   ```powershell
   dotnet publish src/Navpaky.Setup -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:Version=0.1.0 "-p:EmbeddedSetupPath=$env:USERPROFILE\NavpakyFeed\navpaky-app-win-Setup.exe" -o setup
   ```
   For the folder wizard, publish without `PublishSingleFile` and `EmbeddedSetupPath`, then put the setup beside it:
   ```powershell
   dotnet publish src/Navpaky.Setup -c Release -r win-x64 --self-contained -p:Version=0.1.0 -o setup-folder\NavpakySetup
   New-Item -ItemType Directory setup-folder\NavpakySetup\payload
   Copy-Item $env:USERPROFILE\NavpakyFeed\navpaky-app-win-Setup.exe setup-folder\NavpakySetup\payload\Setup.exe
   ```
   Install with `setup\NavpakySetup.exe`. To install without the wizard, use `%USERPROFILE%\NavpakyFeed\navpaky-app-win-Setup.exe` from the 0.1.0 pack: packing 0.2.0 replaces it, so first copy it out, for example to `%USERPROFILE%\NavpakySetup-0.1.0.exe`. To check updates, quit Navpaky and start `%LOCALAPPDATA%\navpaky-app\current\Navpaky.App.exe --update-feed %USERPROFILE%\NavpakyFeed --update-key %USERPROFILE%\NavpakyTestKey\update-key.pub` (Debug builds only; Release builds ignore both arguments).
4. **Authenticode, optional.** To check the pinned-publisher path as well, create a test CA and code-signing certificate, trust the CA for your user only, pass `--signParams "/fd sha256 /sha1 <leaf thumbprint>"` to `vpk pack`, sign the wizard with `signtool sign /fd sha256 /sha1 <leaf thumbprint> setup\NavpakySetup.exe`, and add `--update-pin "CN=Navpaky Test Publisher" <CA thumbprint>` when starting Navpaky:
   ```powershell
   $ca = New-SelfSignedCertificate -Type Custom -Subject 'CN=Navpaky Test CA' -KeyUsage CertSign -TextExtension '2.5.29.19={text}CA=true' -CertStoreLocation Cert:\CurrentUser\My
   $leaf = New-SelfSignedCertificate -Subject 'CN=Navpaky Test Publisher' -Type CodeSigningCert -Signer $ca -CertStoreLocation Cert:\CurrentUser\My
   Export-Certificate -Cert $ca -FilePath $env:TEMP\navpaky-test-ca.cer
   Import-Certificate -FilePath $env:TEMP\navpaky-test-ca.cer -CertStoreLocation Cert:\CurrentUser\Root
   $leaf.Thumbprint; $ca.Thumbprint
   ```
   A test CA publishes no revocation list, so Debug builds skip the revocation check for a package from `--update-feed`; Release builds always check it.
5. Afterwards uninstall Navpaky, delete `%USERPROFILE%\NavpakyTestKey`, and remove any test certificates from `Cert:\CurrentUser\My` and the CA from `Cert:\CurrentUser\Root`.
