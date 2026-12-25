using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Pursuit;
using MetroPolice.UI;

namespace MetroPolice.Support
{
    /// <summary>Police air unit that tracks a live fleeing vehicle and keeps its last known position.</summary>
    [DisallowMultipleComponent]
    public sealed class PoliceAirSupportManager : MonoBehaviour
    {
        [SerializeField] private PursuitManager pursuit;
        [SerializeField] private Transform playerVehicle;
        [SerializeField] private MobileActionButton requestButton;
        [SerializeField] private Text statusText;
        [SerializeField, Min(12f)] private float altitude = 34f;
        [SerializeField, Min(8f)] private float followDistance = 28f;
        [SerializeField, Min(1f)] private float trackingRefresh = 0.2f;
        [SerializeField, Min(2f)] private float lostTargetSearchSeconds = 18f;

        private GameObject helicopter;
        private Transform target;
        private Light searchLight;
        private Vector3 lastKnownPosition;
        private float nextRefresh;
        private float lostTargetTimer;
        private bool tracking;

        public bool IsTracking => tracking;
        public Vector3 LastKnownPosition => lastKnownPosition;

        private void Awake()
        {
            if (pursuit == null) pursuit = FindFirstObjectByType<PursuitManager>();
        }

        private void Update()
        {
            if (requestButton != null && requestButton.WasPressedThisFrame)
                RequestAirSupport();

            if (!tracking || helicopter == null) return;
            if (pursuit == null) pursuit = FindFirstObjectByType<PursuitManager>();
            if (pursuit != null && (pursuit.State == PursuitState.Active ||
                pursuit.State == PursuitState.TargetStopped) && pursuit.TargetVehicle != null)
            {
                target = pursuit.TargetVehicle;
                if (pursuit.HasVisualContact)
                {
                    // Only refresh the aircraft's live position while ground units
                    // still have visual contact. Otherwise preserve the last seen point.
                    lastKnownPosition = pursuit.LastKnownTargetPosition;
                    lostTargetTimer = 0f;
                    UpdateAircraft(lastKnownPosition, true);
                }
                else
                {
                    // Do not let the helicopter magically follow a hidden suspect
                    // through buildings or beyond the ground unit's visual range.
                    lastKnownPosition = pursuit.LastKnownTargetPosition;
                    lostTargetTimer += Time.deltaTime;
                    UpdateAircraft(lastKnownPosition, false);
                    if (lostTargetTimer >= lostTargetSearchSeconds)
                        ReturnToBase();
                }
                return;
            }

            if (pursuit != null && pursuit.State != PursuitState.Active &&
                pursuit.State != PursuitState.TargetStopped)
                target = null;

            if (target != null && target.gameObject.activeInHierarchy)
            {
                lastKnownPosition = target.position;
                lostTargetTimer = 0f;
                UpdateAircraft(lastKnownPosition, true);
                return;
            }

            lostTargetTimer += Time.deltaTime;
            UpdateAircraft(lastKnownPosition, false);
            if (lostTargetTimer >= lostTargetSearchSeconds)
                ReturnToBase();
        }

        public void RequestAirSupport()
        {
            if (tracking)
            {
                SetStatus("POLICE AIR UNIT ALREADY DEPLOYED.");
                return;
            }
            if (pursuit == null) pursuit = FindFirstObjectByType<PursuitManager>();
            if (pursuit == null || pursuit.State != PursuitState.Active || pursuit.TargetVehicle == null)
            {
                SetStatus("AIR SUPPORT AVAILABLE DURING AN ACTIVE VEHICLE PURSUIT.");
                return;
            }

            target = pursuit.TargetVehicle;
            lastKnownPosition = target.position;
            lostTargetTimer = 0f;
            Vector3 spawn = lastKnownPosition + new Vector3(-followDistance, altitude + 16f, -followDistance);
            helicopter = CreatePoliceHelicopter(spawn);
            tracking = true;
            SetStatus("POLICE AIR UNIT EN ROUTE — TARGET TRACKING ACTIVE.");
        }

