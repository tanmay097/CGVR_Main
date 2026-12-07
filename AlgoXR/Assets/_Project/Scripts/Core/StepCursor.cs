using System.Collections.Generic;
using AlgoXR.Algorithms;

namespace AlgoXR.Core
{
    /// <summary>
    /// Walks an algorithm's lazy step sequence and caches every step, so we can move
    /// backwards (iterators only go forwards). Plain C#: unit-testable.
    /// Index −1 means "before the first step".
    /// </summary>
    public sealed class StepCursor
    {
        private readonly IEnumerator<AlgorithmStep> _source;
        private readonly List<AlgorithmStep> _cache = new List<AlgorithmStep>();
        private readonly int _maxSteps;
        private bool _exhausted;

        public StepCursor(IEnumerable<AlgorithmStep> steps, int maxSteps)
        {
            _source = steps.GetEnumerator();
            _maxSteps = maxSteps;
        }

        public int Index { get; private set; } = -1;
        public IReadOnlyList<AlgorithmStep> Steps => _cache;
        public AlgorithmStep Current => Index >= 0 ? _cache[Index] : null;
        public bool IsAtEnd => _exhausted && Index >= _cache.Count - 1;
        /// <summary>Total steps if the algorithm has finished generating, otherwise −1.</summary>
        public int KnownTotal => _exhausted ? _cache.Count : -1;

        public bool TryMoveNext()
        {
            if (Index + 1 < _cache.Count)
            {
                Index++;
                return true;
            }
            if (_exhausted)
            {
                return false;
            }
            if (_cache.Count < _maxSteps && _source.MoveNext())
            {
                _cache.Add(_source.Current);
                Index++;
                return true;
            }
            _exhausted = true;
            return false;
        }

        public bool TryMovePrevious()
        {
            if (Index < 0)
            {
                return false;
            }
            Index--;
            return true;
        }

        public void Rewind()
        {
            Index = -1;
        }
    }
}
