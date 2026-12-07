using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AlgoXR.UI
{
    /// <summary>
    /// Builds uGUI + TextMeshPro widgets in code. Generating the UI keeps one layout
    /// for Desktop (screen overlay), AR (screen overlay on a phone) and VR (world-space
    /// panel) — only the Canvas render mode differs.
    /// </summary>
    public static class UIFactory
    {
        public static Canvas CreateCanvas(string name, Transform parent, bool worldSpace, Camera eventCamera = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            var scaler = go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();

            if (worldSpace)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = eventCamera;
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(UITheme.ReferenceWidth, UITheme.ReferenceHeight);
                scaler.dynamicPixelsPerUnit = 2f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(UITheme.ReferenceWidth, UITheme.ReferenceHeight);
                scaler.matchWidthOrHeight = 0.5f;
            }
            return canvas;
        }

        public static RectTransform Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        public static RectTransform Empty(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Anchors a rect to its parent with pixel insets (left, right, top, bottom).</summary>
        public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        public static HorizontalLayoutGroup HorizontalLayout(RectTransform rt, float spacing = 10f, int padding = 10)
        {
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static VerticalLayoutGroup VerticalLayout(RectTransform rt, float spacing = 8f, int padding = 14)
        {
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static LayoutElement Size(Component c, float preferredWidth = -1, float preferredHeight = -1, float flexibleWidth = -1)
        {
            LayoutElement le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (preferredWidth >= 0) { le.preferredWidth = preferredWidth; le.minWidth = preferredWidth; }
            if (preferredHeight >= 0) { le.preferredHeight = preferredHeight; le.minHeight = preferredHeight; }
            if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
            return le;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size = UITheme.FontSize,
                                           TextAlignmentOptions align = TextAlignmentOptions.Left, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color ?? UITheme.TextColor;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.richText = true;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(string name, Transform parent, string label, UnityAction onClick, float width = 140f)
        {
            RectTransform rt = Panel(name, parent, UITheme.ButtonColor);
            var button = rt.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);

            TextMeshProUGUI text = Text("Label", rt, label, UITheme.FontSize, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, 6, 6, 2, 2);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            Size(rt, width, UITheme.ButtonHeight);
            return button;
        }

        public static void SetButtonLabel(Button button, string label)
        {
            button.GetComponentInChildren<TextMeshProUGUI>().text = label;
        }

        public static Slider Slider(string name, Transform parent, float min, float max, float value, bool wholeNumbers,
                                    Action<float> onChanged, float width = 220f)
        {
            GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.name = name;
            go.transform.SetParent(parent, false);
            var slider = go.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            slider.SetValueWithoutNotify(value);
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));

            // Colour the default (sprite-less) parts.
            foreach (Image img in go.GetComponentsInChildren<Image>())
            {
                img.color = img.name == "Fill" ? UITheme.AccentColor
                          : img.name == "Handle" ? UITheme.TextColor
                          : UITheme.ButtonColor;
            }
            Size(go.GetComponent<RectTransform>(), width, 30f);
            return slider;
        }

        public static Toggle Toggle(string name, Transform parent, string label, bool value, Action<bool> onChanged, float width = 220f)
        {
            // Transparent image so clicking the label also toggles.
            RectTransform row = Panel(name, parent, Color.clear);
            HorizontalLayoutGroup layout = HorizontalLayout(row, 8f, 0);
            layout.childAlignment = TextAnchor.MiddleLeft;
            Size(row, width, UITheme.ButtonHeight);

            RectTransform box = Panel("Box", row, UITheme.ButtonColor);
            Size(box, 34f, 34f);
            RectTransform check = Panel("Check", box, UITheme.AccentColor);
            Stretch(check, 6, 6, 6, 6);

            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.SetIsOnWithoutNotify(value);
            if (onChanged != null) toggle.onValueChanged.AddListener(v => onChanged(v));

            TextMeshProUGUI text = Text("Label", row, label, UITheme.SmallFontSize);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Size(text, -1, -1, 1);
            return toggle;
        }
    }
}
