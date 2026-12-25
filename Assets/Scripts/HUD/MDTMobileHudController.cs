using UnityEngine;
using UnityEngine.UI;
using MetroPolice.MDT;
using MetroPolice.UI;

namespace MetroPolice.HUD
{
    /// <summary>Touch-friendly mobile MDT terminal for plate, license and name queries.</summary>
    [DisallowMultipleComponent]
    public sealed class MDTMobileHudController : MonoBehaviour
    {
        [SerializeField] private MDTTerminalController terminal;
        [SerializeField] private GameObject panel;
        [SerializeField] private InputField searchInput;
        [SerializeField] private Text resultText;
        [SerializeField] private MobileActionButton openButton;
        [SerializeField] private MobileActionButton closeButton;
        [SerializeField] private MobileActionButton plateButton;
        [SerializeField] private MobileActionButton licenseButton;
        [SerializeField] private MobileActionButton nameButton;

        private void OnEnable()
        {
            if (terminal != null)
            {
                terminal.QueryCompleted += ShowResult;
                terminal.QueryRejected += ShowResult;
            }
        }

        private void OnDisable()
        {
            if (terminal != null)
            {
                terminal.QueryCompleted -= ShowResult;
                terminal.QueryRejected -= ShowResult;
            }
        }

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (openButton != null && openButton.WasPressedThisFrame && panel != null)
            {
                panel.SetActive(!panel.activeSelf);
                if (panel.activeSelf && resultText != null) resultText.text = "ENTER PLATE, LICENSE OR DRIVER NAME.";
            }
            if (closeButton != null && closeButton.WasPressedThisFrame && panel != null)
                panel.SetActive(false);
            if (terminal == null || searchInput == null) return;
            if (plateButton != null && plateButton.WasPressedThisFrame) terminal.SearchPlate(searchInput.text);
            if (licenseButton != null && licenseButton.WasPressedThisFrame) terminal.SearchDriverLicense(searchInput.text);
            if (nameButton != null && nameButton.WasPressedThisFrame) terminal.SearchDriverName(searchInput.text);
        }

        private void ShowResult(string message)
        {
            if (resultText != null) resultText.text = message;
        }
    }
}
