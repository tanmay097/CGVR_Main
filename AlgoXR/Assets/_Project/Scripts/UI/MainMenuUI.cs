using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlgoXR.UI
{
    /// <summary>Main menu: pick an algorithm, grid size and mode (Desktop / VR / AR).</summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        public struct Entry
        {
            public string id;
            public string name;
            public string description;
            public int phase;
        }

        public event Action<string> AlgorithmSelected;
        public event Action<int> GridSizeChanged;
        public event Action<int> ModeChosen; // 0 Desktop, 1 VR, 2 AR, 3 Camera AR (matches AppMode)
        public event Action QuitClicked;

        private readonly List<(string id, Image image)> _algorithmButtons = new List<(string, Image)>();
        private TextMeshProUGUI _description, _gridLabel, _notice;

        public void Build(Canvas canvas, IReadOnlyList<Entry> entries, string selectedId, int minGrid, int maxGrid, int grid)
        {
            Transform root = canvas.transform;
            RectTransform background = UIFactory.Panel("Background", root, new Color(0.04f, 0.05f, 0.07f, 1f));
            UIFactory.Stretch(background);

            RectTransform column = UIFactory.Empty("Column", background);
            UIFactory.Anchor(column, new Vector2(0.18f, 0.04f), new Vector2(0.82f, 0.96f), Vector2.zero, Vector2.zero);
            UIFactory.VerticalLayout(column, 14f, 0).childAlignment = TextAnchor.UpperCenter;

            TextMeshProUGUI title = UIFactory.Text("Title", column, "AlgoXR", 72f, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            UIFactory.Text("Subtitle", column, "Computer Graphics Algorithms Visualizer — Desktop · VR · AR",
                UITheme.FontSize, TextAlignmentOptions.Center, UITheme.MutedTextColor);

            UIFactory.Text("Pick", column, "1. Choose an algorithm", UITheme.FontSize, TextAlignmentOptions.Left, UITheme.FormulaColor);
            RectTransform grid2 = UIFactory.Empty("Algorithms", column);
            var gridLayout = grid2.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(400f, 60f);
            gridLayout.spacing = new Vector2(14f, 12f);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            gridLayout.childAlignment = TextAnchor.UpperCenter;
            int rows = Mathf.CeilToInt(entries.Count / 3f);
            UIFactory.Size(grid2, -1, rows * 72f);

            foreach (Entry e in entries)
            {
                string id = e.id;
                Button b = UIFactory.Button(e.id, grid2, $"<size=70%>P{e.phase}</size>  {e.name}", () => Select(id, entries));
                _algorithmButtons.Add((id, b.GetComponent<Image>()));
            }

            _description = UIFactory.Text("Description", column, string.Empty, UITheme.FontSize, TextAlignmentOptions.Center, UITheme.MutedTextColor);
            UIFactory.Size(_description, -1, 80f);

            UIFactory.Text("Size", column, "2. Grid size", UITheme.FontSize, TextAlignmentOptions.Left, UITheme.FormulaColor);
            RectTransform sizeRow = UIFactory.Empty("Size Row", column);
            UIFactory.HorizontalLayout(sizeRow, 16f, 0).childAlignment = TextAnchor.MiddleCenter;
            UIFactory.Size(sizeRow, -1, 50f);
            _gridLabel = UIFactory.Text("Grid Label", sizeRow, string.Empty, UITheme.FontSize);
            UIFactory.Size(_gridLabel, 160f);
            UIFactory.Slider("Grid Slider", sizeRow, minGrid, maxGrid, grid, true, v =>
            {
                _gridLabel.text = $"{(int)v} × {(int)v}";
                GridSizeChanged?.Invoke((int)v);
            }, 500f);
            _gridLabel.text = $"{grid} × {grid}";

            UIFactory.Text("Mode", column, "3. Start in a mode", UITheme.FontSize, TextAlignmentOptions.Left, UITheme.FormulaColor);
            RectTransform modeRow = UIFactory.Empty("Mode Row", column);
            UIFactory.HorizontalLayout(modeRow, 14f, 0).childAlignment = TextAnchor.MiddleCenter;
            UIFactory.Size(modeRow, -1, 90f);
            AddModeButton(modeRow, "Desktop\n<size=60%>mouse + keyboard</size>", 0);
            AddModeButton(modeRow, "VR\n<size=60%>headset or XR Device Simulator</size>", 1);
            AddModeButton(modeRow, "AR\n<size=60%>phone, or XR Simulation in Editor</size>", 2);
            AddModeButton(modeRow, "iPhone Camera AR\n<size=60%>Continuity Camera on this Mac</size>", 3);

            _notice = UIFactory.Text("Notice", column, string.Empty, UITheme.FontSize, TextAlignmentOptions.Center, UITheme.FormulaColor);
            UIFactory.Size(_notice, -1, 60f);

            UIFactory.Button("Quit", column, "Quit", () => QuitClicked?.Invoke(), 160f);

            Select(selectedId, entries, notify: false);
        }

        public void ShowNotice(string text) => _notice.text = text ?? string.Empty;

        private void AddModeButton(Transform parent, string label, int mode)
        {
            Button b = UIFactory.Button("Mode " + mode, parent, label, () => ModeChosen?.Invoke(mode), 290f);
            UIFactory.Size(b, 290f, 86f);
            b.GetComponent<Image>().color = UITheme.AccentColor;
            b.GetComponentInChildren<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;
        }

        private void Select(string id, IReadOnlyList<Entry> entries, bool notify = true)
        {
            foreach ((string bid, Image image) in _algorithmButtons)
            {
                image.color = bid == id ? UITheme.AccentColor : UITheme.ButtonColor;
            }
            foreach (Entry e in entries)
            {
                if (e.id == id) _description.text = e.description;
            }
            if (notify) AlgorithmSelected?.Invoke(id);
        }
    }
}
