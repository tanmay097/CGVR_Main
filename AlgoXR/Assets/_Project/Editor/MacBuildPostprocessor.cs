using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;

namespace AlgoXR.EditorTools
{
    /// <summary>
    /// After a macOS build, adds the Info.plist keys Camera AR mode needs:
    ///  - NSCameraUsageDescription: without it macOS terminates the app the moment it
    ///    opens a camera (and never shows the permission prompt).
    ///  - NSCameraUseContinuityCameraDeviceType: without it macOS hides iPhone
    ///    Continuity Cameras from the app's camera list.
    /// Editing Info.plist breaks the bundle's code signature, so the app is re-signed
    /// ad hoc (fine for running locally; distribution would need a Developer ID).
    /// </summary>
    public sealed class MacBuildPostprocessor : IPostprocessBuildWithReport
    {
        public const string CameraReason =
            "AlgoXR shows the live camera (e.g. your iPhone as a Continuity Camera) behind the 3D board in Camera AR mode.";

        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneOSX) return;
            string app = report.summary.outputPath;
            string plist = Path.Combine(app, "Contents", "Info.plist");
            if (!File.Exists(plist))
            {
                Debug.LogWarning("[AlgoXR Setup] Info.plist not found at " + plist);
                return;
            }

            SetKey(plist, "NSCameraUsageDescription", "string", CameraReason);
            SetKey(plist, "NSCameraUseContinuityCameraDeviceType", "bool", "true");
            // Finder / iCloud extended attributes inside the bundle make codesign refuse
            // ("resource fork, Finder information, or similar detritus not allowed").
            Run("/usr/bin/xattr", $"-cr \"{app}\"");
            if (Run("/usr/bin/codesign", $"--force --deep --sign - \"{app}\"") != 0)
            {
                Debug.LogWarning("[AlgoXR Setup] Re-signing failed; the app may not launch. Run: codesign --force --deep --sign - <app>");
            }
            Debug.Log("[AlgoXR Setup] Added camera usage + Continuity Camera keys to Info.plist and re-signed the app.");
        }

        private static void SetKey(string plist, string key, string type, string value)
        {
            // "Set" fails if the key is missing, then "Add" creates it.
            if (Run("/usr/libexec/PlistBuddy", $"-c \"Set :{key} {Quote(value)}\" \"{plist}\"") != 0)
            {
                Run("/usr/libexec/PlistBuddy", $"-c \"Add :{key} {type} {Quote(value)}\" \"{plist}\"");
            }
        }

        private static string Quote(string value) => value.Contains(" ") ? "'" + value.Replace("'", "") + "'" : value;

        private static int Run(string file, string args)
        {
            var psi = new ProcessStartInfo(file, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            using (Process p = Process.Start(psi))
            {
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0 && !err.Contains("Does Not Exist"))
                {
                    Debug.Log($"[AlgoXR Setup] {Path.GetFileName(file)} {args} → {p.ExitCode}: {err.Trim()}");
                }
                return p.ExitCode;
            }
        }
    }
}
