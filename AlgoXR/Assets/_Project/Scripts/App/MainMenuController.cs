using System.Collections.Generic;
using AlgoXR.Core;
using AlgoXR.UI;
using UnityEngine;

namespace AlgoXR.App
{
    /// <summary>Main menu scene: stores the user's choices in AppSession and loads the mode scene.</summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private AppConfig config;
        [SerializeField] private AlgorithmCatalog catalog;
        [SerializeField] private MainMenuUI menu;

        public void Configure(AppConfig appConfig, AlgorithmCatalog algorithmCatalog, MainMenuUI menuUi)
        {
            config = appConfig;
            catalog = algorithmCatalog;
            menu = menuUi;
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(AppSession.AlgorithmId)) AppSession.AlgorithmId = catalog.algorithms[0].algorithmId;
            if (AppSession.GridSize <= 0) AppSession.GridSize = config.defaultGridSize;

            var entries = new List<MainMenuUI.Entry>();
            foreach (AlgorithmInfo info in catalog.algorithms)
            {
                entries.Add(new MainMenuUI.Entry
                {
                    id = info.algorithmId, name = info.displayName, description = info.description, phase = info.phase,
                });
            }

            menu.Build(menu.GetComponent<Canvas>(), entries, AppSession.AlgorithmId,
                config.minGridSize, config.maxGridSize, AppSession.GridSize);
            menu.AlgorithmSelected += id => AppSession.AlgorithmId = id;
            menu.GridSizeChanged += size => AppSession.GridSize = size;
            menu.ModeChosen += m => ModeManager.LoadMode(config, (AppMode)m);
            menu.QuitClicked += Quit;

            if (!string.IsNullOrEmpty(AppSession.PendingNotice))
            {
                menu.ShowNotice(AppSession.PendingNotice);
                AppSession.PendingNotice = null;
            }

            TryStartFromCommandLine();
        }

        /// <summary>
        /// Demo shortcut: <c>AlgoXR.app/Contents/MacOS/AlgoXR -mode VR -algorithm bresenham</c>
        /// skips the menu (handy for presentations and automated smoke tests).
        /// </summary>
        private void TryStartFromCommandLine()
        {
            if (s_commandLineHandled) return;
            s_commandLineHandled = true;
            string[] args = System.Environment.GetCommandLineArgs();
            string mode = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-mode") mode = args[i + 1];
                if (args[i] == "-algorithm") AppSession.AlgorithmId = args[i + 1];
            }
            if (mode != null && System.Enum.TryParse(mode, true, out AppMode parsed))
            {
                ModeManager.LoadMode(config, parsed);
            }
        }

        private static bool s_commandLineHandled;

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