        private void UpdateAircraft(Vector3 targetPosition, bool hasVisual)
        {
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + trackingRefresh;
            Vector3 desired = targetPosition + new Vector3(-followDistance, altitude, -followDistance * 0.65f);
            helicopter.transform.position = Vector3.Lerp(helicopter.transform.position, desired,
                Mathf.Clamp01(Time.deltaTime * 1.8f));
            Vector3 direction = targetPosition - helicopter.transform.position;
            if (direction.sqrMagnitude > 0.01f)
                helicopter.transform.rotation = Quaternion.Slerp(helicopter.transform.rotation,
                    Quaternion.LookRotation(direction.normalized, Vector3.up), Time.deltaTime * 2f);
            if (searchLight != null)
            {
                searchLight.enabled = hasVisual;
                searchLight.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            }
            SetStatus(hasVisual
                ? "POLICE AIR UNIT OVERHEAD — LIVE VISUAL ON SUSPECT."
                : "POLICE AIR UNIT SEARCHING — LAST KNOWN POSITION MARKED.");
        }

        private GameObject CreatePoliceHelicopter(Vector3 position)
        {
            GameObject root = new GameObject("METRO POLICE AIR SUPPORT");
            root.transform.position = position;
            CreatePart(root.transform, "Fuselage", Vector3.zero,
                new Vector3(1.9f, 1.45f, 4.6f), new Color(0.12f, 0.16f, 0.19f));
            CreatePart(root.transform, "Cockpit", new Vector3(0f, 0.18f, 1.45f),
                new Vector3(1.62f, 0.95f, 1.45f), new Color(0.08f, 0.18f, 0.24f));
            CreatePart(root.transform, "TailBoom", new Vector3(0f, 0.15f, -3f),
                new Vector3(0.28f, 0.28f, 3.2f), new Color(0.12f, 0.16f, 0.19f));
            CreatePart(root.transform, "MainRotor", new Vector3(0f, 1.05f, 0f),
                new Vector3(0.18f, 0.08f, 9f), new Color(0.07f, 0.07f, 0.07f));
            CreatePart(root.transform, "TailRotor", new Vector3(0f, 0.25f, -4.45f),
                new Vector3(0.1f, 1.45f, 0.12f), new Color(0.07f, 0.07f, 0.07f));
            GameObject lamp = new GameObject("AirSearchlight");
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(0f, -0.35f, 0.8f);
            searchLight = lamp.AddComponent<Light>();
            searchLight.type = LightType.Spot;
            searchLight.range = 75f;
            searchLight.spotAngle = 34f;
            searchLight.intensity = 4f;
            searchLight.color = new Color(0.82f, 0.9f, 1f);
            searchLight.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            for (int i = 0; i < 2; i++)
            {
                GameObject skid = CreatePart(root.transform, "LandingSkid" + i,
                    new Vector3(i == 0 ? -0.85f : 0.85f, -0.85f, 0f),
                    new Vector3(0.08f, 0.08f, 3.2f), new Color(0.08f, 0.08f, 0.08f));
            }
            return root;
        }

        private static GameObject CreatePart(Transform parent, string name, Vector3 localPosition,
            Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader != null)
                {
                    Material material = new Material(shader);
                    material.color = color;
                    renderer.sharedMaterial = material;
                }
            }
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            return part;
        }

        private void ReturnToBase()
        {
            tracking = false;
            if (helicopter != null) Destroy(helicopter);
            helicopter = null;
            target = null;
            searchLight = null;
            SetStatus("POLICE AIR UNIT RETURNED TO BASE.");
        }

        private void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }

        private void OnDisable()
        {
            if (helicopter != null) Destroy(helicopter);
            helicopter = null;
            tracking = false;
        }
    }
}
