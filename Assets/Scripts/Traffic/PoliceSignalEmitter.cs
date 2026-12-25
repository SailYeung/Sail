using System.Collections.Generic;
using UnityEngine;
using MetroPolice.Vehicles;
using MetroPolice.Pursuit;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Relays active patrol lights/siren to nearby civilian traffic AI.
    /// Place on the same GameObject as PoliceVehicleController.
    /// </summary>
    [RequireComponent(typeof(PoliceVehicleController))]
    public class PoliceSignalEmitter : MonoBehaviour
    {
        [SerializeField, Min(5f)] private float signalRadius = 45f;
        [SerializeField, Min(0.1f)] private float scanInterval = 0.5f;
        [SerializeField] private LayerMask trafficLayers = ~0;

        private PoliceVehicleController policeVehicle;
        private float nextScanTime;
        private PursuitManager pursuitManager;
        private readonly HashSet<CivilianRoadTrafficAI> escalatedRefusals =
            new HashSet<CivilianRoadTrafficAI>();

        private void Awake()
        {
            policeVehicle = GetComponent<PoliceVehicleController>();
        }

        private void Update()
        {
            if (Time.time < nextScanTime) return;
            nextScanTime = Time.time + scanInterval;

            bool lights = policeVehicle.AreEmergencyLightsOn;
            bool siren = policeVehicle.IsSirenOn;
            if (!lights && !siren) return;

            // Keep destroyed traffic actors from accumulating in the escalation set.
            escalatedRefusals.RemoveWhere(vehicle => vehicle == null);
            Collider[] nearby = Physics.OverlapSphere(
                transform.position, signalRadius, trafficLayers,
                QueryTriggerInteraction.Ignore);
            CivilianRoadTrafficAI targetedRoadVehicle = null;
            CivilianTrafficStopAI targetedNavVehicle = null;
            float nearestTargetDistance = float.PositiveInfinity;
            Vector3 patrolForward = transform.forward;

            foreach (Collider hit in nearby)
            {
                CivilianTrafficStopAI civilian = hit.GetComponentInParent<CivilianTrafficStopAI>();
                if (civilian != null)
                {
                    Vector3 toCivilian = civilian.transform.position - transform.position;
                    float civilianDistance = toCivilian.magnitude;
                    Vector3 civilianDirection = civilianDistance > 0.1f
                        ? toCivilian / civilianDistance : Vector3.zero;
                    if (civilianDistance > 1f && civilianDistance <= signalRadius &&
                        Vector3.Dot(patrolForward, civilianDirection) >= 0.65f &&
                        Vector3.Dot(patrolForward, civilian.transform.forward) >= 0.55f &&
                        Mathf.Abs(Vector3.Dot(civilianDirection, transform.right)) < 0.65f &&
                        civilianDistance < nearestTargetDistance)
                    {
                        nearestTargetDistance = civilianDistance;
                        targetedNavVehicle = civilian;
                        targetedRoadVehicle = null;
                    }
                    continue;
                }

                // Rigidbody-driven road traffic uses its own pull-over route and
                // must not receive a NavMeshAgent-based traffic-stop command.
                CivilianRoadTrafficAI roadVehicle =
                    hit.GetComponentInParent<CivilianRoadTrafficAI>();
                if (roadVehicle == null) continue;

                // All nearby traffic yields to an approaching emergency vehicle.
                roadVehicle.ReceiveEmergencyPassageSignal(transform.position, patrolForward);

                // A traffic-stop command targets the nearest vehicle actually
                // ahead of the patrol, rather than ordering every nearby car to stop.
                Vector3 toVehicle = roadVehicle.transform.position - transform.position;
                float distance = toVehicle.magnitude;
                Vector3 vehicleDirection = distance > 0.1f
                    ? toVehicle / distance : Vector3.zero;
                if (distance <= 1f || distance > signalRadius ||
                    Vector3.Dot(patrolForward, vehicleDirection) < 0.65f ||
                    Vector3.Dot(patrolForward, roadVehicle.transform.forward) < 0.55f ||
                    Mathf.Abs(Vector3.Dot(vehicleDirection, transform.right)) >= 0.65f ||
                    distance >= nearestTargetDistance)
                    continue;
                nearestTargetDistance = distance;
                targetedRoadVehicle = roadVehicle;
                targetedNavVehicle = null;
            }

            if (targetedNavVehicle != null)
                targetedNavVehicle.ReceivePoliceSignal(lights, siren);

            if (targetedRoadVehicle != null)
            {
                targetedRoadVehicle.ReceivePoliceSignal(lights, siren);
                if (targetedRoadVehicle.HasRefusedPoliceStop &&
                    escalatedRefusals.Add(targetedRoadVehicle))
                {
                    if (pursuitManager == null)
                    {
                        pursuitManager = GetComponent<PursuitManager>();
                        if (pursuitManager == null)
                            pursuitManager = gameObject.AddComponent<PursuitManager>();
                        pursuitManager.SetPlayerVehicle(transform);
                    }
                    pursuitManager.StartPursuit(targetedRoadVehicle.transform);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(transform.position, signalRadius);
        }
    }
}