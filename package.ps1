$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$version = (Get-Content (Join-Path $root 'VERSION') -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'VERSION must be major.minor.patch' }
$stage = Join-Path $root ('dist/staging-' + [guid]::NewGuid().ToString('N'))
& (Join-Path $root 'tools/TtsDeckApp/build.ps1') -OutputDirectory $stage
Copy-Item -LiteralPath (Join-Path $root 'LICENSE'),(Join-Path $root 'VERSION') -Destination $stage
$zip = Join-Path $root "dist/MSE-Exporter-$version-windows.zip"
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash.ToLowerInvariant()
"$hash  $([IO.Path]::GetFileName($zip))" | Set-Content -LiteralPath "$zip.sha256" -Encoding ascii
Write-Output "Packaged $zip"
