// -----------------------------------------------------------------------------
// AlgoXRProjectSetup.cs
// One-click, repeatable project configuration for AlgoXR (Deliverable 1).
//
// Menu:  AlgoXR ▸ Setup ▸ 1. Apply Project Settings (macOS)
//        AlgoXR ▸ Setup ▸ 2. Install Packages
//        AlgoXR ▸ Setup ▸ 3. Import XRI Samples
//        AlgoXR ▸ Setup ▸ Verify Setup
//
// Why a script instead of clicking through Project Settings?
//   - Every teammate gets the same settings (reproducible).
//   - The settings are documented in code, which is easy to explain in a viva.
//   - Each step is idempotent: running it twice is harmless.
//
// This is Editor-only code (its asmdef targets the Editor platform), so it is
// never compiled into the macOS player build.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Rendering;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using Sample = UnityEditor.PackageManager.UI.Sample;

namespace AlgoXR.EditorTools
{
    /// <summary>Menu commands that configure the AlgoXR Unity project for macOS.</summary>
    public static class AlgoXRProjectSetup
    {
        private const string MenuRoot = "AlgoXR/Setup/";
        private const string LogPrefix = "[AlgoXR Setup] ";

        // ---- Player settings for the macOS desktop build -----------------------
        private const string CompanyName = "CGVR";
        private const string ProductName = "AlgoXR";
        private const string BundleId = "com.cgvr.algoxr";
        private const string InitialVersion = "0.1.0";
        private const int DefaultWindowWidth = 1600;
        private const int DefaultWindowHeight = 900;

        // ProjectSettings.asset → activeInputHandler: 0 = Input Manager (old),
        // 1 = Input System Package (new), 2 = Both. XRI 3.x and the XR Device
        // Simulator only need the new Input System.
        private const string ActiveInputHandlerProperty = "activeInputHandler";
        private const int InputSystemPackageOnly = 1;

        // ---- Packages ------------------------------------------------------------
        // Added by NAME only, so Package Manager picks the newest version that is
        // verified for the installed Unity 6 editor (XRI 3.x, AR Foundation 6.x).
        // Dependencies (XR Plug-in Management, XR Core Utils, …) come automatically.
        // ARCore / OpenXR are intentionally NOT installed: this build targets macOS.
        private static readonly string[] RequiredPackages =
        {
            "com.unity.inputsystem",            // New Input System (XRI requirement)
            "com.unity.xr.interaction.toolkit", // VR rays, UI interaction, Device Simulator
            "com.unity.xr.arfoundation",        // AR mode; XR Simulation tests it in-Editor on Mac
            "com.unity.render-pipelines.universal",
            "com.unity.shadergraph",
            "com.unity.ugui",                   // uGUI + TextMeshPro (merged in Unity 6)
            "com.unity.test-framework",
        };

        private const string XriPackage = "com.unity.xr.interaction.toolkit";
        // Order matters: the Device Simulator sample builds on Starter Assets.
        private static readonly string[] XriSamples = { "Starter Assets", "XR Device Simulator" };

        // ---- Expected folders (mirrors the agreed folder structure) -------------
        private static readonly string[] ProjectFolders =
        {
            "Assets/_Project/Scripts/Algorithms",
            "Assets/_Project/Scripts/Core",
            "Assets/_Project/Scripts/Rendering",
            "Assets/_Project/Scripts/Input",
            "Assets/_Project/Scripts/UI",
            "Assets/_Project/Scripts/XR",
            "Assets/_Project/Prefabs",
            "Assets/_Project/Scenes",
            "Assets/_Project/ScriptableObjects",
            "Assets/_Project/Materials",
            "Assets/_Project/Shaders",
            "Assets/_Project/Models",
            "Assets/_Project/Tests/EditMode",
            "Assets/_Project/Editor",
        };

        private static AddAndRemoveRequest s_installRequest;

