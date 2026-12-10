# 0.1.2

- TTS linked fronts and backs now export as one card with state 2 for the reverse, matching the MTG Deluxe Table importer. Either selected face includes the pair once.
- Each state has its own name, rules, stats, image and card ID, with the same shared card back. Table scripts can detect and switch the states.
- Landscape faces rotate counterclockwise into portrait sheet cells instead of being letterboxed. Rotate the physical card in TTS to read it horizontally.
- Fix DPI-sensitive image loading that could clip 300-dpi PNGs.

Validated multi-page and single-card state JSON, IDs, metadata, rotation, and both export paths using a 15-entry set. Source set and MSE settings remain unchanged. Live TTS gameplay has not been tested.

Use Add deck to TTS and Objects > Saved Objects to retain states and metadata. Importing only the sheet cannot restore states. Extract the Windows ZIP and run TtsDeckApp.exe; no Python required.
