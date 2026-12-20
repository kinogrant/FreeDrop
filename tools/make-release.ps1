# Prepares release assets in dist\: FreeDrop.exe, update.json, update.json.sig.
# update.json is signed with the private key from %USERPROFILE%\.freedrop-signing\update-key.xml (never in the repo).
# The app accepts an update only if the signature, the SHA-256 and the size match and the version is newer.
# Run build.ps1 first. Uploading to GitHub is a separate, manual step.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'dist\FreeDrop.exe'
$keyFile = Join-Path $env:USERPROFILE '.freedrop-signing\update-key.xml'
if (-not (Test-Path $exe)) { throw 'dist\FreeDrop.exe not found: run build.ps1' }
if (-not (Test-Path $keyFile)) { throw "signing key not found: $keyFile" }
$ver = (Get-Item $exe).VersionInfo.FileVersion -replace '\.0$', ''
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()
$size = (Get-Item $exe).Length
$json = '{"version":"' + $ver + '","sha256":"' + $hash + '","size":' + $size + '}'
$bytes = [Text.Encoding]::UTF8.GetBytes($json)
[IO.File]::WriteAllBytes((Join-Path $root 'dist\update.json'), $bytes)
$rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider
$rsa.PersistKeyInCsp = $false
$rsa.FromXmlString((Get-Content $keyFile -Raw))
$sig = $rsa.SignData($bytes, [Security.Cryptography.CryptoConfig]::MapNameToOID('SHA256'))
[IO.File]::WriteAllText((Join-Path $root 'dist\update.json.sig'), [Convert]::ToBase64String($sig))
"update.json: $json"
"Upload to the GitHub release: FreeDrop.exe, update.json, update.json.sig"
