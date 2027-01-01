# Building and releasing

## Requirements

- Windows with .NET Framework 4.8 and its C# compiler at `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`.
- PowerShell 5.1 or newer.
- A compatible MSE installation only for rendering/integration tests.

No Python, Pillow, NuGet packages, or MSE source changes are required.

## Build and unit tests

```powershell
.\tools\TtsDeckApp\build.ps1
.\tools\TtsDeckApp\test.ps1
```

Build output: `dist/TtsDeckApp/TtsDeckApp.exe`. Tests cover TTS grid capacity and placement, metadata/Unicode/BBCode, duplicate IDs, native MPC bleed/corners/rotation/alpha face splitting/DPI, cancellation and invalid proportions. Autofill tests check XML escaping, slots, linked/shared backs, portable paths, settings and missing images/backs. Live browser upload/checkout is not run. Generated files and the UI preview go under ignored `tests/standalone-output/`.

## Optional MSE integration test

Create a packed smoke set from the included text-only fixture:

```powershell
Add-Type -AssemblyName System.IO.Compression.FileSystem
$fixture = Join-Path $env:TEMP ('mse-smoke-' + [guid]::NewGuid() + '.mse-set')
[IO.Compression.ZipFile]::CreateFromDirectory((Resolve-Path '.\tests\tts-smoke.mse-set').Path, $fixture)
.\tools\TtsDeckApp\test.ps1 -Mse 'C:\path\to\mse.exe' -Set $fixture
```

This renders all fixture cards through the supplied MSE and exports TTS, 300 PPI MPC images and a 600 PPI MPC Autofill package. It checks the raw high-resolution faces, output dimensions, bleed metadata and hashes of the source set and existing `mse.config`. It never edits the MSE installation. A set with template errors may fail independently of the exporter.

## Package

```powershell
.\package.ps1
```

Builds into a fresh staging folder and writes `dist/MSE-Exporter-<version>-windows.zip` and its SHA-256 file. The ZIP contains the executable, offline `Sticker-Sheets.html` tool, user guide, license, and version. Personal config files, MSE binaries, Python reference code, artwork, sets, and test outputs are excluded.

## GitHub releases

Pull requests and pushes build, test, and package on Windows. To publish:

1. Update `VERSION`, `CHANGELOG.md`, and `RELEASE_NOTES.md`.
2. Commit and push; ensure CI passes.
3. Tag that commit with `v` plus the exact version and push the tag.

```powershell
git tag v0.1.0
git push origin v0.1.0
```

The Windows workflow verifies the tag/version match, repeats tests, builds a fresh ZIP, and publishes the ZIP and checksum as a GitHub release. The executable is unsigned.

## Optional algorithm comparison

`reference/prepare_mpc.py` is the original supplied algorithm for developer comparison. Running that reference requires Pillow, but it is not used by normal tests, builds, packages, or the app. Initial comparisons of three MSE smoke renders found a maximum channel difference of 1/255 due to resampling rounding; a solid corner-cleanup fixture matched exactly.
