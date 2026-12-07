using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>A short text floating above the grid, e.g. a Cohen–Sutherland region code.</summary>
    public readonly struct OverlayLabel
    {
        public readonly Vector2 position;
        public readonly string text;
        public readonly CellTag tag;

        public OverlayLabel(Vector2 position, string text, CellTag tag)
        {
            this.position = position;
            this.text = text;
            this.tag = tag;
        }
    }
}
