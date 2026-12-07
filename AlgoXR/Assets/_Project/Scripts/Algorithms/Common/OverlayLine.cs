using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// A continuous (non-rasterised) line in grid coordinates, e.g. the ideal line
    /// y = mx + c that a raster algorithm approximates, or a clipping-window edge.
    /// Grid coordinate (x, y) is the CENTRE of cell (x, y).
    /// </summary>
    public readonly struct OverlayLine
    {
        public readonly Vector2 from;
        public readonly Vector2 to;
        public readonly CellTag tag;

        public OverlayLine(Vector2 from, Vector2 to, CellTag tag)
        {
            this.from = from;
            this.to = to;
            this.tag = tag;
        }
    }
}
