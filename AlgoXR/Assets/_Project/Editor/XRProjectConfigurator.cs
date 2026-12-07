using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace AlgoXR.EditorTools
{
    /// <summary>
    /// Project-level settings the scenes rely on:
    ///  • TextMeshPro Essential Resources (default font) imported;
    ///  • XR Plug-in Management (Standalone/Editor): XR Simulation loader assigned,
    ///    "Initialize XR on Startup" OFF (the AR scene starts XR itself);
    ///  • URP renderers get the AR Background Renderer Feature (draws the camera feed).
    /// </summary>
    public static class XRProjectConfigurator
    {
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string SimulationLoaderType = "UnityEngine.XR.Simulation.SimulationLoader";
        private const string XRSettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";

        public static bool ImportTmpEssentialsIfNeeded()
        {
            if (File.Exists(TmpSettingsPath)) return false;
            PackageInfo ugui = PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            string package = Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(package, false);
            Debug.Log("[AlgoXR Builder] Imported TMP Essential Resources.");
            return true;
        }

        public static void ConfigureXR()
        {
            var perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(XRSettingsPath);
            if (perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                EditorAssetUtil.EnsureFolder("Assets/XR");
                AssetDatabase.CreateAsset(perTarget, XRSettingsPath);
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);

            const BuildTargetGroup group = BuildTargetGroup.Standalone;
            if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

            XRGeneralSettings general = perTarget.SettingsForBuildTarget(group);
            general.InitManagerOnStart = false;
            EditorUtility.SetDirty(general);

            XRManagerSettings manager = perTarget.ManagerSettingsForBuildTarget(group);
            bool assigned = false;
            foreach (XRLoader loader in manager.activeLoaders)
            {
                if (loader != null && loader.GetType().FullName == SimulationLoaderType) assigned = true;
            }
            if (!assigned)
            {
                assigned = XRPackageMetadataStore.AssignLoader(manager, SimulationLoaderType, group);
            }
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(perTarget);
            Debug.Log($"[AlgoXR Builder] XR Simulation loader for Standalone: {(assigned ? "assigned" : "FAILED")}, init on startup: off.");
        }

        public static void AddARBackgroundFeature()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.StartsWith("Assets/Settings")) continue;
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                bool has = false;
                foreach (ScriptableRendererFeature f in data.rendererFeatures)
                {
                    if (f is ARBackgroundRendererFeature) has = true;
                }
                if (has) continue;

                var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
                feature.name = "AR Background Renderer Feature";
                AssetDatabase.AddObjectToAsset(feature, data);
                data.rendererFeatures.Add(feature);
                // The renderer keeps a parallel list of local file ids; SetDirty + Validate rebuilds it.
                data.SetDirty();
                EditorUtility.SetDirty(data);
                Debug.Log("[AlgoXR Builder] Added AR Background Renderer Feature to " + path);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
