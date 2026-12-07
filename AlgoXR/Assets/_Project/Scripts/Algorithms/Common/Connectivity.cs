namespace AlgoXR.Algorithms
{
    /// <summary>Which neighbours count as "connected" for fill algorithms.</summary>
    public enum Connectivity
    {
        /// <summary>N, S, E, W only. Cannot leak through diagonal gaps.</summary>
        Four = 4,
        /// <summary>Also the 4 diagonals. Leaks through a boundary drawn with diagonal steps.</summary>
        Eight = 8,
    }
}
