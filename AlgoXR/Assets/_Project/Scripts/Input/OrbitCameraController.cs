using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AlgoXR.Input
{
    /// <summary>
    /// Desktop orbit camera around a target point (spherical coordinates).
    ///   Right-drag or Alt+left-drag: orbit (yaw/pitch)
    ///   Scroll / two-finger swipe: zoom          Middle-drag or Shift+right-drag: pan
    ///   F: frame the board again
    /// Position = target + R(yaw, pitch) · (0, 0, −distance).
    /// </summary>
    public sealed class OrbitCameraController : MonoBehaviour
    {
        [SerializeField] private Vector3 target = Vector3.zero;
        [SerializeField] private float distance = 14f;
        [SerializeField] private float yaw = 0f;
        [SerializeField] private float pitch = 55f;
        [SerializeField] private float minPitch = 5f;
        [SerializeField] private float maxPitch = 89f;
        [SerializeField] private float minDistance = 2f;
        [SerializeField] private float maxDistance = 60f;
        [SerializeField] private float orbitSpeed = 0.25f;   // degrees per pixel
        [SerializeField] private float zoomSpeed = 0.01f;    // fraction per scroll unit
        [SerializeField] private float panSpeed = 0.002f;    // fraction of distance per pixel

        private Vector3 _homeTarget;
        private float _homeDistance, _homeYaw, _homePitch;

        public void Frame(Vector3 point, float viewDistance)
        {
            target = _homeTarget = point;
            distance = _homeDistance = viewDistance;
            _homeYaw = yaw;
            _homePitch = pitch;
            Apply();
        }

        private void Start()
        {
            _homeTarget = target;
            _homeDistance = distance;
            _homeYaw = yaw;
            _homePitch = pitch;
            Apply();
        }

        private void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if (mouse == null) return;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool alt = keyboard != null && keyboard.altKey.isPressed;
            bool shift = keyboard != null && keyboard.shiftKey.isPressed;
            Vector2 delta = mouse.delta.ReadValue();

            bool orbit = (mouse.rightButton.isPressed && !shift) || (alt && mouse.leftButton.isPressed);
            bool pan = mouse.middleButton.isPressed || (shift && mouse.rightButton.isPressed);

            if (orbit)
            {
                yaw += delta.x * orbitSpeed;
                pitch = Mathf.Clamp(pitch - delta.y * orbitSpeed, minPitch, maxPitch);
            }
            else if (pan)
            {
                Vector3 right = transform.right;
                Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                target -= (right * delta.x + forward * delta.y) * (panSpeed * distance);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (!overUi && Mathf.Abs(scroll) > 0.01f)
            {
                distance = Mathf.Clamp(distance * (1f - scroll * zoomSpeed), minDistance, maxDistance);
            }

            if (keyboard != null && keyboard.fKey.wasPressedThisFrame)
            {
                target = _homeTarget;
                distance = _homeDistance;
                yaw = _homeYaw;
                pitch = _homePitch;
            }

            Apply();
        }

        private void Apply()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(target + rotation * new Vector3(0f, 0f, -distance), rotation);
        }
    }
}
