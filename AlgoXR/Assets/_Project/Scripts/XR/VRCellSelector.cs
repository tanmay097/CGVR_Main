using System.Collections.Generic;
using AlgoXR.Input;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace AlgoXR.XR
{
    /// <summary>
    /// VR: point a controller ray at the board and pull the trigger to select a cell.
    ///
    /// The board has an XRSimpleInteractable (XR Interaction Toolkit). When a ray
    /// interactor hovers or selects it, we rebuild a Ray from the controller towards
    /// the ray's end point and hand it to the shared InputRouter — the same code path
    /// the mouse and AR tap use.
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
            _interactable.selectEntered.AddListener(OnSelectEntered);
            _interactable.hoverEntered.AddListener(OnHoverEntered);
            _interactable.hoverExited.AddListener(OnHoverExited);
        }

        private void OnDisable()
        {
            _interactable.selectEntered.RemoveListener(OnSelectEntered);
            _interactable.hoverEntered.RemoveListener(OnHoverEntered);
            _interactable.hoverExited.RemoveListener(OnHoverExited);
            _hovering.Clear();
            router?.Hover(null);
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            router?.TrySelect(RayFrom(args.interactorObject));
        }

        private void OnHoverEntered(HoverEnterEventArgs args) => _hovering.Add(args.interactorObject);

        private void OnHoverExited(HoverExitEventArgs args)
        {
            _hovering.Remove(args.interactorObject);
            if (_hovering.Count == 0) router?.Hover(null);
        }

        private void Update()
        {
            if (_hovering.Count > 0 && router != null)
            {
                router.Hover(RayFrom(_hovering[0]));
            }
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
