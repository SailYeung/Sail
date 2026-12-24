using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Dispatch
{
    public enum IncidentType { TrafficCollision, SpeedingComplaint, DisabledVehicle, NoiseComplaint, ShopTheftReport, SuspiciousActivity }
    public enum IncidentPriority { Routine, Normal, Urgent, Emergency }
    public enum IncidentState { Available, Responding, OnScene, Resolved, Cancelled }

    [Serializable]
    public class PoliceIncident
    {
        public string incidentId;
        public IncidentType type;
        public IncidentPriority priority;
        public IncidentState state;
        public string district;
        public string description;
        public Vector3 worldPosition;
        public bool accepted;
        public bool resolved;
    }

    public class DispatchSystem : MonoBehaviour
    {
        [Header("Callout generation")]
        [SerializeField, Min(30f)] private float minimumIntervalSeconds = 150f;
        [SerializeField, Min(30f)] private float maximumIntervalSeconds = 300f;
        [SerializeField, Min(1)] private int maximumActiveIncidents = 3;
        [SerializeField] private Transform[] calloutSpawnPoints;
        [SerializeField] private Transform playerTransform;

        private readonly List<PoliceIncident> activeIncidents = new List<PoliceIncident>();
        private Coroutine generationRoutine;

        public IReadOnlyList<PoliceIncident> ActiveIncidents => activeIncidents;
        public event Action<PoliceIncident> IncidentCreated;
        public event Action<PoliceIncident> IncidentChanged;

        public void SetCalloutSpawnPoints(Transform[] points)
        {
            calloutSpawnPoints = points ?? new Transform[0];
        }

        private void OnEnable()
        {
            // Calls are available whenever the player is in-game; no shifts or clock-in.
            generationRoutine = StartCoroutine(GenerateIncidents());
        }

        private void OnDisable()
        {
            if (generationRoutine == null) return;
            StopCoroutine(generationRoutine);
            generationRoutine = null;
        }

        private IEnumerator GenerateIncidents()
        {
            while (true)
            {
                float minimum = Mathf.Max(30f, minimumIntervalSeconds);
                float maximum = Mathf.Max(minimum, maximumIntervalSeconds);
                yield return new WaitForSeconds(UnityEngine.Random.Range(minimum, maximum));

                activeIncidents.RemoveAll(i => i == null ||
                    i.state == IncidentState.Resolved || i.state == IncidentState.Cancelled);
                if (activeIncidents.Count >= maximumActiveIncidents) continue;

                PoliceIncident incident = CreateIncident();
                activeIncidents.Add(incident);
                IncidentCreated?.Invoke(incident);
            }
        }

        private PoliceIncident CreateIncident()
        {
            IncidentType type = (IncidentType)UnityEngine.Random.Range(0,
                Enum.GetValues(typeof(IncidentType)).Length);
            Transform location = GetCalloutLocation();
            Vector3 position = location != null ? location.position :
                (playerTransform != null ? playerTransform.position : transform.position);

            return new PoliceIncident
            {
                incidentId = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(),
                type = type,
                priority = RollPriority(type),
                state = IncidentState.Available,
                district = location != null && !string.IsNullOrWhiteSpace(location.name)
                    ? location.name : "Metro City",
                description = GetDescription(type),
                worldPosition = position,
                accepted = false,
                resolved = false
            };
        }

        private Transform GetCalloutLocation()
        {
            if (calloutSpawnPoints == null || calloutSpawnPoints.Length == 0) return null;
            int start = UnityEngine.Random.Range(0, calloutSpawnPoints.Length);
            for (int i = 0; i < calloutSpawnPoints.Length; i++)
            {
                Transform candidate = calloutSpawnPoints[(start + i) % calloutSpawnPoints.Length];
                if (candidate != null) return candidate;
            }
            return null;
        }

        private static IncidentPriority RollPriority(IncidentType type)
        {
            int roll = UnityEngine.Random.Range(0, 100);
            if (type == IncidentType.TrafficCollision && roll < 18) return IncidentPriority.Emergency;
            if ((type == IncidentType.ShopTheftReport || type == IncidentType.SuspiciousActivity) && roll < 12)
                return IncidentPriority.Urgent;
            if (roll < 8) return IncidentPriority.Urgent;
            if (roll < 35) return IncidentPriority.Routine;
            return IncidentPriority.Normal;
        }

        private static string GetDescription(IncidentType type)
        {
            switch (type)
            {
                case IncidentType.TrafficCollision:
                    return "A caller reports a traffic collision. Check hazards, involved parties and injuries.";
                case IncidentType.SpeedingComplaint:
                    return "A caller reports a speeding vehicle. Locate the vehicle and investigate.";
                case IncidentType.DisabledVehicle:
                    return "A disabled vehicle is obstructing the roadway. Check occupants and traffic hazards.";
                case IncidentType.NoiseComplaint:
                    return "A noise complaint has been received. Locate the source and speak with involved parties.";
                case IncidentType.ShopTheftReport:
                    return "A store reports a suspected theft. Contact the reporting party and identify any suspect.";
                default:
                    return "A caller reports suspicious activity. Attend the area and assess the situation.";
            }
        }

        public bool AcceptIncident(string incidentId)
        {
            PoliceIncident incident = FindIncident(incidentId);
            if (incident == null || incident.state != IncidentState.Available) return false;
            incident.accepted = true;
            incident.state = IncidentState.Responding;
            IncidentChanged?.Invoke(incident);
            return true;
        }

        public bool DeclineIncident(string incidentId)
        {
            PoliceIncident incident = FindIncident(incidentId);
            if (incident == null || incident.state != IncidentState.Available) return false;
            incident.state = IncidentState.Cancelled;
            incident.resolved = true;
            IncidentChanged?.Invoke(incident);
            return true;
        }

        public bool MarkOnScene(string incidentId)
        {
            PoliceIncident incident = FindIncident(incidentId);
            if (incident == null || incident.state != IncidentState.Responding) return false;
            incident.state = IncidentState.OnScene;
            IncidentChanged?.Invoke(incident);
            return true;
        }

        public bool ResolveIncident(string incidentId)
        {
            PoliceIncident incident = FindIncident(incidentId);
            if (incident == null || (incident.state != IncidentState.Responding &&
                incident.state != IncidentState.OnScene)) return false;
            incident.state = IncidentState.Resolved;
            incident.resolved = true;
            IncidentChanged?.Invoke(incident);
            return true;
        }

        private PoliceIncident FindIncident(string incidentId)
        {
            if (string.IsNullOrWhiteSpace(incidentId)) return null;
            return activeIncidents.Find(i => i != null && i.incidentId == incidentId);
        }
    }
}