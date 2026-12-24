using UnityEngine;
using MetroPolice.Interaction;
using MetroPolice.Vehicles;
using MetroPolice.UI;

namespace MetroPolice.Vehicles
{
    /// <summary>Polls touch controls and forwards deliberate actions to the active patrol vehicle.</summary>
    [DisallowMultipleComponent]
    public sealed class VehicleMobileInputBridge : MonoBehaviour
    {
        [SerializeField] private VehicleInteractionManager interaction;
        [SerializeField] private PoliceVehicleController vehicle;
        [SerializeField] private MobileActionButton enterExitButton;
        [SerializeField] private MobileActionButton lightsButton;
        [SerializeField] private MobileActionButton sirenButton;

        private void Update()
        {
            if (enterExitButton != null && enterExitButton.WasPressedThisFrame)
            {
                if (interaction != null)
                {
                    if (interaction.IsInVehicle) interaction.ExitVehicle();
                    else interaction.EnterVehicle();
                }
            }
            if (vehicle == null || interaction == null || !interaction.IsInVehicle) return;
            if (lightsButton != null && lightsButton.WasPressedThisFrame) vehicle.ToggleEmergencyLights();
            if (sirenButton != null && sirenButton.WasPressedThisFrame) vehicle.ToggleSiren();
        }
    }
}
