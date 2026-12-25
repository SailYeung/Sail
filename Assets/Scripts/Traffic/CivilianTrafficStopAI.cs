using System;
using UnityEngine;
using UnityEngine.AI;

namespace MetroPolice.Traffic
{
    public enum CivilianDriverState
    {
        Cruising,
        Yielding,
        Stopped,
        Fleeing
    }

    /// <summary>
    /// Lightweight civilian traffic-stop response. Assign a roadside pull-over
    /// point in the scene; the player decides how to handle the stop.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class CivilianTrafficStopAI : MonoBehaviour
    {
        [Header("Driver behaviour")]
        [SerializeField, Range(0f, 1f)] private float complianceChance = 0.88f;
        [SerializeField, Min(0f)] private float stopDistance = 1.8f;
        [SerializeField, Min(0f)] private float fleeDecisionDelay = 2.5f;
        [SerializeField, Min(0f)] private float fleeSpeedMultiplier = 1.25f;
        [SerializeField] private Transform pullOverPoint;
        [SerializeField] private Transform resumeRoutePoint;
        [SerializeField] private Transform fleeRoutePoint;

        [Header("Optional vehicle presentation")]
        [SerializeField] private Light[] brakeLights;
        [SerializeField] private Animator driverAnimator;
        [SerializeField] private string stoppedParameter = "IsStopped";

        private NavMeshAgent agent;
        private float decisionTimer;
        private bool hasReceivedSignal;
        private float originalAgentSpeed;

        public CivilianDriverState State { get; private set; } = CivilianDriverState.Cruising;
        public event Action<CivilianDriverState> StateChanged;
        public event Action<string> DriverResponse;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (agent != null) originalAgentSpeed = agent.speed;
        }

        private void Update()
        {
            if (State == CivilianDriverState.Yielding && agent != null &&
                !agent.pathPending && agent.remainingDistance <= stopDistance)
            {
                StopVehicle();
            }
            else if (State == CivilianDriverState.Fleeing && fleeRoutePoint != null &&
                     agent != null && !agent.pathPending &&
                     agent.remainingDistance <= stopDistance)
            {
                // Keep the vehicle moving along its assigned route; do not teleport it.
                agent.isStopped = true;
            }
        }

        public void ReceivePoliceSignal(bool emergencyLightsOn, bool sirenOn)
        {
            if (State != CivilianDriverState.Cruising || hasReceivedSignal) return;
            if (!emergencyLightsOn && !sirenOn) return;

            hasReceivedSignal = true;
            bool compliant = UnityEngine.Random.value <= complianceChance;
            if (!compliant)
            {
                decisionTimer = fleeDecisionDelay;
                DriverResponse?.Invoke("Driver hesitates and does not immediately yield.");
                Invoke(nameof(BeginFleeing), decisionTimer);
                return;
            }

            if (pullOverPoint == null)
            {
                DriverResponse?.Invoke("Driver acknowledges the signal but no pull-over route is assigned.");
                hasReceivedSignal = false;
                return;
            }

            SetState(CivilianDriverState.Yielding);
            DriverResponse?.Invoke("Driver signals and moves toward the roadside.");
            if (agent != null)
            {
                agent.isStopped = false;
                agent.speed = Mathf.Max(agent.speed, 4f);
                agent.SetDestination(pullOverPoint.position);
            }
        }

        public void StopVehicle()
        {
            if (State != CivilianDriverState.Yielding) return;
            if (agent != null)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
            SetBrakeLights(true);
            if (driverAnimator != null && !string.IsNullOrEmpty(stoppedParameter))
                driverAnimator.SetBool(stoppedParameter, true);
            SetState(CivilianDriverState.Stopped);
            DriverResponse?.Invoke("Vehicle has stopped at the roadside.");
        }

        public void ResumeTraffic()
        {
            if (State != CivilianDriverState.Stopped) return;
            SetBrakeLights(false);
            if (driverAnimator != null && !string.IsNullOrEmpty(stoppedParameter))
                driverAnimator.SetBool(stoppedParameter, false);
            hasReceivedSignal = false;
            if (agent != null)
            {
                agent.speed = originalAgentSpeed > 0f ? originalAgentSpeed : agent.speed;
                agent.isStopped = false;

                // Rejoin the lane using an authored route point when available.
                // Otherwise, sample a short forward point on the NavMesh.
                if (resumeRoutePoint != null)
                {
                    agent.SetDestination(resumeRoutePoint.position);
                }
                else
                {
                    Vector3 forwardCandidate = transform.position + transform.forward * 18f;
                    if (NavMesh.SamplePosition(forwardCandidate, out NavMeshHit hit,
                            10f, NavMesh.AllAreas))
                        agent.SetDestination(hit.position);
                    else
                        agent.ResetPath();
                }
            }
            SetState(CivilianDriverState.Cruising);
            DriverResponse?.Invoke("Driver has been released and is rejoining traffic.");
        }

        private void BeginFleeing()
        {
            if (State != CivilianDriverState.Cruising) return;
            SetState(CivilianDriverState.Fleeing);
            DriverResponse?.Invoke("Driver fails to yield and flees.");
            if (agent == null) return;
            agent.isStopped = false;
            agent.speed *= fleeSpeedMultiplier;
            if (fleeRoutePoint != null) agent.SetDestination(fleeRoutePoint.position);
        }

        private void SetBrakeLights(bool enabledNow)
        {
            if (brakeLights == null) return;
            foreach (Light lightSource in brakeLights)
                if (lightSource != null) lightSource.enabled = enabledNow;
        }

        private void SetState(CivilianDriverState next)
        {
            State = next;
            StateChanged?.Invoke(next);
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(BeginFleeing));
        }
    }
}