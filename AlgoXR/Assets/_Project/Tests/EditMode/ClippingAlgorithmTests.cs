using System.Collections.Generic;
using System.Linq;
using AlgoXR.Algorithms;
using NUnit.Framework;
using UnityEngine;
using static AlgoXR.Tests.StepTestUtils;

namespace AlgoXR.Tests
{
    public class ClippingAlgorithmTests
    {
        private static List<AlgorithmStep> Clip(int x0, int y0, int x1, int y1) =>
            new CohenSutherlandAlgorithm().Run(AlgorithmInput.FromPoints(40, 40,
                new Vector2Int(10, 10), new Vector2Int(20, 20),
                new Vector2Int(x0, y0), new Vector2Int(x1, y1))).ToList();

        [TestCase(5, 15, 0b0001)]
        [TestCase(25, 15, 0b0010)]
        [TestCase(15, 5, 0b0100)]
        [TestCase(15, 25, 0b1000)]
        [TestCase(5, 25, 0b1001)]
        [TestCase(25, 5, 0b0110)]
        [TestCase(15, 15, 0b0000)]
        public void Outcode_MatchesTBRLConvention(int x, int y, int expected)
        {
            Assert.AreEqual(expected, CohenSutherlandAlgorithm.Outcode(new Vector2(x, y), 10, 10, 20, 20));
        }

        [Test]
        public void HorizontalLineThroughWindow_IsClippedToWindowEdges()
        {
            List<AlgorithmStep> steps = Clip(5, 15, 25, 15);
            AlgorithmStep last = steps.Last();
            Assert.AreEqual("ACCEPTED", last.variables["result"]);
            Assert.AreEqual("(10, 15)", last.variables["P0'"]);
            Assert.AreEqual("(20, 15)", last.variables["P1'"]);

            List<Vector2Int> accepted = FinalPaint(steps).Where(kv => kv.Value == CellTag.Accepted)
                .Select(kv => kv.Key).OrderBy(c => c.x).ToList();
            Assert.AreEqual(11, accepted.Count);
            Assert.AreEqual(new Vector2Int(10, 15), accepted.First());
            Assert.AreEqual(new Vector2Int(20, 15), accepted.Last());
        }

        [Test]
        public void LineInside_IsTriviallyAccepted()
        {
            List<AlgorithmStep> steps = Clip(12, 12, 18, 17);
            Assert.AreEqual(2, steps.Count, "setup + accept, no clipping iterations");
            Assert.AreEqual("ACCEPTED", steps.Last().variables["result"]);
        }

        [Test]
        public void LineInSameOutsideRegion_IsTriviallyRejected()
        {
            List<AlgorithmStep> steps = Clip(0, 0, 5, 8); // both bottom-left (0101)
            Assert.AreEqual(2, steps.Count);
            Assert.AreEqual("REJECTED", steps.Last().variables["result"]);
        }

        [Test]
        public void LineCrossingTwoOutsideRegions_ButMissingWindow_IsRejectedAfterClipping()
        {
            // From left (0001) to top (1000): codes AND to 0000, but the line misses the corner.
            List<AlgorithmStep> steps = Clip(2, 18, 12, 30);
            Assert.AreEqual("REJECTED", steps.Last().variables["result"]);
            Assert.Greater(steps.Count, 2, "needed at least one intersection step");
        }
    }
}
