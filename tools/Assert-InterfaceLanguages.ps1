# Fails, naming the language, when a published folder lacks the texts of an interface language
# (design D11 of add-interface-languages). The languages come from the Strings.<code>.resx files.
#
# Usage: pwsh tools/Assert-InterfaceLanguages.ps1 -Folder publish -Project Navpaky.App
#        pwsh tools/Assert-InterfaceLanguages.ps1 ... -Manifest unpacked/AppxManifest.xml
param(
  [Parameter(Mandatory)] [string] $Folder,
  [Parameter(Mandatory)] [ValidateSet('Navpaky.App', 'Navpaky.Setup')] [string] $Project,
  # The Store package's manifest, which must declare each language too.
  [string] $Manifest
)

$ErrorActionPreference = 'Stop'
$sources = Join-Path $PSScriptRoot "../src/$Project"
$languages = @(Get-ChildItem $sources -Filter 'Strings.*.resx' |
  ForEach-Object { $_.Name.Split('.')[1] })
if (-not $languages) {
  throw "No Strings.<code>.resx was found in $sources."
}

# The wizard's assembly is named NavpakySetup.
$assembly = $Project -eq 'Navpaky.Setup' ? 'NavpakySetup' : $Project
$missing = @($languages | Where-Object {
    -not (Test-Path (Join-Path $Folder "$_/$assembly.resources.dll"))
  })
if ($missing) {
  throw "$Folder lacks the $Project texts of: $($missing -join ', ')."
}

if ($Manifest) {
  [xml] $package = Get-Content $Manifest -Raw
  $declared = @($package.Package.Resources.Resource.Language | ForEach-Object { $_.Split('-')[0] })
  $undeclared = @(@('en') + $languages | Where-Object { $_ -notin $declared })
  if ($undeclared) {
    throw "$Manifest does not declare: $($undeclared -join ', ')."
  }
}

"${Folder}: $Project has the texts of en, $($languages -join ', ')."
