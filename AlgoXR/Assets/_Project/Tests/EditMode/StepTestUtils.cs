using System.Collections.Generic;
using AlgoXR.Algorithms;
using UnityEngine;

namespace AlgoXR.Tests
{
    /// <summary>Helpers that "replay" algorithm steps the same way the renderer does.</summary>
    public static class StepTestUtils
    {
        /// <summary>All cells switched on (pixelsOn), in plot order.</summary>
        public static List<Vector2Int> PlottedPixels(IEnumerable<AlgorithmStep> steps)
        {
            var result = new List<Vector2Int>();
            foreach (AlgorithmStep s in steps)
            {
                result.AddRange(s.pixelsOn);
            }
            return result;
        }

        /// <summary>Final colour of every painted cell after applying all persistent deltas.</summary>
        public static Dictionary<Vector2Int, CellTag> FinalPaint(IEnumerable<AlgorithmStep> steps)
        {
            var grid = new Dictionary<Vector2Int, CellTag>();
            foreach (AlgorithmStep s in steps)
            {
                foreach (Vector2Int c in s.pixelsOn) grid[c] = CellTag.On;
                foreach (CellPaint p in s.paints) grid[p.cell] = p.tag;
                foreach (Vector2Int c in s.pixelsOff) grid.Remove(c);
            }
            return grid;
        }

        public static int Count(Dictionary<Vector2Int, CellTag> grid, CellTag tag)
        {
            int n = 0;
            foreach (CellTag t in grid.Values)
            {
                if (t == tag) n++;
            }
            return n;
        }

        public static List<Vector2Int> V(params int[] xy)
        {
            var list = new List<Vector2Int>();
            for (int i = 0; i < xy.Length; i += 2)
            {
                list.Add(new Vector2Int(xy[i], xy[i + 1]));
            }
            return list;
        }
    }
}
