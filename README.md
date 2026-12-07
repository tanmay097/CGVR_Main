# AlgoXR — Computer Graphics Algorithms Visualizer (Unity 6 · Desktop · VR · AR)

AlgoXR shows classic computer graphics algorithms step by step on a 3D voxel board.
You can play, pause, step forward and back, enter your own input by clicking cells, and compare
two algorithms side by side. The same app runs in three modes:

| Mode | On this Mac | On real hardware |
|---|---|---|
| **Desktop** | Mouse + keyboard, orbit camera | — |
| **VR** | **XR Device Simulator** (fake headset + controllers), in the Editor and in the macOS build | Meta Quest via OpenXR (see `Docs/BUILD_GUIDES.md`) |
| **AR** | **XR Simulation** in the Unity Editor (virtual room with detectable planes) | ARCore Android phone |

| **iPhone Camera AR** | **Continuity Camera**: the iPhone's live video is the background and the board sits on your real table; calibrated and controlled from the laptop | — |

The macOS build shows a clear "AR not available — use Desktop mode" dialog for the ARKit/ARCore **AR** mode (graceful
fallback); use **iPhone Camera AR** there instead.

### iPhone Camera AR (Continuity Camera)
1. iPhone and Mac on the same Apple ID with Wi-Fi and Bluetooth on. Mount the phone **in landscape on a stand**, rear camera
   pointing at the table, screen locked. (Continuity Camera sends video only, not ARKit tracking, so the phone must stay still.)
2. Main menu → **iPhone Camera AR**. Allow camera access the first time. The app picks the iPhone automatically
   (**Next camera** in the panel switches cameras). Check what Unity sees with **AlgoXR ▸ Setup ▸ List Cameras**.
3. **Calibrate once** in the **AR Settings** panel (**C**): set *Height above table* and *Tilt down* to match the phone,
   then adjust *Field of view* until the cyan 10 cm grid lies flat on the table. Tip: put an A4 sheet down, set *Size* to
   21 cm, and line the board up with the paper.
4. Move the board with **right-drag**, rotate with **Shift + right-drag** or **Q / E**, resize with the **scroll wheel**,
   and use **G** for the grid and **F** to freeze the frame. Every change shows straight away in the camera image. The calibration is saved.

## Algorithms

| Phase | Algorithm | What the visualisation shows |
|---|---|---|
| 1 | DDA line | x, y increments, rounding per step, ideal line overlay |
| 1 | Bresenham line | decision parameter **p_k** and p_k+1 at every step |
| 1 | Midpoint circle | 8-way symmetry, one colour per octant, p_k |
| 1 | Flood fill / Boundary fill | explicit **stack** (orange), 4- vs 8-connected toggle, obstacles show the difference |
| 2 | Scanline polygon fill | **Edge table / active edge table**, the sweeping scanline, sorted crossings x0 ≤ x1 ≤ …, spans filled pair by pair, x += 1/m |
| 2 | Cohen–Sutherland clipping | 4-bit **region codes** on endpoints, each intersection step |
| 2 | Sutherland–Hodgman clipping | Polygon clipped one window edge at a time (L, R, B, T); each S→P edge shows its **in/out case** and the output list growing |
| — | **Compare mode** | DDA vs Bresenham on the same input, side by side |

Still to do (later deliverables): 2D/3D transformations, and the Phase 3 viewing-pipeline labs (frustum, projections, Z-buffer, shading).

---

## Running it

### In the Unity Editor (recommended for the demo)
1. Open the project from Unity Hub (`CGVR/AlgoXR`, Unity 6000.6).
2. Open `Assets/_Project/Scenes/MainMenu.unity` and press **Play**.
3. Pick an algorithm, a grid size and a mode.

### The macOS app
`Builds/macOS/AlgoXR.app` (rebuild via **AlgoXR ▸ Setup ▸ Build macOS (Universal)**).
To skip the menu: `Builds/macOS/AlgoXR.app/Contents/MacOS/AlgoXR -mode VR -algorithm bresenham`
(modes: `Desktop`, `VR`, `AR`, `CameraAR`; algorithm ids: `dda`, `bresenham`, `midpoint-circle`, `flood-fill`, `boundary-fill`, `scanline-fill`, `cohen-sutherland`, `sutherland-hodgman`).

