# Pattern Studio • user guide

## First five minutes

1. Open a test project in Revit 2025. Use a plan with a work plane and clear the selection.
2. Launch **TROVIAN → Pattern Studio**. The first list selects the geometry. The second selects a pattern. Scroll down the left panel for dimensions and material.
3. Start with the default Wave. At 1200 × 1200 mm per panel, a 10 mm joint and two panels, the full run spans 2410 mm. Expect 932 holes and 9.37% open area.
4. Click in the preview to move the focus. The amber dots show holes. The colour is a preview convention and does not add lighting to Revit.
5. Save a JSON preset. Choose **Place in Revit** and pick the lower-left corner. Press Esc to cancel. The panel extends along global +X and rises along +Z. Inspect it in a 3D view or front elevation. A plan shows only its thickness.
6. Select one of those panels and reopen Studio. Change Frequency and choose **Update run**. Revit keeps the existing element IDs. A single Undo reverses the transaction. Clear selection before starting a separate run.

![Studio controls](Preview.png)

## Exercises

**Variable diameters** — Load Attractor.json. The 2400 × 1200 panel has a 30 mm grid, Ø4–24 mm, a 3 mm minimum edge allowance and no cutoff. Its 80 × 40 grid gives 3200 holes. Click near one corner. Lower Fade to shrink the dense area. At zero cutoff, even a zero-intensity point gets the minimum diameter.

**Turbine** — Load Rotor.json. Change Frequency from 9 to 6 for fewer blades. Rotation changes the orientation. Contrast above 100 reduces intermediate intensities.

**Curve** — Draw and preselect one model spline, then open Studio. The command samples 101 points, normalises the first and last varying coordinate axes to the full run, and takes a snapshot. Use Fade to control band width. To refresh a changed curve, select both that curve and a Studio panel before reopening. The link is manual.

**Logo** — Crop whitespace before loading a PNG, JPEG or BMP. For WEBP, convert to PNG first. Black means large holes and white means blank at a positive cutoff. Use Invert for the opposite. A 512 × 512 intensity map is embedded in the recipe. Reimport after changing the run aspect ratio. Choose Text to sample the typed caption in a bold system font. Small lettering needs a fine grid. For a precise brand mark use your artwork.

## Control reference

- All lengths use mm. Focus X and Y use percentages of the whole run. Rotation acts around that point. Fade controls the falloff of distance fields. Frequency controls repeated features where applicable. Rotation has no effect on a circularly symmetric field.
- Pitch is the centre spacing. Clear edge is a minimum ligament between the largest circle and each boundary. A centred grid may leave more. Diameters round to 0.5 mm. The software reserves at least 2 mm between openings. These are geometric checks only.
- Cutoff removes cells below a percentage intensity. Open area is hole area divided by gross sheet area. It excludes joints. Joints do affect where the shared field is sampled.
- Wave blends two continuous ridges. Attractor and Twin use distance. Ripple and Rotor use radial coordinates. Weave and Dunes combine periodic functions. Voronoi uses cell boundaries. Stars uses repeating octagonal outlines. Scatter is deterministic.
- Perforated mode uses one extruded solid per panel. Fins are full-height rectangular blades driven by a sample at mid-height, with depth and angle controls. Use pitch larger than depth plus thickness by at least 2 mm. Relief produces separated square blocks with varying depths. Canopy builds a faceted horizontal shell in XY with vertical thickness. It may return a mesh. Non-perforated previews are intensity maps, not exact 3D renders.
- Limits per run are 20,000 potential perforations, 800 fins, 1,600 relief blocks or 6,000 canopy cells. Start small. Large sets may keep Revit busy. Only flat perforated panels support DXF export.

## Updating and data handling

Runs are Generic Model DirectShapes. They retain the original insertion point and settings in ApplicationDataId. Updating resets manual transforms, marks and comments. Avoid copying, deleting, grouping or pinning individual members. Keep the count fixed on updates. Start a new run for a different count. Select a material present in the current project. If a saved name is unavailable the geometry uses the category default. The earlier Dynamo and MCP studies are separate elements.

Exports work before placement. DXF + CSV creates a new timestamped directory. Import the R12 DXFs at 1 unit per mm. P01 is the leftmost panel when viewed from negative Y. Each DXF uses its local lower-left corner. EDGE has four straight lines and BORE has true circles. Panels.csv includes net sheet area and volume. Holes.csv lists centres and diameters. Check kerf, corner treatment, fixing zones, material stiffness and installation clearances with the fabricator. The output has no allowances for those details.

## Troubleshooting

If the tab is missing, verify that the manifest Assembly path points to the DLL, the version is 2025, the add-in is enabled and no duplicate manifest is installed. If placement asks for a work plane, switch to a floor plan. For a blank preview check the cutoff, pattern source and grid. For an unresolved curve select a model curve before running. Close Studio with the window X to cancel.