        // =====================================================================
        // 1. Project settings
        // =====================================================================
        [MenuItem(MenuRoot + "1. Apply Project Settings (macOS)", priority = 1)]
        public static void ApplyProjectSettings()
        {
            // --- Version-control friendliness ---------------------------------
            // Force Text: scenes/prefabs saved as YAML, so git can diff and Smart Merge them.
            EditorSettings.serializationMode = SerializationMode.ForceText;
            // Visible Meta Files: every asset's .meta (holding its GUID) is committed;
            // losing a .meta breaks every reference to that asset.
            VersionControlSettings.mode = "Visible Meta Files";

            // --- Identity -----------------------------------------------------
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = InitialVersion;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);

            // --- Rendering ----------------------------------------------------
            // Linear colour space gives physically correct lighting maths
            // (matters for the Gouraud vs Phong comparison in Phase 3).
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // --- macOS standalone player -------------------------------------
            // Mono: fastest iteration and needs no extra Hub module.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = DefaultWindowWidth;
            PlayerSettings.defaultScreenHeight = DefaultWindowHeight;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.macRetinaSupport = true;
            PlayerSettings.runInBackground = true;

            // --- Input handling (no public API, so edit the serialized asset) --
            bool needsRestart = SetActiveInputHandler(InputSystemPackageOnly);

            AssetDatabase.SaveAssets();
            Debug.Log(LogPrefix + "Project settings applied (Force Text, Visible Meta Files, " +
                      "Linear, Mono, windowed " + DefaultWindowWidth + "x" + DefaultWindowHeight + ").");

            if (needsRestart && !Application.isBatchMode &&
                EditorUtility.DisplayDialog("AlgoXR Setup",
                    "Active Input Handling was switched to 'Input System Package (New)'.\n" +
                    "Unity must restart for this to take effect.", "Restart now", "Later"))
            {
                EditorApplication.OpenProject(Directory.GetCurrentDirectory());
            }
        }

