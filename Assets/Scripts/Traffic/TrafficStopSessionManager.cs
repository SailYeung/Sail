using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Police;
using MetroPolice.UI;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Finds compliant vehicles that have pulled over, opens a nearby mobile
    /// traffic-stop workflow, and advances the documented procedure one step
    /// at a time. The UI is wired by the prototype scene builder.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrafficStopSessionManager : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField, Min(2f)] private float discoveryRadius = 8f;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text heading;
        [SerializeField] private Text details;
        [SerializeField] private Text status;
        [SerializeField] private MobileActionButton actionButton;
        [SerializeField] private MobileActionButton warningButton;
        [SerializeField] private MobileActionButton citationButton;
        [SerializeField] private MobileActionButton investigationButton;
        [SerializeField] private MobileActionButton noActionButton;

        private TrafficStopInteractionController activeController;
        private CivilianRoadTrafficAI activeVehicle;
        private PoliceProcedureManager activeProcedure;
        private float nextScanTime;
        private string feedbackMessage;

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (activeVehicle == null || !activeVehicle.isActiveAndEnabled ||
                !activeVehicle.IsPulledOverForPolice || player == null ||
                Vector3.Distance(player.position, activeVehicle.transform.position) > discoveryRadius)
            {
                ClearSession();
                if (Time.time >= nextScanTime)
                {
                    nextScanTime = Time.time + 0.35f;
                    FindNearbyStoppedVehicle();
                }
            }

            if (activeController == null) return;
            if (warningButton != null && warningButton.WasPressedThisFrame) SelectOutcome(StopOutcome.VerbalWarning, "Verbal warning issued based on the recorded stop.");
            if (citationButton != null && citationButton.WasPressedThisFrame) SelectOutcome(StopOutcome.Citation, "Citation issued based on the recorded violation.");
            if (investigationButton != null && investigationButton.WasPressedThisFrame) SelectOutcome(StopOutcome.FurtherInvestigation, "Further investigation required based on the record check.");
            if (noActionButton != null && noActionButton.WasPressedThisFrame) SelectOutcome(StopOutcome.NoAction, "No further action was warranted.");
            if (actionButton != null && actionButton.WasPressedThisFrame) AdvanceProcedure();
            RefreshPanel();
        }

        private void FindNearbyStoppedVehicle()
        {
            if (player == null) return;
            CivilianRoadTrafficAI[] vehicles =
                FindObjectsByType<CivilianRoadTrafficAI>(FindObjectsSortMode.None);
            CivilianRoadTrafficAI nearest = null;
            float nearestSqr = discoveryRadius * discoveryRadius;
            for (int i = 0; i < vehicles.Length; i++)
            {
                CivilianRoadTrafficAI candidate = vehicles[i];
                if (candidate == null || !candidate.isActiveAndEnabled ||
                    !candidate.IsPulledOverForPolice) continue;
                float distance = (candidate.transform.position - player.position).sqrMagnitude;
                if (distance < nearestSqr)
                {
                    nearest = candidate;
                    nearestSqr = distance;
                }
            }
            if (nearest == null) return;

            CivilianDriverProfile profile = nearest.GetComponent<CivilianDriverProfile>();
            if (profile == null) profile = nearest.gameObject.AddComponent<CivilianDriverProfile>();
            PoliceProcedureManager procedure = nearest.GetComponent<PoliceProcedureManager>();
            if (procedure == null) procedure = nearest.gameObject.AddComponent<PoliceProcedureManager>();
            TrafficStopInteractionController controller =
                nearest.GetComponent<TrafficStopInteractionController>();
            bool createdController = controller == null;
            if (createdController)
                controller = nearest.gameObject.AddComponent<TrafficStopInteractionController>();

            controller.InteractionFeedback -= OnInteractionFeedback;
            controller.InteractionFeedback += OnInteractionFeedback;
            bool startingNewStop = procedure.Stage == StopStage.NotStarted ||
                procedure.Stage == StopStage.Closed;
            if (createdController || startingNewStop)
                controller.Configure(player, nearest, profile, procedure);
            if (startingNewStop)
            {
                procedure.BeginStop("Observed vehicle violation; driver complied with emergency equipment.");
                procedure.ConfirmVehicleStopped();
            }

            activeVehicle = nearest;
            activeProcedure = procedure;
            activeController = controller;
            if (panel != null) panel.SetActive(true);
            RefreshPanel();
        }

        private void AdvanceProcedure()
        {
            if (activeController == null || activeProcedure == null) return;
            switch (activeProcedure.Stage)
            {
                case StopStage.VehicleStopped:
                case StopStage.DispatchNotified:
                    activeController.BeginContact();
                    break;
                case StopStage.ContactMade:
                    activeController.RequestDocuments();
                    break;
                case StopStage.DocumentsRequested:
                    activeController.CheckDocuments();
                    break;
                case StopStage.DocumentsChecked:
                    SelectOutcome(StopOutcome.VerbalWarning,
                        "Verbal warning issued based on the recorded stop.");
                    break;
                case StopStage.OutcomeSelected:
                    activeController.SubmitReport("Traffic stop completed. Driver and vehicle records reviewed; outcome: " + activeProcedure.Outcome + ".");
                    if (activeProcedure.Stage == StopStage.Closed) ClearSession();
                    break;
            }
        }

        private void SelectOutcome(StopOutcome outcome, string explanation)
        {
            if (activeController == null || activeProcedure == null ||
                activeProcedure.Stage != StopStage.DocumentsChecked) return;
            activeController.SelectPlayerOutcome(outcome, explanation);
            RefreshPanel();
        }

        private void RefreshPanel()
        {
            if (activeController == null || activeProcedure == null) return;
            if (heading != null)
                heading.text = "TRAFFIC STOP  |  " +
                    (activeVehicle != null && activeVehicle.GetComponent<CivilianDriverProfile>() != null
                        ? activeVehicle.GetComponent<CivilianDriverProfile>().DriverName.ToUpperInvariant()
                        : "DRIVER");
            if (details != null)
                details.text = activeVehicle != null
                    ? "Vehicle pulled over. Approach the driver's window and complete the stop procedure."
                    : string.Empty;
            if (status != null) status.text = string.IsNullOrEmpty(feedbackMessage)
                ? activeProcedure.Stage.ToString().ToUpperInvariant() : feedbackMessage.ToUpperInvariant();

            bool choosingOutcome = activeProcedure.Stage == StopStage.DocumentsChecked;
            if (warningButton != null) warningButton.gameObject.SetActive(choosingOutcome);
            if (citationButton != null) citationButton.gameObject.SetActive(choosingOutcome);
            if (investigationButton != null) investigationButton.gameObject.SetActive(choosingOutcome);
            if (noActionButton != null) noActionButton.gameObject.SetActive(choosingOutcome);
            if (actionButton != null)
            {
                actionButton.gameObject.SetActive(!choosingOutcome);
                Text buttonText = actionButton.GetComponentInChildren<Text>();
                if (buttonText == null) return;
                switch (activeProcedure.Stage)
                {
                    case StopStage.VehicleStopped:
                    case StopStage.DispatchNotified: buttonText.text = "MAKE CONTACT"; break;
                    case StopStage.ContactMade: buttonText.text = "REQUEST DOCUMENTS"; break;
                    case StopStage.DocumentsRequested: buttonText.text = "CHECK DOCUMENTS"; break;
                    case StopStage.OutcomeSelected: buttonText.text = "FILE REPORT"; break;
                    default: buttonText.text = "COMPLETE"; break;
                }
            }
        }

        private void OnInteractionFeedback(string message)
        {
            feedbackMessage = message;
        }

        private void ClearSession()
        {
            activeController = null;
            activeVehicle = null;
            activeProcedure = null;
            feedbackMessage = null;
            if (panel != null && panel.activeSelf) panel.SetActive(false);
        }
    }
}
