using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AlgoXR.Tests
{
    /// <summary>
    /// Renders a camera (including screen-space UI, temporarily switched to camera
    /// space) to a PNG in CGVR/Builds/screenshots — lets batch-mode tests produce
    /// images for review without a visible Game view.
    /// </summary>
    public static class ScreenshotUtil
    {
        public const int Width = 1600;
        public const int Height = 900;

        public static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "screenshots"));

        public static string Capture(Camera cam, string name)
        {
            Directory.CreateDirectory(Folder);
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };

            var switched = new List<Canvas>();
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = cam.nearClipPlane + 0.05f;
                    switched.Add(c);
                }
            }

            // Instanced voxels are queued per frame in LateUpdate; queue them for this manual render.
            foreach (AlgoXR.Rendering.GridView grid in Object.FindObjectsByType<AlgoXR.Rendering.GridView>(FindObjectsSortMode.None))
            {
                grid.SubmitDraw();
            }

            RenderTexture previous = cam.targetTexture;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = previous;

            foreach (Canvas c in switched)
            {
                c.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            string path = Path.Combine(Folder, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Debug.Log("[AlgoXR Test] Screenshot: " + path);
            return path;
        }
    }
}
