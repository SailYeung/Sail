using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Dispatch
{
    public enum IncidentType { TrafficCollision, SpeedingComplaint, DisabledVehicle, NoiseComplaint, ShopTheftReport, SuspiciousActivity, MedicalEmergency, FatalCollision }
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
        [NonSerialized] public GameObject scenarioActor;
    }

    public class DispatchSystem : MonoBehaviour
    {
        [Header("Callout generation")]
        [SerializeField, Min(30f)] private float minimumIntervalSeconds = 150f;
        [SerializeField, Min(30f)] private float maximumIntervalSeconds = 300f;
        [SerializeField, Min(1)] private int maximumActiveIncidents = 3;
        [SerializeField] private Transform[] calloutSpawnPoints;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private GameObject suspectVisualPrefab;

        private static readonly IncidentType[] CoreCalloutTypes =
        {
            IncidentType.TrafficCollision, IncidentType.SpeedingComplaint,
            IncidentType.DisabledVehicle, IncidentType.NoiseComplaint,
            IncidentType.ShopTheftReport, IncidentType.SuspiciousActivity
        };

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
            IncidentType type = CoreCalloutTypes[UnityEngine.Random.Range(0, CoreCalloutTypes.Length)];
            Transform location = GetCalloutLocation();
            Vector3 position = location != null ? location.position :
                (playerTransform != null ? playerTransform.position : transform.position);

            PoliceIncident incident = new PoliceIncident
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
            if (type == IncidentType.MedicalEmergency || type == IncidentType.FatalCollision)
                CreateIncidentPatient(position, incident.incidentId,
                    type == IncidentType.FatalCollision ? MetroPolice.Emergency.MedicalCondition.Deceased :
                    (UnityEngine.Random.value < 0.25f ? MetroPolice.Emergency.MedicalCondition.Critical :
                    MetroPolice.Emergency.MedicalCondition.Injured));
            if (type == IncidentType.ShopTheftReport || type == IncidentType.SuspiciousActivity)
                incident.scenarioActor = CreateIncidentSuspect(position, incident.incidentId);
            else if (type == IncidentType.DisabledVehicle)
                incident.scenarioActor = CreateDisabledVehicleScene(position, incident.incidentId, false);
            else if (type == IncidentType.TrafficCollision)
                incident.scenarioActor = CreateDisabledVehicleScene(position, incident.incidentId, true);
            return incident;
        }

        private static GameObject CreateSpeedingScene(Vector3 position, string incidentId)
        {
            GameObject scene = new GameObject("Speeding Complaint " + incidentId);
            scene.transform.position = position;
            GameObject vehicle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vehicle.name = "Reported Speeding Vehicle";
            vehicle.transform.SetParent(scene.transform, false);
            vehicle.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            vehicle.transform.localScale = new Vector3(1.9f, 0.72f, 4.3f);
            Renderer renderer = vehicle.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (renderer != null && shader != null)
            {
                Material material = new Material(shader);
                material.color = new Color(0.12f, 0.24f, 0.48f);
                renderer.sharedMaterial = material;
            }
            var body = vehicle.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            vehicle.AddComponent<MetroPolice.Traffic.CivilianDriverProfile>().GenerateRandomRecord();
            var traffic = vehicle.AddComponent<MetroPolice.Traffic.CivilianRoadTrafficAI>();
            traffic.SetCruiseSpeed(21f);

            var graph = FindFirstObjectByType<MetroPolice.Navigation.RoadNavigationGraph>();
            List<Vector3> route = new List<Vector3>();
            if (graph != null && graph.NodeCount > 1)
            {
                for (int attempt = 0; attempt < 24 && route.Count < 2; attempt++)
                {
                    int targetNode = Random.Range(0, graph.NodeCount);
                    if (!graph.TryGetNodePosition(targetNode, out Vector3 destination)) continue;
                    if (Vector3.Distance(position, destination) < 45f) continue;
                    graph.TryFindRouteAvoidingClosures(position, destination, route);
                }
            }
            if (route.Count >= 2)
            {
                List<Transform> points = new List<Transform>();
                GameObject routeRoot = new GameObject("SpeedingRoute_" + incidentId);
                routeRoot.transform.SetParent(scene.transform, false);
                for (int i = 0; i < route.Count; i++)
                {
                    GameObject point = new GameObject("RoutePoint_" + i.ToString("D2"));
                    point.transform.SetParent(routeRoot.transform, false);
                    point.transform.position = route[i];
                    points.Add(point.transform);
                }
                traffic.SetRoadGraph(graph);
                traffic.SetRoute(points, false);
            }
            else
            {
                // Without a road route, keep the reported vehicle stationary rather than
                // sending it on a straight-line path through buildings or sidewalks.
                traffic.enabled = false;
            }
            return scene;
        }

        private static GameObject CreateNoiseComplaintScene(Vector3 position, string incidentId)
        {
            GameObject scene = new GameObject("Noise Complaint " + incidentId);
            scene.transform.position = position;
            GameObject speaker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            speaker.name = "Reported Noise Source";
            speaker.transform.SetParent(scene.transform, false);
            speaker.transform.localPosition = new Vector3(1.4f, 0.65f, 0.8f);
            speaker.transform.localScale = new Vector3(0.8f, 1.1f, 0.55f);
            Renderer speakerRenderer = speaker.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (speakerRenderer != null && shader != null)
            {
                Material material = new Material(shader);
                material.color = new Color(0.07f, 0.08f, 0.09f);
                speakerRenderer.sharedMaterial = material;
            }
            GameObject resident = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            resident.name = "Noise Complaint Resident";
            resident.transform.SetParent(scene.transform, false);
            resident.transform.localPosition = new Vector3(-1.5f, 1f, 1.2f);
            resident.transform.localScale = new Vector3(0.45f, 0.95f, 0.45f);
            resident.AddComponent<MetroPolice.Police.SuspectBehaviorAI>()
                .ConfigureDisposition(MetroPolice.Police.SuspectDisposition.Cooperative, 0.95f, 0.01f);
            AudioSource noise = speaker.AddComponent<AudioSource>();
            noise.clip = CreateNoiseComplaintTone();
            noise.loop = true;
            noise.playOnAwake = true;
            noise.spatialBlend = 1f;
            noise.volume = 0.3f;
            noise.minDistance = 3f;
            noise.maxDistance = 24f;
            noise.rolloffMode = AudioRolloffMode.Linear;
            noise.Play();
            return scene;
        }

        private static AudioClip CreateNoiseComplaintTone()
        {
            const int sampleRate = 22050;
            const int sampleCount = sampleRate;
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                float envelope = 0.55f + 0.45f * Mathf.Sin(time * Mathf.PI * 2f * 1.5f);
                samples[i] = Mathf.Sin(time * Mathf.PI * 2f * 145f) * 0.08f * envelope;
            }
            AudioClip clip = AudioClip.Create("Original_Noise_Complaint_Hum", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static GameObject CreateDisabledVehicleScene(Vector3 position, string incidentId, bool collision)
        {
            GameObject scene = new GameObject((collision ? "Traffic Collision " : "Disabled Vehicle ") + incidentId);
            scene.transform.position = position;
            int count = collision ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                GameObject vehicle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                vehicle.name = collision ? "Collision Vehicle " + (i + 1) : "Disabled Civilian Vehicle";
                vehicle.transform.SetParent(scene.transform, false);
                vehicle.transform.localPosition = new Vector3(collision ? (i == 0 ? -2.2f : 2.2f) : 0f,
                    0.58f, collision ? (i == 0 ? 0.8f : -0.8f) : 0f);
                vehicle.transform.localRotation = Quaternion.Euler(0f, collision ? (i == 0 ? -18f : 24f) : 0f, 0f);
                vehicle.transform.localScale = new Vector3(1.9f, 0.72f, 4.3f);
                Renderer renderer = vehicle.GetComponent<Renderer>();
                if (renderer != null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (shader != null)
                    {
                        Material material = new Material(shader);
                        material.color = i == 0 ? new Color(0.18f, 0.25f, 0.34f) :
                            new Color(0.38f, 0.14f, 0.12f);
                        renderer.sharedMaterial = material;
                    }
                }
                Rigidbody body = vehicle.AddComponent<Rigidbody>();
                body.mass = 1450f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                var profile = vehicle.AddComponent<MetroPolice.Traffic.CivilianDriverProfile>();
                profile.GenerateRandomRecord();
                var trafficAI = vehicle.AddComponent<MetroPolice.Traffic.CivilianRoadTrafficAI>();
                trafficAI.MarkDisabledForRecovery();

                GameObject cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cabin.name = "Vehicle Cabin";
                cabin.transform.SetParent(vehicle.transform, false);
                cabin.transform.localPosition = new Vector3(0f, 0.78f, -0.2f);
                cabin.transform.localScale = new Vector3(0.84f, 0.85f, 0.48f);
                cabin.GetComponent<Renderer>().sharedMaterial = renderer != null
                    ? renderer.sharedMaterial : null;
                Collider cabinCollider = cabin.GetComponent<Collider>();
                if (cabinCollider != null) Destroy(cabinCollider);
            }
            return scene;
        }

        private GameObject CreateIncidentSuspect(Vector3 position, string incidentId)
        {
            GameObject suspect = new GameObject("Callout Suspect " + incidentId);
            suspect.transform.position = position + new Vector3(2f, 0f, 2f);
            GameObject visual;
            if (suspectVisualPrefab != null)
            {
                visual = Instantiate(suspectVisualPrefab, suspect.transform);
                visual.name = "Suspect Humanoid Visual";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;
                var nestedDriver = visual.GetComponent<MetroPolice.Characters.HumanoidAnimationDriver>();
                if (nestedDriver != null) Destroy(nestedDriver);
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.name = "Suspect Visual";
                visual.transform.SetParent(suspect.transform, false);
                visual.transform.localPosition = Vector3.up;
                visual.transform.localScale = new Vector3(0.48f, 0.95f, 0.48f);
                Collider visualCollider = visual.GetComponent<Collider>();
                if (visualCollider != null) Destroy(visualCollider);
            }
            var agent = suspect.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.speed = 3.5f;
            agent.angularSpeed = 220f;
            agent.acceleration = 9f;
            agent.stoppingDistance = 1.4f;
            var behavior = suspect.AddComponent<MetroPolice.Police.SuspectBehaviorAI>();
            if (visual.GetComponentInChildren<Animator>(true) != null)
                suspect.AddComponent<MetroPolice.Characters.HumanoidAnimationDriver>();
            float roll = UnityEngine.Random.value;
            if (roll < 0.55f)
                behavior.ConfigureDisposition(MetroPolice.Police.SuspectDisposition.Cooperative, 0.96f, 0.02f);
            else if (roll < 0.85f)
                behavior.ConfigureDisposition(MetroPolice.Police.SuspectDisposition.Nervous, 0.78f, 0.18f);
            else
                behavior.ConfigureDisposition(MetroPolice.Police.SuspectDisposition.Defiant, 0.58f, 0.48f);
            return suspect;
        }

        private static void CreateIncidentPatient(Vector3 position, string incidentId,
            MetroPolice.Emergency.MedicalCondition condition)
        {
            GameObject patient = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            patient.name = "Incident Patient " + incidentId;
            patient.transform.position = position + Vector3.up * 0.9f;
            patient.transform.localScale = new Vector3(0.45f, 0.9f, 0.45f);
            Collider collider = patient.GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
            Renderer renderer = patient.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader != null)
                {
                    Material material = new Material(shader);
                    material.color = condition == MetroPolice.Emergency.MedicalCondition.Deceased
                        ? new Color(0.22f, 0.2f, 0.2f) : new Color(0.55f, 0.25f, 0.2f);
                    renderer.sharedMaterial = material;
                }
            }
            patient.AddComponent<MetroPolice.Emergency.MedicalPatient>()
                .Configure("PAT-" + incidentId, condition);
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
            if ((type == IncidentType.TrafficCollision || type == IncidentType.MedicalEmergency || type == IncidentType.FatalCollision) && roll < 45) return IncidentPriority.Emergency;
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
                case IncidentType.MedicalEmergency:
                    return "Medical emergency reported. Secure the scene and request EMS.";
                case IncidentType.FatalCollision:
                    return "Severe collision reported with a possible fatality. Secure the scene and request EMS and a medical examiner when appropriate.";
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
            CleanupScenarioActor(incident);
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
            CleanupScenarioActor(incident);
            IncidentChanged?.Invoke(incident);
            return true;
        }

        private static void CleanupScenarioActor(PoliceIncident incident)
        {
            if (incident == null || incident.scenarioActor == null) return;
            Destroy(incident.scenarioActor);
            incident.scenarioActor = null;
        }

        private PoliceIncident FindIncident(string incidentId)
        {
            if (string.IsNullOrWhiteSpace(incidentId)) return null;
            return activeIncidents.Find(i => i != null && i.incidentId == incidentId);
        }
    }
}