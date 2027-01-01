# 0.1.4

Choose **600 PPI** under **MPC resolution** for sharper printed text. MSE renders each face at high resolution, including linked backs and landscape cards. The default remains 300 PPI.

- 600 PPI exports produce 1644 × 2244 PNGs with 72 pixels of bleed per edge. Both resolutions trim to 2.5 × 3.5 inches.
- Open the bundled `Sticker-Sheets.html` in a browser to make a Letter or A4 PDF from the numbered PNGs in `MPC-images`. It works offline and embeds each image at its original resolution.
- The default layout includes full bleed, crop marks and ¼-inch gaps for scissors. Print at actual size and verify the one-inch line on plain paper first.

Tested both resolutions with a real MSE set, including linked faces, landscape cards and an Autofill package. The source set and MSE settings stayed unchanged. The PDF was checked digitally. Printed results depend on the artwork, printer and paper.

# 0.1.3

MPC exports can now include an order file for the separate MPC Autofill desktop tool.

- Check **Include MPC Autofill order**, choose cardstock/foil, then click **Export MPC images**.
- The package includes `order.xml`, local print images, and usage instructions. Keep the XML and images together when moving the folder.
- One copy per selected physical card. Linked fronts and backs share a slot; other cards use your chosen shared back.
- Every card needs a back for Autofill. Images-only exports still permit unassigned backs. Plastic cannot use foil.
- No Python installation, Autofill installation, upload, browser launch, or MSE modification is performed by the exporter.

Extract the Windows ZIP and run `TtsDeckApp.exe`. Use the separate Autofill desktop executable with the export folder as its active directory, then review its printer preview before saving or purchasing.

Validated XML escaping, local paths after moving a package, slot coverage, linked/shared backs, print settings, and real MSE exports with unchanged source/config. Live Autofill browser upload/checkout is not tested. Per-card copy quantities are not yet supported.

# 0.1.2

- TTS linked fronts and backs now export as one card with state 2 for the reverse, matching the MTG Deluxe Table importer. Either selected face includes the pair once.
- Each state has its own name, rules, stats, image and card ID, with the same shared card back. Table scripts can detect and switch the states.
- Landscape faces rotate counterclockwise into portrait sheet cells instead of being letterboxed. Rotate the physical card in TTS to read it horizontally.
- Fix DPI-sensitive image loading that could clip 300-dpi PNGs.

Validated multi-page and single-card state JSON, IDs, metadata, rotation, and both export paths using a 15-entry set. Source set and MSE settings remain unchanged. Live TTS gameplay has not been tested.

Use Add deck to TTS and Objects > Saved Objects to retain states and metadata. Importing only the sheet cannot restore states. Extract the Windows ZIP and run TtsDeckApp.exe; no Python required.

# 0.1.1

Fixes rendering resolution and linked MPC card faces.

- Respect MSE image-export scaling instead of using low-resolution template dimensions. This applies to TTS and MPC renders.
- Recognize explicit Front Face/Back Face links for MPC. Selecting either face includes the pair once, even if both are selected.
- Keep a side-by-side linked render plus the individual original faces. Map both set indices and names in export metadata.
- Preserve a linked back when a shared back is supplied, and report inconsistent links instead of silently pairing incorrectly.

Verified both export paths using a 15-entry set with a landscape Battle and portrait back. MSE settings and source set hashes remain unchanged. Native MPC output still requires no Python.

Download and extract the Windows ZIP, then run TtsDeckApp.exe. Requires .NET Framework 4.8 and a compatible modern MSE installation. The executable is unsigned.

# 0.1.0

First public Windows release of MSE Exporter.

- Read saved MSE sets and select cards using your existing MSE installation.
- Export TTS sheets and saved deck objects with names, rules and bold stats.
- Choose an export/deck name and optionally remove decorative text symbols.
- Native C# MPC conversion: 822 × 1122 RGB PNGs, 300 dpi, bleed, corner cleanup, landscape rotation and linked-face mapping.
- No Python or Pillow runtime; no changes to MSE or source sets.

Download and extract the Windows ZIP, then run TtsDeckApp.exe. Requires .NET Framework 4.8 and a compatible MSE installation with your templates/fonts. The executable is unsigned.

MPC output requires visual review before printing. TTS double-faced back pairing and live gameplay verification are not included. Template errors from MSE are reported rather than repaired.
