namespace AlgoXR.Algorithms
{
    /// <summary>
    /// Default human-readable info shipped with each algorithm. The Editor uses it to
    /// seed the AlgorithmInfo ScriptableObjects, which are the runtime source of truth
    /// (so a teammate can reword pseudocode in the Inspector without touching code).
    /// Pseudocode line indices MUST match the algorithm's <c>pseudocodeLine</c> values.
    /// </summary>
    public sealed class AlgorithmMetadata
    {
        public readonly string displayName;
        public readonly int phase;
        public readonly string description;
        public readonly string[] pseudocode;

        public AlgorithmMetadata(string displayName, int phase, string description, params string[] pseudocode)
        {
            this.displayName = displayName;
            this.phase = phase;
            this.description = description;
            this.pseudocode = pseudocode;
        }
    }
}
