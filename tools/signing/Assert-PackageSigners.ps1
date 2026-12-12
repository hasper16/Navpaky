# Fails when an executable or library in a Velopack package is unsigned, or is signed by a
# publisher the app would refuse (design D5 of publish-as-folder). The main executable's signer is
# the release certificate; Squirrel.exe and every Navpaky* file must carry it, and any other file must carry it or
# one of the listed third parties. Keep the list in step with NavpakyPublisher.ThirdParty, which a
# unit test checks.
#
# Usage: pwsh tools/signing/Assert-PackageSigners.ps1 -Package releases/navpaky-app-1.0.0-full.nupkg
#        pwsh tools/signing/Assert-PackageSigners.ps1 -Package setup/Navpaky-Portable.zip -PortableZip
param(
  [Parameter(Mandatory)] [string] $Package,
  [string] $MainExe = 'Navpaky.App.exe',
  [switch] $PortableZip
)

$ErrorActionPreference = 'Stop'

# Signer subject | thumbprint of the CA that issued the signer's certificate.
$thirdParty = @(
  'CN=.NET, O=Microsoft Corporation, L=Redmond, S=Washington, C=US|5039C8DC9ACE1CE039587E43486DE073FA459222'
  'CN=.NET DAC, O=Microsoft Corporation, L=Redmond, S=Washington, C=US|D30F05F637E605239C0070D1EA9860D434AC2A94'
  'CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US|F252E794FE438E35ACE6E53762C0A234A2C52135'
  'CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US|5039C8DC9ACE1CE039587E43486DE073FA459222'
  'CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US|D30F05F637E605239C0070D1EA9860D434AC2A94'
  'CN=Microsoft Windows, O=Microsoft Corporation, L=Redmond, S=Washington, C=US|5729E4C3DD4DB546929CA8760097E5FA49896AB5'
)

function Get-Signer([string] $path) {
  $signature = Get-AuthenticodeSignature -LiteralPath $path
  if ($signature.Status -ne 'Valid') {
    return $null
  }

  $chain = [Security.Cryptography.X509Certificates.X509Chain]::new()
  try {
    $chain.ChainPolicy.RevocationMode = 'NoCheck'
    [void] $chain.Build($signature.SignerCertificate)
    $issuer = if ($chain.ChainElements.Count -gt 1) {
      $chain.ChainElements[1].Certificate.Thumbprint
    } else {
      $signature.SignerCertificate.Thumbprint
    }
    return "$($signature.SignerCertificate.Subject)|$issuer"
  } finally {
    $chain.Dispose()
  }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$folder = Join-Path ([IO.Path]::GetTempPath()) "navpaky-signers-$([guid]::NewGuid().ToString('N'))"
try {
  [IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path -LiteralPath $Package).Path, $folder)
  if ($PortableZip) {
    foreach ($required in @('.portable', 'Navpaky.exe', 'Update.exe', "current/$MainExe")) {
      if (-not (Test-Path -LiteralPath (Join-Path $folder $required) -PathType Leaf)) {
        throw "Portable zip is missing $required."
      }
    }

    $main = Join-Path $folder "current/$MainExe"
  } else {
    $main = Join-Path $folder "lib/app/$MainExe"
  }

  $ours = if (Test-Path -LiteralPath $main -PathType Leaf) { Get-Signer $main } else { $null }
  if (-not $ours) {
    throw "$MainExe is missing or has no valid signature."
  }

  $refused = foreach ($file in Get-ChildItem $folder -Recurse -File -Include *.exe, *.dll) {
    $signer = Get-Signer $file.FullName
    $isOurs = $file.Name -like 'Navpaky*' -or $file.Name -eq 'Squirrel.exe' -or
      ($PortableZip -and $file.Name -eq 'Update.exe')
    if (-not $signer -or ($signer -ne $ours -and ($isOurs -or $signer -notin $thirdParty))) {
      $file.FullName.Substring($folder.Length + 1)
    }
  }

  if ($refused) {
    throw "Unsigned or unlisted signer: $($refused -join ', ')"
  }

  Write-Output "Every executable and library is signed by the release certificate or a listed publisher."
} finally {
  if (Test-Path -LiteralPath $folder) {
    Remove-Item -LiteralPath $folder -Recurse -Force
  }
}
