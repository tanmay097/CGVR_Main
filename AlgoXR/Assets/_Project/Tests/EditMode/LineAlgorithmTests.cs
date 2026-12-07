using System.Collections.Generic;
using System.Linq;
using AlgoXR.Algorithms;
using NUnit.Framework;
using UnityEngine;
using static AlgoXR.Tests.StepTestUtils;

namespace AlgoXR.Tests
{
    public class LineAlgorithmTests
    {
        private static List<Vector2Int> Run(IGraphicsAlgorithm algo, int x0, int y0, int x1, int y1) =>
            PlottedPixels(algo.Run(AlgorithmInput.FromPoints(50, 50, new Vector2Int(x0, y0), new Vector2Int(x1, y1))));

        // Hearn & Baker, "Computer Graphics C Version", Bresenham example: (20,10) → (30,18).
        private static readonly List<Vector2Int> s_hearnBaker = V(
            20, 10, 21, 11, 22, 12, 23, 12, 24, 13, 25, 14, 26, 15, 27, 16, 28, 16, 29, 17, 30, 18);

        [Test]
        public void Bresenham_MatchesHearnBakerTextbookExample()
        {
            CollectionAssert.AreEqual(s_hearnBaker, Run(new BresenhamLineAlgorithm(), 20, 10, 30, 18));
        }

        [Test]
        public void Bresenham_ReportsTextbookDecisionParameters()
        {
            // p_k column from the same textbook table: 6, 2, −2, 14, 10, 6, 2, −2, 14, 10.
            int[] expected = { 6, 2, -2, 14, 10, 6, 2, -2, 14, 10 };
            List<AlgorithmStep> plotted = new BresenhamLineAlgorithm()
                .Run(AlgorithmInput.FromPoints(50, 50, new Vector2Int(20, 10), new Vector2Int(30, 18)))
                .Where(s => s.pixelsOn.Count > 0).ToList();
            for (int k = 0; k < expected.Length; k++)
            {
                Assert.AreEqual(expected[k].ToString(), plotted[k].variables["p_k"], $"p_{k}");
            }
        }

        [Test]
        public void Dda_MatchesTextbookExample()
        {
            // DDA rounds y = 10 + 0.8k: 10, 10.8→11, 11.6→12, 12.4→12, 13.2→13, 14, 14.8→15, 15.6→16, 16.4→16, 17.2→17, 18.
            // For this line DDA and Bresenham agree pixel-for-pixel.
            CollectionAssert.AreEqual(s_hearnBaker, Run(new DdaLineAlgorithm(), 20, 10, 30, 18));
        }

        [TestCase(0, 0, 10, 0)]
        [TestCase(0, 0, 0, 10)]
        [TestCase(0, 0, 7, 7)]
        [TestCase(10, 10, 2, 3)]     // right-to-left, steep-ish
        [TestCase(5, 20, 9, 1)]      // steep, downward
        [TestCase(30, 4, 1, 15)]     // shallow, leftward
        public void BothLines_AreConnected_AndHitBothEndpoints(int x0, int y0, int x1, int y1)
        {
            foreach (IGraphicsAlgorithm algo in new IGraphicsAlgorithm[] { new DdaLineAlgorithm(), new BresenhamLineAlgorithm() })
            {
                List<Vector2Int> px = Run(algo, x0, y0, x1, y1);
                Assert.AreEqual(new Vector2Int(x0, y0), px[0], algo.Id + " start");
                Assert.AreEqual(new Vector2Int(x1, y1), px[px.Count - 1], algo.Id + " end");
                int expectedCount = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) + 1;
                Assert.AreEqual(expectedCount, px.Count, algo.Id + " pixel count = max(|dx|,|dy|)+1");
                for (int i = 1; i < px.Count; i++)
                {
                    Vector2Int d = px[i] - px[i - 1];
                    Assert.LessOrEqual(Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)), 1, $"{algo.Id} gap at {i}");
                }
            }
        }

        [Test]
        public void SinglePointLine_PlotsOnePixel()
        {
            Assert.AreEqual(1, Run(new DdaLineAlgorithm(), 4, 4, 4, 4).Count);
            Assert.AreEqual(1, Run(new BresenhamLineAlgorithm(), 4, 4, 4, 4).Count);
        }

        [Test]
        public void Steps_UseValidPseudocodeLines()
        {
            foreach (string id in AlgorithmRegistry.AllIds)
            {
                IGraphicsAlgorithm algo = AlgorithmRegistry.Create(id);
                AlgorithmInput input = algo.CreateDefaultInput(20, 20);
                int lines = algo.Metadata.pseudocode.Length;
                foreach (AlgorithmStep s in algo.Run(input))
                {
                    Assert.Less(s.pseudocodeLine, lines, $"{id}: pseudocode line out of range");
                    Assert.IsFalse(string.IsNullOrEmpty(s.message), $"{id}: every step needs a message");
                }
            }
        }
    }
}
