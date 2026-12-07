using System.Collections.Generic;
using AlgoXR.Algorithms;
using UnityEngine;

namespace AlgoXR.Core
{
    /// <summary>
    /// Global tunables (colours, sizes, speeds, scene names). Lives as an asset in
    /// ScriptableObjects/ so every value can be changed in the Inspector without code.
    /// Create via Assets ▸ Create ▸ AlgoXR ▸ App Config (the Editor builder makes one).
    /// </summary>
    [CreateAssetMenu(menuName = "AlgoXR/App Config", fileName = "AppConfig")]
    public sealed class AppConfig : ScriptableObject
    {
        [Header("Grid")]
        public int minGridSize = 10;
        public int maxGridSize = 50;
        public int defaultGridSize = 20;
        [Tooltip("Gap between voxels as a fraction of one cell.")]
        [Range(0f, 0.5f)] public float cellGap = 0.12f;
        [Tooltip("Mesh used for every voxel. Leave empty for the procedural cube.")]
        public Mesh cellMesh;
        [Tooltip("URP/Lit material with 'Enable GPU Instancing' ticked.")]
        public Material cellMaterial;
        public Material boardMaterial;
        public Material overlayMaterial;
        [Tooltip("Overlay line width in cell widths.")]
        public float overlayLineWidth = 0.12f;
        [Tooltip("Label font size in cell widths.")]
        public float labelSize = 0.9f;

        [Header("Board size in metres per mode")]
        public float desktopBoardSize = 10f;
        public float vrBoardSize = 1.2f;
        public float arBoardSize = 0.4f;
        public float arMinScale = 0.25f;
        public float arMaxScale = 4f;

        [Header("Playback")]
        public float minStepsPerSecond = 0.5f;
        public float maxStepsPerSecond = 30f;
        public float defaultStepsPerSecond = 3f;
        [Tooltip("Safety cap on cached steps per run.")]
        public int maxCachedSteps = 20000;

        [Header("Input")]
        public float maxRayDistance = 100f;

        [Header("Scenes (must be in Build Profiles scene list)")]
        public string menuScene = "MainMenu";
        public string desktopScene = "Desktop";
        public string vrScene = "VR";
        public string arScene = "AR";
        public string cameraArScene = "CameraAR";

        [Header("Cell styles (colour + height per role)")]
        public List<CellStyle> cellStyles = new List<CellStyle>();

        private Dictionary<CellTag, CellStyle> _lookup;

        public CellStyle StyleFor(CellTag tag)
        {
            if (_lookup == null || _lookup.Count != cellStyles.Count)
            {
                _lookup = new Dictionary<CellTag, CellStyle>();
                foreach (CellStyle s in cellStyles)
                {
                    _lookup[s.tag] = s;
                }
            }
            return _lookup.TryGetValue(tag, out CellStyle style) ? style : new CellStyle(tag, Color.magenta, 0.5f);
        }

        public string SceneFor(AppMode mode)
        {
            switch (mode)
            {
                case AppMode.VR: return vrScene;
                case AppMode.AR: return arScene;
                case AppMode.CameraAR: return cameraArScene;
                default: return desktopScene;
            }
        }

        private void OnValidate()
        {
            _lookup = null;
        }
    }
}
