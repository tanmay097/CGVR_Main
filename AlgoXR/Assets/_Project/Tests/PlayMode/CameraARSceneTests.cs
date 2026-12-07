using System.Collections;
using AlgoXR.Algorithms;
using AlgoXR.App;
using AlgoXR.Core;
using AlgoXR.Input;
using AlgoXR.Rendering;
using AlgoXR.XR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AlgoXR.Tests
{
    /// <summary>
    /// Camera AR mode (iPhone Continuity Camera background). No real camera is opened:
    /// a generated "table" picture stands in for the video, and the user's saved
    /// calibration is never touched.
    /// </summary>
    public class CameraARSceneTests
    {
        [SetUp]
        public void SetUp()
        {
            WebcamBackground.DisableCamera = true;
            CameraARController.SuppressPersistence = true;
        }

        [TearDown]
        public void TearDown()
        {
            WebcamBackground.DisableCamera = false;
            CameraARController.SuppressPersistence = false;
        }

        private static IEnumerator Load(string algorithmId)
        {
            AppSession.AlgorithmId = algorithmId;
            AppSession.GridSize = 20;
            AppSession.PendingNotice = null;
            SceneManager.LoadScene("CameraAR");
            for (int i = 0; i < 10; i++) yield return null;
        }

        /// <summary>A wood-coloured table with a perspective-ish plank pattern.</summary>
        private static Texture2D FakeTablePhoto()
        {
            const int w = 640, h = 360;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool table = y < h * 0.62f;
                    float plank = Mathf.Repeat((x - w * 0.5f) / (1f + (h - y) * 0.01f), 60f) < 2f ? 0.8f : 1f;
                    pixels[y * w + x] = table
                        ? new Color(0.55f, 0.38f, 0.24f) * plank
                        : Color.Lerp(new Color(0.78f, 0.80f, 0.82f), new Color(0.6f, 0.62f, 0.66f), (y - h * 0.62f) / (h * 0.38f));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        [UnityTest]
        public IEnumerator CameraAR_PlacesBoardFromSettings_AndLaptopChangesMoveIt()
        {
            yield return Load(AlgorithmIds.Bresenham);
            var ar = Object.FindAnyObjectByType<CameraARController>();
            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            Assert.IsNotNull(ar, "CameraARController in scene");
            Assert.AreEqual(AppMode.CameraAR, ws.Mode);
            Transform board = ws.PrimaryGrid.transform.parent;
            Camera cam = Camera.main;

            var defaults = new CameraARSettings();
            Assert.That(Vector3.Distance(board.position, new Vector3(0f, 0f, defaults.boardDistance)), Is.LessThan(1e-4f));
            Assert.That(board.localScale.x, Is.EqualTo(defaults.boardSize).Within(1e-4f));
            Assert.That(cam.transform.position.y, Is.EqualTo(defaults.cameraHeight).Within(1e-4f));
            Assert.IsTrue(ar.PanelVisible, "settings panel opens on first run");

            // The laptop panel changes settings → the scene follows.
            CameraARSettings s = ar.Settings.Clone();
            s.boardX = 0.1f;
            s.boardDistance = 0.5f;
            s.boardYaw = 30f;
            s.boardSize = 0.2f;
            s.cameraTilt = 45f;
            ar.SetSettings(s);
            yield return null;
            Assert.That(Vector3.Distance(board.position, new Vector3(0.1f, 0f, 0.5f)), Is.LessThan(1e-4f));
            Assert.That(board.eulerAngles.y, Is.EqualTo(30f).Within(0.01f));
            Assert.That(board.localScale.x, Is.EqualTo(0.2f).Within(1e-4f));
            Assert.That(cam.transform.eulerAngles.x, Is.EqualTo(45f).Within(0.01f));

            // Cells are still picked through the real ray path with the AR camera.
            GridView grid = ws.PrimaryGrid;
            var router = Object.FindAnyObjectByType<InputRouter>();
            foreach (Vector2Int cell in new[] { new Vector2Int(2, 3), new Vector2Int(15, 11) })
            {
                Vector3 target = grid.CellToWorld(cell);
                Assert.IsTrue(router.TrySelect(new Ray(cam.transform.position, (target - cam.transform.position).normalized)),
                    "ray from the AR camera hits cell " + cell);
                yield return null;
            }
            Assert.IsTrue(ws.Player.HasRun, "two clicks started a Bresenham run");

            ar.TogglePanel();
            Assert.IsFalse(ar.PanelVisible);
        }

        [UnityTest]
        public IEnumerator CameraAR_DrawsBoardOverCameraImage()
        {
            yield return Load(AlgorithmIds.ScanlineFill);
            var ar = Object.FindAnyObjectByType<CameraARController>();
            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            Object.FindAnyObjectByType<WebcamBackground>().ShowStill(FakeTablePhoto());
            ar.TogglePanel(); // panel open, like on first launch
            ar.TogglePanel();
            CameraARSettings s = ar.Settings.Clone();
            s.boardDistance = 0.55f;
            s.cameraTilt = 38f;
            ar.SetSettings(s);
            for (int i = 0; i < 200 && ws.Player.StepForward(); i++) { }
            yield return null;
            yield return null;
            ScreenshotUtil.Capture(Camera.main, "33-camera-ar");

            ar.TogglePanel();
            yield return null;
            ScreenshotUtil.Capture(Camera.main, "33b-camera-ar-settings");
        }
    }
}
