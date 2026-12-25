using System;
using UnityEngine;
using MetroPolice.Police;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Player-triggered interaction bridge between a stopped civilian, the
    /// traffic-stop procedure tracker, and mobile UI buttons.
    /// </summary>
    public class TrafficStopInteractionController : MonoBehaviour
    {
        [SerializeField] private Transform playerTransform;
        [SerializeField] private CivilianTrafficStopAI trafficAI;
        [SerializeField] private CivilianRoadTrafficAI roadTrafficAI;
        [SerializeField] private CivilianDriverProfile driverProfile;
        [SerializeField] private PoliceProcedureManager procedure;
        [SerializeField, Min(1f)] private float interactionDistance = 3.5f;

        private bool contactMade;
        private bool documentsRequested;
        private bool documentsChecked;

        public event Action<string> InteractionFeedback;

        public void Configure(Transform player, CivilianRoadTrafficAI roadVehicle,
            CivilianDriverProfile profile, PoliceProcedureManager procedureManager)
        {
            playerTransform = player;
            roadTrafficAI = roadVehicle;
            trafficAI = null;
            driverProfile = profile;
            procedure = procedureManager;
            contactMade = false;
            documentsRequested = false;
            documentsChecked = false;
        }

        public bool BeginContact()
        {
            if (!ReferencesReady()) return false;
            if (!IsVehicleStopped())
                return Reject("The vehicle must be stopped before contact.");
            if (!IsInRange())
                return Reject("Move closer to the driver's window.");
            if (procedure.Stage != StopStage.VehicleStopped &&
                procedure.Stage != StopStage.DispatchNotified)
                return Reject("Start and confirm the traffic stop first.");

            procedure.ApproachVehicle();
            procedure.MakeContact(driverProfile.GreetingResponse());
            contactMade = true;
            Notify("Initial contact made with " + driverProfile.DriverName + ".");
            return true;
        }

        public bool RequestDocuments()
        {
            if (!CanInteract()) return false;
            if (!contactMade) return Reject("Make initial contact first.");
            if (documentsRequested) return Reject("Documents have already been requested.");

            procedure.RequestDocuments();
            documentsRequested = true;
            Notify("Driver has been asked to provide license, registration, and insurance.");
            return true;
        }

        public bool CheckDocuments()
        {
            if (!CanInteract()) return false;
            if (!documentsRequested) return Reject("Request the documents first.");
            if (documentsChecked) return Reject("Documents have already been checked.");

            string result = driverProfile.BuildDocumentCheckSummary();
            procedure.RecordDocumentCheck(result);
            documentsChecked = true;
            Notify(result);
            return true;
        }

        public bool SelectPlayerOutcome(StopOutcome outcome, string explanation)
        {
            if (!CanInteract()) return false;
            if (!documentsChecked) return Reject("Check the documents before selecting an outcome.");
            if (string.IsNullOrWhiteSpace(explanation))
                return Reject("Enter a reason for the selected outcome.");

            procedure.SelectOutcome(outcome, explanation);
            Notify("Player selected: " + outcome + ".");
            return true;
        }

        public bool SubmitReport(string summary)
        {
            if (!ReferencesReady()) return false;
            if (procedure.Stage != StopStage.OutcomeSelected)
                return Reject("Select an outcome before filing the report.");
            if (string.IsNullOrWhiteSpace(summary))
                return Reject("Enter a report summary.");

            procedure.FileReport(summary);
            if (procedure.Stage != StopStage.Closed)
                return Reject("The report could not be finalized. The driver remains stopped.");

            // A completed report closes the interaction and releases the compliant driver.
            if (trafficAI != null) trafficAI.ResumeTraffic();
            if (roadTrafficAI != null) roadTrafficAI.ResumeFromPoliceTrafficStop();
            contactMade = false;
            documentsRequested = false;
            documentsChecked = false;
            Notify("Traffic-stop report submitted. The driver has been released and patrol may resume.");
            return true;
        }

        private bool CanInteract()
        {
            if (!ReferencesReady()) return false;
            if (!IsVehicleStopped())
                return Reject("The vehicle is no longer stopped.");
            if (!IsInRange())
                return Reject("Move closer to the driver's window.");
            return true;
        }

        private bool ReferencesReady()
        {
            if (playerTransform != null && (trafficAI != null || roadTrafficAI != null) &&
                driverProfile != null && procedure != null) return true;
            return Reject("Traffic-stop interaction references are incomplete.");
        }

        private bool IsVehicleStopped()
        {
            return (trafficAI != null && trafficAI.State == CivilianDriverState.Stopped) ||
                (roadTrafficAI != null && roadTrafficAI.IsPulledOverForPolice);
        }

        private bool IsInRange()
        {
            return Vector3.Distance(playerTransform.position, transform.position)
                   <= interactionDistance;
        }

        private bool Reject(string message)
        {
            Notify(message);
            return false;
        }

        private void Notify(string message)
        {
            InteractionFeedback?.Invoke(message);
            Debug.Log("[METRO POLICE] " + message, this);
        }
    }
}