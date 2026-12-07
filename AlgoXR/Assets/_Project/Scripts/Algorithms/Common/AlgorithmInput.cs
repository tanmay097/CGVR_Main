using System.Collections.Generic;
using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// Everything an algorithm needs to run: grid size, the clicked points (grouped by
    /// <see cref="PointRole"/>), and options. Plain data, so unit tests can build it.
    /// </summary>
    public sealed class AlgorithmInput
    {
        public int width;
        public int height;
        /// <summary>groups[i] holds the points for role i of the algorithm's InputSpec.</summary>
        public readonly List<List<Vector2Int>> groups = new List<List<Vector2Int>>();
        public Connectivity connectivity = Connectivity.Four;

        public AlgorithmInput(int width, int height)
        {
            this.width = width;
            this.height = height;
        }

        /// <summary>Convenience: input made of single-point groups, e.g. Line(start, end).</summary>
        public static AlgorithmInput FromPoints(int width, int height, params Vector2Int[] singlePoints)
        {
            var input = new AlgorithmInput(width, height);
            foreach (Vector2Int p in singlePoints)
            {
                input.groups.Add(new List<Vector2Int> { p });
            }
            return input;
        }

        public AlgorithmInput AddGroup(params Vector2Int[] points)
        {
            groups.Add(new List<Vector2Int>(points));
            return this;
        }

        public IReadOnlyList<Vector2Int> Group(int index) => groups[index];
        public Vector2Int Point(int group, int index = 0) => groups[group][index];
        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height;
    }
}
