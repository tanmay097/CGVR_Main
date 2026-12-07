using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace AlgoXR.UI
{
    /// <summary>Shows the step's plain-English message, the formula used and the variables.</summary>
    public sealed class ExplanationPanel
    {
        private readonly TextMeshProUGUI _description;
        private readonly TextMeshProUGUI _message;
        private readonly TextMeshProUGUI _formula;
        private readonly TextMeshProUGUI _variables;
        private readonly TextMeshProUGUI _compare;
        private readonly StringBuilder _sb = new StringBuilder(512);

        public RectTransform Root { get; }

        public ExplanationPanel(Transform parent)
        {
            Root = UIFactory.Panel("Explanation Panel", parent, UITheme.PanelColor);
            UIFactory.VerticalLayout(Root, 12f, 18);

            TextMeshProUGUI title = UIFactory.Text("Title", Root, "Explanation", UITheme.TitleFontSize);
            title.fontStyle = FontStyles.Bold;
            _description = UIFactory.Text("Description", Root, string.Empty, UITheme.SmallFontSize, color: UITheme.MutedTextColor);
            _message = UIFactory.Text("Message", Root, string.Empty, UITheme.FontSize);
            _formula = UIFactory.Text("Formula", Root, string.Empty, UITheme.FontSize, color: UITheme.FormulaColor);
            _formula.fontStyle = FontStyles.Italic;
            TextMeshProUGUI varsTitle = UIFactory.Text("Variables Title", Root, "Variables", UITheme.SmallFontSize, color: UITheme.MutedTextColor);
            varsTitle.fontStyle = FontStyles.Bold;
            _variables = UIFactory.Text("Variables", Root, string.Empty, UITheme.SmallFontSize);
            _compare = UIFactory.Text("Compare", Root, string.Empty, UITheme.SmallFontSize, color: UITheme.MutedTextColor);
        }

        public void SetDescription(string description) => _description.text = description;

        public void Show(string message, string formula, IReadOnlyDictionary<string, string> variables)
        {
            _message.text = string.IsNullOrEmpty(message) ? "Press Play or Step to begin." : message;
            _formula.text = string.IsNullOrEmpty(formula) ? string.Empty : "ƒ  " + formula;
            _sb.Clear();
            if (variables != null)
            {
                foreach (KeyValuePair<string, string> kv in variables)
                {
                    _sb.Append("<color=").Append(UITheme.VariableNameHex).Append('>').Append(kv.Key)
                       .Append("</color> = <b>").Append(kv.Value).Append("</b>\n");
                }
            }
            _variables.text = _sb.Length > 0 ? _sb.ToString() : "—";
        }

        public void ShowCompare(string text) => _compare.text = text ?? string.Empty;
    }
}
