using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AlgoXR.XR
{
    /// <summary>
    /// Live camera "passthrough" for Camera AR mode. Shows a webcam feed — normally an
    /// iPhone used as a Continuity Camera — behind the 3D scene.
    ///
    /// How: a Screen Space – Camera canvas placed near the camera's far plane holds a
    /// RawImage with the WebCamTexture. The UI is drawn in the transparent pass, after
    /// the opaque voxels, with depth testing, so the voxels always appear IN FRONT of
    /// the video. An AspectRatioFitter (Envelope) makes the video fill the window
    /// without stretching, like a phone camera app.
    ///
    /// macOS lists a Continuity Camera only if the app's Info.plist has
    /// NSCameraUseContinuityCameraDeviceType (added by MacBuildPostprocessor).
    /// </summary>
    public sealed class WebcamBackground : MonoBehaviour
    {
        /// <summary>Tests and batch runs set this so no real camera is opened.</summary>
        public static bool DisableCamera;

        [SerializeField] private Camera targetCamera;
        [SerializeField] private int requestedWidth = 1920;
        [SerializeField] private int requestedHeight = 1080;
        [SerializeField] private int requestedFps = 30;

        private WebCamTexture _texture;
        private RawImage _image;
        private AspectRatioFitter _fitter;
        private Canvas _canvas;
        private int _deviceIndex = -1;
        private bool _mirror;
        private float _brightness = 1f;
        private bool _frozen;

        /// <summary>Human-readable state ("Using iPhone Camera", "No camera found"…).</summary>
        public event Action<string> StatusChanged;
        public string Status { get; private set; } = "Starting camera…";
        public string DeviceName => _texture != null ? _texture.deviceName : string.Empty;
        public bool IsRunning => _texture != null && _texture.isPlaying;
        public bool IsFrozen => _frozen;
        /// <summary>Width / height of the video, or 16:9 until the first frame arrives.</summary>
        public float VideoAspect { get; private set; } = 16f / 9f;
        public string PreferredDevice { get; set; } = string.Empty;
        /// <summary>Raised when the user switches camera (to remember the choice).</summary>
        public event Action<string> DeviceChosen;

        public void Configure(Camera cam) => targetCamera = cam;

        private void Awake()
        {
            BuildCanvas();
        }

        private IEnumerator Start()
        {
            if (DisableCamera || Application.isBatchMode)
            {
                SetStatus("Camera disabled (test / batch run).");
                yield break;
            }

            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                SetStatus("Waiting for camera permission…");
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            }
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                SetStatus("Camera permission denied. Allow AlgoXR in System Settings > Privacy & Security > Camera.");
                yield break;
            }

            StartDevice(PickDevice());
        }

        private void OnDestroy()
        {
            if (_texture != null)
            {
                _texture.Stop();
                Destroy(_texture);
            }
        }

        private void Update()
        {
            if (_texture == null || !_texture.isPlaying || !_texture.didUpdateThisFrame || _texture.width < 32) return;

            float aspect = (float)_texture.width / _texture.height;
            if (!Mathf.Approximately(aspect, VideoAspect))
            {
                VideoAspect = aspect;
                _fitter.aspectRatio = aspect;
            }
            bool flipY = _texture.videoVerticallyMirrored;
            _image.uvRect = new Rect(_mirror ? 1f : 0f, flipY ? 1f : 0f, _mirror ? -1f : 1f, flipY ? -1f : 1f);
            _image.rectTransform.localEulerAngles = new Vector3(0f, 0f, -_texture.videoRotationAngle);
        }

        // ---- Public controls (driven by the laptop settings panel) -----------------------

        public void SetMirror(bool mirror) => _mirror = mirror;

        public void SetBrightness(float value)
        {
            _brightness = Mathf.Clamp(value, 0.1f, 1f);
            if (_image != null) _image.color = new Color(_brightness, _brightness, _brightness, 1f);
        }

        /// <summary>Freeze frame: keeps the last image (handy while explaining a step).</summary>
        public void SetFrozen(bool frozen)
        {
            _frozen = frozen;
            if (_texture == null) return;
            if (frozen) _texture.Pause();
            else _texture.Play();
        }

        public void SetVisible(bool visible)
        {
            if (_canvas != null) _canvas.enabled = visible;
        }

        /// <summary>Switches to the next camera in WebCamTexture.devices.</summary>
        public void NextDevice()
        {
            WebCamDevice[] devices = WebCamTexture.devices;
            if (devices.Length == 0)
            {
                SetStatus("No camera found. Bring the iPhone near the Mac (same Apple ID, Wi-Fi and Bluetooth on).");
                return;
            }
            StartDevice((_deviceIndex + 1) % devices.Length);
            DeviceChosen?.Invoke(DeviceName);
        }

        /// <summary>Shows a still image instead of a camera (tests / screenshots without a webcam).</summary>
        public void ShowStill(Texture texture)
        {
            if (_image == null || texture == null) return;
            _image.texture = texture;
            VideoAspect = (float)texture.width / texture.height;
            _fitter.aspectRatio = VideoAspect;
            SetBrightness(_brightness);
        }

        public static string[] DeviceNames()
        {
            WebCamDevice[] devices = WebCamTexture.devices;
            var names = new string[devices.Length];
            for (int i = 0; i < devices.Length; i++) names[i] = devices[i].name;
            return names;
        }

        // ---- Internals --------------------------------------------------------------------

        /// <summary>Saved choice → an iPhone (Continuity Camera, not "Desk View") → first camera.</summary>
        private int PickDevice()
        {
            WebCamDevice[] devices = WebCamTexture.devices;
            if (devices.Length == 0) return -1;
            for (int i = 0; i < devices.Length; i++)
            {
                if (!string.IsNullOrEmpty(PreferredDevice) && devices[i].name == PreferredDevice) return i;
            }
            for (int i = 0; i < devices.Length; i++)
            {
                string n = devices[i].name;
                if (n.IndexOf("iPhone", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    n.IndexOf("Desk View", StringComparison.OrdinalIgnoreCase) < 0) return i;
            }
            return 0;
        }

        private void StartDevice(int index)
        {
            if (_texture != null)
            {
                _texture.Stop();
                Destroy(_texture);
                _texture = null;
            }
            WebCamDevice[] devices = WebCamTexture.devices;
            if (index < 0 || index >= devices.Length)
            {
                SetStatus("No camera found. Bring the iPhone near the Mac (same Apple ID, Wi-Fi and Bluetooth on), " +
                          "lock it and mount it in landscape, then press \"Next camera\".");
                return;
            }

            _deviceIndex = index;
            _texture = new WebCamTexture(devices[index].name, requestedWidth, requestedHeight, requestedFps);
            _image.texture = _texture;
            _texture.Play();
            _frozen = false;
            bool iPhone = devices[index].name.IndexOf("iPhone", StringComparison.OrdinalIgnoreCase) >= 0;
            SetStatus(iPhone
                ? $"Using {devices[index].name} (Continuity Camera)."
                : $"Using {devices[index].name}. No iPhone found — press \"Next camera\" once it's connected.");
        }

        private void BuildCanvas()
        {
            var go = new GameObject("Camera Background");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = targetCamera != null ? targetCamera : GetComponent<Camera>();
            _canvas.planeDistance = _canvas.worldCamera != null ? _canvas.worldCamera.farClipPlane * 0.9f : 15f;
            _canvas.sortingOrder = -1000;

            var imageGo = new GameObject("Video");
            imageGo.transform.SetParent(go.transform, false);
            _image = imageGo.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _image.color = Color.black; // until the first frame
            var rt = _image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _fitter = imageGo.AddComponent<AspectRatioFitter>();
            _fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            _fitter.aspectRatio = VideoAspect;
            SetBrightness(_brightness);
        }

        private void SetStatus(string status)
        {
            Status = status;
            if (_texture == null && _image != null) _image.color = Color.black;
            else SetBrightness(_brightness);
            StatusChanged?.Invoke(status);
        }
    }
}
