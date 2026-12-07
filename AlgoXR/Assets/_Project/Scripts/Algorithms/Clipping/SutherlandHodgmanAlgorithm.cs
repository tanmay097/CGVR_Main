using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// Sutherland–Hodgman polygon clipping against an axis-aligned window.
    ///
    /// The polygon is clipped against ONE window edge at a time (Left, Right, Bottom,
    /// Top). Each pass walks the polygon's edges S → P and applies four cases:
    ///     in  → in  : output P
    ///     in  → out : output I (the intersection with the clip edge)
    ///     out → in  : output I, then P
    ///     out → out : output nothing
    /// The output vertex list of one pass is the input of the next — a pipeline.
    /// After four passes the polygon lies inside the window. Works for any polygon
    /// against a CONVEX window; a concave polygon that splits into pieces comes out
    /// joined by degenerate edges along the window border (a known limitation —
    /// Weiler–Atherton handles that case).
    /// </summary>
    public sealed class SutherlandHodgmanAlgorithm : IGraphicsAlgorithm
    {
        public enum ClipEdge { Left, Right, Bottom, Top }

        private static class Line
        {
            public const int ForEdge = 0;
            public const int Init = 1;
            public const int InIn = 3;
            public const int InOut = 4;
            public const int OutIn = 5;
            public const int OutOut = 6;
            public const int Next = 8;
            public const int Result = 9;
        }

        private static readonly AlgorithmMetadata s_metadata = new AlgorithmMetadata(
            "Sutherland–Hodgman Clipping", 2,
            "Clips a whole polygon to a rectangular window, one window edge at a time. " +
            "Each pass keeps, drops or adds vertices using four in/out cases.",
            "for each window edge E in (Left, Right, Bottom, Top):",
            "    output ← empty;  S ← last vertex of input",
            "    for each vertex P of input:",
            "        S in, P in:    output P",
            "        S in, P out:   output I = SP ∩ E",
            "        S out, P in:   output I, then P",
            "        S out, P out:  output nothing",
            "        S ← P",
            "    input ← output",
            "input is the clipped polygon");

        private static readonly PointRole[] s_inputSpec =
        {
            new PointRole("Window corner A", "Click one CORNER of the clipping window"),
            new PointRole("Window corner B", "Click the OPPOSITE corner of the clipping window"),
            new PointRole("Polygon", "Click 3–8 POLYGON vertices (click the first vertex again to close)",
                minCount: 3, maxCount: 8, closesPolygon: true),
        };

        public string Id => AlgorithmIds.SutherlandHodgman;
        public AlgorithmMetadata Metadata => s_metadata;
        public IReadOnlyList<PointRole> InputSpec => s_inputSpec;

        public AlgorithmInput CreateDefaultInput(int width, int height)
        {
            var input = AlgorithmInput.FromPoints(width, height,
                GridMath.FromDesign(6, 5, width, height), GridMath.FromDesign(15, 14, width, height));
            // A triangle poking out of three sides of the window.
            input.AddGroup(
                GridMath.FromDesign(2, 7, width, height),
                GridMath.FromDesign(18, 3, width, height),
                GridMath.FromDesign(11, 18, width, height));
            return input;
        }

        public static bool Inside(Vector2 p, ClipEdge edge, float xMin, float yMin, float xMax, float yMax)
        {
            switch (edge)
            {
                case ClipEdge.Left: return p.x >= xMin;
                case ClipEdge.Right: return p.x <= xMax;
                case ClipEdge.Bottom: return p.y >= yMin;
                default: return p.y <= yMax;
            }
        }

        public static Vector2 Intersect(Vector2 s, Vector2 p, ClipEdge edge, float xMin, float yMin, float xMax, float yMax)
        {
            switch (edge)
            {
                case ClipEdge.Left: return new Vector2(xMin, s.y + (p.y - s.y) * (xMin - s.x) / (p.x - s.x));
                case ClipEdge.Right: return new Vector2(xMax, s.y + (p.y - s.y) * (xMax - s.x) / (p.x - s.x));
                case ClipEdge.Bottom: return new Vector2(s.x + (p.x - s.x) * (yMin - s.y) / (p.y - s.y), yMin);
                default: return new Vector2(s.x + (p.x - s.x) * (yMax - s.y) / (p.y - s.y), yMax);
            }
        }

        /// <summary>Plain (non-visual) clip, used by tests.</summary>
        public static List<Vector2> Clip(IReadOnlyList<Vector2> polygon, float xMin, float yMin, float xMax, float yMax)
        {
            var current = new List<Vector2>(polygon);
            foreach (ClipEdge edge in (ClipEdge[])Enum.GetValues(typeof(ClipEdge)))
            {
                if (current.Count == 0) break;
                var output = new List<Vector2>();
                Vector2 s = current[current.Count - 1];
                foreach (Vector2 p in current)
                {
                    bool sIn = Inside(s, edge, xMin, yMin, xMax, yMax);
                    bool pIn = Inside(p, edge, xMin, yMin, xMax, yMax);
                    if (sIn && pIn) output.Add(p);
                    else if (sIn) output.Add(Intersect(s, p, edge, xMin, yMin, xMax, yMax));
                    else if (pIn)
                    {
                        output.Add(Intersect(s, p, edge, xMin, yMin, xMax, yMax));
                        output.Add(p);
                    }
                    s = p;
                }
                current = output;
            }
            return current;
        }

        public IEnumerable<AlgorithmStep> Run(AlgorithmInput input)
        {
            Vector2Int a = input.Point(0);
            Vector2Int b = input.Point(1);
            float xMin = Math.Min(a.x, b.x), xMax = Math.Max(a.x, b.x);
            float yMin = Math.Min(a.y, b.y), yMax = Math.Max(a.y, b.y);
            IReadOnlyList<Vector2Int> original = input.Group(2);

            var current = new List<Vector2>();
            foreach (Vector2Int v in original) current.Add(v);

            List<OverlayLine> BaseLines()
            {
                var lines = new List<OverlayLine>
                {
                    new OverlayLine(new Vector2(xMin, yMin), new Vector2(xMax, yMin), CellTag.Window),
                    new OverlayLine(new Vector2(xMax, yMin), new Vector2(xMax, yMax), CellTag.Window),
                    new OverlayLine(new Vector2(xMax, yMax), new Vector2(xMin, yMax), CellTag.Window),
                    new OverlayLine(new Vector2(xMin, yMax), new Vector2(xMin, yMin), CellTag.Window),
                };
                for (int i = 0; i < original.Count; i++)
                {
                    lines.Add(new OverlayLine(original[i], original[(i + 1) % original.Count], CellTag.Candidate));
                }
                return lines;
            }

            void AddPolygon(List<OverlayLine> lines, List<Vector2> poly, CellTag tag, bool closed)
            {
                int count = closed ? poly.Count : poly.Count - 1;
                for (int i = 0; i < count && poly.Count > 1; i++)
                {
                    lines.Add(new OverlayLine(poly[i], poly[(i + 1) % poly.Count], tag));
                }
            }

            List<OverlayLabel> VertexLabels(List<Vector2> poly, CellTag tag)
            {
                var labels = new List<OverlayLabel>();
                for (int i = 0; i < poly.Count; i++) labels.Add(new OverlayLabel(poly[i], "v" + i, tag));
                return labels;
            }

            var setup = new AlgorithmStep
            {
                pseudocodeLine = Line.ForEdge,
                message = $"Window (yellow) and a {original.Count}-vertex polygon (grey). The polygon is clipped " +
                          "against the Left, Right, Bottom and Top edges in turn.",
                formula = "output of one pass = input of the next",
                lines = BaseLines(),
                labels = VertexLabels(current, CellTag.Candidate),
            };
            foreach (Vector2Int c in SeedFillAlgorithm.BuildBoundary(original))
            {
                if (input.InBounds(c)) setup.paints.Add(new CellPaint(c, CellTag.Candidate));
            }
            AddWindowCells(setup, (int)xMin, (int)yMin, (int)xMax, (int)yMax, input);
            setup.Var("window", $"x in [{xMin},{xMax}], y in [{yMin},{yMax}]").Var("vertices", Fmt(current));
            yield return setup;

            foreach (ClipEdge edge in (ClipEdge[])Enum.GetValues(typeof(ClipEdge)))
            {
                string edgeName = EdgeName(edge, xMin, yMin, xMax, yMax);
                if (current.Count == 0) break;

                var output = new List<Vector2>();
                Vector2 s = current[current.Count - 1];

                var start = new AlgorithmStep
                {
                    pseudocodeLine = Line.Init,
                    message = $"Pass: clip against the {edgeName} edge. Input has {current.Count} vertices; S starts at the last one.",
                    formula = InsideRule(edge),
                    lines = BaseLines(),
                    labels = VertexLabels(current, CellTag.Highlight),
                };
                AddPolygon(start.lines, current, CellTag.Highlight, closed: true);
                start.lines.Add(EdgeLine(edge, xMin, yMin, xMax, yMax, input));
                start.Var("edge", edgeName).Var("input", Fmt(current)).Var("output", "[]");
                yield return start;

                foreach (Vector2 p in current)
                {
                    bool sIn = Inside(s, edge, xMin, yMin, xMax, yMax);
                    bool pIn = Inside(p, edge, xMin, yMin, xMax, yMax);
                    string kase;
                    int line;
                    var added = new List<Vector2>();
                    if (sIn && pIn)
                    {
                        added.Add(p);
                        kase = "in → in: output P";
                        line = Line.InIn;
                    }
                    else if (sIn)
                    {
                        added.Add(Intersect(s, p, edge, xMin, yMin, xMax, yMax));
                        kase = "in → out: output the intersection I";
                        line = Line.InOut;
                    }
                    else if (pIn)
                    {
                        added.Add(Intersect(s, p, edge, xMin, yMin, xMax, yMax));
                        added.Add(p);
                        kase = "out → in: output I, then P";
                        line = Line.OutIn;
                    }
                    else
                    {
                        kase = "out → out: output nothing";
                        line = Line.OutOut;
                    }
                    output.AddRange(added);

                    var step = new AlgorithmStep
                    {
                        pseudocodeLine = line,
                        message = $"{edgeName}: edge S{Fmt(s)} → P{Fmt(p)} is {kase}.",
                        formula = added.Count > 0 && !(sIn && pIn) ? IntersectionFormula(edge) : InsideRule(edge),
                        lines = BaseLines(),
                        labels = new List<OverlayLabel>
                        {
                            new OverlayLabel(s, "S", sIn ? CellTag.Accepted : CellTag.Rejected),
                            new OverlayLabel(p, "P", pIn ? CellTag.Accepted : CellTag.Rejected),
                        },
                    };
                    AddPolygon(step.lines, current, CellTag.Candidate, closed: true);
                    step.lines.Add(EdgeLine(edge, xMin, yMin, xMax, yMax, input));
                    step.lines.Add(new OverlayLine(s, p, CellTag.Highlight));
                    AddPolygon(step.lines, output, CellTag.Accepted, closed: false);
                    foreach (Vector2 q in added)
                    {
                        if (q != p) step.labels.Add(new OverlayLabel(q, "I", CellTag.Accepted));
                        var c = new Vector2Int(GridMath.Round(q.x), GridMath.Round(q.y));
                        if (input.InBounds(c)) step.highlights.Add(c);
                    }
                    step.Var("edge", edgeName).Var("S", Fmt(s) + (sIn ? " in" : " out"))
                        .Var("P", Fmt(p) + (pIn ? " in" : " out")).Var("output", Fmt(output));
                    yield return step;
                    s = p;
                }

                current = output;
                var passDone = new AlgorithmStep
                {
                    pseudocodeLine = Line.Next,
                    message = $"{edgeName} pass done: {current.Count} vertices. This list is the input of the next pass.",
                    lines = BaseLines(),
                    labels = VertexLabels(current, CellTag.Accepted),
                };
                AddPolygon(passDone.lines, current, CellTag.Accepted, closed: true);
                passDone.Var("edge", edgeName).Var("result", Fmt(current));
                yield return passDone;
            }

            var result = new AlgorithmStep
            {
                pseudocodeLine = Line.Result,
                message = current.Count == 0
                    ? "Every vertex was outside: the polygon is completely REJECTED."
                    : $"Clipped polygon has {current.Count} vertices (green), drawn inside the window.",
                lines = BaseLines(),
                labels = VertexLabels(current, CellTag.Accepted),
            };
            AddPolygon(result.lines, current, CellTag.Accepted, closed: true);
            if (current.Count >= 2)
            {
                var rounded = new List<Vector2Int>();
                foreach (Vector2 v in current) rounded.Add(new Vector2Int(GridMath.Round(v.x), GridMath.Round(v.y)));
                foreach (Vector2Int c in SeedFillAlgorithm.BuildBoundary(rounded))
                {
                    if (input.InBounds(c)) result.paints.Add(new CellPaint(c, CellTag.Accepted));
                }
            }
            result.Var("vertices", current.Count).Var("result", current.Count == 0 ? "REJECTED" : Fmt(current));
            yield return result;
        }

        private static OverlayLine EdgeLine(ClipEdge edge, float xMin, float yMin, float xMax, float yMax, AlgorithmInput input)
        {
            float w = input.width - 0.5f, h = input.height - 0.5f;
            switch (edge)
            {
                case ClipEdge.Left: return new OverlayLine(new Vector2(xMin, -0.5f), new Vector2(xMin, h), CellTag.Window);
                case ClipEdge.Right: return new OverlayLine(new Vector2(xMax, -0.5f), new Vector2(xMax, h), CellTag.Window);
                case ClipEdge.Bottom: return new OverlayLine(new Vector2(-0.5f, yMin), new Vector2(w, yMin), CellTag.Window);
                default: return new OverlayLine(new Vector2(-0.5f, yMax), new Vector2(w, yMax), CellTag.Window);
            }
        }

        private static string EdgeName(ClipEdge edge, float xMin, float yMin, float xMax, float yMax)
        {
            switch (edge)
            {
                case ClipEdge.Left: return $"LEFT (x = {xMin})";
                case ClipEdge.Right: return $"RIGHT (x = {xMax})";
                case ClipEdge.Bottom: return $"BOTTOM (y = {yMin})";
                default: return $"TOP (y = {yMax})";
            }
        }

        private static string InsideRule(ClipEdge edge)
        {
            switch (edge)
            {
                case ClipEdge.Left: return "inside if x ≥ xmin";
                case ClipEdge.Right: return "inside if x ≤ xmax";
                case ClipEdge.Bottom: return "inside if y ≥ ymin";
                default: return "inside if y ≤ ymax";
            }
        }

        private static string IntersectionFormula(ClipEdge edge)
        {
            switch (edge)
            {
                case ClipEdge.Left: return "I = (xmin, yS + (yP − yS)(xmin − xS)/(xP − xS))";
                case ClipEdge.Right: return "I = (xmax, yS + (yP − yS)(xmax − xS)/(xP − xS))";
                case ClipEdge.Bottom: return "I = (xS + (xP − xS)(ymin − yS)/(yP − yS), ymin)";
                default: return "I = (xS + (xP − xS)(ymax − yS)/(yP − yS), ymax)";
            }
        }

        private static void AddWindowCells(AlgorithmStep step, int xMin, int yMin, int xMax, int yMax, AlgorithmInput input)
        {
            for (int x = xMin; x <= xMax; x++)
            {
                for (int y = yMin; y <= yMax; y++)
                {
                    var c = new Vector2Int(x, y);
                    if ((x == xMin || x == xMax || y == yMin || y == yMax) && input.InBounds(c))
                    {
                        step.paints.Add(new CellPaint(c, CellTag.Window));
                    }
                }
            }
        }

        private static string Fmt(Vector2 v) => $"({v.x:0.##}, {v.y:0.##})";

        private static string Fmt(List<Vector2> poly)
        {
            var sb = new StringBuilder("[");
            for (int i = 0; i < poly.Count; i++) sb.Append(i == 0 ? "" : " ").Append(Fmt(poly[i]));
            return sb.Append(']').ToString();
        }
    }
}
