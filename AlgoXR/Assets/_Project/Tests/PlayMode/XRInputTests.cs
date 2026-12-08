using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AlgoXR.Algorithms;
using AlgoXR.App;
using AlgoXR.Core;
using AlgoXR.Input;
using AlgoXR.Rendering;
using AlgoXR.XR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace AlgoXR.Tests
{
    /// <summary>
    /// "New input" through each mode's real device path — mouse clicks, touchscreen
    /// taps, a controller trigger — instead of calling InputRouter directly.
    /// </summary>
    public class XRInputTests
    {
        private Touchscreen _touchscreen;
        private Mouse _mouse;
        private int _touchId;
        private InputSettings _savedSettings;

        [SetUp]
        public void SetUp()
        {
            // Batch-mode runs have no window focus; without this the Input System disables devices.
            _savedSettings = InputSystem.settings;
            var settings = Object.Instantiate(_savedSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
        }

        [TearDown]
        public void TearDown()
        {
            if (_touchscreen != null) InputSystem.RemoveDevice(_touchscreen);
            _touchscreen = null;
            if (_mouse != null) InputSystem.RemoveDevice(_mouse);
            _mouse = null;
            if (_savedSettings != null) InputSystem.settings = _savedSettings;
        }

        private IEnumerator Tap(Vector2 screenPosition)
        {
            int id = ++_touchId;
            InputSystem.QueueStateEvent(_touchscreen, new TouchState { touchId = id, phase = TouchPhase.Began, position = screenPosition });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_touchscreen, new TouchState { touchId = id, phase = TouchPhase.Ended, position = screenPosition });
            yield return null;
            yield return null;
        }

        private static IEnumerator LoadScene(string scene)
        {
            AppSession.AlgorithmId = AlgorithmIds.Bresenham;
            AppSession.GridSize = 20;
            AppSession.PendingNotice = null;
            SceneManager.LoadScene(scene);
            for (int i = 0; i < 10; i++) yield return null;
        }

        private static Button NewInputButton(WorkspaceController ws) =>
            ws.UI.Canvas.GetComponentsInChildren<Button>(true).First(b => b.name == "Clear");

        private IEnumerator Click(Vector2 screenPosition)
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = screenPosition });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = screenPosition }.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = screenPosition });
            yield return null;
            yield return null;
        }

        /// <summary>Cells of <paramref name="grid"/> on screen and not under any UI element.</summary>
        private static List<Vector2Int> VisibleCells(Camera cam, GridView grid)
        {
            var visible = new List<Vector2Int>();
            var results = new List<RaycastResult>();
            for (int y = 2; y < grid.Size - 2; y++)
            {
                for (int x = 2; x < grid.Size - 2; x++)
                {
                    var cell = new Vector2Int(x, y);
                    Vector3 sp = cam.WorldToScreenPoint(grid.CellToWorld(cell));
                    if (sp.z <= 0f || sp.x < 0f || sp.y < 0f || sp.x > Screen.width || sp.y > Screen.height) continue;
                    results.Clear();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = sp }, results);
                    if (results.Count == 0) visible.Add(cell);
                }
            }
            return visible;
        }

        [UnityTest]
        public IEnumerator Mouse_NewInputButton_ThenClicksOnCells_StartRun([Values("Desktop", "CameraAR")] string scene)
        {
            yield return LoadScene(scene);
            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            ws.UI.CloseDialog();
            Camera cam = Camera.main;
            _mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.EnableDevice(_mouse);
            yield return null;

            var picked = new List<Vector2Int>();
            Object.FindAnyObjectByType<InputRouter>().OnCellSelected += (_, cell) => picked.Add(cell);

            NewInputButton(ws).onClick.Invoke();
            Assert.IsFalse(ws.Player.HasRun, "'New input' clears the run and waits for cells");

            // The side panels cover parts of the board on the small batch-mode screen: use visible cells.
            List<Vector2Int> clear = VisibleCells(cam, ws.PrimaryGrid);
            Assert.GreaterOrEqual(clear.Count, 2, "some board cells are not hidden behind the UI");
            Vector2Int a = clear[0];
            Vector2Int b = clear[clear.Count - 1];
            yield return Click(cam.WorldToScreenPoint(ws.PrimaryGrid.CellToWorld(a)));
            yield return Click(cam.WorldToScreenPoint(ws.PrimaryGrid.CellToWorld(b)));

            CollectionAssert.AreEqual(new[] { a, b }, picked, "each click picks the cell under it");
            Assert.IsTrue(ws.Player.HasRun, "two picked points start a Bresenham run");
        }

        [UnityTest]
        public IEnumerator VR_NewInputButton_ThenTriggerOnCells_StartRun()
        {
            yield return LoadScene("VR");
            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            var picked = new List<Vector2Int>();
            Object.FindAnyObjectByType<InputRouter>().OnCellSelected += (_, cell) => picked.Add(cell);

            // The button itself is pressed with the trigger through XRUIInputModule; that part
            // of XRI is not ours, so raise its click and test the board picking that follows.
            NewInputButton(ws).onClick.Invoke();
            Assert.IsFalse(ws.Player.HasRun, "'New input' clears the run and waits for cells");

            // A stand-in controller: a ray interactor whose trigger ("activate") we drive by hand.
            var hand = new GameObject("Test Controller");
            hand.SetActive(false);
            var ray = hand.AddComponent<XRRayInteractor>();
            var trigger = new XRInputButtonReader("Test Trigger", null, false, XRInputButtonReader.InputSourceMode.ManualValue);
            ray.activateInput = trigger;
            ray.selectInput = new XRInputButtonReader("Test Grip", null, false, XRInputButtonReader.InputSourceMode.ManualValue);
            hand.SetActive(true);
            Vector3 handPosition = new Vector3(0.2f, 1.2f, 0.2f);

            var cells = new[] { new Vector2Int(3, 4), new Vector2Int(15, 12) };
            foreach (Vector2Int cell in cells)
            {
                Vector3 target = ws.PrimaryGrid.CellToWorld(cell);
                hand.transform.SetPositionAndRotation(handPosition, Quaternion.LookRotation(target - handPosition));
                for (int i = 0; i < 3; i++) yield return null; // let the ray hover the board
                trigger.QueueManualState(true, 1f, true, false);
                yield return null;
                yield return null;
                trigger.QueueManualState(false, 0f, false, true);
                yield return null;
                yield return null;
            }

            Object.Destroy(hand);
            CollectionAssert.AreEqual(cells, picked, "pulling the trigger picks the cell under the controller ray");
            Assert.IsTrue(ws.Player.HasRun, "two picked points start a Bresenham run");
        }

        [UnityTest]
        public IEnumerator AR_NewInputButton_ThenTapsOnCells_StartRun()
        {
            AppSession.AlgorithmId = AlgorithmIds.Bresenham;
            AppSession.GridSize = 20;
            AppSession.PendingNotice = null;
            SceneManager.LoadScene("AR");
            for (int i = 0; i < 10; i++) yield return null;

            var bootstrap = Object.FindAnyObjectByType<ARSessionBootstrap>();
            string failure = null;
            bootstrap.Unsupported += r => failure = r;
            for (float t = 0f; !bootstrap.IsReady && failure == null && t < 15f; t += Time.unscaledDeltaTime) yield return null;

            var ws = Object.FindAnyObjectByType<WorkspaceController>();
            ws.UI.CloseDialog(); // "AR unsupported" dialog, if the simulator didn't start in batch mode
            var touch = Object.FindAnyObjectByType<ARTouchController>();
            Camera cam = Camera.main;

            // Place the board as a tap on a table 0.4 m below / 0.6 m in front of the camera would.
            Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            touch.PlaceAt(cam.transform.position + forward * 0.6f + Vector3.down * 0.4f, Quaternion.LookRotation(forward, Vector3.up));
            cam.transform.LookAt(ws.PrimaryGrid.transform.position);
            yield return null;

            _touchscreen = InputSystem.AddDevice<Touchscreen>();
            InputSystem.EnableDevice(_touchscreen);
            yield return null;

            var picked = new List<Vector2Int>();
            Object.FindAnyObjectByType<InputRouter>().OnCellSelected += (_, cell) => picked.Add(cell);

            Button newInput = ws.UI.Canvas.GetComponentsInChildren<Button>(true).First(b => b.name == "Clear");
            yield return Tap(RectTransformUtility.WorldToScreenPoint(null, newInput.transform.position));
            Assert.IsFalse(ws.Player.HasRun, "tapping 'New input' clears the run and waits for cells");
            Assert.IsEmpty(picked, "the button tap must not also pick a cell");

            var a = new Vector2Int(3, 4);
            var b = new Vector2Int(15, 12);
            yield return Tap(cam.WorldToScreenPoint(ws.PrimaryGrid.CellToWorld(a)));
            yield return Tap(cam.WorldToScreenPoint(ws.PrimaryGrid.CellToWorld(b)));

            CollectionAssert.AreEqual(new[] { a, b }, picked, "each tap picks the cell under it");
            Assert.IsTrue(ws.Player.HasRun, "two picked points start a Bresenham run");
        }
    }
}
