using System;
using System.Collections.Generic;
using AlgoXR.Core;
using AlgoXR.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace AlgoXR.XR
{
    /// <summary>
    /// AR touch handling:
    ///   • before placement: tap a detected plane → the board is placed there, facing you;
    ///   • after placement:  tap a cell → select it (via the shared InputRouter);
    ///   • two-finger pinch → scale the board (scroll wheel does the same in the Editor).
    /// Plane hits come from ARRaycastManager (ray vs detected planes, not colliders).
    /// </summary>
    public sealed class ARTouchController : MonoBehaviour
    {
        [SerializeField] private AppConfig config;
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private Camera arCamera;
        [SerializeField] private Transform workspace;
        [SerializeField] private InputRouter router;

        private static readonly List<ARRaycastHit> s_hits = new List<ARRaycastHit>();
        private float _pinchStartDistance;
        private float _pinchStartScale;
        private float _baseScale = 1f;
        private float _scaleFactor = 1f;

        public bool IsPlaced { get; private set; }
        public event Action Placed;

        public void Configure(AppConfig appConfig, ARRaycastManager raycaster, ARPlaneManager planes, Camera cam,
                              Transform workspaceRoot, InputRouter inputRouter)
        {
            config = appConfig;
            raycastManager = raycaster;
            planeManager = planes;
            arCamera = cam;
            workspace = workspaceRoot;
            router = inputRouter;
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
            // In the Editor (XR Simulation) the mouse acts as a finger.
            TouchSimulation.Enable();
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            TouchSimulation.Disable();
#endif
            EnhancedTouchSupport.Disable();
        }

        private void Start()
        {
            _baseScale = workspace.localScale.x;
            workspace.gameObject.SetActive(false);
        }

        /// <summary>Hides the board so the next tap places it again.</summary>
        public void ResetPlacement()
        {
            IsPlaced = false;
            workspace.gameObject.SetActive(false);
            SetPlanesVisible(true);
        }

        private void Update()
        {
            var touches = Touch.activeTouches;
            if (touches.Count >= 2)
            {
                HandlePinch(touches[0], touches[1]);
                return;
            }
            _pinchStartDistance = 0f;

#if UNITY_EDITOR
            // Editor stand-in for pinch: scroll wheel scales the board.
            if (Mouse.current != null && IsPlaced)
            {
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) SetScaleFactor(_scaleFactor * (1f + scroll * 0.001f));
            }
#endif

            if (touches.Count == 1 && touches[0].phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                Vector2 position = touches[0].screenPosition;
                if (IsOverUi(touches[0].touchId)) return;

                if (!IsPlaced) TryPlace(position);
                else router.TrySelect(arCamera.ScreenPointToRay(position));
            }
            else if (IsPlaced && touches.Count == 1 && touches[0].isInProgress)
            {
                router.Hover(arCamera.ScreenPointToRay(touches[0].screenPosition));
            }
        }

        private void TryPlace(Vector2 screenPosition)
        {
            if (!raycastManager.Raycast(screenPosition, s_hits, TrackableType.PlaneWithinPolygon))
            {
                return;
            }

            Pose pose = s_hits[0].pose;
            // Face the user: keep only the camera's yaw so the board lies flat on the plane.
            Vector3 toCamera = arCamera.transform.position - pose.position;
            toCamera.y = 0f;
            Quaternion facing = toCamera.sqrMagnitude > 1e-4f
                ? Quaternion.LookRotation(-toCamera.normalized, Vector3.up)
                : pose.rotation;

            PlaceAt(pose.position, facing);
        }

        /// <summary>Puts the board at a pose and switches taps to cell picking.</summary>
        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            workspace.SetPositionAndRotation(position, rotation);
            workspace.gameObject.SetActive(true);
            Physics.SyncTransforms(); // the very next tap must hit the board where it is drawn
            IsPlaced = true;
            SetPlanesVisible(false);
            Placed?.Invoke();
        }

        private void HandlePinch(Touch a, Touch b)
        {
            if (!IsPlaced) return;
            float distance = Vector2.Distance(a.screenPosition, b.screenPosition);
            if (_pinchStartDistance <= 0f)
            {
                _pinchStartDistance = Mathf.Max(1f, distance);
                _pinchStartScale = _scaleFactor;
                return;
            }
            // Scale is proportional to how far the fingers moved apart since the pinch began.
            SetScaleFactor(_pinchStartScale * distance / _pinchStartDistance);
        }

        private void SetScaleFactor(float factor)
        {
            _scaleFactor = Mathf.Clamp(factor, config.arMinScale, config.arMaxScale);
            workspace.localScale = Vector3.one * (_baseScale * _scaleFactor);
        }

        private void SetPlanesVisible(bool visible)
        {
            if (planeManager == null) return;
            foreach (ARPlane plane in planeManager.trackables)
            {
                plane.gameObject.SetActive(visible);
            }
        }

        private static bool IsOverUi(int touchId)
        {
            return EventSystem.current != null &&
                   (EventSystem.current.IsPointerOverGameObject(touchId) || EventSystem.current.IsPointerOverGameObject());
        }
    }
}
