# Blender assets

The MVP uses procedural meshes (cube voxels, board, lab table), so no Blender assets are required to run.
These are the planned replacements. Keep `.blend` sources in `CGVR/Blender/` (Git LFS) and export FBX into
`AlgoXR/Assets/_Project/Models/`.

| Asset | Poly budget | Notes |
|---|---|---|
| Voxel cell | < 100 tris | Cube, Bevel modifier (width 0.04, 2 segments), applied. One material slot; colour comes from instancing. Assign it in **AppConfig ▸ Cell Mesh**. |
| Board / tabletop | < 500 tris | 1×1 m top, slight chamfered rim; origin at top-centre. |
| Camera model + frustum wire | < 1,500 tris | For Phase 3; frustum as a separate wireframe mesh (edges only) or generated in code. |
| Teapot / Suzanne / house | 500–5,000 tris | Phase 3 shading and Z-buffer demos. Export one low-poly (~500) and one smooth (~5k) version to show Gouraud vs Phong. |
| Graphics lab room | < 10k tris | Walls, desk, whiteboard. Mark static and bake lighting (Lighting ▸ Generate) for VR performance. |

## Export settings (File ▸ Export ▸ FBX)
- Selected Objects, Object Types: Mesh (plus Empty for pivots)
- **Apply Scalings: FBX All**, Scale 1.0, **Forward: −Z Forward, Up: Y Up**, **Apply Transform** ticked
- Geometry: Smoothing **Face**, Apply Modifiers on, no Animation
- Before export: `Ctrl+A ▸ All Transforms`, origin set sensibly, normals recalculated outside (`Shift+N`)

## Unity import settings (select the FBX ▸ Inspector)
- **Model:** Scale Factor 1, Convert Units on, **Read/Write off** (saves memory), **Mesh Compression Medium**
  (Low for the teapot used in shading comparisons), Normals Import, Generate Colliders off
- **Rig:** Animation Type None. **Animation:** Import Animation off
- **Materials:** Location **Use External Materials (Legacy)** or Extract Materials into `Materials/`, then switch
  extracted materials to **URP/Lit** (Edit ▸ Rendering ▸ Materials ▸ Convert Selected… if needed)
