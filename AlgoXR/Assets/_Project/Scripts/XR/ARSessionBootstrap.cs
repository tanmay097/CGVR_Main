using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

namespace AlgoXR.XR
{
    /// <summary>
    /// Starts AR only in the AR scene, and fails gracefully where AR isn't available.
    ///
    /// "Initialize XR on Startup" is OFF project-wide so the Desktop/VR scenes never
    /// spin up an AR provider. Here we:
    ///   1. start the XR loader manually (XR Simulation in the Editor, ARCore on Android),
    ///   2. ask AR Foundation whether AR is supported on this device,
    ///   3. enable the AR managers (session, camera, planes, raycasts) — or raise
    ///      <see cref="Unsupported"/> so the UI can offer Desktop mode instead.
    /// </summary>
    public sealed class ARSessionBootstrap : MonoBehaviour
    {
        [SerializeField] private ARSession session;
        [Tooltip("AR components kept disabled in the scene until XR has started.")]
        [SerializeField] private Behaviour[] enableWhenReady;

        private bool _startedLoader;

        /// <summary>Raised with a human-readable reason when AR can't run here.</summary>
        public event Action<string> Unsupported;
        public event Action Ready;

        public bool IsReady { get; private set; }

        public void Configure(ARSession arSession, Behaviour[] components)
        {
            session = arSession;
            enableWhenReady = components;
        }

        private IEnumerator Start()
        {
            // Desktop player builds (e.g. the macOS app) have no real AR hardware; XR
            // Simulation is an Editor-only tool, so don't even try to start it there.
            if (!Application.isEditor && !Application.isMobilePlatform)
            {
                yield return null; // let the UI finish building first
                Fail("This desktop build has no AR camera. Run AR in the Unity Editor (XR Simulation) or on an ARCore phone.");
                yield break;
            }

            XRManagerSettings manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null)
            {
                Fail("XR Plug-in Management has no AR provider configured for this platform.");
                yield break;
            }

            if (manager.activeLoader == null)
            {
                yield return manager.InitializeLoader();
                _startedLoader = manager.activeLoader != null;
            }

            if (manager.activeLoader == null)
            {
                Fail(Application.isEditor
                    ? "No AR provider could start. Enable XR Simulation in Project Settings ▸ XR Plug-in Management."
                    : "This device doesn't support AR (no ARCore / ARKit provider).");
                yield break;
            }

            manager.StartSubsystems();

            // Deprecated in AR Foundation 6.7 (replaced by TryStartAsync) but still the
            // simplest cross-platform availability check; kept for clarity in the viva.
#pragma warning disable CS0618
            yield return ARSession.CheckAvailability();
#pragma warning restore CS0618
            if (ARSession.state == ARSessionState.Unsupported)
            {
                Fail("AR is not supported on this device.");
                yield break;
            }

            foreach (Behaviour b in enableWhenReady)
            {
                if (b != null) b.enabled = true;
            }
            if (session != null) session.enabled = true;

            IsReady = true;
            Ready?.Invoke();
        }

        private void Fail(string reason)
        {
            Debug.LogWarning("[AlgoXR AR] " + reason);
            Unsupported?.Invoke(reason);
        }

        private void OnDestroy()
        {
            // Leave XR as we found it so returning to the menu doesn't keep AR running.
            if (_startedLoader && XRGeneralSettings.Instance != null && XRGeneralSettings.Instance.Manager != null)
            {
                XRGeneralSettings.Instance.Manager.StopSubsystems();
                XRGeneralSettings.Instance.Manager.DeinitializeLoader();
            }
        }
    }
}
