# MSE Exporter

A standalone Windows app that exports saved Magic Set Editor sets to Tabletop Simulator decks or MPC print images. Both exporters run in C#: **no Python, Pillow, browser, or MSE modification required**.

## Download and use

Download the Windows ZIP from [Releases](https://github.com/MrE42/mse-exporter/releases), extract it, and run `TtsDeckApp.exe`.

You need Windows with .NET Framework 4.8 and an existing MSE installation containing the templates and fonts used by your set. TTS and 300 PPI exports follow your MSE image-export scale. For 600 PPI, the exporter sets the render scale for each face automatically.

1. Browse to your `mse.exe` and saved `.mse-set` file.
2. Choose an output folder, optional shared card back, and export/deck name.
3. Load the set and select cards.
4. Choose **Export TTS sheets** or **Export MPC images**.

### Tabletop Simulator

Creates card sheets up to 4096 pixels per side, a saved deck JSON, and import settings. Automatic grids maximize card resolution; the final cell is reserved for the hidden image. Card names, rules, bold stats, and type/mana-value metadata are included. An optional toggle removes decorative symbols from names and descriptions.

Click **Add deck to TTS**, then open Objects > Saved Objects in TTS. The app uses your Windows Documents save location; it does not need the Steam installation path. Keep exported images in place until you upload them through TTS Cloud Manager and save the deck again for multiplayer.

### MPC

Choose **MPC resolution** before exporting. Both options produce RGB PNGs for a 2.5 × 3.5 inch card after trimming.

| Resolution | PNG with bleed | Bleed per edge |
| --- | --- | --- |
| 300 PPI (default) | 822 × 1122 | 36 px |
| 600 PPI | 1644 × 2244 | 72 px |

At 600 PPI, MSE renders each face at a minimum of 1500 × 2100 pixels in portrait or 2100 × 1500 in landscape. This improves fine text. Artwork and shared backs retain the detail of the original images.

The converter cleans white rounded corners, extends edge pixels, rotates landscape cards counterclockwise with an extra inset, and pairs explicitly linked front/back faces. Selecting either face exports the pair once, even when both are selected. Original faces and a side-by-side composite are retained in `renders`. Stable numbered filenames preserve duplicate names and selection order. `face-map.json` pairs fronts and backs. A linked back takes precedence over the optional shared back.

Inspect your printer's preview before ordering. This app prepares images; it does not place orders or upload them.

See the [user guide](tools/TtsDeckApp/README.md) for output details and limitations.

### Home printing

Open the bundled `Sticker-Sheets.html` in a browser and select the numbered PNGs from `MPC-images`. Choose Letter or A4 and click **Save print PDF**. The default layout leaves ¼ inch of white space between the bleed areas for scissors. Print at **Actual size (100%)** and measure the one-inch line on plain paper before using sticker paper. The tool works offline.

## Build

On Windows, from a checkout:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\TtsDeckApp\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\TtsDeckApp\test.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\package.ps1
```

The app is built with the Windows .NET Framework C# compiler. No NuGet restore or Python installation is needed. See [BUILD.md](BUILD.md) for integration tests and releases.

## Source and compatibility

The app invokes MSE's raw CLI against a temporary copy of the saved set. It does not install templates or modify MSE, the source set, or settings. It stops only its own background MSE worker after rendering to prevent normal shutdown from rewriting `mse.config`.

MSE template/script errors can still prevent a set from loading. Use an MSE installation compatible with that set. The current version accepts packed `.mse-set` files. TTS pairs linked faces as alternate states; MPC pairs them as front/back print files. Live gameplay integration is not covered by automated tests.

MIT licensed. The MPC conversion originated in MrE42's supplied converter and was ported to native C#. The original algorithm is retained under `reference/` for comparison only and is never bundled or executed by the app. This project is independent of Magic Set Editor, Tabletop Simulator, MakePlayingCards, and Wizards of the Coast.

Linked TTS cards follow MTG Deluxe Table's importer: the reverse is state 2 with its own image and metadata, and both states retain the shared card back. Selecting either face includes the pair once. Landscape faces rotate counterclockwise to fill portrait cells; rotate the card on the table to read it. Use the saved deck JSON to retain states. Sheet-only import contains fronts only.


## MPC Autofill package

Check **Include MPC Autofill order**, select cardstock and foil, then click **Export MPC images**. The output folder contains `order.xml`, `MPC-images/`, and `MPC-Autofill.txt` with instructions. Each selected physical card gets one copy; linked faces share a slot. Choose a shared back for cards without a linked reverse. All-linked selections can export without a shared back. Plastic cardstock cannot use foil.

Use the separate [MPC Autofill desktop tool](https://github.com/chilli-axe/mpc-autofill/releases) with the export folder as its active directory: place its executable beside `order.xml` and run it there, or launch it with `--directory` pointing to the export folder. Keep `order.xml` and `MPC-images` together when moving the package. It uses local images and does not need the community image-search website. The exporter does not install or launch Autofill. Review Autofill's completed printer project before saving or purchasing.

If every card has an explicit back, Autofill may warn that no common back is specified; this is expected. Without the checkbox, images-only export still permits unassigned backs.

The order follows the upstream [XML specification](https://github.com/chilli-axe/mpc-autofill/wiki/XML-Schema-Specification). XML contents, portable local paths, and linked/shared image assignments are tested, including a real MSE set; live browser upload/checkout is not tested. Per-card copy quantities are not yet supported.
