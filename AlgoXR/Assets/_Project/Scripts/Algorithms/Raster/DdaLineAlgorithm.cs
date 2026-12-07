using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// DDA (Digital Differential Analyzer) line drawing.
    ///
    /// Maths: a line from (x0,y0) to (x1,y1) has slope m = Δy/Δx. Instead of computing
    /// y = mx + c for every x (a multiply per pixel), DDA uses the *differential* form:
    ///     x_{k+1} = x_k + Δx/steps,   y_{k+1} = y_k + Δy/steps,
    /// where steps = max(|Δx|, |Δy|). Choosing the larger delta guarantees that one of
    /// the increments is exactly ±1, so we never skip a pixel along the faster-moving
    /// axis (no gaps, for any slope). Each pixel is plotted at (round(x), round(y)).
    ///
    /// Cost: one floating-point add per axis per pixel + a round(). Drawbacks: floating
    /// point is slower than integers and round-off error accumulates on long lines —
    /// exactly the problem Bresenham's algorithm solves.
    /// </summary>
    public sealed class DdaLineAlgorithm : IGraphicsAlgorithm
    {
        private static class Line
        {
            public const int Steps = 1;
            public const int Increments = 2;
            public const int Plot = 5;
            public const int Done = 7;
        }

        private static readonly AlgorithmMetadata s_metadata = new AlgorithmMetadata(
            "DDA Line", 1,
            "Digital Differential Analyzer: steps along the faster-changing axis in unit " +
            "increments and adds the slope to the other axis, rounding to the nearest pixel.",
            "dx ← x1 − x0;  dy ← y1 − y0",
            "steps ← max(|dx|, |dy|)",
            "xInc ← dx / steps;  yInc ← dy / steps",
            "x ← x0;  y ← y0",
            "for k ← 0 to steps:",
            "    plot(round(x), round(y))",
            "    x ← x + xInc;  y ← y + yInc",
            "end");

        private static readonly PointRole[] s_inputSpec =
        {
            new PointRole("Start", "Select the START point of the line"),
            new PointRole("End", "Select the END point of the line"),
        };

        public string Id => AlgorithmIds.Dda;
        public AlgorithmMetadata Metadata => s_metadata;
        public IReadOnlyList<PointRole> InputSpec => s_inputSpec;

        public AlgorithmInput CreateDefaultInput(int width, int height) =>
            AlgorithmInput.FromPoints(width, height,
                GridMath.FromDesign(2, 3, width, height), GridMath.FromDesign(17, 12, width, height));

        public IEnumerable<AlgorithmStep> Run(AlgorithmInput input)
        {
            Vector2Int p0 = input.Point(0);
            Vector2Int p1 = input.Point(1);

            int dx = p1.x - p0.x;
            int dy = p1.y - p0.y;
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));

            var setup = new AlgorithmStep
            {
                pseudocodeLine = Line.Steps,
                message = steps == 0
                    ? "Start and end are the same pixel, so there is just one pixel to plot."
                    : (Math.Abs(dx) >= Math.Abs(dy)
                        ? "|dx| ≥ |dy|: x is the driving axis, so x moves exactly 1 per step."
                        : "|dy| > |dx|: y is the driving axis, so y moves exactly 1 per step."),
                formula = "steps = max(|dx|, |dy|)",
                lines = new List<OverlayLine> { new OverlayLine(p0, p1, CellTag.Candidate) },
            };
            setup.Var("dx", dx).Var("dy", dy).Var("steps", steps);
            setup.highlights.Add(p0);
            setup.highlights.Add(p1);
            yield return setup;

            // Doubles keep accumulated round-off tiny on 50-cell lines.
            double xInc = steps == 0 ? 0 : (double)dx / steps;
            double yInc = steps == 0 ? 0 : (double)dy / steps;
            double x = p0.x;
            double y = p0.y;

            var increments = new AlgorithmStep
            {
                pseudocodeLine = Line.Increments,
                message = "Each step adds a constant increment to x and y (no multiplication per pixel).",
                formula = "xInc = dx / steps,  yInc = dy / steps",
            };
            increments.Var("xInc", xInc).Var("yInc", yInc).Var("x", x).Var("y", y);
            yield return increments;

            for (int k = 0; k <= steps; k++)
            {
                var pixel = new Vector2Int(GridMath.Round(x), GridMath.Round(y));
                var step = new AlgorithmStep
                {
                    pseudocodeLine = Line.Plot,
                    message = $"k = {k}: x = {x:0.###}, y = {y:0.###} → round to pixel ({pixel.x}, {pixel.y}).",
                    formula = "plot(round(x), round(y))",
                };
                step.pixelsOn.Add(pixel);
                step.highlights.Add(pixel);
                step.Var("k", k).Var("x", x).Var("y", y).Var("round(x)", pixel.x).Var("round(y)", pixel.y)
                    .Var("xInc", xInc).Var("yInc", yInc);
                yield return step;

                x += xInc;
                y += yInc;
            }

            var done = new AlgorithmStep
            {
                pseudocodeLine = Line.Done,
                message = $"Done: {steps + 1} pixels plotted using floating-point additions.",
            };
            done.Var("pixels", steps + 1);
            yield return done;
        }
    }
}
