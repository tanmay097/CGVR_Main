using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// Scanline polygon fill with an EDGE TABLE (ET) and ACTIVE EDGE TABLE (AET).
    ///
    /// Instead of growing outwards from a seed, we sweep a horizontal line y = const
    /// across the polygon from bottom to top. On each scanline:
    ///  1. edges whose lower end is at this y enter the AET; edges whose upper end is
    ///     at this y leave it (half-open rule [ymin, ymax) — see below);
    ///  2. the AET's x-intersections are sorted: x0 ≤ x1 ≤ x2 ≤ …;
    ///  3. pixels between PAIRS (x0, x1), (x2, x3)… are inside (even–odd / parity rule);
    ///  4. every active edge advances x ← x + 1/m for the next scanline — one addition,
    ///     no line equation solving (edge coherence).
    ///
    /// Vertex problem: a scanline through a vertex meets two edges. If the vertex is a
    /// local min/max it must count twice (or zero times); if the edges continue on
    /// opposite sides it must count ONCE. Treating each edge as covering y in
    /// [ymin, ymax) does exactly that: at a monotone vertex one edge ends and the other
    /// begins, so only one intersection is counted. Horizontal edges are skipped
    /// (1/m would be infinite) — the boundary already draws them.
    /// </summary>
    public sealed class ScanlineFillAlgorithm : IGraphicsAlgorithm
    {
        private static class Line
        {
            public const int EdgeTable = 0;
            public const int Loop = 2;
            public const int UpdateAet = 3;
            public const int Sort = 4;
            public const int Fill = 5;
            public const int Advance = 6;
            public const int Done = 7;
        }

        /// <summary>One non-horizontal polygon edge, as stored in the edge table.</summary>
        public sealed class Edge
        {
            public int yMin;
            public int yMax;
            /// <summary>x at the current scanline (starts as x at ymin).</summary>
            public double x;
            public double inverseSlope;
            public int index;

            public override string ToString() => $"e{index}: x={x:0.##}, 1/m={inverseSlope:0.##}, ymax={yMax}";
        }

        private static readonly AlgorithmMetadata s_metadata = new AlgorithmMetadata(
            "Scanline Polygon Fill", 2,
            "Sweeps a horizontal scanline upwards. An Active Edge Table gives the x where the " +
            "scanline crosses the polygon; pixels between pairs of crossings are filled.",
            "build edge table ET: each non-horizontal edge → (ymin, ymax, x at ymin, 1/m)",
            "AET ← empty",
            "for y ← ymin to ymax − 1:",
            "    add edges with ymin = y to AET;  remove edges with ymax = y",
            "    sort AET by x  →  x0 ≤ x1 ≤ x2 ≤ …",
            "    fill pixels from ceil(x0) to floor(x1), ceil(x2) to floor(x3), …",
            "    for each edge in AET:  x ← x + 1/m",
            "end");

        private static readonly PointRole[] s_inputSpec =
        {
            new PointRole("Polygon", "Click 3–8 POLYGON vertices (click the first vertex again to close)",
                minCount: 3, maxCount: 8, closesPolygon: true),
        };

        public string Id => AlgorithmIds.ScanlineFill;
        public AlgorithmMetadata Metadata => s_metadata;
        public IReadOnlyList<PointRole> InputSpec => s_inputSpec;

        public AlgorithmInput CreateDefaultInput(int width, int height)
        {
            // A concave "arrow" shape: some scanlines cross it 4 times (two spans).
            var input = new AlgorithmInput(width, height);
            input.AddGroup(
                GridMath.FromDesign(2, 3, width, height),
                GridMath.FromDesign(17, 2, width, height),
                GridMath.FromDesign(13, 9, width, height),
                GridMath.FromDesign(18, 17, width, height),
                GridMath.FromDesign(9, 12, width, height),
                GridMath.FromDesign(3, 17, width, height));
            return input;
        }

        /// <summary>Builds the edge table (horizontal edges skipped), sorted by ymin.</summary>
        public static List<Edge> BuildEdgeTable(IReadOnlyList<Vector2Int> vertices)
        {
            var edges = new List<Edge>();
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector2Int a = vertices[i];
                Vector2Int b = vertices[(i + 1) % vertices.Count];
                if (a.y == b.y)
                {
                    continue;
                }
                Vector2Int low = a.y < b.y ? a : b;
                Vector2Int high = a.y < b.y ? b : a;
                edges.Add(new Edge
                {
                    yMin = low.y,
                    yMax = high.y,
                    x = low.x,
                    inverseSlope = (double)(high.x - low.x) / (high.y - low.y),
                    index = i,
                });
            }
            edges.Sort((p, q) => p.yMin.CompareTo(q.yMin));
            return edges;
        }

        public IEnumerable<AlgorithmStep> Run(AlgorithmInput input)
        {
            IReadOnlyList<Vector2Int> vertices = input.Group(0);
            HashSet<Vector2Int> boundary = SeedFillAlgorithm.BuildBoundary(vertices);
            List<Edge> edgeTable = BuildEdgeTable(vertices);

            List<OverlayLine> PolygonLines()
            {
                var lines = new List<OverlayLine>();
                for (int i = 0; i < vertices.Count; i++)
                {
                    lines.Add(new OverlayLine(vertices[i], vertices[(i + 1) % vertices.Count], CellTag.Boundary));
                }
                return lines;
            }

            int yLow = int.MaxValue, yHigh = int.MinValue;
            foreach (Vector2Int v in vertices)
            {
                yLow = Math.Min(yLow, v.y);
                yHigh = Math.Max(yHigh, v.y);
            }

            var setup = new AlgorithmStep
            {
                pseudocodeLine = Line.EdgeTable,
                message = $"Polygon drawn (blue). Edge table built: {edgeTable.Count} non-horizontal edges, " +
                          "each stored as (ymin, ymax, x at ymin, 1/m).",
                formula = "1/m = Δx / Δy  (how far x moves per scanline)",
                lines = PolygonLines(),
                labels = new List<OverlayLabel>(),
            };
            foreach (Vector2Int c in boundary)
            {
                if (input.InBounds(c)) setup.paints.Add(new CellPaint(c, CellTag.Boundary));
            }
            foreach (Edge e in edgeTable)
            {
                setup.Var($"e{e.index}", $"y {e.yMin}→{e.yMax}, x={e.x:0.##}, 1/m={e.inverseSlope:0.##}");
            }
            yield return setup;

            var aet = new List<Edge>();
            int next = 0;
            int filled = 0;
            for (int y = yLow; y < yHigh; y++)
            {
                // 1. Update the AET.
                int removed = aet.RemoveAll(e => e.yMax <= y);
                int added = 0;
                while (next < edgeTable.Count && edgeTable[next].yMin <= y)
                {
                    aet.Add(edgeTable[next++]);
                    added++;
                }

                // 2. Sort by x.
                aet.Sort((p, q) => p.x != q.x ? p.x.CompareTo(q.x) : p.inverseSlope.CompareTo(q.inverseSlope));

                List<OverlayLine> lines = PolygonLines();
                lines.Add(new OverlayLine(new Vector2(-0.5f, y), new Vector2(input.width - 0.5f, y), CellTag.Highlight));
                var labels = new List<OverlayLabel>();
                var xs = new StringBuilder();
                for (int i = 0; i < aet.Count; i++)
                {
                    labels.Add(new OverlayLabel(new Vector2((float)aet[i].x, y), $"x{i}={aet[i].x:0.#}", CellTag.Highlight));
                    xs.Append(i == 0 ? "" : ", ").Append(aet[i].x.ToString("0.##"));
                }

                var sorted = new AlgorithmStep
                {
                    pseudocodeLine = Line.Sort,
                    message = $"Scanline y = {y}: {added} edge(s) added, {removed} removed. " +
                              $"AET has {aet.Count} edges; sorted crossings x = [{xs}].",
                    formula = "an edge is active while ymin ≤ y < ymax",
                    lines = lines,
                    labels = labels,
                };
                foreach (Edge e in aet)
                {
                    var c = new Vector2Int(GridMath.Round(e.x), y);
                    if (input.InBounds(c)) sorted.highlights.Add(c);
                }
                sorted.Var("y", y).Var("AET size", aet.Count).Var("crossings", "[" + xs + "]");
                for (int i = 0; i < aet.Count; i++) sorted.Var("AET[" + i + "]", aet[i]);
                yield return sorted;

                // 3. Fill between pairs.
                var fill = new AlgorithmStep
                {
                    pseudocodeLine = Line.Fill,
                    lines = lines,
                    labels = labels,
                };
                var spans = new StringBuilder();
                int spanPixels = 0;
                for (int i = 0; i + 1 < aet.Count; i += 2)
                {
                    int from = (int)Math.Ceiling(aet[i].x - 1e-9);
                    int to = (int)Math.Floor(aet[i + 1].x + 1e-9);
                    spans.Append(spans.Length == 0 ? "" : ", ").Append($"{from}..{to}");
                    for (int x = from; x <= to; x++)
                    {
                        var c = new Vector2Int(x, y);
                        if (!input.InBounds(c) || boundary.Contains(c)) continue;
                        fill.paints.Add(new CellPaint(c, CellTag.Fill));
                        fill.highlights.Add(c);
                        spanPixels++;
                    }
                }
                filled += spanPixels;
                fill.message = aet.Count >= 2
                    ? $"Fill between pairs of crossings: x = {spans} ({spanPixels} new interior pixels)."
                    : "Fewer than two crossings on this scanline — nothing to fill.";
                fill.formula = "pairs (x0,x1), (x2,x3)… → inside by the even–odd rule";
                fill.Var("y", y).Var("spans", spans.Length == 0 ? "-" : spans.ToString()).Var("filled", filled);
                yield return fill;

                // 4. Edge coherence: advance x for the next scanline.
                foreach (Edge e in aet)
                {
                    e.x += e.inverseSlope;
                }
            }

            var done = new AlgorithmStep
            {
                pseudocodeLine = Line.Done,
                message = $"Reached the top vertex (y = {yHigh}): AET empty. {filled} interior pixels filled.",
                lines = PolygonLines(),
                labels = new List<OverlayLabel>(),
            };
            done.Var("filled", filled).Var("scanlines", Math.Max(0, yHigh - yLow));
            yield return done;
        }
    }
}
