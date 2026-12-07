using AlgoXR.Core;
using AlgoXR.XR;
using UnityEngine;

namespace AlgoXR.App
{
    /// <summary>
    /// AR-scene glue: shows status messages while AR starts, explains how to place the
    /// board, adds a "Re-place" button, and — the graceful fallback — offers Desktop
    /// mode if the device (or a macOS build) can't run AR.
    /// </summary>
    public sealed class ARModeController : MonoBehaviour
    {
        [SerializeField] private WorkspaceController workspace;
        [SerializeField] private ARSessionBootstrap bootstrap;
        [SerializeField] private ARTouchController touch;

        public void Configure(WorkspaceController workspaceController, ARSessionBootstrap sessionBootstrap, ARTouchController touchController)
        {
            workspace = workspaceController;
            bootstrap = sessionBootstrap;
            touch = touchController;
        }

        private void OnEnable()
        {
            bootstrap.Unsupported += OnUnsupported;
            bootstrap.Ready += OnReady;
            touch.Placed += OnPlaced;
        }

        private void OnDisable()
        {
            bootstrap.Unsupported -= OnUnsupported;
            bootstrap.Ready -= OnReady;
            touch.Placed -= OnPlaced;
        }

        private void Start()
        {
            workspace.UI.SetStatus("Starting AR…");
            workspace.UI.AddModeButton("Re-place", () =>
            {
                touch.ResetPlacement();
                workspace.UI.SetStatus("Tap a highlighted surface to place the board.");
            }, 140f);
        }

        private void OnReady()
        {
            workspace.UI.SetStatus("Move the device slowly to find a table or floor, then tap a highlighted surface to place the board.");
        }

        private void OnPlaced()
        {
            workspace.UI.SetStatus(string.Empty);
        }

        private void OnUnsupported(string reason)
        {
            workspace.UI.SetStatus(string.Empty);
            workspace.UI.ShowDialog(
                "AR isn't available here.\n<size=80%>" + reason + "</size>",
                "Use Desktop mode", () => ModeManager.LoadMode(workspace.Config, AppMode.Desktop),
                "Main menu", () => ModeManager.LoadMenu(workspace.Config));
        }
    }
}