### Controls
| | Desktop | VR (XR Device Simulator) | AR (XR Simulation in Editor) |
|---|---|---|---|
| Pick a cell | Left-click | Point controller ray + trigger (left-click) | Tap (click) a cell |
| Camera | Right-drag / Alt+drag orbit, scroll zoom, middle-drag pan, **F** re-frame | Hold right mouse to look, **WASD/QE** move, **T / Y** select left/right controller, **Tab** cycle | Simulated device: right-mouse look, WASD move |
| Steps | Buttons, or **Space** play/pause, **← →** step, **R** reset, **D** demo | Buttons on the floating panel | Buttons |
| Other | — | — | Tap a highlighted surface to place the board, **scroll = pinch** to scale, **Re-place** button |

Entering input: click **New input** (or just click the board after a run). The prompt at the bottom tells you
what to click next. Polygons (fill boundary) close when you click the first vertex again.

---

## Architecture

```
AlgoXR.Algorithms  plain C#: IGraphicsAlgorithm.Run(input) → IEnumerable<AlgorithmStep> (yield return)
      ▲               no rendering/XR references → unit-tested, reused by every mode
AlgoXR.Core        AlgorithmPlayer (play/pause/step/speed, multi-lane for compare), StepCursor (caches steps → step back),
      ▲               AppConfig / AlgorithmInfo / AlgorithmCatalog ScriptableObjects, ModeManager, AppSession
AlgoXR.Rendering   GridView (IStepSink), GridModel (layers), GridInstancedRenderer (Graphics.RenderMeshInstanced), GridOverlay
AlgoXR.Input       InputRouter (Ray → cell → OnCellSelected), MouseCellInput, OrbitCameraController
AlgoXR.XR          VRCellSelector (XRI ray → router), ARSessionBootstrap (start XR, fallback), ARTouchController (place/pinch/tap),
                   WebcamBackground (Continuity Camera / webcam video behind the scene)
AlgoXR.UI          UIFactory + WorkspaceUI (pseudocode / explanation / controls) + MainMenuUI — built in code, same for all modes
AlgoXR.App         WorkspaceController (composition root), ARModeController, CameraARController (calibration + laptop panel), MainMenuController
AlgoXR.Editor      Setup menu, content & scene builder (AlgoXR ▸ Build ▸ Rebuild Content & Scenes)
```

* **Steps are deltas.** `pixelsOn` / `paints` / `pixelsOff` persist, while `highlights` / `marks` / overlay lines are transient.
  Step back = replay deltas 0..k.
* **Rendering:** cells are bucketed by colour, and each bucket is one `RenderMeshInstanced` call (about 10 draw calls for 2,500 voxels).
  Matrices are rebuilt only when something changes, so there are no per-frame allocations.
* **Scenes are generated** by `SceneFactory`, so they can always be rebuilt from code. Each mode scene = rig + shared workspace.
* **XR start-up:** "Initialize XR on Startup" is off; `ARSessionBootstrap` starts the loader only in the AR scene.

## Tests

* **EditMode (45):** pixel lists versus textbook tables (Hearn & Baker Bresenham p_k, midpoint circle r = 10), DDA/Bresenham
  connectivity in all octants, fill behaviour (obstacles, 8-connected leak), scanline fill (rectangle, concave U notch, edge table),
  Cohen–Sutherland outcodes and clipping, Sutherland–Hodgman (inside / outside / covering / one-edge cases),
  Camera AR field-of-view crop maths and settings save/load.
* **PlayMode (9):** each scene loads; demo runs to completion; step-back; input through the real ray path; compare mode;
  VR ray selection; AR start-up with XR Simulation; Camera AR board placement from settings, ray picking, and
  compositing over a stand-in camera image (no real camera opened, saved calibration untouched). The tests save screenshots to `Builds/screenshots/`.

Run: **Window ▸ General ▸ Test Runner**, or from the terminal:
```bash
/Applications/Unity/Hub/Editor/6000.6.12f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath AlgoXR \
  -runTests -testPlatform EditMode -testResults "$PWD/Builds/logs/editmode.xml"
```

## Project setup (fresh clone)
1. Install Unity Hub and Unity **6000.6.12f1**, plus `brew install git-lfs && git lfs install`.
2. `./Tools/bootstrap_unity.sh` (git merge driver and LFS hooks).
3. Open the project. **AlgoXR ▸ Setup ▸ Verify Setup** should show all ✔.
4. If scenes are missing: **AlgoXR ▸ Build ▸ Rebuild Content & Scenes**.

More: `Docs/DEMO_SCRIPT.md` (5-minute demo) · `Docs/VIVA_QA.md` (viva questions) ·
`Docs/BUILD_GUIDES.md` (Android AR / Quest) · `Docs/BLENDER_ASSETS.md` (asset list and export settings).
