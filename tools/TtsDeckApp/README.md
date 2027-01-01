# MSE Exporter — TTS and MPC

Run `TtsDeckApp.exe`. Both export modes run natively in C# with no Python, Pillow, browser, or exporter package.
Uses Windows' .NET Framework 4.8 and your existing Magic Set Editor installation.
An optional `mse-path.txt` beside the app supplies the default MSE executable path
(one full path on a single line). You can still choose another executable with Browse.

1. Browse to **mse.exe** (or **magicseteditor.exe**) in the MSE installation that has your set's templates and fonts.
2. Choose a saved `.mse-set` and an output folder. Add a shared card-back image if desired.
3. Click **Load set**, then check the cards you want. Duplicate names stay separate.
   Enter an **Export / deck name** to name the export folder, Saved Objects entry,
   and TTS deck object. Leaving it blank uses the set filename. Folder names have
   a timestamp/suffix to keep exports separate; the deck object uses your exact name.
   Individual cards keep their card names (including a single-card export).
4. Choose Automatic grid or a fixed grid, then **Export TTS sheets**.
   Optional: check **Remove decorative symbols from exported names and descriptions**
   to turn `「Voidling」` into `Voidling`, including references in its rules text.
   This removes common ornamental brackets, stars, diamonds, circles and card-suit
   decorations. It preserves accented letters, normal quotes, rules punctuation,
   mana braces, mathematical symbols and `[b]` formatting. It is off by default
   and affects only TTS text, not card images or the source set.
5. Click **Add deck to TTS**. In TTS, open **Objects > Saved Objects** and spawn the newly added deck. Reopen the menu if it was already open.
6. For multiplayer, use **Cloud Manager > Upload All**, then save the deck/table again. This replaces local image references with hosted URLs. You can do this on an empty table with just the new deck to avoid uploading other table assets.

The app writes `deck.json` with rules text followed by bold power/toughness
(`[b]4/3[/b]`) or bold loyalty where present, matching the table's Archidekt import
description format. Names, types, mana costs, mana values and flavor text are not
repeated in the description. Original rules wording is preserved. It also reads
the Rules Reminder style's body. MSE formatting tags are removed. The nickname
includes the type line and `5CMC`-style mana value convention used by **MTG Deluxe
Table [Scripted]** (Workshop 2688047075). This supports its existing type search,
land detection and mana-value parsing. Descriptions supply text for keyword checks.
Custom keywords are still your own game rules; no automatic Scryfall lookup or
token-generation integration is added.

**Keep the export folder** until you have uploaded and saved: deck.json references
its images by absolute local path. The Add button copies only the JSON into your
Windows Documents/My Games/Tabletop Simulator/Saves/Saved Objects folder. If you
use a custom TTS save location, copy deck.json into that location manually instead.
A missing shared back produces a solid black back. Choose your own image to replace it.

The PNG sheets also work with the standard **Custom Deck** importer using the
Width/Height/Number in `TTS-import-settings.txt`, but image-only import does **not**
include names or descriptions. Use the saved deck for those.

Automatic grid maximizes each card's resolution within 4096 pixels on either side,
reserving the bottom-right cell for TTS's hidden image. A sheet holds at most 69 cards.
Each page can have different grid dimensions. Images retain their proportions;
mixed shapes receive black padding. The sheet need not be exactly 4096 × 4096.
Individual card PNGs are also kept in `renders`. Every export gets a fresh folder.

## MSE remains unchanged

The app uses the documented `--cli --raw` interface. It does not install anything
in MSE, change templates, save the source set, or send save/settings commands.
Rendering uses a temporary snapshot of the set. After the final image is acknowledged,
the app terminates only its own background MSE worker before MSE's normal shutdown
can write `mse.config`. It never terminates an existing MSE window. Cancellation and
errors also stop the owned worker. No network calls or uploads are made by this app.

Save edits in MSE before loading. If the set changes after loading, reload it.
MSE warnings are included in the import instructions; inspect the renders before use.
Failed/cancelled exports retain an `INCOMPLETE.txt` marker and must not be imported.

## Current scope

Each selected set entry produces one rendered card. No decklist quantities. Linked TTS faces use alternate states; MPC produces paired print files. MSE must have the required fonts, games and styles installed.
This version accepts saved `.mse-set` files, not unpacked set directories.

## MPC print images

The **Export MPC images** button runs the supplied conversion algorithm ported to C#.

