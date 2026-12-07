using System.Collections.Generic;
using AlgoXR.Algorithms;

namespace AlgoXR.Core
{
    /// <summary>
    /// Anything that can display algorithm steps (the voxel grid). Core only knows
    /// this interface, so it doesn't depend on rendering code.
    /// </summary>
    public interface IStepSink
    {
        /// <summary>Show the state after step <paramref name="index"/> (-1 = nothing yet).</summary>
        void Present(IReadOnlyList<AlgorithmStep> steps, int index);

        /// <summary>Forget all steps and show an empty grid.</summary>
        void ClearSteps();
    }
}
