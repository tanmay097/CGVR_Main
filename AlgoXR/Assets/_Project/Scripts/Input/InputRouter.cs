using System;
using AlgoXR.Core;
using AlgoXR.Rendering;
using UnityEngine;

namespace AlgoXR.Input
{
    /// <summary>
    /// One entry point for "the user picked a cell", whatever the device:
    ///   Desktop: mouse ray from the camera  (MouseCellInput)
    ///   VR:      controller ray             (VRCellSelector, XR assembly)
    ///   AR:      screen-tap ray             (ARTouchController, XR assembly)
    /// Every source just builds a Ray; the router ray-casts against the board's
    /// collider, converts the hit point into a cell and raises OnCellSelected.
    /// </summary>
    public sealed class InputRouter : MonoBehaviour
    {
        [SerializeField] private AppConfig config;
        [SerializeField] private LayerMask gridLayers = ~0;

        /// <summary>Raised with the board and the cell that was selected.</summary>
        public event Action<GridView, Vector2Int> OnCellSelected;

        private GridView _hovered;

        public void SetConfig(AppConfig appConfig) => config = appConfig;

        /// <summary>Selects the cell hit by <paramref name="ray"/>. Returns true on a hit.</summary>
        public bool TrySelect(Ray ray)
        {
            if (!TryCast(ray, out GridView grid, out Vector2Int cell))
            {
                return false;
            }
            OnCellSelected?.Invoke(grid, cell);
            return true;
        }

        /// <summary>Shows a hover highlight under the ray (pass null to clear).</summary>
        public void Hover(Ray? ray)
        {
            GridView grid = null;
            Vector2Int cell = default;
            bool hit = ray.HasValue && TryCast(ray.Value, out grid, out cell);

            if (_hovered != null && _hovered != grid)
            {
                _hovered.SetHover(null);
            }
            _hovered = hit ? grid : null;
            if (hit)
            {
                grid.SetHover(cell);
            }
        }

        private bool TryCast(Ray ray, out GridView grid, out Vector2Int cell)
        {
            grid = null;
            cell = default;
            float distance = config != null ? config.maxRayDistance : 100f;
            if (!Physics.Raycast(ray, out RaycastHit hit, distance, gridLayers, QueryTriggerInteraction.Collide))
            {
                return false;
            }
            grid = hit.collider.GetComponentInParent<GridView>();
            if (grid == null) return false;

            // The collider is a thin box, but the cells are drawn on its middle plane. Use where
            // the ray crosses that plane, not the box's top face — otherwise slanted rays (VR
            // controllers, low AR viewing angles) land one cell short of the one aimed at.
            Vector3 point = hit.point;
            var boardPlane = new Plane(grid.transform.up, grid.transform.position);
            if (boardPlane.Raycast(ray, out float enter) && enter <= distance)
            {
                point = ray.GetPoint(enter);
            }
            return grid.TryWorldToCell(point, out cell);
        }
    }
}
