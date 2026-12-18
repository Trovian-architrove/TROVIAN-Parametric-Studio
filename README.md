# TROVIAN Parametric Studio

**A pattern editor for Revit 2025.** Design a perforated screen, explore a relief surface or vary a row of fins using the same pattern controls. Built in C# for Windows x64 by Talha Khan / TROVIAN with AI assistance.

![Pattern Studio window showing two wave panels](docs/Preview.png)

## Use the add-in

**[Download TROVIAN Parametric Studio v1.0.1 for Revit 2025](https://github.com/Trovian-architrove/TROVIAN-Parametric-Studio/raw/refs/heads/main/downloads/TrovianStudio-Revit2025-v1.0.1.zip)** · [Release notes](CHANGELOG.md)

Extract the entire ZIP, close Revit, run **Install.cmd**, then open a project and choose **TROVIAN → Pattern Studio**. The unsigned build includes a manual setup alternative in START-HERE.txt. Dynamo, MCP and an internet connection are unnecessary.

- Click the preview to move the focus. Change the pitch, diameters and cutoff to control open area.
- Place a new run with one click on a work plane. Select a generated panel and reopen Studio to update the entire run.
- Sample a selected Revit curve, a bitmap or typed text. Save and reload settings as JSON.
- Export a flat screen as one DXF per panel plus hole coordinates, panel areas and nominal volumes in CSV.

See the [illustrated workflow and limits](docs/Guide.md) and [release checklist](docs/Release.md). Try the JSON files in [package](package) via Load.

## Watch and reproduce

These short, silent videos show parameter changes in the Studio editor. Open **Load** and choose the matching JSON to reproduce the final frame.

- **[Lobby privacy screen](docs/demos/Lobby.mp4)** — Move the focus and change the gradient across two panels. [Load the preset](examples/Lobby.json).
- **[Gallery feature wall](docs/demos/Gallery.mp4)** — Rotate a wave across three panels and adjust its frequency. [Load the preset](examples/Gallery.json).

[Compare the panel schedules and Revit test results](examples/README.md). The examples are design studies. Neither is a built project.

## Try a variable gradient

Choose **Load** and open Attractor.json from the extracted release. The screen is 2400 x 1200 mm with 3,200 openings. Click near a corner and change Fade from 750 to 400 mm. The larger holes cluster closer to the point. Choose **Place in Revit** in a plan, then inspect the model in 3D.

## Help shape the next update

Use **Issues > New issue** to report a problem or suggest a workflow improvement. Small examples with the Revit build, pattern and settings are especially helpful. Remove confidential information before posting. Image presets contain sampled artwork. The add-in does not collect usage analytics.

See the [release history](CHANGELOG.md) for version notes.

## Build from source

Requires Windows x64, the .NET 8 SDK and locally installed Revit 2025 assemblies. Open PowerShell in this directory.

```powershell
.\Build.ps1
# For a custom installation
.\Build.ps1 -RevitDir 'D:\Autodesk\Revit 2025'
```

The script tests the engine, compiles Studio.csproj, stages the DLL and manifest, verifies isolated install/removal and writes dist/TrovianStudio-Revit2025-v1.0.1.zip. Autodesk assemblies are referenced locally and excluded from distribution.

Run `dotnet run --project tests/Checks.csproj -c Release` to test pattern generation, JSON, safety limits, DXF counts and the 3,200-hole example without Revit. GitHub Actions runs these independent checks on Windows. Full add-in builds require a workstation with Revit.

## Code map

- **src/Engine.cs** samples the field, validates clearances and generates panel-local cells.
- **src/StudioWindow.cs** draws the live 2D preview and handles user input.
- **src/Revit.cs** registers the ribbon, builds geometry and updates DirectShapes in a single transaction.
- **src/Export.cs** writes the 1:1 drawing set and saved settings.
- **setup** contains installer source. **package** contains the manifest, launchers and examples.

## Scope

This first release targets Revit 2025. Perforated mode creates circular through-holes. Fins, relief and canopy are static design studies. Outputs need project-specific engineering and fabrication review. No Autodesk endorsement is implied.

Copyright © 2026 Talha Khan / TROVIAN. Released under the [MIT License](LICENSE). Autodesk products and assemblies are excluded.
