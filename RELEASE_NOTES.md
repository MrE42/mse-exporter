# 0.1.1

Fixes rendering resolution and linked MPC card faces.

- Respect MSE image-export scaling instead of using low-resolution template dimensions. This applies to TTS and MPC renders.
- Recognize explicit Front Face/Back Face links for MPC. Selecting either face includes the pair once, even if both are selected.
- Keep a side-by-side linked render plus the individual original faces. Map both set indices and names in export metadata.
- Preserve a linked back when a shared back is supplied, and report inconsistent links instead of silently pairing incorrectly.

Verified both export paths using a 15-entry set with a landscape Battle and portrait back. MSE settings and source set hashes remain unchanged. Native MPC output still requires no Python.

Download and extract the Windows ZIP, then run TtsDeckApp.exe. Requires .NET Framework 4.8 and a compatible modern MSE installation. The executable is unsigned.
