namespace AlgoXR.Core
{
    /// <summary>
    /// Choices made in the main menu, carried across scene loads. Static fields
    /// survive SceneManager.LoadScene; defaults apply when a mode scene is opened
    /// directly in the Editor.
    /// </summary>
    public static class AppSession
    {
        public static string AlgorithmId { get; set; }
        public static int GridSize { get; set; }
        public static AppMode Mode { get; set; } = AppMode.Desktop;
        /// <summary>Message to show once after a scene change (e.g. "AR not supported").</summary>
        public static string PendingNotice { get; set; }
    }
}
