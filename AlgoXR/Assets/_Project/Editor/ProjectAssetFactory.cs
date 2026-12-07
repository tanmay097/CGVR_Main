using System.Collections.Generic;
using AlgoXR.Algorithms;
using AlgoXR.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace AlgoXR.EditorTools
{
    /// <summary>
    /// Creates the project's data assets: materials, the AppConfig (colours/sizes),
    /// one AlgorithmInfo per algorithm (seeded from the algorithm's metadata), the
    /// catalog, and the AR plane prefab. Re-running updates them in place.
    /// </summary>
    public static class ProjectAssetFactory
    {
        public sealed class Assets
        {
            public AppConfig config;
            public AlgorithmCatalog catalog;
            public GameObject planePrefab;
            public Material floorMaterial;
            public Material tableMaterial;
        }

        private const string LitShader = "Universal Render Pipeline/Lit";
        private const string ParticlesUnlitShader = "Universal Render Pipeline/Particles/Unlit";

        public static Assets CreateAll()
        {
            var result = new Assets();
            Material cell = LitMaterial("Cell", new Color(0.8f, 0.8f, 0.8f), 0.45f, instancing: true);
            Material board = LitMaterial("Board", new Color(0.07f, 0.08f, 0.11f), 0.2f, instancing: false);
            Material overlay = UnlitVertexColorMaterial("Overlay", transparent: false, Color.white);
            Material plane = UnlitVertexColorMaterial("AR Plane", transparent: true, new Color(0.3f, 0.75f, 1f, 0.25f));
            result.floorMaterial = LitMaterial("Floor", new Color(0.32f, 0.34f, 0.38f), 0.1f, instancing: false);
            result.tableMaterial = LitMaterial("Table", new Color(0.45f, 0.33f, 0.22f), 0.3f, instancing: false);

            result.config = CreateConfig(cell, board, overlay);
            result.catalog = CreateCatalog();
            result.planePrefab = CreatePlanePrefab(plane, overlay);
            AssetDatabase.SaveAssets();
            return result;
        }

        // ---- Materials ------------------------------------------------------------------

        private static Material LitMaterial(string name, Color color, float smoothness, bool instancing)
        {
            Material m = EditorAssetUtil.LoadOrCreate($"{EditorAssetUtil.MaterialsFolder}/{name}.mat",
                () => new Material(Shader.Find(LitShader)));
            m.shader = Shader.Find(LitShader);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.enableInstancing = instancing; // required for Graphics.RenderMeshInstanced
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>URP Particles/Unlit multiplies by vertex colour — LineRenderer colours work.</summary>
        private static Material UnlitVertexColorMaterial(string name, bool transparent, Color color)
        {
            Material m = EditorAssetUtil.LoadOrCreate($"{EditorAssetUtil.MaterialsFolder}/{name}.mat",
                () => new Material(Shader.Find(ParticlesUnlitShader)));
            m.shader = Shader.Find(ParticlesUnlitShader);
            m.SetColor("_BaseColor", color);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---- Config ---------------------------------------------------------------------

        private static AppConfig CreateConfig(Material cell, Material board, Material overlay)
        {
            AppConfig c = EditorAssetUtil.LoadOrCreate($"{EditorAssetUtil.ScriptableObjectsFolder}/AppConfig.asset",
                ScriptableObject.CreateInstance<AppConfig>);
            c.cellMaterial = cell;
            c.boardMaterial = board;
            c.overlayMaterial = overlay;
            if (c.cellStyles == null || c.cellStyles.Count == 0)
            {
                c.cellStyles = DefaultStyles();
            }
            EditorUtility.SetDirty(c);
            return c;
        }

        /// <summary>Default colour + voxel height for each role. Edit in the AppConfig asset.</summary>
        private static List<CellStyle> DefaultStyles()
        {
            var s = new List<CellStyle>
            {
                new CellStyle(CellTag.Off, new Color(0.17f, 0.19f, 0.24f), 0.12f),
                new CellStyle(CellTag.On, new Color(0.20f, 0.85f, 1.00f), 0.70f),
                new CellStyle(CellTag.Highlight, new Color(1.00f, 0.86f, 0.20f), 1.00f),
                new CellStyle(CellTag.Selected, new Color(1.00f, 0.30f, 0.80f), 0.90f),
                new CellStyle(CellTag.Hover, new Color(0.85f, 0.90f, 1.00f), 0.30f),
                new CellStyle(CellTag.Boundary, new Color(0.25f, 0.45f, 1.00f), 0.80f),
                new CellStyle(CellTag.Fill, new Color(0.30f, 0.85f, 0.40f), 0.45f),
                new CellStyle(CellTag.Frontier, new Color(1.00f, 0.70f, 0.20f), 0.60f),
                new CellStyle(CellTag.Obstacle, new Color(1.00f, 0.42f, 0.18f), 0.60f),
                new CellStyle(CellTag.Window, new Color(0.95f, 0.80f, 0.30f), 0.25f),
                new CellStyle(CellTag.Accepted, new Color(0.20f, 1.00f, 0.50f), 0.80f),
                new CellStyle(CellTag.Rejected, new Color(1.00f, 0.25f, 0.25f), 0.50f),
                new CellStyle(CellTag.Candidate, new Color(0.55f, 0.58f, 0.66f), 0.35f),
                new CellStyle(CellTag.Compare, new Color(0.70f, 0.45f, 1.00f), 0.70f),
            };
            // Octants: evenly spaced hues around the colour wheel.
            CellTag[] octants =
            {
                CellTag.Octant1, CellTag.Octant2, CellTag.Octant3, CellTag.Octant4,
                CellTag.Octant5, CellTag.Octant6, CellTag.Octant7, CellTag.Octant8,
            };
            for (int i = 0; i < octants.Length; i++)
            {
                s.Add(new CellStyle(octants[i], Color.HSVToRGB(i / 8f, 0.75f, 1f), 0.70f));
            }
            return s;
        }

        // ---- Algorithm metadata ---------------------------------------------------------

        private static AlgorithmCatalog CreateCatalog()
        {
            AlgorithmCatalog catalog = EditorAssetUtil.LoadOrCreate($"{EditorAssetUtil.ScriptableObjectsFolder}/AlgorithmCatalog.asset",
                ScriptableObject.CreateInstance<AlgorithmCatalog>);
            catalog.algorithms.Clear();

            foreach (string id in AlgorithmRegistry.AllIds)
            {
                IGraphicsAlgorithm algorithm = AlgorithmRegistry.Create(id);
                AlgorithmInfo info = EditorAssetUtil.LoadOrCreate($"{EditorAssetUtil.AlgorithmInfoFolder}/{id}.asset",
                    ScriptableObject.CreateInstance<AlgorithmInfo>);
                AlgorithmMetadata meta = algorithm.Metadata;
                info.algorithmId = id;
                info.displayName = meta.displayName;
                info.phase = meta.phase;
                info.description = meta.description;
                info.pseudocode = meta.pseudocode;
                info.supportsCompare = id == AlgorithmIds.Dda || id == AlgorithmIds.Bresenham;
                info.compareWithId = id == AlgorithmIds.Dda ? AlgorithmIds.Bresenham
                                   : id == AlgorithmIds.Bresenham ? AlgorithmIds.Dda : string.Empty;
                info.usesConnectivity = id == AlgorithmIds.FloodFill || id == AlgorithmIds.BoundaryFill;
                EditorUtility.SetDirty(info);
                catalog.algorithms.Add(info);
            }
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        // ---- AR plane prefab ------------------------------------------------------------

        private static GameObject CreatePlanePrefab(Material planeMaterial, Material lineMaterial)
        {
            string path = $"{EditorAssetUtil.PrefabsFolder}/AR Plane.prefab";
            var go = new GameObject("AR Plane");
            go.AddComponent<ARPlane>();
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>().sharedMaterial = planeMaterial;
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = lineMaterial;
            line.widthMultiplier = 0.005f;
            line.useWorldSpace = false;
            line.loop = true;
            line.startColor = line.endColor = new Color(0.4f, 0.85f, 1f, 1f);
            go.AddComponent<ARPlaneMeshVisualizer>();
            EditorAssetUtil.EnsureFolder(EditorAssetUtil.PrefabsFolder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
