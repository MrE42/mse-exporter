# 0.1.3

MPC exports can now include an order file for the separate MPC Autofill desktop tool.

- Check **Include MPC Autofill order**, choose cardstock/foil, then click **Export MPC images**.
- The package includes `order.xml`, local print images, and usage instructions. Keep the XML and images together when moving the folder.
- One copy per selected physical card. Linked fronts and backs share a slot; other cards use your chosen shared back.
- Every card needs a back for Autofill. Images-only exports still permit unassigned backs. Plastic cannot use foil.
- No Python installation, Autofill installation, upload, browser launch, or MSE modification is performed by the exporter.

Extract the Windows ZIP and run `TtsDeckApp.exe`. Use the separate Autofill desktop executable with the export folder as its active directory, then review its printer preview before saving or purchasing.

Validated XML escaping, local paths after moving a package, slot coverage, linked/shared backs, print settings, and real MSE exports with unchanged source/config. Live Autofill browser upload/checkout is not tested. Per-card copy quantities are not yet supported.
