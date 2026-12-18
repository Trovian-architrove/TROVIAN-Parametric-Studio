# Two architectural applications

Both studies use the v1.0 geometry engine. We loaded each preset, generated the panel solids with the add-in in Revit 2025.3 and counted the opening loops on the faces. The test transaction was rolled back. No client project data is included.

## Lobby screen • controlling the view into a waiting area

[Watch the walkthrough](../docs/demos/Lobby.mp4) · [Preset](Lobby.json) · [Panel schedule](Lobby.csv)

Imagine a reception desk on the right and a waiting area on the left. Keep the same number of holes on each sheet and change their diameters to concentrate openings near the desk. The left sheet is 0.74% open and the right is 7.90% open, despite each having 1,479 holes.

1. Load Lobby.json in Pattern Studio. Use two 1,200 × 2,100 × 3 mm sheets and a 10 mm joint.
2. Check Focus X 82%, Focus Y 34%, Fade 840 mm and Cutoff 0%. The 40 mm grid stays intact.
3. Place the screen in a plan. Inspect the front from negative Y. Compare the view through the two halves at seated and standing heights.
4. The test produced **2,958 holes** and **4.32% open area**. Check actual sightlines and lighting with a mock-up before using this for privacy.

## Gallery wall • carrying a graphic over three panels

[Watch the walkthrough](../docs/demos/Gallery.mp4) · [Preset](Gallery.json) · [Panel schedule](Gallery.csv)

Use a 3,620 × 1,800 mm screen as a backdrop for an automotive display. The diagonal wave connects three sheets and the two 10 mm joints interrupt it. Compare the brightest band with the exhibit position before setting out the supports.

1. Load Gallery.json. Each panel is 1,200 mm wide and 3 mm thick. Frequency is 4, rotation is 32° and grid spacing is 50 mm.
2. Select DXF + CSV. Check P01, P02 and P03 in order from the front. The three sheets have 342, 487 and 235 holes.
3. The Revit test produced **1,064 holes** and **7.92% open area**. Shift the focus if a joint cuts through an important part of the graphic.

These percentages describe nominal sheet openings, excluding joints. They do not predict light transmission or structural performance. Confirm mounting, edge returns, kerf and support zones with a fabricator.

## Share a test

Use [the issue forms](https://github.com/Trovian-architrove/TROVIAN-Parametric-Studio/issues/new/choose) to share the preset name, Revit version, expected behaviour and result. Remove client names, images and private paths. A saved image preset contains sampled artwork.
