# Maintaining TROVIAN Parametric Studio

## v1.0.1

The setup update retains the tested Revit binary. The installer checks both file identity and manifest registration. See [the changelog](../CHANGELOG.md) for the package checksum.

## v1.0.0

The original Revit 2025 installer is preserved in downloads. Keep this archive unchanged. For a later release, add a new versioned filename, update the download link and add a changelog entry.

SHA-256 of TrovianStudio-Revit2025.zip

```
F9BFD6747C69A927BA9C1B77FF7E39F0DFF4854AC2B166ACC9E108BF2FF41659
```

## Testing future updates

Use Build.ps1 on a Windows machine with the .NET 8 SDK and Revit 2025. Test placement, materials, saving, reopening, updates and Undo in a scratch project. Review the DXF dimensions against the model. Build from a clean checkout and keep Autodesk assemblies and user data out of the package.

## Local verification

Compiled with Roslyn using local .NET 8 runtime references and Revit 2025 assemblies. Automated checks exercised all 13 fields, preset round trips, DXF counts, limits, CSV row counts and the editor preview. Revit 2025.3 accepted a dry-run DirectShape for each geometry mode. The transaction was rolled back. The author confirmed the installed build works in Revit 2025. An independent end-to-end check of the interactive update workflow and a standard SDK build are still pending.