1. Load a saved set, select cards, and choose an output folder and export name.
2. Optionally select a shared back. Leave it blank to leave backs unassigned.
3. Choose **MPC resolution** and click **Export MPC images**. Open `MPC-images` in the resulting folder.

**300 PPI** (default) produces 822 × 1122 RGB PNGs with 36 px of bleed on each edge.
It uses your MSE image export scale, as does TTS.
**600 PPI** produces 1644 × 2244 RGB PNGs with 72 px of bleed on each edge.
MSE renders each face at high resolution for sharper text. Artwork and shared backs
remain limited by the original images. Both sizes trim to 2.5 × 3.5 inches.

The converter cleans white corner fringes, rotates landscape faces counterclockwise
with an extra inset, and pairs explicitly linked front/back faces. Selecting either face includes the pair once. Original faces and a side-by-side composite are retained in `renders`.
`face-map.json` lists the set index, card name, front file and back file when present.
A linked back takes priority over a shared back. Duplicate names remain separate.
The `renders` folder retains the original MSE exports. Grid and symbol-cleanup
controls affect TTS only. No upload is made. Inspect the printer preview.
Errors and cancellation leave an `INCOMPLETE.txt` marker; do not use that export.

## Home printing on sticker paper

1. Open `Sticker-Sheets.html` beside the app in a browser. It runs offline.
2. Select the numbered PNGs in `MPC-images`. Uncheck **Include linked backs as separate stickers** for fronts only. The shared back is skipped.
3. Choose your paper and finished size. For scissors, leave **6 per sheet · full bleed + ¼ in gaps** selected. Click **Save print PDF**.
4. Print a plain-paper test at **Actual size (100%)**, single-sided, with Fit and borderless enlargement disabled. Measure the one-inch line before using sticker paper.
5. Cut through the white gaps to separate the stickers, then trim to the crop marks.

## Build and checks

Run `powershell -File tools/TtsDeckApp/build.ps1` from the repo root.
The source uses the Windows .NET Framework compiler; no NuGet packages are needed.
Run `tools/TtsDeckApp/test.ps1` for grid, image and JSON checks. Optional `-Mse`
and `-Set` arguments run real rendering and verify the set/config remain unchanged.
Table integration was checked against the locally cached Workshop Lua scripts;
live gameplay in TTS has not been verified.

Protocol reference: https://github.com/twanvl/MagicSetEditor2/blob/master/doc/cli/cli.txt
TTS reference: https://kb.tabletopsimulator.com/custom-content/custom-deck/

## The table's default card back

The supplied MTG Deluxe Table (Workshop 2688047075) uses this same Steam-hosted
image in the Omes loader, rikrassen importer, and Amuzet importer:

http://cloud-3.steamusercontent.com/ugc/1647720103762682461/35EF6E87970E2A5D6581E7D96A99F8A575B7A15F/

Omes declares it as `DEFAULT_CARDBACK`; the other importers use it as their fallback.
This is the URL stored in the table scripts, not an image generated by this app.
Save the image locally and choose it in the app's Back field to use the same back.

Linked TTS cards follow MTG Deluxe Table's importer: the reverse is state 2 with its own image and metadata, and both states retain the shared card back. Selecting either face includes the pair once. Landscape faces rotate counterclockwise to fill portrait cells; rotate the card on the table to read it. Use the saved deck JSON to retain states. Sheet-only import contains fronts only.


## MPC Autofill package

Check **Include MPC Autofill order**, select cardstock and foil, then click **Export MPC images**. The output folder contains `order.xml`, `MPC-images/`, and `MPC-Autofill.txt` with instructions. Each selected physical card gets one copy; linked faces share a slot. Choose a shared back for cards without a linked reverse. All-linked selections can export without a shared back. Plastic cardstock cannot use foil.

Use the separate [MPC Autofill desktop tool](https://github.com/chilli-axe/mpc-autofill/releases) with the export folder as its active directory: place its executable beside `order.xml` and run it there, or launch it with `--directory` pointing to the export folder. Keep `order.xml` and `MPC-images` together when moving the package. It uses local images and does not need the community image-search website. The exporter does not install or launch Autofill. Review Autofill's completed printer project before saving or purchasing.

If every card has an explicit back, Autofill may warn that no common back is specified; this is expected. Without the checkbox, images-only export still permits unassigned backs.

The order follows the upstream [XML specification](https://github.com/chilli-axe/mpc-autofill/wiki/XML-Schema-Specification). XML contents, portable local paths, and linked/shared image assignments are tested, including a real MSE set; live browser upload/checkout is not tested. Per-card copy quantities are not yet supported.
