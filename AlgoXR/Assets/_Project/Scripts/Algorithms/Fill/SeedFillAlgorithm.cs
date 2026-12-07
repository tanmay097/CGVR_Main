using System.Collections.Generic;
using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// Seed fills: FLOOD fill and BOUNDARY fill, 4- or 8-connected, using an explicit
    /// stack (an iterative version of the textbook recursive procedure — recursion on
    /// a 50×50 region could overflow the call stack).
    ///
    /// Flood fill:    replace every connected pixel whose colour == the seed's ORIGINAL
    ///                colour (here: Off). It doesn't care what the boundary colour is.
    /// Boundary fill: fill every connected pixel until the BOUNDARY colour is hit; any
    ///                other colour inside (the orange "obstacles") gets painted over.
    /// The demo scene contains obstacles inside the boundary so the difference is
    /// visible: flood fill flows AROUND them, boundary fill paints OVER them.
    ///
    /// 4- vs 8-connected: the boundary is drawn with Bresenham, which takes diagonal
    /// steps. 8-connected filling can squeeze through those diagonal gaps and LEAK
    /// outside — a classic viva question.
    /// </summary>
    public sealed class SeedFillAlgorithm : IGraphicsAlgorithm
    {
        public enum Variant { Flood, Boundary }

        private static class Line
        {
            public const int Push = 1;
            public const int Pop = 3;
            public const int Fill = 5;
            public const int Neighbours = 6;
            public const int Done = 7;
        }

        /// <summary>Caps how many stack cells are drawn per step (keeps memory bounded).</summary>
        private const int MaxFrontierShown = 512;

        private static readonly Vector2Int[] s_neighbours4 =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
        };

        private static readonly Vector2Int[] s_neighbours8 =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
            new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1),
        };

        private static readonly AlgorithmMetadata s_floodMetadata = new AlgorithmMetadata(
            "Flood Fill", 1,
            "Starting at a seed, repaints every connected pixel that still has the seed's " +
            "original colour. Uses an explicit stack (orange-yellow cells).",
            "procedure FloodFill(seed, oldColour, newColour):",
            "    push(seed)",
            "    while stack not empty:",
            "        p ← pop()",
            "        if colour(p) = oldColour:",
            "            colour(p) ← newColour",
            "            push the 4 (or 8) neighbours of p",
            "end");

        private static readonly AlgorithmMetadata s_boundaryMetadata = new AlgorithmMetadata(
            "Boundary Fill", 1,
            "Starting at a seed, paints outwards until it reaches pixels of the boundary " +
            "colour. Interior pixels of any other colour are painted over.",
            "procedure BoundaryFill(seed, boundaryColour, fillColour):",
            "    push(seed)",
            "    while stack not empty:",
            "        p ← pop()",
            "        if colour(p) ≠ boundaryColour and colour(p) ≠ fillColour:",
            "            colour(p) ← fillColour",
            "            push the 4 (or 8) neighbours of p",
            "end");

        private static readonly PointRole[] s_inputSpec =
        {
            new PointRole("Boundary", "Click 3–8 BOUNDARY vertices (click the first vertex again to close)",
                minCount: 3, maxCount: 8, closesPolygon: true),
            new PointRole("Seed", "Click the SEED pixel inside the boundary"),
        };

        private readonly Variant _variant;

        public SeedFillAlgorithm(Variant variant)
        {
            _variant = variant;
        }

        public string Id => _variant == Variant.Flood ? AlgorithmIds.FloodFill : AlgorithmIds.BoundaryFill;
        public AlgorithmMetadata Metadata => _variant == Variant.Flood ? s_floodMetadata : s_boundaryMetadata;
        public IReadOnlyList<PointRole> InputSpec => s_inputSpec;

        public AlgorithmInput CreateDefaultInput(int width, int height)
        {
            var input = new AlgorithmInput(width, height);
            // An irregular hexagon designed on a 20×20 grid, scaled to the real size.
            input.AddGroup(
                GridMath.FromDesign(3, 4, width, height),
                GridMath.FromDesign(10, 2, width, height),
                GridMath.FromDesign(17, 5, width, height),
                GridMath.FromDesign(16, 15, width, height),
                GridMath.FromDesign(9, 17, width, height),
                GridMath.FromDesign(4, 13, width, height));
            input.AddGroup(GridMath.FromDesign(10, 9, width, height));
            return input;
        }

        /// <summary>Rasterises the closed boundary polygon with Bresenham.</summary>
        public static HashSet<Vector2Int> BuildBoundary(IReadOnlyList<Vector2Int> vertices)
        {
            var boundary = new HashSet<Vector2Int>();
            for (int i = 0; i < vertices.Count; i++)
            {
                foreach (Vector2Int c in BresenhamLineAlgorithm.Rasterize(vertices[i], vertices[(i + 1) % vertices.Count]))
                {
                    boundary.Add(c);
                }
            }
            return boundary;
        }

        /// <summary>A small "+" of obstacle cells near the seed, kept strictly inside the region.</summary>
        public static List<Vector2Int> BuildObstacles(IReadOnlyList<Vector2Int> vertices, HashSet<Vector2Int> boundary,
                                                      Vector2Int seed, AlgorithmInput input)
        {
            var obstacles = new List<Vector2Int>();
            Vector2Int centre = seed + new Vector2Int(3, 2);
            Vector2Int[] plus = { Vector2Int.zero, Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            foreach (Vector2Int offset in plus)
            {
                Vector2Int c = centre + offset;
                if (input.InBounds(c) && c != seed && !boundary.Contains(c) && GridMath.PolygonContains(vertices, c))
                {
                    obstacles.Add(c);
                }
            }
            return obstacles;
        }

        public IEnumerable<AlgorithmStep> Run(AlgorithmInput input)
        {
            IReadOnlyList<Vector2Int> vertices = input.Group(0);
            Vector2Int seed = input.Point(1);
            bool flood = _variant == Variant.Flood;
            Vector2Int[] neighbours = input.connectivity == Connectivity.Eight ? s_neighbours8 : s_neighbours4;

            // Working "frame buffer" of colours.
            var colours = new CellTag[input.width, input.height];
            HashSet<Vector2Int> boundary = BuildBoundary(vertices);
            List<Vector2Int> obstacles = BuildObstacles(vertices, boundary, seed, input);

            var setup = new AlgorithmStep
            {
                pseudocodeLine = 0,
                message = flood
                    ? "Boundary (blue) and obstacles (orange) drawn. Flood fill replaces only pixels of the seed's colour."
                    : "Boundary (blue) and obstacles (orange) drawn. Boundary fill stops only at the boundary colour.",
            };
            foreach (Vector2Int c in boundary)
            {
                if (input.InBounds(c))
                {
                    colours[c.x, c.y] = CellTag.Boundary;
                    setup.paints.Add(new CellPaint(c, CellTag.Boundary));
                }
            }
            foreach (Vector2Int c in obstacles)
            {
                colours[c.x, c.y] = CellTag.Obstacle;
                setup.paints.Add(new CellPaint(c, CellTag.Obstacle));
            }
            setup.highlights.Add(seed);
            setup.Var("connectivity", (int)input.connectivity + "-connected").Var("seed", seed);
            yield return setup;

            if (!input.InBounds(seed))
            {
                yield break;
            }

            CellTag oldColour = colours[seed.x, seed.y];
            var stack = new Stack<Vector2Int>();
            stack.Push(seed);

            var push = new AlgorithmStep
            {
                pseudocodeLine = Line.Push,
                message = $"Push the seed {seed} onto the stack. Old colour = {oldColour}.",
            };
            push.marks.Add(new CellPaint(seed, CellTag.Frontier));
            push.Var("stack size", 1).Var("old colour", oldColour);
            yield return push;

            int filled = 0;
            int skipped = 0;
            while (stack.Count > 0)
            {
                Vector2Int p = stack.Pop();
                CellTag current = colours[p.x, p.y];
                bool fillable = flood
                    ? current == oldColour
                    : current != CellTag.Boundary && current != CellTag.Fill;

                if (!fillable)
                {
                    // Already filled / boundary / different colour: skipped silently to
                    // keep the step count readable (counted in the "skipped pops" variable).
                    skipped++;
                    continue;
                }

                colours[p.x, p.y] = CellTag.Fill;
                filled++;
                int pushed = 0;
                foreach (Vector2Int offset in neighbours)
                {
                    Vector2Int n = p + offset;
                    if (!input.InBounds(n))
                    {
                        continue;
                    }
                    CellTag nc = colours[n.x, n.y];
                    bool candidate = flood ? nc == oldColour : nc != CellTag.Boundary && nc != CellTag.Fill;
                    if (candidate)
                    {
                        stack.Push(n);
                        pushed++;
                    }
                }

                var step = new AlgorithmStep
                {
                    pseudocodeLine = Line.Neighbours,
                    message = flood
                        ? $"Pop {p}: colour = {current} (matches old colour) → fill it, push {pushed} neighbour(s)."
                        : $"Pop {p}: colour = {current} (not boundary) → fill it, push {pushed} neighbour(s).",
                    formula = flood ? "colour(p) = old → fill" : "colour(p) ≠ boundary and ≠ fill → fill",
                };
                step.paints.Add(new CellPaint(p, CellTag.Fill));
                step.highlights.Add(p);
                int shown = 0;
                foreach (Vector2Int s in stack)
                {
                    if (shown++ >= MaxFrontierShown)
                    {
                        break;
                    }
                    step.marks.Add(new CellPaint(s, CellTag.Frontier));
                }
                step.Var("p", p).Var("filled", filled).Var("stack size", stack.Count).Var("skipped pops", skipped)
                    .Var("stack top", stack.Count > 0 ? stack.Peek().ToString() : "(empty)");
                yield return step;
            }

            var done = new AlgorithmStep
            {
                pseudocodeLine = Line.Done,
                message = $"Stack empty: {filled} pixels filled ({skipped} duplicate pops skipped).",
            };
            done.Var("filled", filled).Var("skipped pops", skipped);
            yield return done;
        }
    }
}
