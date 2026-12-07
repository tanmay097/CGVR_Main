using System.Collections.Generic;
using System.Linq;
using AlgoXR.Algorithms;
using NUnit.Framework;
using UnityEngine;
using static AlgoXR.Tests.StepTestUtils;

namespace AlgoXR.Tests
{
    /// <summary>Scanline polygon fill and Sutherland–Hodgman polygon clipping.</summary>
    public class PolygonAlgorithmTests
    {
        private static Dictionary<Vector2Int, CellTag> Scanline(params int[] xy)
        {
            var input = new AlgorithmInput(30, 30);
            input.groups.Add(V(xy));
            return FinalPaint(new ScanlineFillAlgorithm().Run(input).ToList());
        }

        [Test]
        public void Scanline_Rectangle_FillsExactlyTheInterior()
        {
            Dictionary<Vector2Int, CellTag> grid = Scanline(2, 2, 10, 2, 10, 8, 2, 8);
            // Interior is x 3..9, y 3..7 (the outline is boundary).
            Assert.AreEqual(7 * 5, Count(grid, CellTag.Fill));
            Assert.AreEqual(CellTag.Fill, grid[new Vector2Int(5, 5)]);
            Assert.AreEqual(CellTag.Boundary, grid[new Vector2Int(2, 5)]);
        }

        [Test]
        public void Scanline_ConcaveU_LeavesTheNotchEmpty()
        {
            Dictionary<Vector2Int, CellTag> grid = Scanline(2, 2, 18, 2, 18, 16, 13, 16, 13, 8, 7, 8, 7, 16, 2, 16);
            Assert.AreEqual(CellTag.Fill, grid[new Vector2Int(4, 12)], "left arm");
            Assert.AreEqual(CellTag.Fill, grid[new Vector2Int(15, 12)], "right arm");
            Assert.AreEqual(CellTag.Fill, grid[new Vector2Int(10, 5)], "base");
            for (int x = 8; x <= 12; x++)
            {
                for (int y = 9; y <= 15; y++)
                {
                    Assert.IsFalse(grid.ContainsKey(new Vector2Int(x, y)), $"notch cell ({x},{y}) must stay empty");
                }
            }
        }

        [Test]
        public void Scanline_Triangle_FillsEveryInteriorCell()
        {
            List<Vector2Int> poly = V(3, 3, 25, 7, 10, 22);
            var input = new AlgorithmInput(30, 30);
            input.groups.Add(poly);
            Dictionary<Vector2Int, CellTag> grid = FinalPaint(new ScanlineFillAlgorithm().Run(input).ToList());
            for (int x = 0; x < 30; x++)
            {
                for (int y = 0; y < 30; y++)
                {
                    var c = new Vector2Int(x, y);
                    if (GridMath.PolygonContains(poly, c) && grid.TryGetValue(c, out CellTag t) && t == CellTag.Boundary) continue;
                    if (GridMath.PolygonContains(poly, c) && y > 3 && y < 22)
                    {
                        Assert.IsTrue(grid.ContainsKey(c), $"interior cell {c} filled");
                    }
                }
            }
            foreach (KeyValuePair<Vector2Int, CellTag> kv in grid.Where(kv => kv.Value == CellTag.Fill))
            {
                Assert.That(kv.Key.x, Is.InRange(3, 25));
                Assert.That(kv.Key.y, Is.InRange(3, 22));
            }
        }

        [Test]
        public void Scanline_EdgeTable_SkipsHorizontalEdges()
        {
            List<ScanlineFillAlgorithm.Edge> et = ScanlineFillAlgorithm.BuildEdgeTable(V(2, 2, 10, 2, 10, 8, 2, 8));
            Assert.AreEqual(2, et.Count);
            Assert.That(et.All(e => e.inverseSlope == 0));
        }

        [Test]
        public void SH_PolygonInside_IsUnchanged()
        {
            var tri = new List<Vector2> { new Vector2(12, 12), new Vector2(18, 12), new Vector2(15, 18) };
            List<Vector2> result = SutherlandHodgmanAlgorithm.Clip(tri, 10, 10, 20, 20);
            CollectionAssert.AreEquivalent(tri, result);
        }

        [Test]
        public void SH_PolygonOutside_IsRejected()
        {
            var tri = new List<Vector2> { new Vector2(0, 0), new Vector2(5, 0), new Vector2(2, 5) };
            Assert.AreEqual(0, SutherlandHodgmanAlgorithm.Clip(tri, 10, 10, 20, 20).Count);
        }

        [Test]
        public void SH_SquareCoveringWindow_BecomesTheWindow()
        {
            var square = new List<Vector2> { new Vector2(0, 0), new Vector2(30, 0), new Vector2(30, 30), new Vector2(0, 30) };
            List<Vector2> result = SutherlandHodgmanAlgorithm.Clip(square, 10, 10, 20, 20);
            CollectionAssert.AreEquivalent(
                new[] { new Vector2(10, 10), new Vector2(20, 10), new Vector2(20, 20), new Vector2(10, 20) },
                result.Distinct().ToList());
        }

        [Test]
        public void SH_TriangleCrossingOneEdge_GainsAVertex()
        {
            // Apex above the top edge: in→out and out→in add two intersections, the apex is dropped.
            var tri = new List<Vector2> { new Vector2(12, 12), new Vector2(18, 12), new Vector2(15, 26) };
            List<Vector2> result = SutherlandHodgmanAlgorithm.Clip(tri, 10, 10, 20, 20);
            Assert.AreEqual(4, result.Count);
            Assert.That(result.All(p => p.y <= 20f + 1e-4f));
            Assert.AreEqual(2, result.Count(p => Mathf.Approximately(p.y, 20f)));
        }

        [Test]
        public void SH_VisualRun_EndsWithSameResultAsClip()
        {
            var alg = new SutherlandHodgmanAlgorithm();
            AlgorithmInput input = alg.CreateDefaultInput(20, 20);
            List<AlgorithmStep> steps = alg.Run(input).ToList();
            var poly = input.Group(2).Select(v => (Vector2)v).ToList();
            Vector2Int a = input.Point(0), b = input.Point(1);
            List<Vector2> expected = SutherlandHodgmanAlgorithm.Clip(poly, a.x, a.y, b.x, b.y);
            Assert.AreEqual(expected.Count.ToString(), steps.Last().variables["vertices"]);
            Assert.Greater(Count(FinalPaint(steps), CellTag.Accepted), 0);
        }
    }
}
