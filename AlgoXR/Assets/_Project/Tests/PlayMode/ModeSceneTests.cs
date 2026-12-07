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
    /// End-to-end checks: each scene loads, the workspace runs algorithms through the
    /// real input path (InputRouter ray-casts), and screenshots are saved for review.
    /// </summary>
    public class ModeSceneTests
    {
        private static IEnumerator Load(string scene, string algorithmId = AlgorithmIds.Bresenham)
        {
            AppSession.AlgorithmId = algorithmId;
            AppSession.GridSize = 20;
            AppSession.PendingNotice = null;
            SceneManager.LoadScene(scene);
            for (int i = 0; i < 10; i++) yield return null;
        }

        private static int CountTag(GridView grid, CellTag tag)
        {
            int n = 0;
            for (int y = 0; y < grid.Size; y++)
                for (int x = 0; x < grid.Size; x++)
                    if (grid.Model.PersistentAt(new Vector2Int(x, y)) == tag) n++;
            return n;
        }

        private static Ray RayToCell(Camera cam, GridView grid, Vector2Int cell)
        {
            Vector3 target = grid.CellToWorld(cell);
            return new Ray(cam.transform.position, (target - cam.transform.position).normalized);
        }

        [UnityTest]
        public IEnumerator MainMenu_Loads()
        {
            yield return Load("MainMenu");
            Assert.IsNotNull(Object.FindAnyObjectByType<MainMenuController>());
            ScreenshotUtil.Capture(Camera.main, "01-main-menu");
        }

        [UnityTest]
        public IEnumerator Desktop_DemoRunsToCompletion_AndStepBackWorks()
        {
            yield return Load("Desktop");
            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            Assert.IsNotNull(ws);
            AlgorithmPlayer player = ws.Player;
            Assert.IsTrue(player.HasRun, "demo input loaded on start");

            for (int i = 0; i < 9; i++) player.StepForward();
            yield return null;
            ScreenshotUtil.Capture(Camera.main, "02-desktop-bresenham-midway");

            while (player.StepForward()) { }
            yield return null;
            int on = CountTag(ws.PrimaryGrid, CellTag.On);
            Assert.AreEqual(16, on, "demo Bresenham line (2,3)→(17,12) has max(15,9)+1 = 16 pixels");

            player.StepBack();
            player.StepBack();
            yield return null;
            Assert.AreEqual(15, CountTag(ws.PrimaryGrid, CellTag.On), "step back removes the last pixel");
            ScreenshotUtil.Capture(Camera.main, "03-desktop-bresenham-stepback");
        }

        [UnityTest]
        public IEnumerator Desktop_MouseStyleInput_SelectsCellsAndRuns()
        {
            yield return Load("Desktop", AlgorithmIds.Dda);
            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            var router = Object.FindAnyObjectByType<InputRouter>();
            Camera cam = Camera.main;

            Assert.IsTrue(router.TrySelect(RayToCell(cam, ws.PrimaryGrid, new Vector2Int(1, 18))), "ray hits the board");
            yield return null;
            Assert.IsTrue(router.TrySelect(RayToCell(cam, ws.PrimaryGrid, new Vector2Int(18, 2))));
            yield return null;

            Assert.IsTrue(ws.Player.IsPlaying, "two clicks complete the input and auto-play");
            while (ws.Player.StepForward()) { }
            yield return null;
            Assert.AreEqual(18, CountTag(ws.PrimaryGrid, CellTag.On), "DDA from (1,18) to (18,2): 17+1 pixels");
            ScreenshotUtil.Capture(cam, "04-desktop-dda-user-input");
        }

        [UnityTest]
        public IEnumerator Desktop_EveryAlgorithm_RunsWithoutErrors()
        {
            yield return Load("Desktop");
            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            var ui = ws.UI;
            int index = 5;
            foreach (string id in AlgorithmRegistry.AllIds)
            {
                AppSession.AlgorithmId = id;
                SceneManager.LoadScene("Desktop");
                for (int i = 0; i < 5; i++) yield return null;
                ws = Object.FindAnyObjectByType<WorkspaceController>();
                int steps = 0;
                while (ws.Player.StepForward() && steps < 5000) steps++;
                yield return null;
                Assert.Greater(steps, 1, id + " produced steps");
                ScreenshotUtil.Capture(Camera.main, $"{index++:00}-desktop-{id}");
            }
        }

        [UnityTest]
        public IEnumerator Desktop_CompareMode_ShowsTwoBoards()
        {
            yield return Load("Desktop", AlgorithmIds.Dda);
            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            var toggle = GameObject.Find("Compare").GetComponent<UnityEngine.UI.Toggle>();
            toggle.isOn = true;
            yield return null;
            Assert.AreEqual(2, ws.Player.LaneCount, "DDA + Bresenham lanes");
            while (ws.Player.StepForward()) { }
            yield return null;
            ScreenshotUtil.Capture(Camera.main, "30-desktop-compare-dda-bresenham");
        }

        [UnityTest]
        public IEnumerator VR_SceneLoads_AndRaySelectsCells()
        {
            yield return Load("VR", AlgorithmIds.MidpointCircle);
            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            Assert.IsNotNull(ws);
            Assert.IsNotNull(Object.FindAnyObjectByType<VRCellSelector>(), "board has VR selector");
            for (int i = 0; i < 12; i++) ws.Player.StepForward();
            yield return null;

            // Controller-style ray from roughly hand height onto the board.
            var router = Object.FindAnyObjectByType<InputRouter>();
            Vector3 hand = new Vector3(0.2f, 1.2f, 0.2f);
            Vector3 target = ws.PrimaryGrid.CellToWorld(new Vector2Int(5, 5));
            Assert.IsTrue(router.TrySelect(new Ray(hand, (target - hand).normalized)), "VR ray hits the board");

            Camera cam = Camera.main;
            Assert.IsNotNull(cam, "XR rig camera is tagged MainCamera");
            // Place the (tracked) camera where a standing user's head would be for the screenshot.
            cam.transform.SetPositionAndRotation(new Vector3(0f, 1.65f, -0.35f), Quaternion.Euler(22f, 0f, 0f));
            ScreenshotUtil.Capture(cam, "31-vr-scene");

            // Second view: turn towards the world-space UI panel behind the board.
            Transform panel = GameObject.Find("UI Canvas (World)").transform;
            Assert.Greater(panel.position.y, 1.2f, "VR panel floats at eye height");
            cam.transform.position = new Vector3(0f, 1.6f, -0.6f);
            cam.transform.LookAt(panel.position + Vector3.down * 0.25f);
            ScreenshotUtil.Capture(cam, "31b-vr-ui-panel");
        }

        [UnityTest]
        public IEnumerator AR_SceneStarts_AndBoardCanBePlaced()
        {
            yield return Load("AR", AlgorithmIds.FloodFill);
            var bootstrap = Object.FindAnyObjectByType<ARSessionBootstrap>();
            Assert.IsNotNull(bootstrap);
            string failure = null;
            bootstrap.Unsupported += r => failure = r;
            float t = 0f;
            while (!bootstrap.IsReady && failure == null && t < 15f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Debug.Log($"[AlgoXR Test] AR ready={bootstrap.IsReady} failure={failure ?? "none"} after {t:0.0}s");

            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            Transform workspace = ws.PrimaryGrid.transform.parent;
            Camera cam = Camera.main;
            // Simulate a placement 0.6 m in front of the camera on a table 0.4 m below it.
            workspace.gameObject.SetActive(true);
            workspace.position = cam.transform.position + cam.transform.forward * 0.6f + Vector3.down * 0.4f;
            for (int i = 0; i < 60; i++) ws.Player.StepForward();
            yield return null;
            ScreenshotUtil.Capture(cam, "32-ar-scene");
            Assert.IsTrue(bootstrap.IsReady || failure != null, "AR either starts or reports a reason");
        }
    }
}
