using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Police
{
    public enum StopStage
    {
        NotStarted,
        SignalIssued,
        VehicleStopped,
        DispatchNotified,
        OfficerApproached,
        ContactMade,
        DocumentsRequested,
        DocumentsChecked,
        OutcomeSelected,
        ReportFiled,
        Closed
    }

    public enum StopOutcome
    {
        None,
        VerbalWarning,
        Citation,
        FurtherInvestigation,
        NoAction
    }

    [Serializable]
    public class ProcedureLogEntry
    {
        public string action;
        public string note;
        public float gameTime;
    }

    /// <summary>
    /// Tracks a player-led traffic stop. This is a gameplay state tracker,
    /// not a substitute for jurisdiction-specific legal advice.
    /// </summary>
    public class PoliceProcedureManager : MonoBehaviour
    {
        [SerializeField] private StopStage stage = StopStage.NotStarted;
        [SerializeField] private StopOutcome outcome = StopOutcome.None;
        [SerializeField] private bool dispatchNotified;
        [SerializeField] private bool bodyCameraActivated;
        [SerializeField] private bool stopReasonRecorded;

        private readonly List<ProcedureLogEntry> log = new List<ProcedureLogEntry>();

        public StopStage Stage => stage;
        public StopOutcome Outcome => outcome;
        public IReadOnlyList<ProcedureLogEntry> Log => log;
        public event Action<StopStage> StageChanged;
        public event Action<string> ProcedureBlocked;

        public void BeginStop(string reason)
        {
            if (stage != StopStage.NotStarted && stage != StopStage.Closed)
            {
                Block("A traffic stop is already active.");
                return;
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                Block("Record a specific reason before initiating the stop.");
                return;
            }

            ResetStop();
            stopReasonRecorded = true;
            Record("Stop initiated", reason.Trim());
            SetStage(StopStage.SignalIssued);
        }

        public void ConfirmVehicleStopped()
        {
            if (!Require(StopStage.SignalIssued)) return;
            Record("Vehicle stopped", "The target vehicle has safely stopped.");
            SetStage(StopStage.VehicleStopped);
        }

        public void NotifyDispatch(string note = "")
        {
            if (!RequireAtLeast(StopStage.VehicleStopped) || !RequireBefore(StopStage.OfficerApproached)) return;
            dispatchNotified = true;
            Record("Dispatch notified", note);
            if (stage == StopStage.VehicleStopped) SetStage(StopStage.DispatchNotified);
        }

        public void ActivateBodyCamera()
        {
            if (!RequireAtLeast(StopStage.VehicleStopped) || !RequireBefore(StopStage.OfficerApproached)) return;
            bodyCameraActivated = true;
            Record("Body camera activated", "Recording status confirmed by player.");
        }

        public void ApproachVehicle()
        {
            if (!RequireAtLeast(StopStage.VehicleStopped)) return;
            if (!dispatchNotified)
            {
                Block("Notify dispatch before approaching, or configure this requirement in the scenario rules.");
                return;
            }
            if (!bodyCameraActivated)
            {
                Block("Activate the body camera before contact, or configure this requirement in the scenario rules.");
                return;
            }
            Record("Officer approached", "Player approached the stopped vehicle.");
            SetStage(StopStage.OfficerApproached);
        }

        public void MakeContact(string note)
        {
            if (!Require(StopStage.OfficerApproached)) return;
            Record("Initial contact", note);
            SetStage(StopStage.ContactMade);
        }

        public void RequestDocuments()
        {
            if (!Require(StopStage.ContactMade)) return;
            Record("Documents requested", "Player requested driver and vehicle documents.");
            SetStage(StopStage.DocumentsRequested);
        }

        public void RecordDocumentCheck(string result)
        {
            if (!Require(StopStage.DocumentsRequested)) return;
            if (string.IsNullOrWhiteSpace(result))
            {
                Block("Enter the result of the document check.");
                return;
            }
            Record("Documents checked", result.Trim());
            SetStage(StopStage.DocumentsChecked);
        }

        public void SelectOutcome(StopOutcome selectedOutcome, string explanation)
        {
            if (!Require(StopStage.DocumentsChecked)) return;
            if (selectedOutcome == StopOutcome.None || string.IsNullOrWhiteSpace(explanation))
            {
                Block("Select an outcome and record the reason.");
                return;
            }
            outcome = selectedOutcome;
            Record("Outcome selected", selectedOutcome + ": " + explanation.Trim());
            SetStage(StopStage.OutcomeSelected);
        }

        public void FileReport(string summary)
        {
            if (!Require(StopStage.OutcomeSelected)) return;
            if (string.IsNullOrWhiteSpace(summary))
            {
                Block("A report summary is required to close the stop.");
                return;
            }
            Record("Report filed", summary.Trim());
            SetStage(StopStage.ReportFiled);
            SetStage(StopStage.Closed);
        }

        private void ResetStop()
        {
            log.Clear();
            outcome = StopOutcome.None;
            dispatchNotified = false;
            bodyCameraActivated = false;
            stopReasonRecorded = false;
            stage = StopStage.NotStarted;
        }

        private bool Require(StopStage expected)
        {
            if (stage == expected) return true;
            Block("This action is unavailable at the current procedure stage: " + stage);
            return false;
        }

        private bool RequireAtLeast(StopStage minimum)
        {
            if ((int)stage >= (int)minimum) return true;
            Block("Complete the earlier procedure steps first.");
            return false;
        }

        private bool RequireBefore(StopStage maximumExclusive)
        {
            if ((int)stage < (int)maximumExclusive) return true;
            Block("This step has already passed.");
            return false;
        }

        private void SetStage(StopStage next)
        {
            stage = next;
            StageChanged?.Invoke(stage);
        }

        private void Record(string action, string note)
        {
            log.Add(new ProcedureLogEntry
            {
                action = action,
                note = note ?? string.Empty,
                gameTime = Time.time
            });
        }

        private void Block(string message)
        {
            ProcedureBlocked?.Invoke(message);
            Debug.LogWarning("[METRO POLICE] " + message, this);
        }
    }
}