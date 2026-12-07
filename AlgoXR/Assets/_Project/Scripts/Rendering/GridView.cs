using System.Collections.Generic;
using AlgoXR.Algorithms;
using AlgoXR.Core;
using UnityEngine;

namespace AlgoXR.Rendering
{
    /// <summary>
    /// The 3D pixel board. Implements <see cref="IStepSink"/> so the AlgorithmPlayer can
    /// push steps to it. Local space: the board is 1×1 on the XZ plane centred on the
    /// origin (grid y → world Z); the GameObject's scale sets the real size (10 m on
    /// desktop, 1.2 m in VR, 0.4 m on an AR table).
    ///
    /// Stepping back: persistent data is stored as deltas, so going backwards rebuilds
    /// the picture by replaying steps 0..k (at most a few thousand tiny deltas — fast).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class GridView : MonoBehaviour, IStepSink
    {
        private const float ColliderThickness = 0.02f;
        private const float BoardMargin = 0.04f;
        private const float BoardThickness = 0.02f;

        [SerializeField] private AppConfig config;
        [SerializeField] private int initialSize = 20;

        private GridModel _model;
        private GridInstancedRenderer _renderer;
        private GridOverlay _overlay;
        private int _appliedIndex = -1;
        private bool _dirty = true;
        private Vector3 _lastScale;
        private Camera _viewer;

        public int Size => _model?.Size ?? initialSize;
        public AppConfig Config => config;
        public GridModel Model => _model;

        public void Initialise(AppConfig appConfig, int size)
        {
            config = appConfig;
            EnsureCreated(size);
        }

        private void Awake()
        {
            // Skip if Initialise() already ran (e.g. the board started inactive in AR).
            if (config != null && _model == null)
            {
                EnsureCreated(initialSize);
            }
        }

        private void EnsureCreated(int size)
        {
            if (_model == null)
            {
                _model = new GridModel(size);
                _renderer = new GridInstancedRenderer(config);
                _overlay = new GridOverlay(transform, config);
                BuildBoardAndCollider();
            }
            else if (_model.Size != size)
            {
                _model.Resize(size);
            }
            _appliedIndex = -1;
            _overlay.Show(null, null, size);
            _dirty = true;
        }

        /// <summary>Changes the grid resolution (clears everything).</summary>
        public void Resize(int size) => EnsureCreated(size);

        private void BuildBoardAndCollider()
        {
            var box = GetComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(1f, ColliderThickness, 1f);

            var board = new GameObject("Board Base");
            board.transform.SetParent(transform, false);
            board.transform.localPosition = new Vector3(0f, -BoardThickness * 0.5f, 0f);
            board.transform.localScale = new Vector3(1f + BoardMargin, BoardThickness, 1f + BoardMargin);
            board.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Cube();
            board.AddComponent<MeshRenderer>().sharedMaterial = config.boardMaterial;
        }

        // ---- IStepSink -----------------------------------------------------------

        public void Present(IReadOnlyList<AlgorithmStep> steps, int index)
        {
            if (index < _appliedIndex)
            {
                _model.ClearPersistent();
                _appliedIndex = -1;
            }
            for (int i = _appliedIndex + 1; i <= index; i++)
            {
                _model.ApplyPersistent(steps[i]);
            }
            _appliedIndex = index;

            AlgorithmStep current = index >= 0 ? steps[index] : null;
            _model.SetTransient(current);

            // Lines/labels: use the most recent step that defined them.
            List<OverlayLine> lines = null;
            List<OverlayLabel> labels = null;
            for (int i = index; i >= 0 && (lines == null || labels == null); i--)
            {
                if (lines == null) lines = steps[i].lines;
                if (labels == null) labels = steps[i].labels;
            }
            _overlay.Show(lines, labels, _model.Size);
            _dirty = true;
        }

        public void ClearSteps()
        {
            _model.ClearPersistent();
            _model.ClearTransient();
            _appliedIndex = -1;
            _overlay.Show(null, null, _model.Size);
            _dirty = true;
        }

        // ---- Input helpers --------------------------------------------------------

        public void SetSelection(IEnumerable<Vector2Int> cells)
        {
            _model.SetSelection(cells);
            _dirty = true;
        }

        public void SetPreviewLines(List<OverlayLine> lines)
        {
            _overlay.Show(lines, null, _model.Size);
        }

        public void SetHover(Vector2Int? cell)
        {
            if (_model.SetHover(cell)) _dirty = true;
        }

        /// <summary>Converts a world-space hit point on the board to a cell coordinate.</summary>
        public bool TryWorldToCell(Vector3 worldPoint, out Vector2Int cell)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            int size = _model.Size;
            cell = new Vector2Int(Mathf.FloorToInt((local.x + 0.5f) * size), Mathf.FloorToInt((local.z + 0.5f) * size));
            return _model.InBounds(cell);
        }

        public Vector3 CellToWorld(Vector2Int cell)
        {
            float c = 1f / _model.Size;
            return transform.TransformPoint(new Vector3((cell.x + 0.5f) * c - 0.5f, 0f, (cell.y + 0.5f) * c - 0.5f));
        }

        // ---- Rendering ------------------------------------------------------------

        private void LateUpdate() => SubmitDraw();

        /// <summary>
        /// Queues this frame's instanced draws (called from LateUpdate, after all state
        /// changes). Public so tools can render a camera manually and include the grid.
        /// </summary>
        public void SubmitDraw()
        {
            if (_model == null || !isActiveAndEnabled) return;

            if (transform.hasChanged || _lastScale != transform.lossyScale)
            {
                _dirty = true;
                if (_lastScale != transform.lossyScale) _overlay.Refresh();
                _lastScale = transform.lossyScale;
                transform.hasChanged = false;
            }

            if (_dirty)
            {
                _renderer.Rebuild(_model, transform.localToWorldMatrix);
                _dirty = false;
            }

            float extent = Mathf.Max(transform.lossyScale.x, transform.lossyScale.z) * 1.5f;
            _renderer.Draw(new Bounds(transform.position, Vector3.one * extent), gameObject.layer);

            if (_viewer == null || !_viewer.isActiveAndEnabled) _viewer = Camera.main;
            _overlay.Billboard(_viewer);
        }

        private void OnDestroy()
        {
            _renderer?.Dispose();
        }
    }
}
