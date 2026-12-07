using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// Cohen–Sutherland line clipping against an axis-aligned window.
    ///
    /// Every endpoint gets a 4-bit REGION CODE (outcode), bit order T B R L:
    ///     1000 = above (y > ymax), 0100 = below (y &lt; ymin),
    ///     0010 = right (x > xmax), 0001 = left  (x &lt; xmin).
    ///  - code0 | code1 == 0000  → both inside: TRIVIALLY ACCEPT.
    ///  - code0 &amp; code1 != 0000 → both share an outside half-plane: TRIVIALLY REJECT.
    ///  - otherwise pick an endpoint that is outside, intersect the line with the
    ///    window edge given by one of its set bits, replace the endpoint, recompute
    ///    its code and repeat. Intersections use the parametric line:
    ///      with y = yEdge:  x = x0 + (x1 − x0)·(yEdge − y0)/(y1 − y0)
    ///      with x = xEdge:  y = y0 + (y1 − y0)·(xEdge − x0)/(x1 − x0)
    /// The bit tests make the common cases (fully in / fully out) very cheap.
    /// </summary>
    public sealed class CohenSutherlandAlgorithm : IGraphicsAlgorithm
    {
        public const int Inside = 0;   // 0000
        public const int Left = 1;     // 0001
        public const int Right = 2;    // 0010
        public const int Bottom = 4;   // 0100
        public const int Top = 8;      // 1000

        private const int MaxIterations = 8; // each iteration clears ≥1 bit; 4 bits × 2 ends

        private static class Line
        {
            public const int Codes = 0;
            public const int Loop = 1;
            public const int Accept = 2;
            public const int Reject = 3;
            public const int Pick = 4;
            public const int Intersect = 5;
            public const int Replace = 6;
        }

        private static readonly AlgorithmMetadata s_metadata = new AlgorithmMetadata(
            "Cohen–Sutherland Clipping", 2,
            "Clips a line to a rectangular window using 4-bit region codes so most lines " +
            "are accepted or rejected with a single bitwise test.",
            "code0 ← outcode(P0);  code1 ← outcode(P1)",
            "loop:",
            "    if (code0 OR code1) = 0000:  accept, draw P0–P1, stop",
            "    if (code0 AND code1) ≠ 0000: reject, stop",
            "    pick an endpoint P with code ≠ 0000",
            "    intersect the line with the edge of P's first set bit (T, B, R, L)",
            "    replace P by the intersection;  recompute its code");

        private static readonly PointRole[] s_inputSpec =
        {
            new PointRole("Window corner A", "Click one CORNER of the clipping window"),
            new PointRole("Window corner B", "Click the OPPOSITE corner of the clipping window"),
            new PointRole("Line start", "Click the START of the line to clip"),
            new PointRole("Line end", "Click the END of the line to clip"),
        };

        public string Id => AlgorithmIds.CohenSutherland;
        public AlgorithmMetadata Metadata => s_metadata;
        public IReadOnlyList<PointRole> InputSpec => s_inputSpec;

        public AlgorithmInput CreateDefaultInput(int width, int height) =>
            AlgorithmInput.FromPoints(width, height,
                GridMath.FromDesign(5, 5, width, height), GridMath.FromDesign(14, 13, width, height),
                GridMath.FromDesign(1, 3, width, height), GridMath.FromDesign(18, 16, width, height));

        /// <summary>Computes the 4-bit region code of point p for the given window.</summary>
        public static int Outcode(Vector2 p, float xMin, float yMin, float xMax, float yMax)
        {
            int code = Inside;
            if (p.x < xMin) code |= Left;
            else if (p.x > xMax) code |= Right;
            if (p.y < yMin) code |= Bottom;
            else if (p.y > yMax) code |= Top;
            return code;
        }

        public static string CodeToString(int code) => Convert.ToString(code, 2).PadLeft(4, '0');

        public IEnumerable<AlgorithmStep> Run(AlgorithmInput input)
        {
            Vector2Int a = input.Point(0);
            Vector2Int b = input.Point(1);
            float xMin = Math.Min(a.x, b.x), xMax = Math.Max(a.x, b.x);
            float yMin = Math.Min(a.y, b.y), yMax = Math.Max(a.y, b.y);
            Vector2Int start = input.Point(2);
            Vector2Int end = input.Point(3);
            Vector2 p0 = start;
            Vector2 p1 = end;

            List<OverlayLine> WindowLines() => new List<OverlayLine>
            {
                new OverlayLine(new Vector2(xMin, yMin), new Vector2(xMax, yMin), CellTag.Window),
                new OverlayLine(new Vector2(xMax, yMin), new Vector2(xMax, yMax), CellTag.Window),
                new OverlayLine(new Vector2(xMax, yMax), new Vector2(xMin, yMax), CellTag.Window),
                new OverlayLine(new Vector2(xMin, yMax), new Vector2(xMin, yMin), CellTag.Window),
            };

            List<OverlayLine> LinesWith(Vector2 q0, Vector2 q1, CellTag tag)
            {
                List<OverlayLine> lines = WindowLines();
                lines.Add(new OverlayLine(start, end, CellTag.Candidate));
                lines.Add(new OverlayLine(q0, q1, tag));
                return lines;
            }

            int code0 = Outcode(p0, xMin, yMin, xMax, yMax);
            int code1 = Outcode(p1, xMin, yMin, xMax, yMax);

            List<OverlayLabel> Labels() => new List<OverlayLabel>
            {
                new OverlayLabel(p0, "P0 " + CodeToString(code0), code0 == Inside ? CellTag.Accepted : CellTag.Rejected),
                new OverlayLabel(p1, "P1 " + CodeToString(code1), code1 == Inside ? CellTag.Accepted : CellTag.Rejected),
            };

            // Step 0: draw the window cells and the original line pixels.
            var setup = new AlgorithmStep
            {
                pseudocodeLine = Line.Codes,
                message = "Each endpoint gets a 4-bit region code TBRL (Top, Bottom, Right, Left).",
                formula = "bit set iff point lies outside that window edge",
                lines = LinesWith(p0, p1, CellTag.Highlight),
                labels = Labels(),
            };
            foreach (Vector2Int c in BresenhamLineAlgorithm.Rasterize(start, end))
            {
                setup.paints.Add(new CellPaint(c, CellTag.Candidate));
            }
            AddWindowCells(setup, (int)xMin, (int)yMin, (int)xMax, (int)yMax, input);
            setup.Var("window", $"x in [{xMin},{xMax}], y in [{yMin},{yMax}]")
                .Var("code0", CodeToString(code0)).Var("code1", CodeToString(code1));
            yield return setup;

            for (int iteration = 0; iteration < MaxIterations; iteration++)
            {
                int or = code0 | code1;
                int and = code0 & code1;

                if (or == Inside)
                {
                    var accept = new AlgorithmStep
                    {
                        pseudocodeLine = Line.Accept,
                        message = "code0 OR code1 = 0000: both endpoints are inside → ACCEPT the (clipped) segment.",
                        formula = $"{CodeToString(code0)} OR {CodeToString(code1)} = 0000",
                        lines = LinesWith(p0, p1, CellTag.Accepted),
                        labels = Labels(),
                    };
                    Vector2Int c0 = new Vector2Int(GridMath.Round(p0.x), GridMath.Round(p0.y));
                    Vector2Int c1 = new Vector2Int(GridMath.Round(p1.x), GridMath.Round(p1.y));
                    foreach (Vector2Int c in BresenhamLineAlgorithm.Rasterize(c0, c1))
                    {
                        accept.paints.Add(new CellPaint(c, CellTag.Accepted));
                    }
                    accept.Var("P0'", Fmt(p0)).Var("P1'", Fmt(p1)).Var("result", "ACCEPTED");
                    yield return accept;
                    yield break;
                }

                if (and != Inside)
                {
                    var reject = new AlgorithmStep
                    {
                        pseudocodeLine = Line.Reject,
                        message = "code0 AND code1 ≠ 0000: both endpoints are outside the same edge → REJECT.",
                        formula = $"{CodeToString(code0)} AND {CodeToString(code1)} = {CodeToString(and)}",
                        lines = LinesWith(p0, p1, CellTag.Rejected),
                        labels = Labels(),
                    };
                    reject.Var("result", "REJECTED");
                    yield return reject;
                    yield break;
                }

                // Pick an outside endpoint and clip it against one violated edge.
                bool clipFirst = code0 != Inside;
                int outCode = clipFirst ? code0 : code1;
                Vector2 q;
                string edge;
                string formula;
                if ((outCode & Top) != 0)
                {
                    q = new Vector2(p0.x + (p1.x - p0.x) * (yMax - p0.y) / (p1.y - p0.y), yMax);
                    edge = "TOP (y = ymax)";
                    formula = "x = x0 + (x1 − x0)(ymax − y0)/(y1 − y0)";
                }
                else if ((outCode & Bottom) != 0)
                {
                    q = new Vector2(p0.x + (p1.x - p0.x) * (yMin - p0.y) / (p1.y - p0.y), yMin);
                    edge = "BOTTOM (y = ymin)";
                    formula = "x = x0 + (x1 − x0)(ymin − y0)/(y1 − y0)";
                }
                else if ((outCode & Right) != 0)
                {
                    q = new Vector2(xMax, p0.y + (p1.y - p0.y) * (xMax - p0.x) / (p1.x - p0.x));
                    edge = "RIGHT (x = xmax)";
                    formula = "y = y0 + (y1 − y0)(xmax − x0)/(x1 − x0)";
                }
                else
                {
                    q = new Vector2(xMin, p0.y + (p1.y - p0.y) * (xMin - p0.x) / (p1.x - p0.x));
                    edge = "LEFT (x = xmin)";
                    formula = "y = y0 + (y1 − y0)(xmin − x0)/(x1 − x0)";
                }

                string which = clipFirst ? "P0" : "P1";
                Vector2 old = clipFirst ? p0 : p1;
                if (clipFirst)
                {
                    p0 = q;
                    code0 = Outcode(p0, xMin, yMin, xMax, yMax);
                }
                else
                {
                    p1 = q;
                    code1 = Outcode(p1, xMin, yMin, xMax, yMax);
                }

                var clip = new AlgorithmStep
                {
                    pseudocodeLine = Line.Replace,
                    message = $"{which} {Fmt(old)} has code {CodeToString(outCode)} → clip against the {edge} edge. " +
                              $"New {which} = {Fmt(q)}.",
                    formula = formula,
                    lines = LinesWith(p0, p1, CellTag.Highlight),
                    labels = Labels(),
                };
                clip.highlights.Add(new Vector2Int(GridMath.Round(q.x), GridMath.Round(q.y)));
                clip.Var("clipped", which).Var("edge", edge).Var("new point", Fmt(q))
                    .Var("code0", CodeToString(code0)).Var("code1", CodeToString(code1));
                yield return clip;
            }
        }

        private static void AddWindowCells(AlgorithmStep step, int xMin, int yMin, int xMax, int yMax, AlgorithmInput input)
        {
            for (int x = xMin; x <= xMax; x++)
            {
                for (int y = yMin; y <= yMax; y++)
                {
                    bool edge = x == xMin || x == xMax || y == yMin || y == yMax;
                    var c = new Vector2Int(x, y);
                    if (edge && input.InBounds(c))
                    {
                        step.paints.Add(new CellPaint(c, CellTag.Window));
                    }
                }
            }
        }

        private static string Fmt(Vector2 v) => $"({v.x:0.##}, {v.y:0.##})";
    }
}
