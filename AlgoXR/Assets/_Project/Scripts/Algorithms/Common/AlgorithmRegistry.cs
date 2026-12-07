using System.Collections.Generic;

namespace AlgoXR.Algorithms
{
    /// <summary>Factory: algorithm id → new algorithm instance.</summary>
    public static class AlgorithmRegistry
    {
        /// <summary>All ids in menu order.</summary>
        public static readonly IReadOnlyList<string> AllIds = new[]
        {
            AlgorithmIds.Dda,
            AlgorithmIds.Bresenham,
            AlgorithmIds.MidpointCircle,
            AlgorithmIds.FloodFill,
            AlgorithmIds.BoundaryFill,
            AlgorithmIds.ScanlineFill,
            AlgorithmIds.CohenSutherland,
            AlgorithmIds.SutherlandHodgman,
        };

        public static IGraphicsAlgorithm Create(string id)
        {
            switch (id)
            {
                case AlgorithmIds.Dda: return new DdaLineAlgorithm();
                case AlgorithmIds.Bresenham: return new BresenhamLineAlgorithm();
                case AlgorithmIds.MidpointCircle: return new MidpointCircleAlgorithm();
                case AlgorithmIds.FloodFill: return new SeedFillAlgorithm(SeedFillAlgorithm.Variant.Flood);
                case AlgorithmIds.BoundaryFill: return new SeedFillAlgorithm(SeedFillAlgorithm.Variant.Boundary);
                case AlgorithmIds.ScanlineFill: return new ScanlineFillAlgorithm();
                case AlgorithmIds.CohenSutherland: return new CohenSutherlandAlgorithm();
                case AlgorithmIds.SutherlandHodgman: return new SutherlandHodgmanAlgorithm();
                default: return null;
            }
        }
    }
}
