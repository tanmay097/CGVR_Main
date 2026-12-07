using System.Collections.Generic;
using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// Midpoint circle algorithm with 8-way symmetry.
    ///
    /// Circle function: f(x, y) = x² + y² − r²  (&lt; 0 inside, = 0 on, &gt; 0 outside).
    /// We compute only octant 2 (from (0, r) while x &lt; y, where the slope is between
    /// 0 and −1) and mirror each point into the other 7 octants: (±x, ±y), (±y, ±x).
    ///
    /// At (x_k, y_k) the next pixel is (x_k+1, y_k) or (x_k+1, y_k−1). Evaluate f at
    /// the MIDPOINT between them, (x_k+1, y_k − ½):
    ///     p_k = f(x_k+1, y_k−½) = (x_k+1)² + (y_k−½)² − r²
    ///   p_k &lt; 0 → midpoint inside → the circle is closer to y_k (keep y).
    ///   p_k ≥ 0 → midpoint outside/on → choose y_k − 1.
    /// Incremental updates (difference p_{k+1} − p_k):
    ///     p_{k+1} = p_k + 2x_{k+1} + 1               (if p_k &lt; 0)
    ///     p_{k+1} = p_k + 2x_{k+1} + 1 − 2y_{k+1}    (if p_k ≥ 0)
    /// Start: p_0 = f(1, r − ½) = 5/4 − r, rounded to 1 − r for integer radii.
    /// </summary>
    public sealed class MidpointCircleAlgorithm : IGraphicsAlgorithm
    {
        private static class Line
        {
            public const int Init = 0;
            public const int Initial = 1;
            public const int Plot = 3;
            public const int Negative = 5;
            public const int NonNegative = 6;
            public const int Done = 7;
        }

        private static readonly AlgorithmMetadata s_metadata = new AlgorithmMetadata(
            "Midpoint Circle", 1,
            "Computes one octant of the circle using the sign of the circle function at a " +
            "midpoint, then mirrors every pixel into all 8 octants (colour-coded).",
            "x ← 0;  y ← r",
            "p ← 1 − r                   (≈ 5/4 − r)",
            "while x ≤ y:",
            "    plot the 8 symmetric points (±x, ±y), (±y, ±x)",
            "    x ← x + 1",
            "    if p < 0:  p ← p + 2x + 1",
            "    else:      y ← y − 1;  p ← p + 2x + 1 − 2y",
            "end");

        private static readonly PointRole[] s_inputSpec =
        {
            new PointRole("Centre", "Select the CENTRE of the circle"),
            new PointRole("Radius", "Select a point ON the circle (sets the radius)"),
        };

        public string Id => AlgorithmIds.MidpointCircle;
        public AlgorithmMetadata Metadata => s_metadata;
        public IReadOnlyList<PointRole> InputSpec => s_inputSpec;

        public AlgorithmInput CreateDefaultInput(int width, int height)
        {
            Vector2Int centre = new Vector2Int(width / 2, height / 2);
            int r = Mathf.Max(1, Mathf.Min(width, height) * 2 / 5);
            return AlgorithmInput.FromPoints(width, height, centre, centre + new Vector2Int(r, 0));
        }

        /// <summary>Radius = rounded distance between the two clicked points.</summary>
        public static int RadiusFrom(AlgorithmInput input) =>
            GridMath.Round(Vector2Int.Distance(input.Point(0), input.Point(1)));

        /// <summary>The 8 mirror images of (x, y) with their octant tag (octant 1 = 0°–45°).</summary>
        public static void AddSymmetricPoints(Vector2Int c, int x, int y, List<CellPaint> output)
        {
            output.Add(new CellPaint(c.x + y, c.y + x, CellTag.Octant1));
            output.Add(new CellPaint(c.x + x, c.y + y, CellTag.Octant2));
            output.Add(new CellPaint(c.x - x, c.y + y, CellTag.Octant3));
            output.Add(new CellPaint(c.x - y, c.y + x, CellTag.Octant4));
            output.Add(new CellPaint(c.x - y, c.y - x, CellTag.Octant5));
            output.Add(new CellPaint(c.x - x, c.y - y, CellTag.Octant6));
            output.Add(new CellPaint(c.x + x, c.y - y, CellTag.Octant7));
            output.Add(new CellPaint(c.x + y, c.y - x, CellTag.Octant8));
        }

        public IEnumerable<AlgorithmStep> Run(AlgorithmInput input)
        {
            Vector2Int c = input.Point(0);
            int r = RadiusFrom(input);
            int x = 0;
            int y = r;
            int p = 1 - r;

            var setup = new AlgorithmStep
            {
                pseudocodeLine = Line.Initial,
                message = $"Radius r = {r}. Start at the top of the circle (0, r); only octant 2 is computed.",
                formula = "p0 = 1 − r",
            };
            setup.Var("xc", c.x).Var("yc", c.y).Var("r", r).Var("x", x).Var("y", y).Var("p0", p);
            setup.highlights.Add(c);
            yield return setup;

            int k = 0;
            while (x <= y)
            {
                var step = new AlgorithmStep
                {
                    pseudocodeLine = Line.Plot,
                    message = $"k = {k}: (x, y) = ({x}, {y}) mirrored into 8 octants. " +
                              (x < y ? (p < 0
                                  ? $"p = {p} < 0 → midpoint inside, keep y."
                                  : $"p = {p} ≥ 0 → midpoint outside, y decreases.")
                                  : "x = y: reached the 45° diagonal."),
                    formula = p < 0 ? "p ← p + 2x + 1" : "p ← p + 2x + 1 − 2y",
                };
                AddSymmetricPoints(c, x, y, step.paints);
                step.highlights.Add(new Vector2Int(c.x + x, c.y + y));
                step.Var("k", k).Var("x", x).Var("y", y).Var("p_k", p);
                yield return step;

                x++;
                if (p < 0)
                {
                    p += 2 * x + 1;
                }
                else
                {
                    y--;
                    p += 2 * x + 1 - 2 * y;
                }
                k++;
            }

            var done = new AlgorithmStep
            {
                pseudocodeLine = Line.Done,
                message = $"Done: {k} points computed, {k * 8} plotted thanks to 8-way symmetry.",
            };
            done.Var("computed", k).Var("plotted (with repeats)", k * 8);
            yield return done;
        }
    }
}
