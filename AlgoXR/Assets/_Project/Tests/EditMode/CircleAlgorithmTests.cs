using System.Collections.Generic;
using System.Linq;
using AlgoXR.Algorithms;
using NUnit.Framework;
using UnityEngine;
using static AlgoXR.Tests.StepTestUtils;

namespace AlgoXR.Tests
{
    public class CircleAlgorithmTests
    {
        [Test]
        public void MidpointCircle_FirstOctant_MatchesHearnBakerR10()
        {
            // Hearn & Baker table for r = 10 (centre at origin, octant 2 points).
            List<Vector2Int> expected = V(0, 10, 1, 10, 2, 10, 3, 10, 4, 9, 5, 9, 6, 8, 7, 7);
            var input = AlgorithmInput.FromPoints(50, 50, new Vector2Int(25, 25), new Vector2Int(35, 25));

            List<Vector2Int> octant2 = new MidpointCircleAlgorithm().Run(input)
                .SelectMany(s => s.paints)
                .Where(p => p.tag == CellTag.Octant2)
                .Select(p => p.cell - new Vector2Int(25, 25))
                .ToList();

            CollectionAssert.AreEqual(expected, octant2);
        }

        [Test]
        public void MidpointCircle_IsEightWaySymmetric()
        {
            var c = new Vector2Int(20, 20);
            var input = AlgorithmInput.FromPoints(50, 50, c, c + new Vector2Int(0, 13));
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>(
                new MidpointCircleAlgorithm().Run(input).SelectMany(s => s.paints).Select(p => p.cell - c));

            foreach (Vector2Int p in cells)
            {
                Assert.IsTrue(cells.Contains(new Vector2Int(-p.x, p.y)), $"mirror x of {p}");
                Assert.IsTrue(cells.Contains(new Vector2Int(p.x, -p.y)), $"mirror y of {p}");
                Assert.IsTrue(cells.Contains(new Vector2Int(p.y, p.x)), $"swap of {p}");
            }
        }

        [Test]
        public void MidpointCircle_PixelsLieWithinHalfAPixelOfRadius()
        {
            var c = new Vector2Int(25, 25);
            const int r = 17;
            var input = AlgorithmInput.FromPoints(60, 60, c, c + new Vector2Int(r, 0));
            foreach (CellPaint p in new MidpointCircleAlgorithm().Run(input).SelectMany(s => s.paints))
            {
                float distance = Vector2.Distance(p.cell, c);
                Assert.That(Mathf.Abs(distance - r), Is.LessThanOrEqualTo(0.71f), $"{p.cell} distance {distance}");
            }
        }

        [Test]
        public void MidpointCircle_RadiusFromClickedPoint()
        {
            var input = AlgorithmInput.FromPoints(50, 50, new Vector2Int(10, 10), new Vector2Int(13, 14));
            Assert.AreEqual(5, MidpointCircleAlgorithm.RadiusFrom(input)); // 3-4-5 triangle
        }
    }
}
