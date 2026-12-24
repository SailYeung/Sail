using UnityEngine;
using MetroPolice.Interaction;
using MetroPolice.Vehicles;
using MetroPolice.UI;
using MetroPolice.Player;

namespace MetroPolice.Vehicles
{
    /// <summary>Polls touch controls and forwards deliberate actions to the active patrol vehicle.</summary>
    [DisallowMultipleComponent]
    public sealed class VehicleMobileInputBridge : MonoBehaviour
    {
        [SerializeField] private VehicleInteractionManager interaction;
        [SerializeField] private PoliceVehicleController vehicle;
        [SerializeField] private MobileActionButton enterButton;
        [SerializeField] private MobileActionButton exitButton;
        [SerializeField] private MobileActionButton lightsButton;
        [SerializeField] private MobileActionButton sirenButton;
        [SerializeField] private MobileActionButton cameraModeButton;
        [SerializeField] private ThirdPersonCameraRig cameraRig;

        private void Update()
        {
            if (cameraModeButton != null && cameraModeButton.WasPressedThisFrame && cameraRig != null)
                cameraRig.ToggleCameraMode();

            if (interaction != null)
            {
                if (!interaction.IsInVehicle && enterButton != null && enterButton.WasPressedThisFrame)
                    interaction.EnterVehicle();
                else if (interaction.IsInVehicle && exitButton != null && exitButton.WasPressedThisFrame)
                    interaction.ExitVehicle();
            }
            if (vehicle == null || interaction == null || !interaction.IsInVehicle) return;
            if (lightsButton != null && lightsButton.WasPressedThisFrame) vehicle.ToggleEmergencyLights();
            if (sirenButton != null && sirenButton.WasPressedThisFrame) vehicle.ToggleSiren();
        }
    }
}
