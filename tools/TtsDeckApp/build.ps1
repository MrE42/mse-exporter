param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$taskRoot = $PSScriptRoot
$destination = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { [IO.Path]::GetFullPath((Join-Path $taskRoot '../../dist/TtsDeckApp')) }
New-Item -ItemType Directory -Force -Path $destination | Out-Null
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$appOutput = Join-Path $destination 'TtsDeckApp.exe'
$appSource = Join-Path $taskRoot 'Program.cs'
$engineSource = Join-Path $taskRoot 'DeckEngine.cs'
& $compiler /nologo /target:winexe /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll "/out:$appOutput" $appSource $engineSource (Join-Path $taskRoot 'DeckJson.cs') (Join-Path $taskRoot 'MpcExport.cs') (Join-Path $taskRoot 'MpcImages.cs') (Join-Path $taskRoot 'MpcAutofill.cs')
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Copy-Item -LiteralPath "$taskRoot/README.md" -Destination $destination -Force
Copy-Item -LiteralPath "$taskRoot/Sticker-Sheets.html" -Destination $destination -Force
Write-Output "Built $destination/TtsDeckApp.exe"
