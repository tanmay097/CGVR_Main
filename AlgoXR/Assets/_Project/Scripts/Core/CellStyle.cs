using System;
using AlgoXR.Algorithms;
using UnityEngine;

namespace AlgoXR.Core
{
    /// <summary>How a <see cref="CellTag"/> is drawn: colour and voxel height (in cell widths).</summary>
    [Serializable]
    public struct CellStyle
    {
        public CellTag tag;
        public Color color;
        [Range(0.02f, 2f)] public float height;

        public CellStyle(CellTag tag, Color color, float height)
        {
            this.tag = tag;
            this.color = color;
            this.height = height;
        }
    }
}
