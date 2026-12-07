namespace AlgoXR.Algorithms
{
    /// <summary>
    /// The visual "role" of a grid cell or overlay line. Algorithms only say WHAT a
    /// cell means (boundary, fill, accepted…); the AppConfig ScriptableObject decides
    /// what colour/height that role is drawn with. This keeps visuals out of logic.
    /// </summary>
    public enum CellTag
    {
        Off = 0,        // empty pixel
        On,             // plotted pixel
        Highlight,      // the pixel being processed in this step
        Selected,       // a point the user clicked as input
        Hover,          // the cell under the cursor / controller ray
        Boundary,       // polygon / region boundary pixels
        Fill,           // pixels filled by a fill algorithm
        Frontier,       // cells waiting in the fill stack/queue
        Obstacle,       // pre-coloured interior cells (flood vs boundary fill demo)
        Window,         // clipping window
        Accepted,       // kept by clipping
        Rejected,       // discarded by clipping
        Candidate,      // the unclipped original line
        Compare,        // second algorithm in compare mode
        Octant1, Octant2, Octant3, Octant4, Octant5, Octant6, Octant7, Octant8,
    }
}
