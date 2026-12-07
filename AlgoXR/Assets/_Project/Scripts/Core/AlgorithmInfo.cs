using UnityEngine;

namespace AlgoXR.Core
{
    /// <summary>
    /// Metadata for one algorithm (name, description, pseudocode). Seeded by the
    /// Editor builder from the algorithm class, then editable in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "AlgoXR/Algorithm Info", fileName = "AlgorithmInfo")]
    public sealed class AlgorithmInfo : ScriptableObject
    {
        [Tooltip("Must match an id in AlgoXR.Algorithms.AlgorithmIds.")]
        public string algorithmId;
        public string displayName;
        public int phase = 1;
        [TextArea(2, 5)] public string description;
        [Tooltip("One entry per line. Steps highlight lines by zero-based index.")]
        public string[] pseudocode;
        [Tooltip("True for DDA / Bresenham: enables the side-by-side compare toggle.")]
        public bool supportsCompare;
        [Tooltip("Algorithm id shown on the second grid in compare mode.")]
        public string compareWithId;
        [Tooltip("Shows the 4- / 8-connected toggle.")]
        public bool usesConnectivity;
    }
}
