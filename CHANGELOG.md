# 0.1.0

First public Windows release of MSE Exporter.

- Read saved MSE sets and select cards using your existing MSE installation.
- Export TTS sheets and saved deck objects with names, rules and bold stats.
- Choose an export/deck name and optionally remove decorative text symbols.
- Native C# MPC conversion: 822 × 1122 RGB PNGs, 300 dpi, bleed, corner cleanup, landscape rotation and linked-face mapping.
- No Python or Pillow runtime; no changes to MSE or source sets.

Download and extract the Windows ZIP, then run TtsDeckApp.exe. Requires .NET Framework 4.8 and a compatible MSE installation with your templates/fonts. The executable is unsigned.

MPC output requires visual review before printing. TTS double-faced back pairing and live gameplay verification are not included. Template errors from MSE are reported rather than repaired.
