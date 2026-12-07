using UnityEngine;

namespace AlgoXR.Algorithms
{
    /// <summary>A grid cell together with the role it should be drawn as.</summary>
    public readonly struct CellPaint
    {
        public readonly Vector2Int cell;
        public readonly CellTag tag;

        public CellPaint(Vector2Int cell, CellTag tag)
        {
            this.cell = cell;
            this.tag = tag;
        }

        public CellPaint(int x, int y, CellTag tag) : this(new Vector2Int(x, y), tag) { }

        public override string ToString() => $"{cell}:{tag}";
    }
}
