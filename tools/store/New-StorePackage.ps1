# Builds Navpaky.msix, the unsigned Microsoft Store package, from the self-contained Store folder
# publish (-p:StoreBuild=true; design D3, D11 of add-store-package); the Store signs it on submission. Fails, naming the value,
# when an identity value in packaging/store/identity.json is empty (spec "Package identity").
#
# Usage: pwsh tools/store/New-StorePackage.ps1 -PublishDir publish -Version 1.2.3 -Out store/Navpaky.msix
#        pwsh tools/store/New-StorePackage.ps1 ... -Identity <another identity.json>
param(
  [Parameter(Mandatory)] [string] $PublishDir,
  [Parameter(Mandatory)] [string] $Version,
  [Parameter(Mandatory)] [string] $Out,
  [string] $Identity = (Join-Path $PSScriptRoot '../../packaging/store/identity.json')
)

$ErrorActionPreference = 'Stop'
$store = Join-Path $PSScriptRoot '../../packaging/store'
$rescap = 'http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities'

# The Store takes numbers only and needs the fourth part to be 0.
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
  throw "Version '$Version' is not x.y.z, so it can't be a Store package version."
}

$values = Get-Content $Identity -Raw | ConvertFrom-Json
foreach ($key in 'name', 'publisher', 'publisherDisplayName') {
  if ([string]::IsNullOrWhiteSpace($values.$key)) {
    throw "Package identity value '$key' is empty in $Identity."
  }
}

$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" |
  Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (-not $makeappx) {
  throw 'makeappx.exe was not found in the Windows SDK.'
}

$package = [IO.Path]::GetFullPath($Out)
New-Item -ItemType Directory -Force (Split-Path $package) | Out-Null
$work = Join-Path ([IO.Path]::GetTempPath()) "navpaky-store-$([guid]::NewGuid().ToString('N'))"
$stage = Join-Path $work 'stage'
$unpacked = Join-Path $work 'unpacked'
try {
  # The same files as the GitHub package: vpk pack leaves out .pdb and .xml.
  Copy-Item $PublishDir $stage -Recurse
  Get-ChildItem $stage -Recurse -File -Include *.pdb, *.xml | Remove-Item
  Copy-Item (Join-Path $store 'Assets') (Join-Path $stage 'Assets') -Recurse

  $manifest = Get-Content (Join-Path $store 'AppxManifest.template.xml') -Raw
  $fill = @{
    Name = $values.name
    Publisher = $values.publisher
    PublisherDisplayName = $values.publisherDisplayName
    Version = "$Version.0"
  }
  foreach ($key in $fill.Keys) {
    $manifest = $manifest.Replace("{{$key}}", [Security.SecurityElement]::Escape($fill[$key]))
  }
  Set-Content (Join-Path $stage 'AppxManifest.xml') $manifest -Encoding utf8NoBOM

  & $makeappx.FullName pack /o /h SHA256 /d $stage /p $package | Out-Host
  if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed with exit code $LASTEXITCODE." }

  # Spec "Store package": runFullTrust is the only restricted capability, and nothing else is
  # declared.
  & $makeappx.FullName unpack /o /p $package /d $unpacked | Out-Host
  if ($LASTEXITCODE -ne 0) { throw "makeappx unpack failed with exit code $LASTEXITCODE." }
  [xml] $packed = Get-Content (Join-Path $unpacked 'AppxManifest.xml') -Raw
  $capabilities = @($packed.Package.Capabilities.ChildNodes |
    Where-Object { $_.NodeType -eq 'Element' })
  if ($capabilities.Count -ne 1 -or $capabilities[0].NamespaceURI -ne $rescap `
      -or $capabilities[0].Name -ne 'runFullTrust') {
    throw 'The package must declare runFullTrust and no other capability.'
  }
  # Spec "GitHub build size": the startup task needs the projection, which only this build has.
  if (-not (Test-Path (Join-Path $unpacked 'Microsoft.Windows.SDK.NET.dll'))) {
    throw 'The package lacks the Windows SDK projection: publish with -p:StoreBuild=true.'
  }
  # Spec "Package languages".
  & (Join-Path $PSScriptRoot '../Assert-InterfaceLanguages.ps1') -Folder $unpacked `
    -Project Navpaky.App -Manifest (Join-Path $unpacked 'AppxManifest.xml')
  "Store package: $package ($Version.0)"
} finally {
  Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
