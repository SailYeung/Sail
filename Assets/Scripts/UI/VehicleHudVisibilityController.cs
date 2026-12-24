using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Interaction;

namespace MetroPolice.UI
{
    /// <summary>
    /// Switches enter/exit controls when the player enters or leaves a patrol vehicle.
    /// </summary>
    public sealed class VehicleHudVisibilityController : MonoBehaviour
    {
        [SerializeField] private VehicleInteractionManager vehicleInteraction;
        [SerializeField] private GameObject enterVehicleControl;
        [SerializeField] private GameObject exitVehicleControl;
        [SerializeField] private GameObject onFootControls;
        [SerializeField] private GameObject drivingControls;

        private void OnEnable()
        {
            if (vehicleInteraction != null)
                vehicleInteraction.VehicleOccupancyChanged += OnOccupancyChanged;
            Refresh(vehicleInteraction != null && vehicleInteraction.IsInVehicle);
        }

        private void OnDisable()
        {
            if (vehicleInteraction != null)
                vehicleInteraction.VehicleOccupancyChanged -= OnOccupancyChanged;
        }

        private void OnOccupancyChanged(bool inVehicle) { Refresh(inVehicle); }

        private void Refresh(bool inVehicle)
        {
            if (enterVehicleControl != null) enterVehicleControl.SetActive(!inVehicle);
            if (exitVehicleControl != null) exitVehicleControl.SetActive(inVehicle);
            if (onFootControls != null) onFootControls.SetActive(!inVehicle);
            if (drivingControls != null) drivingControls.SetActive(inVehicle);
        }
    }
}
