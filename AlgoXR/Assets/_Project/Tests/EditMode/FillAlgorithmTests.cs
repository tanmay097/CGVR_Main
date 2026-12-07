using System.Collections.Generic;
using AlgoXR.Algorithms;
using NUnit.Framework;
using UnityEngine;
using static AlgoXR.Tests.StepTestUtils;

namespace AlgoXR.Tests
{
    public class FillAlgorithmTests
    {
        // A 9×7 axis-aligned rectangle: interior is 7×5 = 35 cells.
        private static AlgorithmInput Rectangle(Connectivity connectivity)
        {
            var input = new AlgorithmInput(20, 20) { connectivity = connectivity };
            input.AddGroup(new Vector2Int(2, 2), new Vector2Int(10, 2), new Vector2Int(10, 8), new Vector2Int(2, 8));
            input.AddGroup(new Vector2Int(4, 4));
            return input;
        }

        [Test]
        public void BoundaryFill_FillsRectangleInterior_IncludingObstacles()
        {
            Dictionary<Vector2Int, CellTag> grid =
                FinalPaint(new SeedFillAlgorithm(SeedFillAlgorithm.Variant.Boundary).Run(Rectangle(Connectivity.Four)));
            Assert.AreEqual(35, Count(grid, CellTag.Fill), "boundary fill paints over the obstacles");
            Assert.AreEqual(0, Count(grid, CellTag.Obstacle));
        }

        [Test]
        public void FloodFill_FillsAroundObstacles()
        {
            AlgorithmInput input = Rectangle(Connectivity.Four);
            Dictionary<Vector2Int, CellTag> grid =
                FinalPaint(new SeedFillAlgorithm(SeedFillAlgorithm.Variant.Flood).Run(input));
            int obstacles = Count(grid, CellTag.Obstacle);
            Assert.Greater(obstacles, 0, "demo obstacles exist");
            Assert.AreEqual(35 - obstacles, Count(grid, CellTag.Fill), "flood fill leaves obstacles untouched");
        }

        [Test]
        public void FillNeverOverwritesBoundary()
        {
            Dictionary<Vector2Int, CellTag> grid =
                FinalPaint(new SeedFillAlgorithm(SeedFillAlgorithm.Variant.Boundary).Run(Rectangle(Connectivity.Eight)));
            Assert.AreEqual(2 * 9 + 2 * 5, Count(grid, CellTag.Boundary)); // rectangle perimeter cells
        }

        [Test]
        public void EightConnected_LeaksThroughDiagonalBoundary_FourConnectedDoesNot()
        {
            // A diamond drawn with Bresenham has only diagonal steps: an 8-connected fill
            // slips through the diagonal gaps and floods the whole grid.
            AlgorithmInput Diamond(Connectivity c)
            {
                var input = new AlgorithmInput(21, 21) { connectivity = c };
                input.AddGroup(new Vector2Int(10, 4), new Vector2Int(16, 10), new Vector2Int(10, 16), new Vector2Int(4, 10));
                input.AddGroup(new Vector2Int(10, 10));
                return input;
            }

            int four = Count(FinalPaint(new SeedFillAlgorithm(SeedFillAlgorithm.Variant.Boundary)
                .Run(Diamond(Connectivity.Four))), CellTag.Fill);
            int eight = Count(FinalPaint(new SeedFillAlgorithm(SeedFillAlgorithm.Variant.Boundary)
                .Run(Diamond(Connectivity.Eight))), CellTag.Fill);

            Assert.Less(four, 21 * 21 / 2, "4-connected stays inside");
            Assert.Greater(eight, 21 * 21 / 2, "8-connected leaks out");
        }
    }
}
