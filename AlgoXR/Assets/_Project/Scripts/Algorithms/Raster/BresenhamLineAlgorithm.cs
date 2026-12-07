using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// Bresenham's line algorithm — integer-only line rasterisation.
    ///
    /// Derivation (case 0 ≤ m ≤ 1, x is the driving axis):
    ///   At column x_k we plotted y_k. The next pixel is either (x_k+1, y_k) or
    ///   (x_k+1, y_k+1). The true line is y = m(x_k+1) + c. Distances to the two
    ///   candidate pixels:
    ///       d1 = y − y_k = m(x_k+1) + c − y_k
    ///       d2 = (y_k+1) − y = y_k + 1 − m(x_k+1) − c
    ///   d1 − d2 = 2m(x_k+1) − 2y_k + 2c − 1.
    ///   Multiply by Δx (> 0, so the sign is unchanged) and use m = Δy/Δx to remove
    ///   the fraction — this is the DECISION PARAMETER:
    ///       p_k = Δx(d1 − d2) = 2Δy·x_k − 2Δx·y_k + const
    ///   If p_k &lt; 0 the line is closer to y_k (keep y); otherwise step y.
    ///   Subtracting p_k from p_{k+1} gives the incremental update:
    ///       p_{k+1} = p_k + 2Δy                (if p_k &lt; 0)
    ///       p_{k+1} = p_k + 2Δy − 2Δx          (if p_k ≥ 0)
    ///   and substituting the start point gives p_0 = 2Δy − Δx.
    ///
    /// Generalisation: work with |Δx|, |Δy| and step signs sx, sy (handles all 8
    /// octants); if |Δy| &gt; |Δx| swap the roles of x and y (y becomes the driving axis).
    /// Only integer additions and comparisons — no floating point, no rounding drift.
    /// </summary>
    public sealed class BresenhamLineAlgorithm : IGraphicsAlgorithm
    {
        private static class Line
        {
            public const int Deltas = 0;
            public const int Initial = 2;
            public const int Plot = 4;
            public const int Negative = 5;
            public const int NonNegative = 7;
            public const int Done = 9;
        }

        private static readonly AlgorithmMetadata s_metadata = new AlgorithmMetadata(
            "Bresenham Line", 1,
            "Integer-only line drawing: a decision parameter p_k tells us whether the next " +
            "pixel stays on the same row or steps diagonally.",
            "dx ← |x1 − x0|;  dy ← |y1 − y0|;  sx, sy ← sign of the steps",
            "(if dy > dx, swap roles: y becomes the driving axis)",
            "p ← 2·dy − dx",
            "repeat dx + 1 times:",
            "    plot(x, y)",
            "    if p < 0:",
            "        p ← p + 2·dy                     (stay on row)",
            "    else:  y ← y + sy;  p ← p + 2·dy − 2·dx  (step diagonally)",
            "    x ← x + sx",
            "end");

        private static readonly PointRole[] s_inputSpec =
        {
            new PointRole("Start", "Select the START point of the line"),
            new PointRole("End", "Select the END point of the line"),
        };

        public string Id => AlgorithmIds.Bresenham;
        public AlgorithmMetadata Metadata => s_metadata;
        public IReadOnlyList<PointRole> InputSpec => s_inputSpec;

        public AlgorithmInput CreateDefaultInput(int width, int height) =>
            AlgorithmInput.FromPoints(width, height,
                GridMath.FromDesign(2, 3, width, height), GridMath.FromDesign(17, 12, width, height));

        /// <summary>Plain rasterisation (no steps) — reused by fill and clipping algorithms.</summary>
        public static List<Vector2Int> Rasterize(Vector2Int p0, Vector2Int p1)
        {
            var result = new List<Vector2Int>();
            foreach (AlgorithmStep step in Trace(p0, p1, emitSteps: false))
            {
                result.AddRange(step.pixelsOn);
            }
            return result;
        }

        public IEnumerable<AlgorithmStep> Run(AlgorithmInput input) =>
            Trace(input.Point(0), input.Point(1), emitSteps: true);

        private static IEnumerable<AlgorithmStep> Trace(Vector2Int p0, Vector2Int p1, bool emitSteps)
        {
            int dx = Math.Abs(p1.x - p0.x);
            int dy = Math.Abs(p1.y - p0.y);
            int sx = p1.x >= p0.x ? 1 : -1;
            int sy = p1.y >= p0.y ? 1 : -1;
            bool steep = dy > dx;

            // Work in (u = driving axis, v = other axis) so one loop covers all octants.
            int du = steep ? dy : dx;
            int dv = steep ? dx : dy;
            int twoDv = 2 * dv;
            int twoDvMinusTwoDu = 2 * dv - 2 * du;
            int p = 2 * dv - du;
            int x = p0.x;
            int y = p0.y;

            if (emitSteps)
            {
                var setup = new AlgorithmStep
                {
                    pseudocodeLine = Line.Initial,
                    message = steep
                        ? "Steep line (dy > dx): y is the driving axis, roles of x and y are swapped."
                        : "Shallow line (dx ≥ dy): x is the driving axis.",
                    formula = steep ? "p0 = 2·dx − dy" : "p0 = 2·dy − dx",
                    lines = new List<OverlayLine> { new OverlayLine(p0, p1, CellTag.Candidate) },
                };
                setup.Var("dx", dx).Var("dy", dy).Var("sx", sx).Var("sy", sy)
                    .Var("2·dy", steep ? 2 * dx : twoDv).Var("2·dy − 2·dx", twoDvMinusTwoDu).Var("p0", p);
                setup.highlights.Add(p0);
                setup.highlights.Add(p1);
                yield return setup;
            }

            for (int k = 0; k <= du; k++)
            {
                var pixel = new Vector2Int(x, y);
                int pk = p;
                bool stepMinor = pk >= 0;

                if (emitSteps)
                {
                    var step = new AlgorithmStep
                    {
                        pseudocodeLine = k == du ? Line.Plot : (stepMinor ? Line.NonNegative : Line.Negative),
                        message = k == du
                            ? $"k = {k}: plot ({x}, {y}) — the end point."
                            : stepMinor
                                ? $"k = {k}: plot ({x}, {y}). p = {pk} ≥ 0 → next pixel steps diagonally."
                                : $"k = {k}: plot ({x}, {y}). p = {pk} < 0 → next pixel stays on the same {(steep ? "column" : "row")}.",
                        formula = k == du ? "plot(x, y)" : (stepMinor ? "p ← p + 2·dy − 2·dx" : "p ← p + 2·dy"),
                    };
                    step.pixelsOn.Add(pixel);
                    step.highlights.Add(pixel);
                    step.Var("k", k).Var("x", x).Var("y", y).Var("p_k", pk);
                    if (k < du)
                    {
                        step.Var("p_k+1", stepMinor ? pk + twoDvMinusTwoDu : pk + twoDv);
                    }
                    yield return step;
                }
                else
                {
                    var raw = new AlgorithmStep();
                    raw.pixelsOn.Add(pixel);
                    yield return raw;
                }

                // Advance: the driving axis always moves; the other only when p ≥ 0.
                if (stepMinor)
                {
                    if (steep) x += sx; else y += sy;
                    p += twoDvMinusTwoDu;
                }
                else
                {
                    p += twoDv;
                }
                if (steep) y += sy; else x += sx;
            }

            if (emitSteps)
            {
                var done = new AlgorithmStep
                {
                    pseudocodeLine = Line.Done,
                    message = $"Done: {du + 1} pixels using only integer additions and sign tests.",
                };
                done.Var("pixels", du + 1);
                yield return done;
            }
        }
    }
}
