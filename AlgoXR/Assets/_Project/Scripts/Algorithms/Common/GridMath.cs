using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>Small maths helpers shared by algorithms.</summary>
    public static class GridMath
    {
        /// <summary>
        /// Textbook rounding: floor(v + 0.5). We avoid Mathf.Round because C# uses
        /// "banker's rounding" (2.5 → 2), which would not match hand-worked examples.
        /// </summary>
        public static int Round(double v) => (int)System.Math.Floor(v + 0.5);

        /// <summary>Even–odd rule point-in-polygon test (ray cast towards +x).</summary>
        public static bool PolygonContains(System.Collections.Generic.IReadOnlyList<Vector2Int> poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[j];
                bool crosses = (a.y > p.y) != (b.y > p.y);
                if (crosses && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        /// <summary>Scales a point given on a 20×20 design grid to the actual grid size.</summary>
        public static Vector2Int FromDesign(int x, int y, int width, int height, int designSize = 20)
        {
            return new Vector2Int(
                Mathf.Clamp(Round((double)x * width / designSize), 0, width - 1),
                Mathf.Clamp(Round((double)y * height / designSize), 0, height - 1));
        }
    }
}
