using UnityEngine.SceneManagement;

namespace AlgoXR.Core
{
    /// <summary>
    /// Switches between the AR, VR and Desktop rigs. Each mode is a separate scene
    /// containing its own camera rig (Desktop Camera / XR Origin (VR) / AR Session +
    /// XR Origin (AR)) plus the shared workspace, so rigs never conflict.
    /// </summary>
    public static class ModeManager
    {
        public static void LoadMode(AppConfig config, AppMode mode)
        {
            AppSession.Mode = mode;
            SceneManager.LoadScene(config.SceneFor(mode));
        }

        public static void LoadMenu(AppConfig config)
        {
            SceneManager.LoadScene(config.menuScene);
        }
    }
}
