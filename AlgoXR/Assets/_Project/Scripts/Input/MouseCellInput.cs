using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AlgoXR.Input
{
    /// <summary>Desktop: left-click a cell to select it; the cell under the mouse is highlighted.</summary>
    public sealed class MouseCellInput : MonoBehaviour
    {
        [SerializeField] private InputRouter router;
        [SerializeField] private Camera viewCamera;

        public void Configure(InputRouter inputRouter, Camera cam)
        {
            router = inputRouter;
            viewCamera = cam;
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || router == null || viewCamera == null)
            {
                return;
            }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Ray ray = viewCamera.ScreenPointToRay(mouse.position.ReadValue());
            router.Hover(overUi ? (Ray?)null : ray);

            // Alt+click is reserved for orbiting on trackpads (see OrbitCameraController).
            bool alt = Keyboard.current != null && Keyboard.current.altKey.isPressed;
            if (!overUi && !alt && mouse.leftButton.wasPressedThisFrame)
            {
                router.TrySelect(ray);
            }
        }
    }
}
