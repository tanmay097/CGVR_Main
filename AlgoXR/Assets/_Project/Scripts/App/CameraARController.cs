using System;
using System.Collections.Generic;
using AlgoXR.Core;
using AlgoXR.UI;
using AlgoXR.XR;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AlgoXR.App
{
    /// <summary>
    /// Camera AR mode (macOS): the iPhone's Continuity Camera (or any webcam) is the
    /// live background, and the voxel board is rendered on top so it appears to sit on
    /// the real table. Everything is controlled from the laptop: an "AR Settings" panel
    /// calibrates the virtual camera to the real one and moves / scales / turns the
    /// board; every change is visible immediately in the camera image.
    ///
    /// Why calibration instead of tracking: Continuity Camera sends only video, not
    /// ARKit pose data, so the phone stays still on a stand and we match the virtual
    /// camera to it once (height, tilt, field of view). The same idea as a fixed
    /// "magic window" AR installation. With a static camera the overlay stays locked
    /// to the table for as long as the phone isn't moved.
    ///
    /// Laptop shortcuts: right-drag = move board on the table, Shift + right-drag or
    /// Q / E = rotate, scroll = resize, G = table grid, C = settings panel, F = freeze.
    /// </summary>
    public sealed class CameraARController : MonoBehaviour
    {
        /// <summary>Tests set this so they never overwrite the user's saved calibration.</summary>
        public static bool SuppressPersistence;

        private const float GridSpacing = 0.10f;   // 10 cm squares: a real-world size reference
        private const int GridHalfCount = 8;       // 1.6 m × 1.6 m
        private const float GridLineWidth = 0.002f;
        private static readonly Color GridColor = new Color(0.35f, 0.9f, 1f);
        private static readonly Color GridAxisColor = new Color(1f, 0.8f, 0.3f);

        [SerializeField] private WorkspaceController workspace;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private WebcamBackground background;
        [SerializeField] private Transform board;
        [SerializeField] private Light sceneLight;

        private CameraARSettings _settings;
        private SettingsPanel _panel;
        private TextMeshProUGUI _cameraStatus;
        private readonly Dictionary<string, Slider> _sliders = new Dictionary<string, Slider>();
        private readonly Dictionary<string, Func<float, string>> _formats = new Dictionary<string, Func<float, string>>();
        private Toggle _gridToggle, _baseToggle, _mirrorToggle, _freezeToggle;
        private Transform _grid;
        private bool _dirty;
        private float _saveAt;
        private bool _dragging;
        private Vector3 _dragOffset;
        private float _dragStartYaw, _dragStartMouseX;

        public CameraARSettings Settings => _settings;
        public bool PanelVisible => _panel != null && _panel.Root.gameObject.activeSelf;

        public void Configure(WorkspaceController workspaceController, Camera cam, WebcamBackground webcam, Transform boardRoot, Light light)
        {
            workspace = workspaceController;
            viewCamera = cam;
            background = webcam;
            board = boardRoot;
            sceneLight = light;
        }

        private void Awake()
        {
            _settings = SuppressPersistence ? new CameraARSettings() : CameraARSettings.Load();
            background.PreferredDevice = _settings.preferredDevice;
            background.DeviceChosen += name =>
            {
                _settings.preferredDevice = name;
                MarkDirty();
            };
        }

        private void Start()
        {
            BuildGrid();
            BuildPanel();
            workspace.UI.AddModeButton("AR Settings", TogglePanel, 170f);
            background.StatusChanged += OnCameraStatus;
            OnCameraStatus(background.Status);

            bool firstRun = !CameraARSettings.HasSaved || SuppressPersistence;
            SetPanelVisible(firstRun);
            if (firstRun)
            {
                workspace.UI.SetStatus("Mount the iPhone in landscape, pointing at the table. " +
                                       "Then match Height, Tilt and FOV until the cyan grid lies flat on the table.");
            }
            Apply();
        }

        private void OnDestroy()
        {
            if (background != null) background.StatusChanged -= OnCameraStatus;
            SaveNow();
        }

        private void OnApplicationQuit() => SaveNow();

        // ---- Applying settings ----------------------------------------------------------

        /// <summary>Pushes every setting into the scene. Cheap; called whenever anything changes.</summary>
        public void Apply()
        {
            CameraARSettings s = _settings;
            viewCamera.transform.SetPositionAndRotation(new Vector3(0f, s.cameraHeight, 0f),
                Quaternion.Euler(s.cameraTilt, 0f, s.cameraRoll));
            UpdateFov();

            board.SetPositionAndRotation(new Vector3(s.boardX, s.boardLift, s.boardDistance), Quaternion.Euler(0f, s.boardYaw, 0f));
            board.localScale = Vector3.one * s.boardSize;
            // Move the board's colliders now, not at the next physics step, so a click
            // right after a change (or during a drag) hits where the board is drawn.
            Physics.SyncTransforms();

            if (_grid != null)
            {
                _grid.gameObject.SetActive(s.showTableGrid);
                _grid.position = new Vector3(s.boardX, 0.0005f, s.boardDistance);
            }
            SetBoardBaseVisible(s.showBoardBase);
            background.SetMirror(s.mirrorVideo);
            background.SetBrightness(s.videoBrightness);
            if (sceneLight != null) sceneLight.intensity = s.lightIntensity;
        }

        /// <summary>Replaces all settings (used by Reset and by tests).</summary>
        public void SetSettings(CameraARSettings settings)
        {
            _settings = settings.Clone();
            RefreshPanel();
            Apply();
            MarkDirty();
        }

        private void UpdateFov()
        {
            float screenAspect = viewCamera.pixelHeight > 0 ? (float)viewCamera.pixelWidth / viewCamera.pixelHeight : 16f / 9f;
            viewCamera.fieldOfView = CameraARSettings.VisibleVerticalFov(_settings.verticalFov, background.VideoAspect, screenAspect);
        }

        private void SetBoardBaseVisible(bool visible)
        {
            foreach (Transform grid in board)
            {
                Transform baseTransform = grid.Find("Board Base");
                if (baseTransform != null) baseTransform.gameObject.SetActive(visible);
            }
        }

        // ---- Per-frame: mouse placement, shortcuts, FOV (window can be resized) ---------

        private void Update()
        {
            UpdateFov();
            HandleMouse();
            HandleKeys();
            if (_dirty && Time.unscaledTime >= _saveAt) SaveNow();
        }

        private void LateUpdate()
        {
            // The grids create their "Board Base" in Start / on resize; keep it in sync.
            SetBoardBaseVisible(_settings.showBoardBase);
        }

        private void HandleMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;

            if (mouse.rightButton.wasPressedThisFrame && !overUi && TableHit(mouse, out Vector3 hit))
            {
                _dragging = true;
                _dragOffset = new Vector3(_settings.boardX, 0f, _settings.boardDistance) - hit;
                _dragStartYaw = _settings.boardYaw;
                _dragStartMouseX = mouse.position.ReadValue().x;
            }
            if (mouse.rightButton.wasReleasedThisFrame) _dragging = false;

            if (_dragging)
            {
                if (shift)
                {
                    float dx = mouse.position.ReadValue().x - _dragStartMouseX;
                    _settings.boardYaw = Mathf.Repeat(_dragStartYaw + dx * 0.4f + 180f, 360f) - 180f;
                    Changed("boardYaw");
                }
                else if (TableHit(mouse, out Vector3 point))
                {
                    Vector3 target = point + _dragOffset;
                    _settings.boardX = Mathf.Clamp(target.x, -1f, 1f);
                    _settings.boardDistance = Mathf.Clamp(target.z, 0.1f, 2.5f);
                    Changed("boardX", "boardDistance");
                }
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (!overUi && Mathf.Abs(scroll) > 0.01f)
            {
                _settings.boardSize = Mathf.Clamp(_settings.boardSize * (scroll > 0 ? 1.05f : 1f / 1.05f), 0.05f, 1.5f);
                Changed("boardSize");
            }
        }

        private void HandleKeys()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.qKey.isPressed || k.eKey.isPressed)
            {
                _settings.boardYaw = Mathf.Repeat(_settings.boardYaw + (k.eKey.isPressed ? 60f : -60f) * Time.unscaledDeltaTime + 180f, 360f) - 180f;
                Changed("boardYaw");
            }
            if (k.gKey.wasPressedThisFrame)
            {
                _settings.showTableGrid = !_settings.showTableGrid;
                _gridToggle.SetIsOnWithoutNotify(_settings.showTableGrid);
                Changed();
            }
            if (k.cKey.wasPressedThisFrame) TogglePanel();
            if (k.fKey.wasPressedThisFrame)
            {
                _freezeToggle.SetIsOnWithoutNotify(!background.IsFrozen);
                background.SetFrozen(!background.IsFrozen);
            }
        }

        /// <summary>Ray from the mouse to the table plane y = 0.</summary>
        private bool TableHit(Mouse mouse, out Vector3 point)
        {
            Ray ray = viewCamera.ScreenPointToRay(mouse.position.ReadValue());
            var table = new Plane(Vector3.up, Vector3.zero);
            if (table.Raycast(ray, out float distance) && distance < 20f)
            {
                point = ray.GetPoint(distance);
                return true;
            }
            point = Vector3.zero;
            return false;
        }

        // ---- Table grid (calibration aid) ---------------------------------------------------

        private void BuildGrid()
        {
            _grid = new GameObject("Table Grid").transform;
            _grid.SetParent(transform, false);
            float half = GridHalfCount * GridSpacing;
            for (int i = -GridHalfCount; i <= GridHalfCount; i++)
            {
                float o = i * GridSpacing;
                Color c = i == 0 ? GridAxisColor : GridColor;
                GridLine(new Vector3(o, 0, -half), new Vector3(o, 0, half), c);
                GridLine(new Vector3(-half, 0, o), new Vector3(half, 0, o), c);
            }
        }

        private void GridLine(Vector3 from, Vector3 to, Color color)
        {
            var go = new GameObject("Line");
            go.transform.SetParent(_grid, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.widthMultiplier = GridLineWidth;
            lr.startColor = lr.endColor = color;
            lr.sharedMaterial = workspace.Config.overlayMaterial;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            // Lay the line flat on the table: local (x, y, 0) maps to world (x, 0, y) after a
            // 90° turn about X, and TransformZ alignment makes the ribbon face up.
            lr.alignment = LineAlignment.TransformZ;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            lr.SetPosition(0, new Vector3(from.x, from.z, 0f));
            lr.SetPosition(1, new Vector3(to.x, to.z, 0f));
        }

        // ---- Laptop control panel -----------------------------------------------------------

        private void BuildPanel()
        {
            _panel = new SettingsPanel(workspace.UI.Canvas.transform, "AR Settings");
            UIFactory.Anchor(_panel.Root, Vector2.zero, new Vector2(0, 1),
                new Vector2(UITheme.Padding, UITheme.BottomBarHeight + UITheme.Padding),
                new Vector2(UITheme.Padding + UITheme.SidePanelWidth, -UITheme.TopBarHeight - UITheme.Padding));

            _panel.AddHeading("Camera");
            _cameraStatus = _panel.AddNote(string.Empty, 50f);
            _panel.AddButtons(("Next camera", background.NextDevice), ("Hide panel  (C)", TogglePanel));
            _freezeToggle = _panel.AddToggle("Freeze frame  (F)", false, background.SetFrozen);
            _mirrorToggle = _panel.AddToggle("Mirror video", _settings.mirrorVideo, v => { _settings.mirrorVideo = v; Changed(); });
            AddSlider("videoBrightness", "Video brightness", 0.2f, 1f, v => $"{v * 100f:0}%", () => _settings.videoBrightness, v => _settings.videoBrightness = v);

            _panel.AddHeading("Calibrate: match the real phone");
            AddSlider("cameraHeight", "Height above table", 0.05f, 1.5f, Cm, () => _settings.cameraHeight, v => _settings.cameraHeight = v);
            AddSlider("cameraTilt", "Tilt down", 0f, 89f, Deg, () => _settings.cameraTilt, v => _settings.cameraTilt = v);
            AddSlider("cameraRoll", "Roll", -20f, 20f, Deg, () => _settings.cameraRoll, v => _settings.cameraRoll = v);
            AddSlider("verticalFov", "Field of view", 25f, 100f, Deg, () => _settings.verticalFov, v => _settings.verticalFov = v);

            _panel.AddHeading("Board on the table  (right-drag · scroll · Q/E)");
            AddSlider("boardX", "Left / right", -1f, 1f, Cm, () => _settings.boardX, v => _settings.boardX = v);
            AddSlider("boardDistance", "Distance", 0.1f, 2.5f, Cm, () => _settings.boardDistance, v => _settings.boardDistance = v);
            AddSlider("boardYaw", "Rotation", -180f, 180f, Deg, () => _settings.boardYaw, v => _settings.boardYaw = v);
            AddSlider("boardSize", "Size", 0.05f, 1.5f, Cm, () => _settings.boardSize, v => _settings.boardSize = v);
            AddSlider("boardLift", "Lift", 0f, 0.5f, Cm, () => _settings.boardLift, v => _settings.boardLift = v);

            _panel.AddHeading("Look");
            _gridToggle = _panel.AddToggle("Table grid (10 cm)  (G)", _settings.showTableGrid, v => { _settings.showTableGrid = v; Changed(); });
            _baseToggle = _panel.AddToggle("Board base", _settings.showBoardBase, v => { _settings.showBoardBase = v; Changed(); });
            AddSlider("lightIntensity", "Light", 0f, 3f, v => $"{v:0.00}", () => _settings.lightIntensity, v => _settings.lightIntensity = v);

            _panel.AddButtons(("Reset calibration", () =>
            {
                var fresh = new CameraARSettings { preferredDevice = _settings.preferredDevice };
                SetSettings(fresh);
            }), ("Save now", SaveNow));
            _panel.AddNote("Tip: lay an A4 sheet on the table, set Size to 21 cm and line the board up with the paper. " +
                           "If the grid looks too big or too small at the back, adjust Field of view; if it slopes, adjust Tilt.", 110f);
        }

        private void AddSlider(string key, string label, float min, float max, Func<float, string> format,
                               Func<float> get, Action<float> set)
        {
            _formats[key] = format;
            _sliders[key] = _panel.AddSlider(label, min, max, get(), format, v =>
            {
                set(v);
                Apply();
                MarkDirty();
            });
        }

        private void RefreshPanel()
        {
            if (_panel == null) return;
            CameraARSettings s = _settings;
            var values = new Dictionary<string, float>
            {
                { "videoBrightness", s.videoBrightness }, { "cameraHeight", s.cameraHeight }, { "cameraTilt", s.cameraTilt },
                { "cameraRoll", s.cameraRoll }, { "verticalFov", s.verticalFov }, { "boardX", s.boardX },
                { "boardDistance", s.boardDistance }, { "boardYaw", s.boardYaw }, { "boardSize", s.boardSize },
                { "boardLift", s.boardLift }, { "lightIntensity", s.lightIntensity },
            };
            foreach (KeyValuePair<string, float> kv in values)
            {
                SettingsPanel.SetSlider(_sliders[kv.Key], kv.Value, _formats[kv.Key]);
            }
            _gridToggle.SetIsOnWithoutNotify(s.showTableGrid);
            _baseToggle.SetIsOnWithoutNotify(s.showBoardBase);
            _mirrorToggle.SetIsOnWithoutNotify(s.mirrorVideo);
        }

        /// <summary>A setting changed outside the panel (mouse / keys): refresh those sliders and apply.</summary>
        private void Changed(params string[] keys)
        {
            foreach (string key in keys)
            {
                if (_sliders.TryGetValue(key, out Slider slider))
                {
                    SettingsPanel.SetSlider(slider, (float)typeof(CameraARSettings).GetField(key).GetValue(_settings), _formats[key]);
                }
            }
            Apply();
            MarkDirty();
        }

        public void TogglePanel() => SetPanelVisible(!PanelVisible);

        private void SetPanelVisible(bool visible)
        {
            _panel.Root.gameObject.SetActive(visible);
            // The panel sits where the pseudocode is; show the code again when it closes.
            workspace.UI.Pseudocode.Root.gameObject.SetActive(!visible);
        }

        private void OnCameraStatus(string status)
        {
            if (_cameraStatus != null) _cameraStatus.text = status;
        }

        private void MarkDirty()
        {
            if (!_dirty && workspace != null) workspace.UI.SetStatus(string.Empty); // first-run hint done its job
            if (!_dirty) _saveAt = Time.unscaledTime + 1f; // batch rapid slider changes into one write
            _dirty = true;
        }

        private void SaveNow()
        {
            if (!_dirty || SuppressPersistence || _settings == null) return;
            _settings.Save();
            _dirty = false;
        }

        private static string Cm(float metres) => $"{metres * 100f:0} cm";
        private static string Deg(float degrees) => $"{degrees:0}°";
    }
}
