using System.Collections.Generic;
using AlgoXR.Algorithms;
using AlgoXR.Core;
using AlgoXR.Input;
using AlgoXR.Rendering;
using AlgoXR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AlgoXR.App
{
    /// <summary>
    /// Composition root of a mode scene. Connects:
    ///   InputRouter (cell clicks) → input collection → AlgorithmPlayer → GridView(s)
    ///   AlgorithmPlayer events    → WorkspaceUI (pseudocode, explanation, counters)
    ///   WorkspaceUI buttons       → AlgorithmPlayer / algorithm switching.
    /// The same component runs in Desktop, VR and AR; only the rig around it differs.
    /// </summary>
    public sealed class WorkspaceController : MonoBehaviour
    {
        private const float CompareOffset = 0.58f;   // board widths from centre
        private const float TitleHeight = 0.08f;     // board widths above the board
        private const float TitleFontSize = 0.6f;

        [Header("Data")]
        [SerializeField] private AppConfig config;
        [SerializeField] private AlgorithmCatalog catalog;
        [SerializeField] private AppMode mode = AppMode.Desktop;

        [Header("Scene references")]
        [SerializeField] private AlgorithmPlayer player;
        [SerializeField] private InputRouter router;
        [SerializeField] private GridView primaryGrid;
        [SerializeField] private GridView compareGrid;
        [SerializeField] private WorkspaceUI ui;
        [SerializeField] private OrbitCameraController orbitCamera;

        private AlgorithmInfo _info;
        private IGraphicsAlgorithm _algorithm;
        private AlgorithmInput _lastInput;
        private readonly List<List<Vector2Int>> _pending = new List<List<Vector2Int>>();
        private int _roleIndex;
        private int _gridSize;
        private bool _compare;
        private Connectivity _connectivity = Connectivity.Four;
        private TextMeshPro _primaryTitle, _compareTitle;

        public AlgorithmPlayer Player => player;
        public GridView PrimaryGrid => primaryGrid;
        public WorkspaceUI UI => ui;
        public AppConfig Config => config;
        public AppMode Mode => mode;

        public void Configure(AppConfig appConfig, AlgorithmCatalog algorithmCatalog, AppMode appMode, AlgorithmPlayer algorithmPlayer,
                              InputRouter inputRouter, GridView primary, GridView compare, WorkspaceUI workspaceUi,
                              OrbitCameraController orbit)
        {
            config = appConfig;
            catalog = algorithmCatalog;
            mode = appMode;
            player = algorithmPlayer;
            router = inputRouter;
            primaryGrid = primary;
            compareGrid = compare;
            ui = workspaceUi;
            orbitCamera = orbit;
        }

        /// <summary>
        /// Awake builds the UI so other components (e.g. ARModeController) can safely use
        /// it from their own Start — Unity runs every Awake before any Start.
        /// </summary>
        private void Awake()
        {
            _gridSize = AppSession.GridSize > 0 ? AppSession.GridSize : config.defaultGridSize;
            player.SetConfig(config);
            ui.Build(ui.GetComponent<Canvas>(), config.minGridSize, config.maxGridSize, _gridSize,
                config.minStepsPerSecond, config.maxStepsPerSecond, config.defaultStepsPerSecond);
            WireUi();
            ui.SetHint(HintForMode());
        }

        private void Start()
        {
            string id = !string.IsNullOrEmpty(AppSession.AlgorithmId) ? AppSession.AlgorithmId : catalog.algorithms[0].algorithmId;

            primaryGrid.Initialise(config, _gridSize);
            compareGrid.Initialise(config, _gridSize);
            _primaryTitle = CreateTitle(primaryGrid);
            _compareTitle = CreateTitle(compareGrid);

            player.StepChanged += RefreshStepUi;
            player.PlayingChanged += ui.SetPlaying;
            router.OnCellSelected += OnCellSelected;

            SelectAlgorithm(id);
            ApplyLayout();

            if (!string.IsNullOrEmpty(AppSession.PendingNotice))
            {
                ui.ShowDialog(AppSession.PendingNotice, "OK", null);
                AppSession.PendingNotice = null;
            }
        }

        private void OnDestroy()
        {
            if (player != null)
            {
                player.StepChanged -= RefreshStepUi;
                if (ui != null) player.PlayingChanged -= ui.SetPlaying;
            }
            if (router != null) router.OnCellSelected -= OnCellSelected;
        }

        private void WireUi()
        {
            ui.MenuClicked += () => ModeManager.LoadMenu(config);
            ui.PreviousAlgorithmClicked += () => CycleAlgorithm(-1);
            ui.NextAlgorithmClicked += () => CycleAlgorithm(+1);
            ui.PlayPauseClicked += player.TogglePlay;
            ui.StepForwardClicked += () => { player.Pause(); player.StepForward(); };
            ui.StepBackClicked += player.StepBack;
            ui.ResetClicked += player.ResetSteps;
            ui.SpeedChanged += player.SetSpeed;
            ui.DemoClicked += RunDemo;
            ui.ClearClicked += BeginInput;
            ui.GridSizeChanged += OnGridSizeChanged;
            ui.CompareToggled += OnCompareToggled;
            ui.EightConnectedToggled += on =>
            {
                _connectivity = on ? Connectivity.Eight : Connectivity.Four;
                RerunLastInput();
            };
        }

        // ---- Algorithm selection ------------------------------------------------------

        private void SelectAlgorithm(string id)
        {
            AlgorithmInfo info = catalog.Find(id) ?? catalog.algorithms[0];
            _info = info;
            _algorithm = AlgorithmRegistry.Create(info.algorithmId);
            AppSession.AlgorithmId = info.algorithmId;

            if (!info.supportsCompare && _compare)
            {
                _compare = false;
                ApplyLayout();
            }
            ui.SetAlgorithm(info.displayName, info.description, info.pseudocode, info.supportsCompare, info.usesConnectivity);
            ui.SetCompare(_compare);
            RunDemo();
        }

        private void CycleAlgorithm(int direction)
        {
            int count = catalog.algorithms.Count;
            int index = catalog.IndexOf(_info.algorithmId);
            SelectAlgorithm(catalog.algorithms[((index + direction) % count + count) % count].algorithmId);
        }

        // ---- Running ------------------------------------------------------------------

        private void RunDemo() => StartRun(_algorithm.CreateDefaultInput(_gridSize, _gridSize));

        private void RerunLastInput()
        {
            if (_lastInput != null) StartRun(_lastInput);
            else RunDemo();
        }

        private void StartRun(AlgorithmInput input)
        {
            input.connectivity = _connectivity;
            _lastInput = input;
            _pending.Clear();
            _roleIndex = -1;

            player.Clear();
            primaryGrid.SetSelection(new Vector2Int[0]);
            player.AddLane(_algorithm, input, primaryGrid);
            _primaryTitle.text = _info.displayName;

            if (_compare && !string.IsNullOrEmpty(_info.compareWithId))
            {
                IGraphicsAlgorithm other = AlgorithmRegistry.Create(_info.compareWithId);
                AlgorithmInfo otherInfo = catalog.Find(_info.compareWithId);
                player.AddLane(other, input, compareGrid);
                _compareTitle.text = otherInfo != null ? otherInfo.displayName : other.Metadata.displayName;
            }

            ui.SetPrompt("Press Play or Step >   ·   click the grid to enter your own input");
            RefreshStepUi();
        }

        // ---- Input collection ---------------------------------------------------------

        private void BeginInput()
        {
            player.Clear();
            _pending.Clear();
            _roleIndex = 0;
            _lastInput = null;
            primaryGrid.SetSelection(new Vector2Int[0]);
            primaryGrid.SetPreviewLines(null);
            UpdatePrompt();
            RefreshStepUi();
        }

        private void OnCellSelected(GridView grid, Vector2Int cell)
        {
            if (_roleIndex < 0)
            {
                BeginInput(); // first click after a run starts a fresh input
            }

            IReadOnlyList<PointRole> roles = _algorithm.InputSpec;
            while (_pending.Count <= _roleIndex) _pending.Add(new List<Vector2Int>());
            PointRole role = roles[_roleIndex];
            List<Vector2Int> group = _pending[_roleIndex];

            bool closes = role.closesPolygon && group.Count >= role.minCount && cell == group[0];
            if (!closes)
            {
                group.Add(cell);
            }
            if (closes || group.Count >= role.maxCount)
            {
                _roleIndex++;
            }

            ShowPendingSelection();

            if (_roleIndex >= roles.Count)
            {
                var input = new AlgorithmInput(_gridSize, _gridSize);
                foreach (List<Vector2Int> g in _pending) input.groups.Add(new List<Vector2Int>(g));
                StartRun(input);
                player.Play();
            }
            else
            {
                UpdatePrompt();
            }
        }

        private void ShowPendingSelection()
        {
            var cells = new List<Vector2Int>();
            var lines = new List<OverlayLine>();
            foreach (List<Vector2Int> g in _pending)
            {
                cells.AddRange(g);
                for (int i = 1; i < g.Count; i++)
                {
                    lines.Add(new OverlayLine(g[i - 1], g[i], CellTag.Selected));
                }
            }
            primaryGrid.SetSelection(cells);
            primaryGrid.SetPreviewLines(lines);
        }

        private void UpdatePrompt()
        {
            IReadOnlyList<PointRole> roles = _algorithm.InputSpec;
            if (_roleIndex < 0 || _roleIndex >= roles.Count) return;
            PointRole role = roles[_roleIndex];
            int have = _pending.Count > _roleIndex ? _pending[_roleIndex].Count : 0;
            string count = role.maxCount > 1 ? $"  ({have}/{role.maxCount})" : string.Empty;
            ui.SetPrompt($"Input {_roleIndex + 1}/{roles.Count}: {role.prompt}{count}");
        }

        // ---- Options --------------------------------------------------------------------

        private void OnGridSizeChanged(int size)
        {
            size = Mathf.Clamp(size, config.minGridSize, config.maxGridSize);
            if (size == _gridSize) return;
            _gridSize = size;
            AppSession.GridSize = size;
            player.Clear();
            primaryGrid.Resize(size);
            compareGrid.Resize(size);
            _lastInput = null;
            RunDemo();
        }

        private void OnCompareToggled(bool on)
        {
            _compare = on && _info.supportsCompare;
            ApplyLayout();
            RerunLastInput();
        }

        /// <summary>Places one board in the centre, or two side by side in compare mode.</summary>
        private void ApplyLayout()
        {
            compareGrid.gameObject.SetActive(_compare);
            primaryGrid.transform.localPosition = new Vector3(_compare ? -CompareOffset : 0f, 0f, 0f);
            compareGrid.transform.localPosition = new Vector3(CompareOffset, 0f, 0f);
            _primaryTitle.gameObject.SetActive(_compare);

            if (orbitCamera != null)
            {
                Transform workspace = primaryGrid.transform.parent;
                float size = workspace != null ? workspace.lossyScale.x : config.desktopBoardSize;
                orbitCamera.Frame(workspace != null ? workspace.position : Vector3.zero, size * (_compare ? 2.3f : 1.3f));
            }
        }

        private TextMeshPro CreateTitle(GridView grid)
        {
            var go = new GameObject("Title");
            go.transform.SetParent(grid.transform, false);
            go.transform.localPosition = new Vector3(0f, TitleHeight, 0.56f);
            go.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            var t = go.AddComponent<TextMeshPro>();
            t.alignment = TextAlignmentOptions.Center;
            t.fontSize = TitleFontSize;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(1f, 0.1f);
            t.fontStyle = FontStyles.Bold;
            return t;
        }

        // ---- UI refresh -----------------------------------------------------------------

        private void RefreshStepUi()
        {
            AlgorithmStep step = player.CurrentStep();
            ui.Pseudocode.Highlight(step?.pseudocodeLine ?? -1);
            ui.Explanation.Show(step?.message, step?.formula, step?.variables);
            ui.SetStepCounter(player.CurrentIndex(), player.KnownTotal());

            if (player.LaneCount > 1)
            {
                AlgorithmStep other = player.CurrentStep(1);
                string name = _compareTitle.text;
                ui.Explanation.ShowCompare(other == null ? $"{name}: waiting…"
                    : $"<b>{name}</b> (right board): {other.message}");
            }
            else
            {
                ui.Explanation.ShowCompare(null);
            }
        }

        private string HintForMode()
        {
            switch (mode)
            {
                case AppMode.VR:
                    return "Point a controller ray at the board and pull the trigger (or grip) to pick cells. " +
                           "Simulator: left-click = trigger, G = grip, hold right mouse to look, WASD to move, T / Y to swap hands.";
                case AppMode.AR:
                    return "Tap a detected surface to place the board · tap cells to pick · pinch to scale";
                case AppMode.CameraAR:
                    return "Left-click: pick cells · Right-drag: move board · Shift+right-drag / Q E: rotate · Scroll: size · " +
                           "C: AR settings · G: grid · F: freeze · Space: play · ← →: step";
                default:
                    return "Left-click: pick cells · Right-drag / Alt+drag: orbit · Scroll: zoom · " +
                           "Space: play · ← →: step · R: reset · F: re-frame";
            }
        }

        // ---- Desktop keyboard shortcuts --------------------------------------------------

        private void Update()
        {
            // Not in VR: the XR Device Simulator uses the keyboard for the headset/controllers.
            Keyboard k = Keyboard.current;
            if (k == null || mode == AppMode.VR) return;
            if (k.spaceKey.wasPressedThisFrame) player.TogglePlay();
            if (k.rightArrowKey.wasPressedThisFrame) { player.Pause(); player.StepForward(); }
            if (k.leftArrowKey.wasPressedThisFrame) player.StepBack();
            if (k.rKey.wasPressedThisFrame) player.ResetSteps();
            if (k.dKey.wasPressedThisFrame && mode == AppMode.Desktop) RunDemo();
        }
    }
}
