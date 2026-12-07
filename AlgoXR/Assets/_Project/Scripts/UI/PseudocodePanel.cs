using System.Text;
using TMPro;
using UnityEngine;

namespace AlgoXR.UI
{
    /// <summary>Shows the algorithm's pseudocode and highlights the line being executed.</summary>
    public sealed class PseudocodePanel
    {
        private readonly TextMeshProUGUI _title;
        private readonly TextMeshProUGUI _body;
        private readonly StringBuilder _sb = new StringBuilder(1024);
        private string[] _lines = new string[0];
        private int _highlight = -2;

        public RectTransform Root { get; }

        public PseudocodePanel(Transform parent)
        {
            Root = UIFactory.Panel("Pseudocode Panel", parent, UITheme.PanelColor);
            UIFactory.VerticalLayout(Root, 10f, 18);
            _title = UIFactory.Text("Title", Root, "Pseudocode", UITheme.TitleFontSize);
            _title.fontStyle = FontStyles.Bold;
            _body = UIFactory.Text("Code", Root, string.Empty, UITheme.SmallFontSize);
            _body.lineSpacing = 18f;
        }

        public void SetCode(string algorithmName, string[] lines)
        {
            _title.text = "Pseudocode — " + algorithmName;
            _lines = lines ?? new string[0];
            _highlight = -2;
            Highlight(-1);
        }

        public void Highlight(int line)
        {
            if (line == _highlight) return;
            _highlight = line;
            _sb.Clear();
            for (int i = 0; i < _lines.Length; i++)
            {
                // <noparse> stops TextMeshPro reading "p < 0" as a rich-text tag;
                // non-breaking spaces keep the indentation when lines wrap.
                string text = "<noparse>" + _lines[i].Replace("    ", "    ") + "</noparse>";
                if (i == line)
                {
                    _sb.Append("<mark=").Append(UITheme.HighlightMarkHex).Append("><b>")
                       .Append(i + 1).Append("  ").Append(text).Append("</b></mark>\n");
                }
                else
                {
                    _sb.Append("<color=#7F8899>").Append(i + 1).Append("</color>  ").Append(text).Append('\n');
                }
            }
            _body.text = _sb.ToString();
        }
    }
}
