using System.Collections.Generic;
using AlgoXR.Algorithms;
using UnityEngine;

namespace AlgoXR.Rendering
{
    /// <summary>
    /// The colour state of every cell, in layers (top wins when composing):
    ///   hover  >  user selection  >  transient step marks  >  persistent picture.
    /// Plain C# — knows nothing about meshes or GameObjects.
    /// </summary>
    public sealed class GridModel
    {
        private const CellTag None = (CellTag)(-1);

        private CellTag[] _persistent;
        private CellTag[] _transient;
        private CellTag[] _selection;
        private int _hoverIndex = -1;

        public int Size { get; private set; }

        public GridModel(int size)
        {
            Resize(size);
        }

        public void Resize(int size)
        {
            Size = size;
            _persistent = new CellTag[size * size];
            _transient = new CellTag[size * size];
            _selection = new CellTag[size * size];
            ClearPersistent();
            ClearTransient();
            ClearSelection();
            _hoverIndex = -1;
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Size && c.y < Size;
        private int IndexOf(Vector2Int c) => c.y * Size + c.x;

        public void ClearPersistent()
        {
            for (int i = 0; i < _persistent.Length; i++) _persistent[i] = CellTag.Off;
        }

        public void ClearTransient()
        {
            for (int i = 0; i < _transient.Length; i++) _transient[i] = None;
        }

        public void ClearSelection()
        {
            for (int i = 0; i < _selection.Length; i++) _selection[i] = None;
        }

        /// <summary>Applies a step's persistent deltas (pixelsOn, paints, pixelsOff).</summary>
        public void ApplyPersistent(AlgorithmStep step)
        {
            foreach (Vector2Int c in step.pixelsOn) SetPersistent(c, CellTag.On);
            foreach (CellPaint p in step.paints) SetPersistent(p.cell, p.tag);
            foreach (Vector2Int c in step.pixelsOff) SetPersistent(c, CellTag.Off);
        }

        /// <summary>Replaces the transient layer with a step's highlights and marks.</summary>
        public void SetTransient(AlgorithmStep step)
        {
            ClearTransient();
            if (step == null) return;
            foreach (CellPaint p in step.marks) SetLayer(_transient, p.cell, p.tag);
            foreach (Vector2Int c in step.highlights) SetLayer(_transient, c, CellTag.Highlight);
        }

        public void SetSelection(IEnumerable<Vector2Int> cells)
        {
            ClearSelection();
            foreach (Vector2Int c in cells) SetLayer(_selection, c, CellTag.Selected);
        }

        /// <summary>Returns true if the hover cell changed.</summary>
        public bool SetHover(Vector2Int? cell)
        {
            int index = cell.HasValue && InBounds(cell.Value) ? IndexOf(cell.Value) : -1;
            if (index == _hoverIndex) return false;
            _hoverIndex = index;
            return true;
        }

        /// <summary>Final tag of cell i after stacking all layers.</summary>
        public CellTag Compose(int i)
        {
            if (i == _hoverIndex) return CellTag.Hover;
            if (_selection[i] != None) return _selection[i];
            if (_transient[i] != None) return _transient[i];
            return _persistent[i];
        }

        public CellTag PersistentAt(Vector2Int c) => InBounds(c) ? _persistent[IndexOf(c)] : CellTag.Off;

        private void SetPersistent(Vector2Int c, CellTag tag)
        {
            if (InBounds(c)) _persistent[IndexOf(c)] = tag;
        }

        private void SetLayer(CellTag[] layer, Vector2Int c, CellTag tag)
        {
            if (InBounds(c)) layer[IndexOf(c)] = tag;
        }
    }
}
