# AlgoXR — 5-minute demo script

Before you start: open the Unity project, open `Assets/_Project/Scenes/MainMenu.unity`, and
maximise the Game view (or run `Builds/macOS/AlgoXR.app`). Close other apps. Have a mouse plugged in.

| Time | What you do | What you say |
|---|---|---|
| **0:00–0:30** | Main menu on screen. | "AlgoXR visualises classic computer-graphics algorithms step by step on a 3D voxel grid, in three modes: desktop, VR and AR. Every algorithm is a plain C# iterator that yields steps, so the same logic drives all three modes, step-back, side-by-side comparison and unit tests." |
| **0:30–1:30** | Pick **Bresenham Line** → **Desktop**. Press **Step >** 4–5 times, then **< Back** twice. | "The yellow voxel is the pixel being plotted. On the right you see the decision parameter p_k: if it's negative we stay on the same row, otherwise we step diagonally, using only integer additions. The highlighted pseudocode line is the one executing. Step-back works because steps are cached." |
| **1:30–2:10** | Tick **Compare**. Press **Play**, raise **Speed**. | "Same input, DDA on the left with floating-point increments and rounding, Bresenham on the right with integers. Here they produce the same pixels; DDA's cost is floating-point maths and accumulated round-off." |
| **2:10–2:40** | Click **New input**, click two cells on the board. | "I can enter my own input with the mouse. The input router turns a ray into a cell, and that same router serves the VR controller ray and the AR screen tap." |
| **2:40–3:20** | `>` to **Midpoint Circle**, Play. Then `>` to **Flood Fill**, Play; tick **8-connected**. | "The circle computes only one octant and mirrors it eight ways (each colour is one octant). Flood fill uses an explicit stack (orange cells) and flows around the orange obstacles. With 8-connectivity it leaks through the diagonal gaps in the boundary." |
| **3:20–3:50** | `>` to **Cohen–Sutherland**, Step through. | "Each endpoint gets a 4-bit TBRL region code. OR = 0000 means trivially accept, AND ≠ 0000 means trivially reject; otherwise we clip against one edge and repeat." |
| **3:50–4:30** | **Menu → VR**. Hold right mouse to look, press **T** for the left controller, point at the board, click. | "VR mode uses the XR Interaction Toolkit. Without a headset, the XR Device Simulator fakes the HMD and controllers. The board is an XR Simple Interactable; the controller ray picks cells and also drives the world-space UI panel." |
| **4:30–5:00** | **Menu → AR** (in the Editor). Click the simulated floor to place the board, scroll to scale. | "AR mode uses AR Foundation: plane detection, raycast placement, pinch to scale. On the Mac it runs in XR Simulation; on an ARCore phone the same scene runs for real. If AR isn't supported, it falls back to Desktop mode gracefully." |

**If asked about polygons (extra 1 minute):** `>` to **Scanline Polygon Fill**, Step: "The yellow line is the scanline; the labels are the
AET crossings, sorted, and we fill between pairs. The concave notch gives four crossings, so two spans." Then `>` to
**Sutherland–Hodgman**, Step: "The polygon is clipped against one window edge at a time; S and P turn green or red for in/out,
and the green polyline is the output list being built."

**If something goes wrong:** press **Demo input** to reset to a known input; **F** re-frames the
camera; **Menu** returns to the main menu.
