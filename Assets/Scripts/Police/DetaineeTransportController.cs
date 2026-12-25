using UnityEngine;
using UnityEngine.AI;

namespace MetroPolice.Police
{
    /// <summary>Prototype escort, patrol-car loading, station arrival and booking flow.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class DetaineeTransportController : MonoBehaviour
    {
        [SerializeField] private SuspectBehaviorAI suspect;
        [SerializeField] private Transform officer;
        [SerializeField] private Transform transportSeat;
        [SerializeField] private Rigidbody transportVehicleBody;
        [SerializeField] private Transform stationDropOff;
        [SerializeField, Min(1f)] private float loadDistance = 2.5f;
        [SerializeField, Min(1f)] private float followDistance = 1.8f;
        [SerializeField, Min(0.1f)] private float destinationRefresh = 0.4f;
        [SerializeField, Min(0f)] private float maximumVehicleSpeed = 0.5f;

        private NavMeshAgent agent;
        private float nextRefresh;
        private bool loaded;

        public bool IsLoaded => loaded;
        public SuspectBehaviorAI Suspect => suspect;

        public void Configure(SuspectBehaviorAI subject, Transform officerTransform,
            Transform seat, Rigidbody vehicleBody, Transform station)
        {
            suspect = subject;
            officer = officerTransform;
            transportSeat = seat;
            transportVehicleBody = vehicleBody;
            stationDropOff = station;
            agent = GetComponent<NavMeshAgent>();
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (suspect == null) suspect = GetComponent<SuspectBehaviorAI>();
        }

        private void Update()
        {
            if (loaded || suspect == null || officer == null ||
                suspect.State != SuspectState.Escorted || Time.time < nextRefresh) return;

            nextRefresh = Time.time + destinationRefresh;
            if (!agent.enabled || !agent.isOnNavMesh) return;

            if (Vector3.Distance(transform.position, officer.position) > followDistance)
            {
                agent.isStopped = false;
                agent.SetDestination(officer.position);
            }
            else
            {
                agent.isStopped = true;
            }
        }

        public bool BeginEscort()
        {
            if (suspect == null || officer == null) return Reject("Escort references are incomplete.");
            if (suspect.State != SuspectState.Detained)
                return Reject("The subject must be detained before escort begins.");
            if (!agent.enabled || !agent.isOnNavMesh)
                return Reject("The subject must be on a valid navigation surface.");
            suspect.IssueCommand(SuspectCommand.FollowOfficer);
            agent.isStopped = false;
            return suspect.State == SuspectState.Escorted;
        }

        public bool LoadIntoTransport()
        {
            if (suspect == null || transportSeat == null)
                return Reject("Transport seat or suspect reference is missing.");
            if (suspect.State != SuspectState.Escorted && suspect.State != SuspectState.Detained)
                return Reject("Only a detained subject can be loaded.");
            if (Vector3.Distance(transform.position, transportSeat.position) > loadDistance)
                return Reject("Bring the subject closer to the transport vehicle.");
            if (transportVehicleBody != null &&
                transportVehicleBody.linearVelocity.magnitude > maximumVehicleSpeed)
                return Reject("The transport vehicle must be stopped.");

            if (agent.enabled) agent.enabled = false;
            transform.SetParent(transportSeat, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            suspect.SetTransported();
            loaded = true;
            return true;
        }

        public bool UnloadAtStation()
        {
            if (!loaded || suspect == null || stationDropOff == null)
                return Reject("The subject is not loaded or the station drop-off is missing.");
            if (transportVehicleBody != null &&
                transportVehicleBody.linearVelocity.magnitude > maximumVehicleSpeed)
                return Reject("Stop the transport vehicle before unloading.");
            if (Vector3.Distance(transportVehicleBody != null ? transportVehicleBody.position : transportSeat.position,
                stationDropOff.position) > 14f)
                return Reject("Drive to the marked station drop-off before unloading.");

            if (!NavMesh.SamplePosition(stationDropOff.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                return Reject("No baked NavMesh was found at the station drop-off. Keep the subject in the vehicle.");

            Transform previousParent = transform.parent;
            Vector3 previousLocalPosition = transform.localPosition;
            Quaternion previousLocalRotation = transform.localRotation;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(hit.position, stationDropOff.rotation);
            agent.enabled = true;
            if (!agent.Warp(hit.position))
            {
                agent.enabled = false;
                transform.SetParent(previousParent, false);
                transform.localPosition = previousLocalPosition;
                transform.localRotation = previousLocalRotation;
                return Reject("The subject could not be placed on the station NavMesh. Transport remains active.");
            }

            loaded = false;
            suspect.SetAtStation();
            return true;
        }

        public void CompleteBooking()
        {
            if (suspect == null) { Reject("Suspect reference is missing."); return; }
            if (suspect.State != SuspectState.AtStation)
            {
                Reject("Bring the subject to the station before completing booking.");
                return;
            }
            suspect.CompleteBooking();
        }

        private bool Reject(string message)
        {
            Debug.LogWarning("[METRO POLICE TRANSPORT] " + message, this);
            return false;
        }
    }
}