param([string]$Mse, [string]$Set)
$ErrorActionPreference = 'Stop'
$testDestination = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../tests/standalone-output'))
New-Item -ItemType Directory -Path $testDestination -Force | Out-Null
$testCompiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$testExe = Join-Path $testDestination 'Tests.exe'
& $testCompiler /nologo /target:exe /main:Tests /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll "/out:$testExe" (Join-Path $PSScriptRoot 'Tests.cs') (Join-Path $PSScriptRoot 'DeckEngine.cs') (Join-Path $PSScriptRoot 'Program.cs') (Join-Path $PSScriptRoot 'DeckJson.cs') (Join-Path $PSScriptRoot 'MpcExport.cs') (Join-Path $PSScriptRoot 'MpcImages.cs') (Join-Path $PSScriptRoot 'MpcAutofill.cs') (Join-Path $PSScriptRoot 'AutofillTests.cs') (Join-Path $PSScriptRoot 'NativeMpcTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Test build failed' }
if ($Mse -and $Set) { & $testExe $testDestination $Mse $Set } else { & $testExe $testDestination }
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
