using UnityEngine;
using UnityEngine.AI;
using MetroPolice.Vehicles;

namespace MetroPolice.Characters
{
    /// <summary>
    /// Lightweight NavMesh pedestrian roaming with a basic response to an approaching
    /// patrol vehicle using emergency lights or siren.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class PedestrianWanderAI : MonoBehaviour
    {
        [Header("Wandering")]
        [SerializeField] private Transform areaCenter;
        [SerializeField, Min(2f)] private float wanderRadius = 28f;
        [SerializeField, Min(1f)] private float destinationInterval = 5f;
        [SerializeField, Min(0f)] private float idleChance = 0.2f;
        [SerializeField, Min(0f)] private float idleDuration = 2f;

        [Header("Emergency vehicle response")]
        [SerializeField, Min(2f)] private float policeAwarenessRadius = 18f;
        [SerializeField, Min(2f)] private float fleeDistance = 12f;
        [SerializeField, Min(0.5f)] private float fleeRepathInterval = 1.2f;

        private NavMeshAgent agent;
        private float nextDestinationTime;
        private bool fleeing;
        private Vector3 homePosition;

        public bool IsFleeing => fleeing;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            homePosition = areaCenter != null ? areaCenter.position : transform.position;
        }

        private void Update()
        {
            if (!agent.enabled || !agent.isOnNavMesh) return;

            if (TryFindEmergencyVehicle(out Vector3 policePosition))
            {
                if (!fleeing) nextDestinationTime = 0f;
                fleeing = true;
                if (Time.time >= nextDestinationTime)
                {
                    nextDestinationTime = Time.time + fleeRepathInterval;
                    FleeFrom(policePosition);
                }
                return;
            }

            if (fleeing)
            {
                fleeing = false;
                nextDestinationTime = 0f;
                agent.isStopped = false;
                ChooseWanderDestination();
                return;
            }

            if (Time.time >= nextDestinationTime &&
                (!agent.hasPath || agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 1f)))
                ChooseWanderDestination();
        }

        private bool TryFindEmergencyVehicle(out Vector3 position)
        {
            position = Vector3.zero;
            var patrols = PoliceVehicleController.ActivePatrolVehicles;
            float bestDistance = policeAwarenessRadius;
            bool found = false;

            for (int i = 0; i < patrols.Count; i++)
            {
                PoliceVehicleController patrol = patrols[i];
                if (patrol == null || !patrol.isActiveAndEnabled ||
                    (!patrol.IsSirenOn && !patrol.AreEmergencyLightsOn)) continue;
                float distance = Vector3.Distance(transform.position, patrol.transform.position);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                position = patrol.transform.position;
                found = true;
            }
            return found;
        }

        private void FleeFrom(Vector3 policePosition)
        {
            Vector3 away = transform.position - policePosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            Vector3 candidate = transform.position + away.normalized * fleeDistance +
                Random.insideUnitSphere * 3f;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, fleeDistance, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
        }

        private void ChooseWanderDestination()
        {
            nextDestinationTime = Time.time + destinationInterval;
            if (Random.value < idleChance)
            {
                agent.isStopped = true;
                nextDestinationTime += idleDuration;
                return;
            }

            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            Vector3 candidate = homePosition + new Vector3(offset.x, 0f, offset.y);
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
        }

        public void SetWanderCenter(Transform center)
        {
            areaCenter = center;
            if (center != null) homePosition = center.position;
        }
    }
}
