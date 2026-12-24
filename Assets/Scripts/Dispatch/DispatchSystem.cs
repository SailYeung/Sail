using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Dispatch
{
    public enum IncidentType
    {
        TrafficCollision,
        SpeedingComplaint,
        DisabledVehicle,
        NoiseComplaint,
        ShopTheftReport,
        SuspiciousActivity
    }

    public enum IncidentPriority
    {
        Routine,
        Normal,
        Urgent,
        Emergency
    }

    [Serializable]
    public class PoliceIncident
    {
        public string incidentId;
        public IncidentType type;
        public IncidentPriority priority;
        public string district;
        public string description;
        public Vector3 worldPosition;
        public bool accepted;
        public bool resolved;
    }

    public class DispatchSystem : MonoBehaviour
    {
        [SerializeField, Min(30f)] private float minimumIntervalSeconds = 150f;
        [SerializeField, Min(30f)] private float maximumIntervalSeconds = 300f;
        [SerializeField] private int maximumActiveIncidents = 3;

        private readonly List<PoliceIncident> activeIncidents = new List<PoliceIncident>();
        private Coroutine generationRoutine;

        public IReadOnlyList<PoliceIncident> ActiveIncidents => activeIncidents;
        public event Action<PoliceIncident> IncidentCreated;

        private void OnEnable()
        {
            // Dispatch runs continuously while the game is active.
            // There is intentionally no shift, clock-in, or clock-out mechanic.
            generationRoutine = StartCoroutine(GenerateIncidents());
        }

        private void OnDisable()
        {
            if (generationRoutine != null) StopCoroutine(generationRoutine);
        }

        private IEnumerator GenerateIncidents()
        {
            while (true)
            {
                float wait = UnityEngine.Random.Range(minimumIntervalSeconds, maximumIntervalSeconds);
                yield return new WaitForSeconds(wait);

                activeIncidents.RemoveAll(i => i.resolved);
                if (activeIncidents.Count >= maximumActiveIncidents) continue;

                var incident = new PoliceIncident
                {
                    incidentId = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(),
                    type = (IncidentType)UnityEngine.Random.Range(0, Enum.GetValues(typeof(IncidentType)).Length),
                    priority = IncidentPriority.Normal,
                    district = "Metro City",
                    description = "A new call is available. Review the details and decide whether to respond.",
                    worldPosition = Vector3.zero,
                    accepted = false,
                    resolved = false
                };

                activeIncidents.Add(incident);
                IncidentCreated?.Invoke(incident);
            }
        }

        public bool AcceptIncident(string incidentId)
        {
            var incident = activeIncidents.Find(i => i.incidentId == incidentId && !i.resolved);
            if (incident == null) return false;
            incident.accepted = true;
            return true;
        }

        public bool ResolveIncident(string incidentId)
        {
            var incident = activeIncidents.Find(i => i.incidentId == incidentId);
            if (incident == null) return false;
            incident.resolved = true;
            return true;
        }
    }
}