        /// <summary>Returns true if the value changed (an Editor restart is required).</summary>
        private static bool SetActiveInputHandler(int value)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning(LogPrefix + "Could not load ProjectSettings.asset; set " +
                                 "Player ▸ Other Settings ▸ Active Input Handling manually.");
                return false;
            }

            var serialized = new SerializedObject(assets[0]);
            SerializedProperty prop = serialized.FindProperty(ActiveInputHandlerProperty);
            if (prop == null || prop.intValue == value)
            {
                return false;
            }

            prop.intValue = value;
            serialized.ApplyModifiedProperties();
            return true;
        }

        // =====================================================================
        // 2. Packages
        // =====================================================================
        [MenuItem(MenuRoot + "2. Install Packages", priority = 2)]
        public static void InstallPackages()
        {
            if (s_installRequest != null && !s_installRequest.IsCompleted)
            {
                Debug.LogWarning(LogPrefix + "A package install is already running.");
                return;
            }

            List<string> missing = GetMissingPackages();
            if (missing.Count == 0)
            {
                Debug.Log(LogPrefix + "All required packages are already installed.");
                return;
            }

            Debug.Log(LogPrefix + "Installing: " + string.Join(", ", missing) +
                      " (Unity will recompile; accept any prompts).");
            s_installRequest = Client.AddAndRemove(missing.ToArray(), null);
            EditorApplication.update += PollInstallRequest;
        }

        private static void PollInstallRequest()
        {
            if (s_installRequest == null || !s_installRequest.IsCompleted)
            {
                return;
            }

            EditorApplication.update -= PollInstallRequest;
            if (s_installRequest.Status == StatusCode.Success)
            {
                Debug.Log(LogPrefix + "Packages installed. Next: AlgoXR ▸ Setup ▸ 3. Import XRI Samples.");
            }
            else
            {
                Debug.LogError(LogPrefix + "Package install failed: " + s_installRequest.Error?.message);
            }
            s_installRequest = null;
        }

        private static List<string> GetMissingPackages()
        {
            var installed = new HashSet<string>();
            foreach (PackageInfo info in PackageInfo.GetAllRegisteredPackages())
            {
                installed.Add(info.name);
            }

            var missing = new List<string>();
            foreach (string package in RequiredPackages)
            {
                if (!installed.Contains(package))
                {
                    missing.Add(package);
                }
            }
            return missing;
        }

        // =====================================================================
        // 3. XRI samples (Starter Assets + XR Device Simulator)
        // =====================================================================
        [MenuItem(MenuRoot + "3. Import XRI Samples", priority = 3)]
        public static void ImportXriSamples()
        {
            var available = new Dictionary<string, Sample>();
            foreach (Sample sample in Sample.FindByPackage(XriPackage, null))
            {
                available[sample.displayName] = sample;
            }

            if (available.Count == 0)
            {
                Debug.LogError(LogPrefix + "XR Interaction Toolkit not found. Run step 2 first.");
                return;
            }

            foreach (string name in XriSamples)
            {
                if (!available.TryGetValue(name, out Sample sample))
                {
                    Debug.LogWarning(LogPrefix + "Sample '" + name + "' not found. Import it via " +
                                     "Package Manager ▸ XR Interaction Toolkit ▸ Samples.");
                    continue;
                }

                if (sample.isImported)
                {
                    Debug.Log(LogPrefix + "Sample already imported: " + name);
                    continue;
                }

                sample.Import();
                Debug.Log(LogPrefix + "Imported sample: " + name + " → " + sample.importPath);
            }
        }

        // =====================================================================
        // Batch-mode entry points (command line, no Editor window)
        //   Unity -batchmode -quit -projectPath AlgoXR \
        //         -executeMethod AlgoXR.EditorTools.AlgoXRProjectSetup.BatchStage1
        // Stage 1 = settings + packages. Stage 2 (a fresh launch, after the new
        // packages compiled) = samples + verify.
        // =====================================================================
        private const int PackagePollMilliseconds = 200;

        public static void BatchStage1()
        {
            ApplyProjectSettings();

            List<string> missing = GetMissingPackages();
            if (missing.Count > 0)
            {
                Debug.Log(LogPrefix + "Installing: " + string.Join(", ", missing));
                AddAndRemoveRequest request = Client.AddAndRemove(missing.ToArray(), null);
                // Package Manager runs out-of-process, so blocking here is safe in batch mode.
                while (!request.IsCompleted)
                {
                    System.Threading.Thread.Sleep(PackagePollMilliseconds);
                }
                if (request.Status != StatusCode.Success)
                {
                    Debug.LogError(LogPrefix + "Package install failed: " + request.Error?.message);
                    EditorApplication.Exit(1);
                }
            }
            Debug.Log(LogPrefix + "BatchStage1 complete.");
        }

        public static void BatchStage2()
        {
            ImportXriSamples();
            AssetDatabase.Refresh();
            VerifySetup();
        }

        // =====================================================================
        // macOS build (Intel + Apple Silicon "universal" app)
        //   Menu, or:  Unity -batchmode -quit -projectPath AlgoXR \
        //     -executeMethod AlgoXR.EditorTools.AlgoXRProjectSetup.BuildMacOS
        // =====================================================================
        private const string MacBuildPath = "../Builds/macOS/AlgoXR.app"; // relative to AlgoXR/

        /// <summary>
        /// iCloud "Desktop &amp; Documents" sync makes conflict copies such as
        /// "Library/BuildPlayerData/Player/TypeDb-All 2.json". Unity loads every TypeDb file,
        /// so an OLD copy registers stale class layouts first: the build then serialises
        /// assets with missing fields (e.g. AppConfig.cameraArScene came out empty) and logs
        /// thousands of "TypeDB: Class … already registered" errors. Library is a cache,
        /// so deleting the copies is safe. PackageCache is skipped: packages ship real files
        /// named like "Round Radius 4.png".
        /// </summary>
        private static void RemoveSyncDuplicatesFromLibrary()
        {
            string library = System.IO.Path.GetFullPath("Library");
            var duplicate = new System.Text.RegularExpressions.Regex(@" \d+(\.[^/\\]+)?$");
            int removed = 0;
            foreach (string path in new List<string>(System.IO.Directory.EnumerateFileSystemEntries(library, "* *", System.IO.SearchOption.AllDirectories)))
            {
                if (path.Contains("/PackageCache/") || !duplicate.IsMatch(System.IO.Path.GetFileName(path))) continue;
                try
                {
                    if (System.IO.Directory.Exists(path)) System.IO.Directory.Delete(path, true);
                    else if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                    removed++;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning(LogPrefix + "Could not remove " + path + ": " + e.Message);
                }
            }
            if (removed > 0) Debug.Log(LogPrefix + $"Removed {removed} iCloud duplicate file(s) from Library before building.");
        }

        [MenuItem(MenuRoot + "Build macOS (Universal)", priority = 40)]
        public static void BuildMacOS()
        {
            // Without this, an Apple Silicon Mac builds an arm64-only app that
            // won't run on Intel Macs (e.g. a lab or examiner's machine).
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.x64ARM64;
            // Camera AR mode uses WebCamTexture; Unity refuses to build without this text
            // (it becomes NSCameraUsageDescription, shown in the macOS permission prompt).
            PlayerSettings.iOS.cameraUsageDescription = MacBuildPostprocessor.CameraReason;

            RemoveSyncDuplicatesFromLibrary();

            var scenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    scenes.Add(scene.path);
                }
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = MacBuildPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            };

            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log(LogPrefix + "macOS build " + summary.result + " → " + summary.outputPath +
                      " (" + (summary.totalSize / (1024 * 1024)) + " MB, " + summary.totalErrors + " errors)");

            if (Application.isBatchMode && summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }

        // =====================================================================
        // Verify
        // =====================================================================
        [MenuItem(MenuRoot + "Verify Setup", priority = 20)]
        public static void VerifySetup()
        {
            int problems = 0;
            Debug.Log(LogPrefix + "Unity " + Application.unityVersion + " on " + SystemInfo.operatingSystem +
                      ", graphics: " + SystemInfo.graphicsDeviceType);

            problems += Check(Application.unityVersion.StartsWith("6000"),
                "Unity 6 editor", "Expected Unity 6 (6000.x). Open the project with a Unity 6 LTS editor.");

            // currentRenderPipeline = the active Quality level's pipeline asset if set
            // (the Universal 3D template assigns PC_RPAsset / Mobile_RPAsset per level),
            // otherwise Graphics ▸ Default Render Pipeline.
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            problems += Check(pipeline != null && pipeline.GetType().Name.Contains("Universal"),
                "URP is the active render pipeline (" + (pipeline != null ? pipeline.name : "none") + ")",
                "Assign a URP asset in Project Settings ▸ Quality (per level) or ▸ Graphics (default).");

            problems += Check(EditorSettings.serializationMode == SerializationMode.ForceText,
                "Asset Serialization = Force Text", "Run step 1.");
            problems += Check(VersionControlSettings.mode == "Visible Meta Files",
                "Version Control = Visible Meta Files", "Run step 1.");

            List<string> missing = GetMissingPackages();
            problems += Check(missing.Count == 0, "Required packages installed",
                "Missing: " + string.Join(", ", missing) + ". Run step 2.");

            var missingFolders = new List<string>();
            foreach (string folder in ProjectFolders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    missingFolders.Add(folder);
                }
            }
            problems += Check(missingFolders.Count == 0, "Folder structure present",
                "Missing: " + string.Join(", ", missingFolders) + ". Re-run Tools/bootstrap_unity.sh.");

            if (problems == 0)
            {
                Debug.Log(LogPrefix + "✅ All checks passed. Deliverable 1 setup is complete.");
            }
            else
            {
                Debug.LogWarning(LogPrefix + "❌ " + problems + " check(s) failed. See messages above.");
            }
        }

        /// <summary>Logs a pass/fail line; returns 1 on failure so callers can count problems.</summary>
        private static int Check(bool ok, string label, string fix)
        {
            if (ok)
            {
                Debug.Log(LogPrefix + "  ✔ " + label);
                return 0;
            }
            Debug.LogWarning(LogPrefix + "  ✘ " + label + " — " + fix);
            return 1;
        }
    }
}
