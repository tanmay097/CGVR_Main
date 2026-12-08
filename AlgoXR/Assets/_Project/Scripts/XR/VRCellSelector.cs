using System.Collections.Generic;
using AlgoXR.Input;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace AlgoXR.XR
{
    /// <summary>
    /// VR: point a controller ray at the board and pull the trigger (or grip) to select a cell.
    ///
    /// The board has an XRSimpleInteractable (XR Interaction Toolkit) so controller rays
    /// hover it. XRI's own "select" is bound to the GRIP only (the trigger is "activate" /
    /// "UI press"), and the XR Device Simulator maps the left mouse button to the trigger —
    /// so we don't rely on select events. Instead, while a controller hovers the board we
    /// read its trigger and grip buttons ourselves, rebuild a Ray from the controller towards
    /// the ray's end point and hand it to the shared InputRouter — the same code path the
    /// mouse and AR tap use.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class VRCellSelector : MonoBehaviour
    {
        [SerializeField] private InputRouter router;

        private XRSimpleInteractable _interactable;
        private readonly List<IXRInteractor> _hovering = new List<IXRInteractor>();

        public void Configure(InputRouter inputRouter) => router = inputRouter;

        private void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
        }

        private void OnEnable()
        {
            _interactable.hoverEntered.AddListener(OnHoverEntered);
            _interactable.hoverExited.AddListener(OnHoverExited);
        }

        private void OnDisable()
        {
            _interactable.hoverEntered.RemoveListener(OnHoverEntered);
            _interactable.hoverExited.RemoveListener(OnHoverExited);
            _hovering.Clear();
            router?.Hover(null);
        }

        private void OnHoverEntered(HoverEnterEventArgs args) => _hovering.Add(args.interactorObject);

        private void OnHoverExited(HoverExitEventArgs args)
        {
            _hovering.Remove(args.interactorObject);
            if (_hovering.Count == 0) router?.Hover(null);
        }

        private void Update()
        {
            if (_hovering.Count == 0 || router == null) return;

            router.Hover(RayFrom(_hovering[0]));
            foreach (IXRInteractor interactor in _hovering)
            {
                if (PressedThisFrame(interactor))
                {
                    router.TrySelect(RayFrom(interactor));
                }
            }
        }

        /// <summary>Trigger or grip went down this frame on the controller behind this interactor.</summary>
        private static bool PressedThisFrame(IXRInteractor interactor)
        {
            if (!(interactor is XRBaseInputInteractor input)) return false;
            return (input.activateInput != null && input.activateInput.ReadWasPerformedThisFrame()) ||
                   (input.selectInput != null && input.selectInput.ReadWasPerformedThisFrame());
        }

        /// <summary>Ray from the controller towards where its (possibly curved) ray ends.</summary>
        private static Ray RayFrom(IXRInteractor interactor)
        {
            Transform t = interactor.transform;
            if (interactor is IXRRayProvider rayProvider)
            {
                Transform origin = rayProvider.GetOrCreateRayOrigin();
                Vector3 start = origin != null ? origin.position : t.position;
                Vector3 direction = rayProvider.rayEndPoint - start;
                if (direction.sqrMagnitude > 1e-6f)
                {
                    return new Ray(start, direction.normalized);
                }
            }
            return new Ray(t.position, t.forward);
        }
    }
}
