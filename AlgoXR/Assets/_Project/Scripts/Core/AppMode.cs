namespace AlgoXR.Core
{
    /// <summary>The three ways the app can run. Each has its own scene and camera rig.</summary>
    public enum AppMode
    {
        Desktop = 0,
        VR = 1,
        AR = 2,
        /// <summary>AR on the Mac using a webcam / iPhone Continuity Camera as the live background.</summary>
        CameraAR = 3,
    }
}
