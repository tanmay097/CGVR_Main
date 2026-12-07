namespace AlgoXR.Algorithms
{
    /// <summary>
    /// One group of points the user must click, e.g. "Start point" (1) or
    /// "Polygon vertices" (3–8, finished by clicking the first vertex again).
    /// </summary>
    public sealed class PointRole
    {
        public readonly string name;
        public readonly string prompt;
        public readonly int minCount;
        public readonly int maxCount;
        /// <summary>If true, clicking the first point again closes the group early.</summary>
        public readonly bool closesPolygon;

        public PointRole(string name, string prompt, int minCount = 1, int maxCount = 1, bool closesPolygon = false)
        {
            this.name = name;
            this.prompt = prompt;
            this.minCount = minCount;
            this.maxCount = maxCount;
            this.closesPolygon = closesPolygon;
        }
    }
}
