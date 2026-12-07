using UnityEngine;

namespace AlgoXR.UI
{
    /// <summary>Shared colours and sizes for all generated UI (one place to restyle).</summary>
    public static class UITheme
    {
        public static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.12f, 0.88f);
        public static readonly Color BarColor = new Color(0.05f, 0.06f, 0.08f, 0.94f);
        public static readonly Color ButtonColor = new Color(0.20f, 0.24f, 0.32f, 1f);
        public static readonly Color AccentColor = new Color(0.25f, 0.60f, 1.00f, 1f);
        public static readonly Color TextColor = new Color(0.93f, 0.95f, 0.98f, 1f);
        public static readonly Color MutedTextColor = new Color(0.65f, 0.70f, 0.78f, 1f);
        public static readonly Color FormulaColor = new Color(1.00f, 0.80f, 0.35f, 1f);
        public static readonly Color DialogShade = new Color(0f, 0f, 0f, 0.6f);

        public const string HighlightMarkHex = "#FFD54A40";
        public const string VariableNameHex = "#8FC1FF";

        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float TopBarHeight = 76f;
        public const float BottomBarHeight = 150f;
        public const float SidePanelWidth = 540f;
        public const float Padding = 12f;
        public const float ButtonHeight = 54f;
        public const float FontSize = 24f;
        public const float SmallFontSize = 20f;
        public const float TitleFontSize = 30f;
    }
}
