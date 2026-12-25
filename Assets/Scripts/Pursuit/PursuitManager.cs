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
        private Vector3 lastKnownTargetPosition;
        private float estimatedTargetSpeed;
        [Header("Visual contact and reacquisition")]
        [SerializeField, Min(0.5f)] private float visualContactGracePeriod = 2.5f;
        [SerializeField, Min(5f)] private float targetReacquisitionRadius = 110f;
        [SerializeField, Min(0.5f)] private float lineOfSightHeight = 1.2f;
        private float visualContactLostFor;
        private bool hasVisualContact;
        private readonly RaycastHit[] visibilityHits = new RaycastHit[12];

        public PursuitState State { get; private set; } = PursuitState.Inactive;
        public PursuitRisk Risk { get; private set; } = PursuitRisk.Low;
        public float ElapsedSeconds => State == PursuitState.Inactive ? 0f : Time.time - pursuitStartTime;
        public Transform TargetVehicle => targetVehicle;
        public Transform PlayerVehicle => playerVehicle;
        public Vector3 LastKnownTargetPosition => lastKnownTargetPosition;
        public bool HasVisualContact => hasVisualContact;
        public float VisualContactLostFor => visualContactLostFor;
        public bool IsSearchingForTarget => State == PursuitState.Active && !hasVisualContact &&
            visualContactLostFor >= visualContactGracePeriod;

        public event Action<bool> VisualContactChanged;
        public event Action<Vector3> TargetLastSeen;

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
            lastKnownTargetPosition = suspectVehicle.position;
            estimatedTargetSpeed = 0f;
            visualContactLostFor = 0f;
            SetVisualContact(true);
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

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            bool visibleNow = HasLineOfSightToTarget();
            if (visibleNow)
            {
                if (!hasVisualContact)
                    Notify("Suspect vehicle reacquired. Visual contact restored.");
                lastKnownTargetPosition = targetVehicle.position;
                TargetLastSeen?.Invoke(lastKnownTargetPosition);
                float measuredSpeed = targetBody != null
                    ? targetBody.linearVelocity.magnitude
                    : (targetVehicle.position - lastTargetPosition).magnitude / deltaTime;
                // Smooth physics-step jitter before using speed as a risk input.
                estimatedTargetSpeed = Mathf.Lerp(estimatedTargetSpeed, measuredSpeed,
                    1f - Mathf.Exp(-5f * deltaTime));
                lastTargetPosition = targetVehicle.position;
                visualContactLostFor = 0f;
                SetVisualContact(true);
            }
            else
            {
                visualContactLostFor += deltaTime;
                estimatedTargetSpeed = Mathf.MoveTowards(estimatedTargetSpeed, 0f, 3f * deltaTime);
                if (hasVisualContact)
                    Notify("Visual contact lost. Search the last known position.");
                SetVisualContact(false);
                if (visualContactLostFor >= visualContactGracePeriod &&
                    visualContactLostFor - deltaTime < visualContactGracePeriod)
                    Notify("Suspect not currently visible. Last known position marked on pursuit system.");
            }

            float distance = Vector3.Distance(playerVehicle.position, lastKnownTargetPosition);
            float rigidbodySpeed = visibleNow && targetBody != null ? targetBody.linearVelocity.magnitude : 0f;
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
            SetVisualContact(false);
            Notify("Pursuit terminated: " + (string.IsNullOrWhiteSpace(reason) ? "No reason entered." : reason));
        }

        public void ClearPursuit()
        {
            targetVehicle = null;
            targetBody = null;
            estimatedTargetSpeed = 0f;
            visualContactLostFor = 0f;
            SetVisualContact(false);
            SetRisk(PursuitRisk.Low);
            SetState(PursuitState.Inactive);
            Notify("Pursuit cleared.");
        }

        private bool HasLineOfSightToTarget()
        {
            if (playerVehicle == null || targetVehicle == null) return false;
            Vector3 origin = playerVehicle.position + Vector3.up * lineOfSightHeight;
            Vector3 destination = targetVehicle.position + Vector3.up * lineOfSightHeight;
            Vector3 offset = destination - origin;
            float distance = offset.magnitude;
            if (distance <= 0.1f) return true;
            if (distance > targetReacquisitionRadius) return false;

            int count = Physics.RaycastNonAlloc(origin, offset / distance, visibilityHits,
                distance, ~0, QueryTriggerInteraction.Ignore);
            // A full buffer means hit ordering may have omitted a nearer blocker.
            // Fail closed rather than incorrectly claiming visual contact.
            if (count >= visibilityHits.Length) return false;
            float nearest = float.PositiveInfinity;
            Transform nearestTransform = null;
            for (int i = 0; i < count; i++)
            {
                Collider hit = visibilityHits[i].collider;
                if (hit == null || hit.transform == playerVehicle || hit.transform.IsChildOf(playerVehicle)) continue;
                float hitDistance = visibilityHits[i].distance;
                if (hitDistance >= nearest) continue;
                nearest = hitDistance;
                nearestTransform = hit.transform;
            }

            return nearestTransform == null || nearestTransform == targetVehicle ||
                nearestTransform.IsChildOf(targetVehicle);
        }

        private void SetVisualContact(bool visible)
        {
            if (hasVisualContact == visible) return;
            hasVisualContact = visible;
            VisualContactChanged?.Invoke(visible);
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