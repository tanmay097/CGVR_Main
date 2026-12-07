using UnityEditor;
using UnityEngine;

namespace AlgoXR.EditorTools
{
    /// <summary>AlgoXR ▸ Setup ▸ List Cameras — shows which cameras Unity can see (is the iPhone there?).</summary>
    public static class CameraTools
    {
        [MenuItem("AlgoXR/Setup/List Cameras", priority = 30)]
        public static void ListCameras()
        {
            WebCamDevice[] devices = WebCamTexture.devices;
            var sb = new System.Text.StringBuilder($"[AlgoXR Setup] {devices.Length} camera(s):");
            foreach (WebCamDevice d in devices)
            {
                sb.Append($"\n  • {d.name}  (kind: {d.kind}, front-facing: {d.isFrontFacing})");
            }
            if (devices.Length == 0) sb.Append("\n  none — check System Settings > Privacy & Security > Camera.");
            Debug.Log(sb.ToString());
        }
    }
}
