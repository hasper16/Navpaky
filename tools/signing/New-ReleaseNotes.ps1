# Writes the release notes: the Microsoft Store badge, which download to pick, the SmartScreen step while the downloads
# carry no Authenticode signature, and the SHA-256 hash of every downloadable asset (spec
# auto-update "Checksums and SmartScreen note in release notes"). Fails when an asset is missing.
#
# Usage: pwsh tools/signing/New-ReleaseNotes.ps1 -Version 1.0.0 -OutFile setup/release-notes.md
#        pwsh tools/signing/New-ReleaseNotes.ps1 -Version 1.0.0 -Signed -OutFile ...
param(
  [Parameter(Mandatory)] [string] $Version,
  [Parameter(Mandatory)] [string] $OutFile,
  [switch] $Signed,
  [string] $Root = '.'
)

$ErrorActionPreference = 'Stop'

$assets = @(
  'setup/NavpakySetup.exe'
  'setup/NavpakySetup.zip'
  'setup/Navpaky-Portable.zip'
  "releases/navpaky-app-$Version-full.nupkg"
  "releases/navpaky-app-$Version-full.nupkg.sig"
  'releases/releases.win.json'
)

$notes = [Collections.Generic.List[string]]::new()
# Spec auto-update "Store badge in release notes": Microsoft's badge image, linked to the listing.
$notes.Add('[![Get it from Microsoft](https://get.microsoft.com/images/en-us%20dark.svg)](https://apps.microsoft.com/detail/9PNPWHJKJ4CT)')
$notes.Add('')
$notes.Add('## Downloads')
$notes.Add('')
$notes.Add('- `NavpakySetup.exe`: the installer, for you or, with administrator rights, for all users of this PC.')
$notes.Add('- `NavpakySetup.zip`: the same installer as a folder, for a work PC that blocks programs in temporary folders. Extract all and run `NavpakySetup.exe` from the extracted folder; it installs just for you.')
$notes.Add('- `Navpaky-Portable.zip`: runs without installing. Extract all and run `Navpaky.exe`.')
$notes.Add('- The other files are for Navpaky''s automatic updates.')
$notes.Add('')
if (-not $Signed) {
  $notes.Add('## Windows SmartScreen')
  $notes.Add('')
  $notes.Add('Navpaky is not code-signed yet. When you start the installer or the portable Navpaky, Windows SmartScreen may say "Windows protected your PC". Choose **More info**, then **Run anyway**. Check the download''s hash first (below) if you want to be sure it is the file published here. Updates inside Navpaky need no such step: Navpaky applies only updates signed with its own release key.')
  $notes.Add('')
}
$notes.Add('## SHA-256')
$notes.Add('')
$notes.Add('To check a download, run `Get-FileHash .\NavpakySetup.exe` in PowerShell (with the name of the file you downloaded) and compare the hash with this list.')
$notes.Add('')
$notes.Add('| File | SHA-256 |')
$notes.Add('|---|---|')
foreach ($asset in $assets) {
  $path = Join-Path $Root $asset
  if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
    throw "Missing release asset: $asset"
  }
  $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
  $notes.Add("| ``$(Split-Path $asset -Leaf)`` | ``$hash`` |")
}

Set-Content -LiteralPath (Join-Path $Root $OutFile) -Value $notes -Encoding utf8
