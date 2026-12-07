# AlgoXR — likely viva questions and answers

**1. Derive Bresenham's decision parameter.**
For 0 ≤ m ≤ 1, after plotting (x_k, y_k) the next pixel is (x_k+1, y_k) or (x_k+1, y_k+1).
With the true line y = m(x_k+1) + c: d1 = y − y_k, d2 = (y_k+1) − y, so d1 − d2 = 2m(x_k+1) − 2y_k + 2c − 1.
Multiply by Δx (positive, so the sign is preserved): p_k = 2Δy·x_k − 2Δx·y_k + const.
If p_k < 0, keep y; else step y. Incrementally: p_{k+1} = p_k + 2Δy, or p_k + 2Δy − 2Δx if y stepped.
Start: p_0 = 2Δy − Δx. Only integer additions and sign tests. (See `BresenhamLineAlgorithm.cs`.)

**2. Why is Bresenham preferred over DDA?**
DDA needs floating-point additions and a round() per pixel, and round-off accumulates on long lines.
Bresenham is all-integer, so it's exact and cheaper. They often give identical pixels (compare mode shows this).

**3. Why does DDA use steps = max(|Δx|, |Δy|)?**
So the faster-changing axis moves exactly one pixel per step and the slower one by ≤ 1. That gives no gaps for any slope.

**4. How does the midpoint circle algorithm use symmetry, and what is p_k?**
A circle is symmetric about both axes and both diagonals, so we compute one octant (x from 0 to x = y) and mirror
each point to (±x, ±y), (±y, ±x). p_k = f(x_k+1, y_k − ½) with f = x² + y² − r²; the sign says whether the midpoint is inside.
p_0 = 5/4 − r ≈ 1 − r.

**5. Flood fill vs boundary fill? 4- vs 8-connected?**
Flood fill recolours pixels that match the seed's old colour; boundary fill stops only at the boundary colour (so it paints
over other interior colours, as the orange obstacles show). 8-connected fill can leak through a boundary drawn with
diagonal steps; a 4-connected fill can't. We use an explicit stack instead of recursion to avoid stack overflow.

**6. Explain Cohen–Sutherland region codes.**
4 bits TBRL: Top (y > ymax), Bottom (y < ymin), Right (x > xmax), Left (x < xmin). OR = 0000 → accept; AND ≠ 0000 → reject
(both endpoints are on the outside of the same edge); else intersect with the edge of a set bit, replace that endpoint, repeat.

**6a. How does scanline fill work, and how are vertices handled?**
An edge table stores each non-horizontal edge as (ymin, ymax, x at ymin, 1/m). Sweeping y upwards, edges enter the active
edge table at ymin and leave at ymax; the AET's x values are sorted and pixels between pairs (x0,x1), (x2,x3)… are filled
(even–odd rule). Each edge then does x ← x + 1/m: one addition per scanline (edge coherence). Vertex problem: treating every
edge as covering [ymin, ymax) makes a local min/max count twice and a pass-through vertex count once, so the parity stays
right. Horizontal edges are skipped. Unlike seed fill it needs no seed and no stack, and it never leaks.

**6b. Sutherland–Hodgman vs Cohen–Sutherland?**
Cohen–Sutherland clips a *line*; Sutherland–Hodgman clips a *polygon* and keeps it a closed polygon. It clips against one
window edge at a time (Left, Right, Bottom, Top) and the output of one pass is the input of the next. For each polygon edge
S→P there are four cases: in→in output P; in→out output I; out→in output I then P; out→out output nothing. It needs a
convex clip window, and a concave polygon that splits into two pieces comes out joined by extra edges along the window
border (Weiler–Atherton fixes that).

**7. How is the grid rendered efficiently?**
GPU instancing via `Graphics.RenderMeshInstanced`: one cube mesh plus an array of per-instance 4×4 model matrices,
bucketed by colour. That's about one draw call per colour (~10) instead of 2,500 GameObjects. Matrices are rebuilt only when the grid
changes or the board moves, so there are no per-frame allocations.

**8. How does step-back work if algorithms use `yield return`?**
Iterators only go forward, so `StepCursor` caches every yielded step. Steps store *deltas* (pixels turned on/off), so
memory stays small. Going back replays deltas 0..k, which takes milliseconds for a few thousand steps.

**9. How do the three input methods share code?**
Each device only produces a `Ray`: mouse (camera.ScreenPointToRay), VR controller (from the XR ray interactor),
AR tap (AR camera ray). `InputRouter` raycasts the board's collider, converts the hit point to a cell via the inverse
transform, and raises one `OnCellSelected` event.

**10. How does AR placement work, and what happens on unsupported devices?**
`ARPlaneManager` detects horizontal planes. A tap is ray-cast against those planes with `ARRaycastManager`, and the board is
placed at the hit pose, turned to face the user. Pinch distance ratio scales it. `ARSessionBootstrap` starts the XR loader only in the AR
scene, checks `ARSession` availability, and if unsupported shows a dialog offering Desktop mode.

**10a. How does iPhone Camera AR work without ARKit?**
Continuity Camera makes the iPhone a webcam for the Mac (video only, no pose data). A `WebCamTexture` is drawn on a
Screen Space – Camera canvas near the far plane, so the opaque voxels are depth-tested in front of it. Instead of tracking,
the phone stays fixed and we *calibrate* the virtual camera to match it: height, tilt, roll and field of view (the camera's
intrinsics/extrinsics, set by hand). The table is the plane y = 0, so a 10 cm grid shows when the calibration is right.
Because the video is cropped to fill the window, the visible vertical FOV is corrected:
tan(v'/2) = tan(v/2) · videoAspect / screenAspect. It's a "magic window" AR set-up, and the limitation is that moving
the phone breaks the alignment. ARKit on the phone itself would track it.

**Bonus — why separate logic from visuals?**
Algorithms are plain C# classes in their own assembly (`AlgoXR.Algorithms`) with no references to rendering/XR, so
they're unit-tested (45 EditMode tests against textbook tables) and reused for compare mode and all three modes.
