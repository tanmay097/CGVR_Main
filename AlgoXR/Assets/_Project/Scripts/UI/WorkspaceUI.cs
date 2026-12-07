using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlgoXR.UI
{
    /// <summary>
    /// The in-workspace UI: top bar (algorithm, grid size, options), pseudocode panel
    /// (left), explanation panel (right) and the step-control bar (bottom).
    /// Raises plain C# events; the App layer decides what they do.
    /// </summary>
    public sealed class WorkspaceUI : MonoBehaviour
    {
        // ---- Events -----------------------------------------------------------------
        public event Action MenuClicked, PreviousAlgorithmClicked, NextAlgorithmClicked;
        public event Action PlayPauseClicked, StepForwardClicked, StepBackClicked, ResetClicked;
        public event Action DemoClicked, ClearClicked;
        public event Action<float> SpeedChanged;
        public event Action<int> GridSizeChanged;
        public event Action<bool> CompareToggled, EightConnectedToggled;

        private Canvas _canvas;
        private RectTransform _topBar, _bottomBar, _extraButtons;
        private PseudocodePanel _pseudocode;
        private ExplanationPanel _explanation;
        private TextMeshProUGUI _algorithmName, _gridSizeLabel, _speedLabel, _stepCounter, _prompt, _status, _hint;
        private Button _playButton;
        private Slider _gridSlider, _speedSlider;
        private Toggle _compareToggle, _connectivityToggle;
        private RectTransform _dialog;
        private bool _panelsVisible = true;

        public Canvas Canvas => _canvas;
        public PseudocodePanel Pseudocode => _pseudocode;
        public ExplanationPanel Explanation => _explanation;

        /// <summary>Creates the whole UI under <paramref name="canvas"/>.</summary>
        public void Build(Canvas canvas, int minGrid, int maxGrid, int grid, float minSpeed, float maxSpeed, float speed)
        {
            _canvas = canvas;
            Transform root = canvas.transform;

            // ---- Top bar ----
            _topBar = UIFactory.Panel("Top Bar", root, UITheme.BarColor);
            UIFactory.Anchor(_topBar, new Vector2(0, 1), Vector2.one, new Vector2(0, -UITheme.TopBarHeight), Vector2.zero);
            UIFactory.HorizontalLayout(_topBar, 12f, 10);
            UIFactory.Button("Menu", _topBar, "Menu", () => MenuClicked?.Invoke(), 110f);
            UIFactory.Button("Prev", _topBar, "<", () => PreviousAlgorithmClicked?.Invoke(), 54f);
            _algorithmName = UIFactory.Text("Algorithm", _topBar, "Algorithm", UITheme.TitleFontSize, TextAlignmentOptions.Center);
            _algorithmName.fontStyle = FontStyles.Bold;
            _algorithmName.textWrappingMode = TextWrappingModes.NoWrap;
            _algorithmName.enableAutoSizing = true; // long names like "Cohen–Sutherland Clipping" shrink to fit
            _algorithmName.fontSizeMin = UITheme.SmallFontSize;
            _algorithmName.fontSizeMax = UITheme.TitleFontSize;
            UIFactory.Size(_algorithmName, 380f);
            UIFactory.Button("Next", _topBar, ">", () => NextAlgorithmClicked?.Invoke(), 54f);

            _gridSizeLabel = UIFactory.Text("Grid Label", _topBar, string.Empty, UITheme.SmallFontSize);
            UIFactory.Size(_gridSizeLabel, 130f);
            _gridSlider = UIFactory.Slider("Grid Size", _topBar, minGrid, maxGrid, grid, true, v =>
            {
                UpdateGridLabel((int)v);
            }, 200f);
            // Apply on release only (resizing restarts the run).
            var trigger = _gridSlider.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var entry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp };
            entry.callback.AddListener(_ => GridSizeChanged?.Invoke((int)_gridSlider.value));
            trigger.triggers.Add(entry);
            UpdateGridLabel(grid);

            _connectivityToggle = UIFactory.Toggle("8-connected", _topBar, "8-connected", false,
                v => EightConnectedToggled?.Invoke(v), 190f);
            _compareToggle = UIFactory.Toggle("Compare", _topBar, "Compare", false, v => CompareToggled?.Invoke(v), 160f);
            UIFactory.Button("Panels", _topBar, "Panels", TogglePanels, 120f);

            _extraButtons = UIFactory.Empty("Mode Buttons", _topBar);
            UIFactory.HorizontalLayout(_extraButtons, 8f, 0);

            // ---- Side panels ----
            _pseudocode = new PseudocodePanel(root);
            UIFactory.Anchor(_pseudocode.Root, Vector2.zero, new Vector2(0, 1),
                new Vector2(UITheme.Padding, UITheme.BottomBarHeight + UITheme.Padding),
                new Vector2(UITheme.Padding + UITheme.SidePanelWidth, -UITheme.TopBarHeight - UITheme.Padding));

            _explanation = new ExplanationPanel(root);
            UIFactory.Anchor(_explanation.Root, new Vector2(1, 0), Vector2.one,
                new Vector2(-UITheme.Padding - UITheme.SidePanelWidth, UITheme.BottomBarHeight + UITheme.Padding),
                new Vector2(-UITheme.Padding, -UITheme.TopBarHeight - UITheme.Padding));

            // ---- Bottom bar ----
            _bottomBar = UIFactory.Panel("Bottom Bar", root, UITheme.BarColor);
            UIFactory.Anchor(_bottomBar, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, UITheme.BottomBarHeight));
            UIFactory.VerticalLayout(_bottomBar, 4f, 8);

            _prompt = UIFactory.Text("Prompt", _bottomBar, string.Empty, UITheme.FontSize, TextAlignmentOptions.Center, UITheme.FormulaColor);
            UIFactory.Size(_prompt, -1, 36f);

            RectTransform controls = UIFactory.Empty("Controls", _bottomBar);
            HorizontalLayoutGroup row = UIFactory.HorizontalLayout(controls, 12f, 4);
            row.childAlignment = TextAnchor.MiddleCenter;
            UIFactory.Size(controls, -1, 66f);

            UIFactory.Button("Demo", controls, "Demo input", () => DemoClicked?.Invoke(), 170f);
            UIFactory.Button("Clear", controls, "New input", () => ClearClicked?.Invoke(), 160f);
            UIFactory.Button("Reset", controls, "Reset", () => ResetClicked?.Invoke(), 120f);
            UIFactory.Button("Back", controls, "< Back", () => StepBackClicked?.Invoke(), 120f);
            _playButton = UIFactory.Button("Play", controls, "Play", () => PlayPauseClicked?.Invoke(), 140f);
            _playButton.GetComponent<Image>().color = UITheme.AccentColor;
            UIFactory.Button("Step", controls, "Step >", () => StepForwardClicked?.Invoke(), 120f);

            _speedLabel = UIFactory.Text("Speed Label", controls, string.Empty, UITheme.SmallFontSize);
            UIFactory.Size(_speedLabel, 150f);
            _speedSlider = UIFactory.Slider("Speed", controls, minSpeed, maxSpeed, speed, false, v =>
            {
                UpdateSpeedLabel(v);
                SpeedChanged?.Invoke(v);
            }, 220f);
            UpdateSpeedLabel(speed);

            _stepCounter = UIFactory.Text("Step Counter", controls, string.Empty, UITheme.SmallFontSize, TextAlignmentOptions.Right);
            UIFactory.Size(_stepCounter, 170f);

            // ---- Status (centre top) and hint (centre bottom, above bar) ----
            _status = UIFactory.Text("Status", root, string.Empty, UITheme.FontSize, TextAlignmentOptions.Center, UITheme.FormulaColor);
            UIFactory.Anchor(_status.rectTransform, new Vector2(0.3f, 1), new Vector2(0.7f, 1),
                new Vector2(0, -UITheme.TopBarHeight - 110), new Vector2(0, -UITheme.TopBarHeight - 10));
            _hint = UIFactory.Text("Hint", root, string.Empty, UITheme.SmallFontSize, TextAlignmentOptions.Center, UITheme.MutedTextColor);
            UIFactory.Anchor(_hint.rectTransform, new Vector2(0.3f, 0), new Vector2(0.7f, 0),
                new Vector2(0, UITheme.BottomBarHeight + 6), new Vector2(0, UITheme.BottomBarHeight + 70));
        }

        // ---- Updates from the App layer ------------------------------------------------

        public void SetAlgorithm(string displayName, string description, string[] pseudocode, bool supportsCompare, bool usesConnectivity)
        {
            _algorithmName.text = displayName;
            _pseudocode.SetCode(displayName, pseudocode);
            _explanation.SetDescription(description);
            _compareToggle.gameObject.SetActive(supportsCompare);
            _connectivityToggle.gameObject.SetActive(usesConnectivity);
        }

        public void SetCompare(bool on) => _compareToggle.SetIsOnWithoutNotify(on);
        public void SetEightConnected(bool on) => _connectivityToggle.SetIsOnWithoutNotify(on);

        public void SetPlaying(bool playing) => UIFactory.SetButtonLabel(_playButton, playing ? "Pause" : "Play");

        public void SetStepCounter(int index, int knownTotal)
        {
            string total = knownTotal >= 0 ? knownTotal.ToString() : "?";
            _stepCounter.text = $"Step {index + 1} / {total}";
        }

        public void SetPrompt(string text) => _prompt.text = text ?? string.Empty;
        public void SetStatus(string text) => _status.text = text ?? string.Empty;
        public void SetHint(string text) => _hint.text = text ?? string.Empty;

        public void SetGridSize(int size)
        {
            _gridSlider.SetValueWithoutNotify(size);
            UpdateGridLabel(size);
        }

        /// <summary>Adds a mode-specific button to the top bar (e.g. AR "Re-place").</summary>
        public Button AddModeButton(string label, Action onClick, float width = 150f)
        {
            return UIFactory.Button(label, _extraButtons, label, () => onClick?.Invoke(), width);
        }

        public void TogglePanels()
        {
            _panelsVisible = !_panelsVisible;
            _pseudocode.Root.gameObject.SetActive(_panelsVisible);
            _explanation.Root.gameObject.SetActive(_panelsVisible);
        }

        /// <summary>Modal message with up to two buttons (e.g. "AR not supported").</summary>
        public void ShowDialog(string message, string primaryLabel, Action primary, string secondaryLabel = null, Action secondary = null)
        {
            if (_dialog != null) Destroy(_dialog.gameObject);
            _dialog = UIFactory.Panel("Dialog", _canvas.transform, UITheme.DialogShade);
            UIFactory.Stretch(_dialog);

            RectTransform box = UIFactory.Panel("Box", _dialog, UITheme.PanelColor);
            UIFactory.Anchor(box, new Vector2(0.3f, 0.35f), new Vector2(0.7f, 0.65f), Vector2.zero, Vector2.zero);
            UIFactory.VerticalLayout(box, 16f, 28).childAlignment = TextAnchor.MiddleCenter;
            UIFactory.Text("Message", box, message, UITheme.FontSize, TextAlignmentOptions.Center);

            RectTransform buttons = UIFactory.Empty("Buttons", box);
            UIFactory.HorizontalLayout(buttons, 16f, 0).childAlignment = TextAnchor.MiddleCenter;
            UIFactory.Size(buttons, -1, UITheme.ButtonHeight);
            UIFactory.Button("Primary", buttons, primaryLabel, () => { CloseDialog(); primary?.Invoke(); }, 260f)
                .GetComponent<Image>().color = UITheme.AccentColor;
            if (!string.IsNullOrEmpty(secondaryLabel))
            {
                UIFactory.Button("Secondary", buttons, secondaryLabel, () => { CloseDialog(); secondary?.Invoke(); }, 220f);
            }
        }

        public void CloseDialog()
        {
            if (_dialog != null) Destroy(_dialog.gameObject);
            _dialog = null;
        }

        private void UpdateGridLabel(int size) => _gridSizeLabel.text = $"Grid {size}×{size}";
        private void UpdateSpeedLabel(float v) => _speedLabel.text = $"Speed {v:0.0}/s";
    }
}
