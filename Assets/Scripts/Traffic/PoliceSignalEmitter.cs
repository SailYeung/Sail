using UnityEngine;
using MetroPolice.Vehicles;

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

            Collider[] nearby = Physics.OverlapSphere(
                transform.position, signalRadius, trafficLayers,
                QueryTriggerInteraction.Ignore);

            foreach (Collider hit in nearby)
            {
                CivilianTrafficStopAI civilian = hit.GetComponentInParent<CivilianTrafficStopAI>();
                if (civilian != null)
                {
                    civilian.ReceivePoliceSignal(lights, siren);
                    continue;
                }

                // Rigidbody-driven road traffic uses its own pull-over route and
                // must not receive a NavMeshAgent-based traffic-stop command.
                CivilianRoadTrafficAI roadVehicle =
                    hit.GetComponentInParent<CivilianRoadTrafficAI>();
                if (roadVehicle != null)
                    roadVehicle.ReceivePoliceSignal(lights, siren);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(transform.position, signalRadius);
        }
    }
}