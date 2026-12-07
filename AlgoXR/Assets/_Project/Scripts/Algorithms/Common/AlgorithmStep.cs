using System.Collections.Generic;
using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// One snapshot of an algorithm's progress. Algorithms <c>yield return</c> these;
    /// the player caches them so the user can step forwards AND backwards.
    ///
    /// Persistent vs transient data:
    ///  - pixelsOn / paints / pixelsOff are DELTAS that stay applied in later steps
    ///    (the picture at step k = all deltas from step 0..k). Deltas keep memory small:
    ///    a 50×50 flood fill would otherwise store ~2500 full grids.
    ///  - highlights / marks / lines / labels are TRANSIENT: shown only while this
    ///    step is the current one (lines/labels: null means "keep the previous ones").
    /// </summary>
    public sealed class AlgorithmStep
    {
        // ---- Fields required by the project spec ---------------------------------
        /// <summary>Cells switched ON in this step (drawn as <see cref="CellTag.On"/>).</summary>
        public readonly List<Vector2Int> pixelsOn = new List<Vector2Int>();
        /// <summary>Cells to emphasise in this step only (e.g. the current pixel).</summary>
        public readonly List<Vector2Int> highlights = new List<Vector2Int>();
        /// <summary>Variable name → value, shown in the explanation panel.</summary>
        public readonly Dictionary<string, string> variables = new Dictionary<string, string>();
        /// <summary>Zero-based index into the algorithm's pseudocode lines.</summary>
        public int pseudocodeLine = -1;
        /// <summary>One-line plain-English explanation of this step.</summary>
        public string message = string.Empty;

        // ---- Extensions -----------------------------------------------------------
        /// <summary>The formula applied in this step (shown under the message).</summary>
        public string formula = string.Empty;
        /// <summary>Persistent cells with an explicit role (octant colours, boundary, fill…).</summary>
        public readonly List<CellPaint> paints = new List<CellPaint>();
        /// <summary>Persistent cells cleared back to Off.</summary>
        public readonly List<Vector2Int> pixelsOff = new List<Vector2Int>();
        /// <summary>Transient cells with an explicit role (e.g. the fill stack contents).</summary>
        public readonly List<CellPaint> marks = new List<CellPaint>();
        /// <summary>Continuous overlay lines; null = keep the previous step's lines.</summary>
        public List<OverlayLine> lines;
        /// <summary>Floating labels; null = keep the previous step's labels.</summary>
        public List<OverlayLabel> labels;

        /// <summary>Fluent helper: <c>step.Var("x", x).Var("y", y)</c>.</summary>
        public AlgorithmStep Var(string name, object value)
        {
            variables[name] = value is float f ? f.ToString("0.###") :
                              value is double d ? d.ToString("0.###") :
                              value?.ToString() ?? "-";
            return this;
        }
    }
}
