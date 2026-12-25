using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Support;
using MetroPolice.UI;

namespace MetroPolice.HUD
{
    /// <summary>Mobile controls for the existing LSPDFR-style backup unit system.</summary>
    [DisallowMultipleComponent]
    public sealed class BackupMobileHudController : MonoBehaviour
    {
        [SerializeField] private BackupRequestManager backup;
        [SerializeField] private Transform player;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text status;
        [SerializeField] private MobileActionButton toggleButton;
        [SerializeField] private MobileActionButton requestButton;
        [SerializeField] private MobileActionButton followButton;
        [SerializeField] private MobileActionButton holdButton;
        [SerializeField] private MobileActionButton standDownButton;

        private string statusMessage = "BACKUP READY";

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (toggleButton != null && toggleButton.WasPressedThisFrame && panel != null)
                panel.SetActive(!panel.activeSelf);
            if (backup == null) return;
            if (requestButton != null && requestButton.WasPressedThisFrame)
            {
                BackupUnitAI unit = player != null ? backup.RequestBackup(player.position) : null;
                SetStatus(unit != null ? "BACKUP UNIT DISPATCHED" : "BACKUP UNAVAILABLE — CHECK NAVMESH / SPAWN SETUP");
            }
            if (followButton != null && followButton.WasPressedThisFrame)
            {
                backup.OrderAllUnitsToFollow();
                SetStatus("UNITS ORDERED TO FOLLOW");
            }
            if (holdButton != null && holdButton.WasPressedThisFrame)
            {
                backup.OrderAllUnitsToHold();
                SetStatus("UNITS ORDERED TO HOLD");
            }
            if (standDownButton != null && standDownButton.WasPressedThisFrame)
            {
                backup.StandDownAllUnits();
                SetStatus("UNITS ORDERED TO STAND DOWN");
            }
            if (status != null && backup.Units != null)
                status.text = "BACKUP UNITS: " + backup.Units.Count + "  |  " + statusMessage;
        }

        private void SetStatus(string message)
        {
            statusMessage = message;
            if (status != null) status.text = message;
        }
    }
}
