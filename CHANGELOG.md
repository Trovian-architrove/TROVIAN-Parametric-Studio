# Release history

## v1.0.1 - Setup and architectural examples

- Running setup with an identical installation now reports **Already installed**. A different DLL, mismatched registration or partial install is left untouched. Fixes [issue #1](https://github.com/Trovian-architrove/TROVIAN-Parametric-Studio/issues/1).
- The package includes two [architectural studies](https://github.com/Trovian-architrove/TROVIAN-Parametric-Studio/tree/main/examples) and the MIT licence. Watch the [lobby](https://github.com/Trovian-architrove/TROVIAN-Parametric-Studio/blob/main/docs/demos/Lobby.mp4) and [gallery](https://github.com/Trovian-architrove/TROVIAN-Parametric-Studio/blob/main/docs/demos/Gallery.mp4) walkthroughs.
- Existing v1.0 users can keep their installed add-in. The Revit engine is unchanged. Download the presets separately or extract the new archive.
- For a fresh installation, extract TrovianStudio-Revit2025-v1.0.1.zip, close Revit 2025 and run Install.cmd. This Windows x64 build is unsigned.

Installer SHA-256: `8fa37b999e8d4c281da08902dfd41ff288910ce87ab6a76833b0877f3bbb3110`

## v1.0.0 - Revit 2025

Create a perforated screen from a wave, a selected Revit curve, a bitmap, text or one of nine other patterns. Click the preview to move the focus and check the hole count and open area before placement.

- Generate vertical panels, fins, relief blocks or a faceted canopy.
- Reopen a selected Studio panel to update its entire run.
- Save a JSON preset or try Attractor.json and Rotor.json.
- For flat perforated panels, export 1:1 DXFs, hole coordinates and a quantity schedule.

### Installation

Download **TrovianStudio-Revit2025.zip** from the downloads folder or release assets. Extract it, close Revit and run **Install.cmd**. Start Revit 2025, open a test project and choose **TROVIAN > Pattern Studio**. The installer and add-in are unsigned. The source ZIP alone does not install the add-in.

### Known limits

Windows x64 and Revit 2025 only. Updates use the original insertion point and reset manual transformations. Keep the number of panels unchanged on updates. For WEBP logos, convert to PNG first. Fabrication files are nominal geometry and require review.

### Feedback

Open a GitHub issue with a small example, what you expected and what happened. Remove client details and confidential images before sharing any presets.
