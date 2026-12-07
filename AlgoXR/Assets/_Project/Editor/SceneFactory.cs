using AlgoXR.App;
using AlgoXR.Core;
using AlgoXR.Input;
using AlgoXR.Rendering;
using AlgoXR.UI;
using AlgoXR.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace AlgoXR.EditorTools
{
    /// <summary>
    /// Generates the four scenes. Each mode scene = a camera rig + the shared
    /// workspace (player, router, grids, UI). Editor steps a human would do by hand
    /// (add component X, drag reference Y) are done here in code, so the scenes can
    /// be rebuilt at any time with AlgoXR ▸ Build ▸ Rebuild Content &amp; Scenes.
    /// </summary>
    public static class SceneFactory
    {
        private static readonly Color DesktopBackground = new Color(0.05f, 0.06f, 0.09f);
        private static readonly Color AmbientColor = new Color(0.42f, 0.44f, 0.5f);

        // VR layout (metres): board on a table in front of the user, UI panel behind it.
        private static readonly Vector3 VrBoardPosition = new Vector3(0f, 0.85f, 1.1f);
        private static readonly Vector3 VrCanvasPosition = new Vector3(0f, 1.7f, 2.05f);
        private const float VrCanvasScale = 0.00125f;
        private const float VrCanvasTilt = -8f;

        public static string BuildMainMenu(ProjectAssetFactory.Assets a)
        {
            Scene scene = NewScene();
            Camera cam = CreateCamera("Main Camera", new Vector3(0, 1, -10));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = DesktopBackground;
            CreateEventSystem(xr: false);

            Canvas canvas = UIFactory.CreateCanvas("Menu Canvas", null, worldSpace: false);
            MainMenuUI menu = canvas.gameObject.AddComponent<MainMenuUI>();
            MainMenuController controller = new GameObject("Main Menu").AddComponent<MainMenuController>();
            controller.Configure(a.config, a.catalog, menu);
            EditorUtility.SetDirty(controller);
            return Save(scene, a.config.menuScene);
        }

        public static string BuildDesktop(ProjectAssetFactory.Assets a)
        {
            Scene scene = NewScene();
            CreateLight();
            CreateEventSystem(xr: false);

            Camera cam = CreateCamera("Main Camera", new Vector3(0, 10, -10));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = DesktopBackground;
            var orbit = cam.gameObject.AddComponent<OrbitCameraController>();

            Workspace w = CreateWorkspace(a, AppMode.Desktop, Vector3.zero, a.config.desktopBoardSize, orbit);
            w.root.AddComponent<MouseCellInput>().Configure(w.router, cam);

            Canvas canvas = UIFactory.CreateCanvas("UI Canvas", null, worldSpace: false);
            AttachUi(w, canvas);
            return Save(scene, a.config.desktopScene);
        }

        public static string BuildVR(ProjectAssetFactory.Assets a)
        {
            Scene scene = NewScene();
            CreateLight();
            CreateEventSystem(xr: true);
            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

            // Rig from the XRI Starter Assets sample: XR Origin + camera + two controllers
            // with Near-Far interactors (ray + direct grab, also drive world-space UI).
            GameObject rigPrefab = EditorAssetUtil.FindPrefab("XR Origin (XR Rig)");
            GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.transform.position = Vector3.zero;
            Camera cam = rig.GetComponentInChildren<Camera>(true);

            // XR Device Simulator: fake HMD + controllers driven by mouse/keyboard.
            GameObject simPrefab = EditorAssetUtil.FindPrefab("XR Device Simulator");
            if (simPrefab != null) PrefabUtility.InstantiatePrefab(simPrefab);

            CreateLabRoom(a);

            Workspace w = CreateWorkspace(a, AppMode.VR, VrBoardPosition, a.config.vrBoardSize, null);
            foreach (GridView grid in new[] { w.primary, w.compare })
            {
                grid.gameObject.AddComponent<XRSimpleInteractable>();
                grid.gameObject.AddComponent<VRCellSelector>().Configure(w.router);
            }

            // A root canvas's RectTransform position can be reset by the Canvas, so we
            // place a plain parent transform and keep the canvas at its local origin.
            var anchor = new GameObject("UI Anchor").transform;
            anchor.SetPositionAndRotation(VrCanvasPosition, Quaternion.Euler(VrCanvasTilt, 0f, 0f));
            Canvas canvas = UIFactory.CreateCanvas("UI Canvas (World)", anchor, worldSpace: true, eventCamera: cam);
            var canvasRect = (RectTransform)canvas.transform;
            canvasRect.anchoredPosition3D = Vector3.zero;
            canvasRect.localRotation = Quaternion.identity;
            canvasRect.localScale = Vector3.one * VrCanvasScale;
            canvas.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            AttachUi(w, canvas);
            return Save(scene, a.config.vrScene);
        }

        public static string BuildAR(ProjectAssetFactory.Assets a)
        {
            Scene scene = NewScene();
            CreateLight();
            CreateEventSystem(xr: false);

            // AR Session: controls the AR lifecycle. Disabled until ARSessionBootstrap
            // has started the XR loader (see that class for why).
            var sessionGo = new GameObject("AR Session");
            var session = sessionGo.AddComponent<ARSession>();
            session.enabled = false;
            sessionGo.AddComponent<ARInputManager>();

            // XR Origin (AR): origin → Camera Offset → AR Camera.
            var originGo = new GameObject("XR Origin (AR)");
            var origin = originGo.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform, false);
            Camera cam = CreateCamera("Main Camera", Vector3.zero);
            cam.transform.SetParent(offset.transform, false);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 30f;
            var cameraManager = cam.gameObject.AddComponent<ARCameraManager>();
            var background = cam.gameObject.AddComponent<ARCameraBackground>();
            AddPoseDriver(cam.gameObject);
            cameraManager.enabled = false;
            background.enabled = false;
            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offset;

            var planes = originGo.AddComponent<ARPlaneManager>();
            planes.planePrefab = a.planePrefab;
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            planes.enabled = false;
            var raycasts = originGo.AddComponent<ARRaycastManager>();
            raycasts.enabled = false;

            Workspace w = CreateWorkspace(a, AppMode.AR, new Vector3(0, -0.5f, 1f), a.config.arBoardSize, null);
            var bootstrap = w.root.AddComponent<ARSessionBootstrap>();
            bootstrap.Configure(session, new Behaviour[] { cameraManager, background, planes, raycasts });
            var touch = w.root.AddComponent<ARTouchController>();
            touch.Configure(a.config, raycasts, planes, cam, w.workspace, w.router);
            var arMode = w.root.AddComponent<ARModeController>();
            arMode.Configure(w.controller, bootstrap, touch);
            EditorUtility.SetDirty(bootstrap);
            EditorUtility.SetDirty(touch);
            EditorUtility.SetDirty(arMode);

            Canvas canvas = UIFactory.CreateCanvas("UI Canvas", null, worldSpace: false);
            AttachUi(w, canvas);
            return Save(scene, a.config.arScene);
        }

        /// <summary>
        /// Camera AR (macOS): a fixed camera whose background is the iPhone Continuity
        /// Camera video. CameraARController calibrates camera + board from the laptop.
        /// </summary>
        public static string BuildCameraAR(ProjectAssetFactory.Assets a)
        {
            Scene scene = NewScene();
            Light light = CreateLight();
            CreateEventSystem(xr: false);

            Camera cam = CreateCamera("Main Camera", new Vector3(0f, 0.4f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 20f;
            var webcam = cam.gameObject.AddComponent<WebcamBackground>();
            webcam.Configure(cam);

            Workspace w = CreateWorkspace(a, AppMode.CameraAR, new Vector3(0f, 0f, 0.6f), a.config.arBoardSize, null);
            w.root.AddComponent<MouseCellInput>().Configure(w.router, cam);
            var cameraAr = w.root.AddComponent<CameraARController>();
            cameraAr.Configure(w.controller, cam, webcam, w.workspace, light);
            EditorUtility.SetDirty(webcam);
            EditorUtility.SetDirty(cameraAr);

            Canvas canvas = UIFactory.CreateCanvas("UI Canvas", null, worldSpace: false);
            AttachUi(w, canvas);
            return Save(scene, a.config.cameraArScene);
        }

        // ---- Shared building blocks ----------------------------------------------------

        private sealed class Workspace
        {
            public GameObject root;
            public Transform workspace;
            public GridView primary, compare;
            public AlgorithmPlayer player;
            public InputRouter router;
            public WorkspaceController controller;
            public AppMode mode;
            public OrbitCameraController orbit;
        }

        /// <summary>"AlgoXR" (logic) + "Workspace" (scaled board root with two GridViews).</summary>
        private static Workspace CreateWorkspace(ProjectAssetFactory.Assets a, AppMode mode, Vector3 position, float boardSize,
                                                 OrbitCameraController orbit)
        {
            var w = new Workspace { mode = mode, orbit = orbit };
            w.root = new GameObject("AlgoXR");
            w.player = w.root.AddComponent<AlgorithmPlayer>();
            EditorAssetUtil.SetField(w.player, "config", a.config);
            w.router = w.root.AddComponent<InputRouter>();
            w.router.SetConfig(a.config);
            w.controller = w.root.AddComponent<WorkspaceController>();

            w.workspace = new GameObject("Workspace").transform;
            w.workspace.position = position;
            w.workspace.localScale = Vector3.one * boardSize;
            w.primary = CreateGrid("Primary Grid", w.workspace, a.config);
            w.compare = CreateGrid("Compare Grid", w.workspace, a.config);
            w.compare.gameObject.SetActive(false);
            return w;
        }

        private static GridView CreateGrid(string name, Transform parent, AppConfig config)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<BoxCollider>();
            var grid = go.AddComponent<GridView>();
            EditorAssetUtil.SetField(grid, "config", config);
            return grid;
        }

        private static void AttachUi(Workspace w, Canvas canvas)
        {
            WorkspaceUI ui = canvas.gameObject.AddComponent<WorkspaceUI>();
            w.controller.Configure(LoadConfig(), LoadCatalog(), w.mode, w.player, w.router, w.primary, w.compare, ui, w.orbit);
            EditorUtility.SetDirty(w.controller);
            EditorUtility.SetDirty(w.router);
        }

        private static AppConfig LoadConfig() =>
            AssetDatabase.LoadAssetAtPath<AppConfig>($"{EditorAssetUtil.ScriptableObjectsFolder}/AppConfig.asset");

        private static AlgorithmCatalog LoadCatalog() =>
            AssetDatabase.LoadAssetAtPath<AlgorithmCatalog>($"{EditorAssetUtil.ScriptableObjectsFolder}/AlgorithmCatalog.asset");

        private static Scene NewScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = AmbientColor;
            RenderSettings.skybox = null;
            return scene;
        }

        private static string Save(Scene scene, string name)
        {
            EditorAssetUtil.EnsureFolder(EditorAssetUtil.ScenesFolder);
            string path = $"{EditorAssetUtil.ScenesFolder}/{name}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static Camera CreateCamera(string name, Vector3 position)
        {
            var go = new GameObject(name) { tag = "MainCamera" };
            go.transform.position = position;
            var cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            return cam;
        }

        private static Light CreateLight()
        {
            var go = new GameObject("Directional Light");
            go.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            return light;
        }

        private static void CreateEventSystem(bool xr)
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            if (xr)
            {
                // Routes tracked-controller rays AND the mouse into uGUI.
                go.AddComponent<XRUIInputModule>();
            }
            else
            {
                var module = go.AddComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
            }
        }

        /// <summary>Head pose for the AR camera: HMD or hand-held AR device position/rotation.</summary>
        private static void AddPoseDriver(GameObject cameraGo)
        {
            var driver = cameraGo.AddComponent<TrackedPoseDriver>();
            var position = new InputAction("Position", InputActionType.Value, expectedControlType: "Vector3");
            position.AddBinding("<XRHMD>/centerEyePosition");
            position.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotation = new InputAction("Rotation", InputActionType.Value, expectedControlType: "Quaternion");
            rotation.AddBinding("<XRHMD>/centerEyeRotation");
            rotation.AddBinding("<HandheldARInputDevice>/deviceRotation");
            driver.positionInput = new InputActionProperty(position);
            driver.rotationInput = new InputActionProperty(rotation);
            driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        }

        /// <summary>A minimal "graphics lab": floor and a table under the board (VR scale).</summary>
        private static void CreateLabRoom(ProjectAssetFactory.Assets a)
        {
            var room = new GameObject("Graphics Lab");
            Primitive("Floor", room.transform, new Vector3(0, -0.05f, 1f), new Vector3(12f, 0.1f, 12f), a.floorMaterial);
            Primitive("Table Top", room.transform, new Vector3(VrBoardPosition.x, VrBoardPosition.y - 0.04f, VrBoardPosition.z),
                new Vector3(1.5f, 0.06f, 1.5f), a.tableMaterial);
            Primitive("Table Base", room.transform, new Vector3(VrBoardPosition.x, (VrBoardPosition.y - 0.07f) * 0.5f, VrBoardPosition.z),
                new Vector3(0.3f, VrBoardPosition.y - 0.07f, 0.3f), a.tableMaterial);
            Primitive("Back Wall", room.transform, new Vector3(0, 2f, 4.5f), new Vector3(12f, 4f, 0.1f), a.floorMaterial);
        }

        private static void Primitive(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.isStatic = true;
        }
    }
}
