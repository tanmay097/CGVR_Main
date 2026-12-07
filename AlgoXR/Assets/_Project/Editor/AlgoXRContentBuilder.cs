using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AlgoXR.EditorTools
{
    /// <summary>
    /// AlgoXR ▸ Build ▸ Rebuild Content &amp; Scenes — regenerates all assets and scenes.
    /// Command line:
    ///   Unity -batchmode -quit -projectPath AlgoXR -executeMethod AlgoXR.EditorTools.AlgoXRContentBuilder.BatchBuildContent
    /// (Run it twice on a fresh clone: the first run imports the TextMeshPro resources.)
    /// </summary>
    public static class AlgoXRContentBuilder
    {
        private const string LogPrefix = "[AlgoXR Builder] ";

        [MenuItem("AlgoXR/Build/Rebuild Content & Scenes", priority = 1)]
        public static void BuildContent()
        {
            if (XRProjectConfigurator.ImportTmpEssentialsIfNeeded())
            {
                Debug.Log(LogPrefix + "TextMeshPro resources are importing; run Rebuild once more when it finishes.");
                return;
            }

            XRProjectConfigurator.ConfigureXR();
            XRProjectConfigurator.AddARBackgroundFeature();
            ProjectAssetFactory.Assets assets = ProjectAssetFactory.CreateAll();

            var scenes = new List<string>
            {
                SceneFactory.BuildMainMenu(assets),
                SceneFactory.BuildDesktop(assets),
                SceneFactory.BuildVR(assets),
                SceneFactory.BuildAR(assets),
                SceneFactory.BuildCameraAR(assets),
            };

            var buildScenes = new List<EditorBuildSettingsScene>();
            foreach (string path in scenes) buildScenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();

            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenes[0]);
            Debug.Log(LogPrefix + "Built " + scenes.Count + " scenes: " + string.Join(", ", scenes));
        }

        public static void BatchBuildContent()
        {
            BuildContent();
        }
    }
}
