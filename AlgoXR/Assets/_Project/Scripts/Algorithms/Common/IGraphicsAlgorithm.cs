using System.Collections.Generic;

namespace AlgoXR.Algorithms
{
    /// <summary>
    /// Contract every visualised algorithm implements. Implementations are plain C#
    /// classes (no MonoBehaviour) so they can be unit-tested, run twice side by side
    /// (compare mode), and stepped backwards (the player caches the yielded steps).
    /// </summary>
    public interface IGraphicsAlgorithm
    {
        /// <summary>Stable id used by ScriptableObjects and the registry (see AlgorithmIds).</summary>
        string Id { get; }

        /// <summary>Default name / description / pseudocode.</summary>
        AlgorithmMetadata Metadata { get; }

        /// <summary>The points the user must click, in order.</summary>
        IReadOnlyList<PointRole> InputSpec { get; }

        /// <summary>A sensible demo input for a grid of the given size ("Demo" button).</summary>
        AlgorithmInput CreateDefaultInput(int width, int height);

        /// <summary>
        /// Lazily produces the algorithm's steps. Uses C# iterators (<c>yield return</c>):
        /// the method body pauses at each yield until the player asks for the next step.
        /// </summary>
        IEnumerable<AlgorithmStep> Run(AlgorithmInput input);
    }
}
