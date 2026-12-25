using System;
using UnityEngine;
using MetroPolice.Traffic;

namespace MetroPolice.Pursuit
{
    public enum PursuitState
    {
        Inactive,
        Active,
        TargetStopped,
        Terminated
    }

    public enum PursuitRisk
    {
        Low,
        Moderate,
        High,
        Critical
    }

    /// <summary>
    /// Tracks pursuit state and player decisions. Vehicle driving, roadblocks,
    /// and arrest interactions are handled by separate gameplay systems.
    /// </summary>
    public class PursuitManager : MonoBehaviour
    {
        [SerializeField] private Transform playerVehicle;
        [SerializeField] private float highRiskSpeed = 28f;
        [SerializeField] private float criticalRiskSpeed = 42f;
        [SerializeField] private float targetDistanceWarning = 80f;

        private Transform targetVehicle;
        private Rigidbody targetBody;
        private float pursuitStartTime;
        private Vector3 lastTargetPosition;
        private float estimatedTargetSpeed;

        public PursuitState State { get; private set; } = PursuitState.Inactive;
        public PursuitRisk Risk { get; private set; } = PursuitRisk.Low;
        public float ElapsedSeconds => State == PursuitState.Inactive ? 0f : Time.time - pursuitStartTime;
        public Transform TargetVehicle => targetVehicle;
        public Transform PlayerVehicle => playerVehicle;

        public void SetPlayerVehicle(Transform vehicle)
        {
            playerVehicle = vehicle;
        }

        public event Action<PursuitState> StateChanged;
        public event Action<PursuitRisk> RiskChanged;
        public event Action<string> PursuitMessage;

        public bool StartPursuit(Transform suspectVehicle)
        {
            if (State == PursuitState.Active || State == PursuitState.TargetStopped)
            {
                Notify("A pursuit is already active.");
                return false;
            }
            if (suspectVehicle == null || playerVehicle == null)
            {
                Notify("Assign both the suspect vehicle and player patrol vehicle.");
                return false;
            }

            targetVehicle = suspectVehicle;
            targetBody = suspectVehicle.GetComponent<Rigidbody>();
            lastTargetPosition = suspectVehicle.position;
            estimatedTargetSpeed = 0f;
            pursuitStartTime = Time.time;
            SetRisk(PursuitRisk.Low);
            SetState(PursuitState.Active);
            Notify("Pursuit started. Maintain visual contact and assess road risk.");
            return true;
        }

        private void Update()
        {
            if (State != PursuitState.Active) return;
            if (targetVehicle == null || playerVehicle == null)
            {
                TerminatePursuit("Visual target or player vehicle was lost.");
                return;
            }

            float distance = Vector3.Distance(playerVehicle.position, targetVehicle.position);
            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            estimatedTargetSpeed = (targetVehicle.position - lastTargetPosition).magnitude / deltaTime;
            lastTargetPosition = targetVehicle.position;
            float rigidbodySpeed = targetBody != null ? targetBody.velocity.magnitude : 0f;
            float speed = Mathf.Max(rigidbodySpeed, estimatedTargetSpeed);

            PursuitRisk next = PursuitRisk.Low;
            if (speed >= criticalRiskSpeed || distance > targetDistanceWarning * 2f)
                next = PursuitRisk.Critical;
            else if (speed >= highRiskSpeed || distance > targetDistanceWarning)
                next = PursuitRisk.High;
            else if (speed >= highRiskSpeed * 0.65f)
                next = PursuitRisk.Moderate;

            if (next != Risk) SetRisk(next);
        }

        public void ConfirmTargetStopped()
        {
            if (State != PursuitState.Active) return;
            SetState(PursuitState.TargetStopped);
            Notify("Suspect vehicle stopped. Player must decide the next action.");
        }

        public void ResumePursuit()
        {
            if (State != PursuitState.TargetStopped || targetVehicle == null || playerVehicle == null) return;
            SetState(PursuitState.Active);
            Notify("Pursuit resumed.");
        }

        public void TerminatePursuit(string reason)
        {
            if (State != PursuitState.Active && State != PursuitState.TargetStopped) return;
            SetState(PursuitState.Terminated);
            Notify("Pursuit terminated: " + (string.IsNullOrWhiteSpace(reason) ? "No reason entered." : reason));
        }

        public void ClearPursuit()
        {
            targetVehicle = null;
            targetBody = null;
            estimatedTargetSpeed = 0f;
            SetRisk(PursuitRisk.Low);
            SetState(PursuitState.Inactive);
            Notify("Pursuit cleared.");
        }

        private void SetRisk(PursuitRisk next)
        {
            Risk = next;
            RiskChanged?.Invoke(next);
        }

        private void SetState(PursuitState next)
        {
            State = next;
            StateChanged?.Invoke(next);
        }

        private void Notify(string message)
        {
            PursuitMessage?.Invoke(message);
            Debug.Log("[METRO POLICE] " + message, this);
        }
    }
}