using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Pursuit;
using MetroPolice.UI;

namespace MetroPolice.HUD
{
    /// <summary>Compact pursuit telemetry and a player-controlled termination action.</summary>
    [DisallowMultipleComponent]
    public sealed class PursuitMobileHudController : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text heading;
        [SerializeField] private Text details;
        [SerializeField] private Text status;
        [SerializeField] private MobileActionButton terminateButton;
        [SerializeField] private MobileActionButton airSupportButton;

        private PursuitManager trackedPursuit;
        private float nextSearchTime;

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (trackedPursuit == null && Time.time >= nextSearchTime)
            {
                nextSearchTime = Time.time + 0.5f;
                PursuitManager[] managers =
                    FindObjectsByType<PursuitManager>(FindObjectsSortMode.None);
                for (int i = 0; i < managers.Length; i++)
                {
                    if (managers[i] != null &&
                        (managers[i].State == PursuitState.Active ||
                         managers[i].State == PursuitState.TargetStopped ||
                         managers[i].State == PursuitState.Terminated))
                    {
                        trackedPursuit = managers[i];
                        break;
                    }
                }
            }

            if (trackedPursuit == null)
            {
                if (panel != null && panel.activeSelf) panel.SetActive(false);
                return;
            }

            bool visible = trackedPursuit.State != PursuitState.Inactive;
            if (panel != null && panel.activeSelf != visible) panel.SetActive(visible);
            if (!visible)
            {
                trackedPursuit = null;
                return;
            }

            if (heading != null)
                heading.text = trackedPursuit.State == PursuitState.Terminated
                    ? "PURSUIT TERMINATED" : "ACTIVE VEHICLE PURSUIT";
            if (status != null)
            {
                string contact = trackedPursuit.State == PursuitState.Terminated ? "PURSUIT CLOSED" :
                    trackedPursuit.HasVisualContact ? "VISUAL CONTACT" :
                    trackedPursuit.IsSearchingForTarget ? "SEARCH LAST KNOWN POSITION" : "VISUAL CONTACT LOST";
                status.text = trackedPursuit.State.ToString().ToUpperInvariant() +
                    "  |  RISK: " + trackedPursuit.Risk.ToString().ToUpperInvariant() +
                    "  |  " + contact;
            }
            if (details != null)
            {
                float distance = trackedPursuit.PlayerVehicle != null
                    ? Vector3.Distance(trackedPursuit.PlayerVehicle.position,
                        trackedPursuit.LastKnownTargetPosition)
                    : 0f;
                details.text = "ELAPSED " + trackedPursuit.ElapsedSeconds.ToString("0") +
                    " SEC   |   LAST KNOWN " + distance.ToString("0") + " M";
                if (!trackedPursuit.HasVisualContact && trackedPursuit.State == PursuitState.Active)
                    details.text += "   |   LOST " + trackedPursuit.VisualContactLostFor.ToString("0") + " SEC";
            }

            if (terminateButton != null)
            {
                terminateButton.gameObject.SetActive(
                    trackedPursuit.State == PursuitState.Active ||
                    trackedPursuit.State == PursuitState.TargetStopped);
                if (terminateButton.WasPressedThisFrame)
                    trackedPursuit.TerminatePursuit("Officer elected to terminate the pursuit.");
            }
            if (airSupportButton != null)
                airSupportButton.gameObject.SetActive(trackedPursuit.State == PursuitState.Active);
        }
    }
}
