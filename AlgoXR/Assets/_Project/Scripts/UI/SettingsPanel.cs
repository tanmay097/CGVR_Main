using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlgoXR.UI
{
    /// <summary>
    /// A titled, scrollable column of labelled sliders, toggles and buttons, built in
    /// code like the rest of the UI. Used for the Camera AR calibration controls.
    /// </summary>
    public sealed class SettingsPanel
    {
        private const float RowHeight = 40f;
        private const float LabelWidth = 190f;
        private const float ValueWidth = 90f;

        private readonly RectTransform _content;

        public RectTransform Root { get; }

        public SettingsPanel(Transform parent, string title)
        {
            Root = UIFactory.Panel("Settings Panel", parent, UITheme.PanelColor);

            RectTransform header = UIFactory.Empty("Header", Root);
            UIFactory.Anchor(header, new Vector2(0, 1), Vector2.one, new Vector2(16, -56), new Vector2(-16, -8));
            TextMeshProUGUI t = UIFactory.Text("Title", header, title, UITheme.TitleFontSize);
            t.fontStyle = FontStyles.Bold;
            UIFactory.Stretch(t.rectTransform);

            // Scroll view: viewport (masked) → content (vertical layout, grows with rows).
            RectTransform viewport = UIFactory.Panel("Viewport", Root, new Color(1, 1, 1, 0.003f));
            UIFactory.Anchor(viewport, Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -60));
            viewport.gameObject.AddComponent<RectMask2D>();

            _content = UIFactory.Empty("Content", viewport);
            _content.anchorMin = new Vector2(0, 1);
            _content.anchorMax = Vector2.one;
            _content.pivot = new Vector2(0.5f, 1f);
            _content.offsetMin = _content.offsetMax = Vector2.zero;
            VerticalLayoutGroup layout = UIFactory.VerticalLayout(_content, 6f, 4);
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = Root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = _content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
        }

        public void AddHeading(string text)
        {
            TextMeshProUGUI h = UIFactory.Text("Heading", _content, text, UITheme.SmallFontSize, TextAlignmentOptions.Left, UITheme.FormulaColor);
            UIFactory.Size(h, -1, 34f);
        }

        public TextMeshProUGUI AddNote(string text, float height = 56f)
        {
            TextMeshProUGUI n = UIFactory.Text("Note", _content, text, 18f, TextAlignmentOptions.TopLeft, UITheme.MutedTextColor);
            n.textWrappingMode = TextWrappingModes.Normal;
            UIFactory.Size(n, -1, height);
            return n;
        }

        /// <summary>A "label  [slider]  value" row. <paramref name="format"/> turns the value into text.</summary>
        public Slider AddSlider(string label, float min, float max, float value, Func<float, string> format, Action<float> onChanged)
        {
            RectTransform row = Row(label);
            TextMeshProUGUI valueText = null;
            Slider slider = UIFactory.Slider(label, row, min, max, value, false, v =>
            {
                valueText.text = format(v);
                onChanged(v);
            }, 10f);
            UIFactory.Size(slider, 10f, 30f, 1f);
            valueText = UIFactory.Text("Value", row, format(value), UITheme.SmallFontSize, TextAlignmentOptions.Right);
            UIFactory.Size(valueText, ValueWidth);
            return slider;
        }

        /// <summary>Sets a slider without raising its callback, but refreshes the value text.</summary>
        public static void SetSlider(Slider slider, float value, Func<float, string> format)
        {
            slider.SetValueWithoutNotify(value);
            TextMeshProUGUI valueText = slider.transform.parent.Find("Value")?.GetComponent<TextMeshProUGUI>();
            if (valueText != null) valueText.text = format(value);
        }

        public Toggle AddToggle(string label, bool value, Action<bool> onChanged)
        {
            Toggle toggle = UIFactory.Toggle(label, _content, label, value, onChanged, 300f);
            UIFactory.Size(toggle, -1, RowHeight);
            return toggle;
        }

        /// <summary>A row of up to three buttons.</summary>
        public void AddButtons(params (string label, Action onClick)[] buttons)
        {
            RectTransform row = UIFactory.Empty("Buttons", _content);
            UIFactory.HorizontalLayout(row, 8f, 0).childForceExpandWidth = true;
            UIFactory.Size(row, -1, UITheme.ButtonHeight);
            foreach ((string label, Action onClick) in buttons)
            {
                Action click = onClick;
                Button b = UIFactory.Button(label, row, label, () => click?.Invoke(), 10f);
                UIFactory.Size(b, 10f, UITheme.ButtonHeight, 1f);
                b.GetComponentInChildren<TextMeshProUGUI>().fontSize = 18f;
            }
        }

        private RectTransform Row(string label)
        {
            RectTransform row = UIFactory.Empty(label + " Row", _content);
            HorizontalLayoutGroup layout = UIFactory.HorizontalLayout(row, 8f, 0);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = false;
            layout.childControlWidth = true;
            UIFactory.Size(row, -1, RowHeight);
            TextMeshProUGUI l = UIFactory.Text("Label", row, label, UITheme.SmallFontSize);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.Size(l, LabelWidth);
            return row;
        }
    }
}
