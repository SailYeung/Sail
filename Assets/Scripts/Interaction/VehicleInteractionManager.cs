using UnityEngine;
using MetroPolice.Player;
using MetroPolice.Vehicles;

namespace MetroPolice.Interaction
{
    /// <summary>Player-controlled entry and exit for a configured patrol vehicle.</summary>
    public class VehicleInteractionManager : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private Transform playerRoot;
        [SerializeField] private CharacterController characterController;
        [SerializeField] private ThirdPersonMobileController playerController;
        [SerializeField] private Renderer[] playerRenderers;

        [Header("Vehicle")]
        [SerializeField] private PoliceVehicleController vehicleController;
        [SerializeField] private Rigidbody vehicleBody;
        [SerializeField] private Transform driverSeat;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private Transform vehicleCameraTarget;
        [SerializeField] private Transform vehicleFirstPersonTarget;

        [Header("Camera")]
        [SerializeField] private ThirdPersonCameraRig cameraRig;

        [Header("Rules")]
        [SerializeField, Min(1f)] private float enterDistance = 3f;
        [SerializeField, Min(0f)] private float maximumEntrySpeed = 0.5f;

        public bool IsInVehicle { get; private set; }
        public event System.Action<bool> VehicleOccupancyChanged;
        public event System.Action<string> InteractionMessage;

        private void Awake()
        {
            if (vehicleBody == null && vehicleController != null)
                vehicleBody = vehicleController.GetComponent<Rigidbody>();
            if (vehicleController != null)
                vehicleController.enabled = false;
        }

        public void EnterVehicle()
        {
            if (IsInVehicle) { Notify("You are already inside a vehicle."); return; }
            if (playerRoot == null || characterController == null || playerController == null ||
                vehicleController == null || driverSeat == null || exitPoint == null)
            { Notify("Vehicle interaction references are incomplete."); return; }

            if (Vector3.Distance(playerRoot.position, driverSeat.position) > enterDistance)
            { Notify("Move closer to the driver's door."); return; }

            if (vehicleBody != null && vehicleBody.linearVelocity.magnitude > maximumEntrySpeed)
            { Notify("The vehicle must be stopped before entering."); return; }

            characterController.enabled = false;
            playerController.enabled = false;
            playerRoot.SetParent(driverSeat, false);
            playerRoot.localPosition = Vector3.zero;
            playerRoot.localRotation = Quaternion.identity;

            SetPlayerVisible(false);
            vehicleController.enabled = true;
            IsInVehicle = true;

            if (cameraRig != null)
            {
                if (vehicleCameraTarget != null) cameraRig.SetFollowTarget(vehicleCameraTarget);
                if (vehicleFirstPersonTarget != null) cameraRig.SetFirstPersonTarget(vehicleFirstPersonTarget);
            }

            VehicleOccupancyChanged?.Invoke(true);
            Notify("Entered patrol vehicle.");
        }

        public void ExitVehicle()
        {
            if (!IsInVehicle) { Notify("You are not inside a vehicle."); return; }
            if (vehicleBody != null && vehicleBody.linearVelocity.magnitude > maximumEntrySpeed)
            { Notify("Stop the vehicle completely before exiting."); return; }

            playerRoot.SetParent(null, true);
            playerRoot.SetPositionAndRotation(exitPoint.position, exitPoint.rotation);
            SetPlayerVisible(true);

            characterController.enabled = true;
            playerController.enabled = true;
            vehicleController.enabled = false;
            IsInVehicle = false;

            if (cameraRig != null)
            {
                cameraRig.SetFollowTarget(playerRoot);
                cameraRig.SetThirdPerson();
            }

            VehicleOccupancyChanged?.Invoke(false);
            Notify("Exited patrol vehicle.");
        }

        private void SetPlayerVisible(bool visible)
        {
            if (playerRenderers == null) return;
            foreach (Renderer item in playerRenderers)
                if (item != null) item.enabled = visible;
        }

        private void Notify(string message)
        {
            InteractionMessage?.Invoke(message);
            Debug.Log("[METRO POLICE] " + message, this);
        }
    }
}