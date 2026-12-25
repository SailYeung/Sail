using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MetroPolice.UI;

namespace MetroPolice.Emergency
{
    public enum EmergencyUnitState { EnRoute, OnScene, Working, Departing }

    /// <summary>Simple ground responder that travels to a scene and performs its assigned role.</summary>
    [DisallowMultipleComponent]
    public sealed class EmergencyGroundUnitAI : MonoBehaviour
    {
        [SerializeField] private float travelSpeed = 8f;
        [SerializeField] private float arrivalRadius = 3f;
        private Vector3 destination;
        private EmergencyUnitState state;
        private float workTimer;
        private bool coroner;
        private bool transportPatients;

        public void Dispatch(Vector3 target, bool isCoroner, bool transportAfterTreatment = false)
        {
            destination = target;
            coroner = isCoroner;
            transportPatients = transportAfterTreatment;
            state = EmergencyUnitState.EnRoute;
        }

        private void Update()
        {
            if (state == EmergencyUnitState.EnRoute)
            {
                Vector3 next = Vector3.MoveTowards(transform.position, destination,
                    travelSpeed * Time.deltaTime);
                Vector3 direction = next - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(direction.normalized, Vector3.up), 100f * Time.deltaTime);
                transform.position = next;
                if (Vector3.Distance(transform.position, destination) <= arrivalRadius)
                {
                    state = EmergencyUnitState.OnScene;
                    workTimer = 0f;
                }
            }
            else if (state == EmergencyUnitState.OnScene || state == EmergencyUnitState.Working)
            {
                state = EmergencyUnitState.Working;
                workTimer += Time.deltaTime;
                if (workTimer >= (coroner ? 5f : 8f))
                {
                    if (coroner) ExaminePatients();
                    else TreatPatients();
                    state = EmergencyUnitState.Departing;
                    destination = transform.position + transform.forward * 55f;
                }
            }
            else if (state == EmergencyUnitState.Departing)
            {
                transform.position = Vector3.MoveTowards(transform.position, destination,
                    travelSpeed * Time.deltaTime);
                if (Vector3.Distance(transform.position, destination) < 1f)
                    Destroy(gameObject);
            }
        }

        private void TreatPatients()
        {
            MedicalPatient[] patients = FindObjectsByType<MedicalPatient>(FindObjectsSortMode.None);
            for (int i = 0; i < patients.Length; i++)
            {
                if (patients[i] == null || !patients[i].RequiresMedicalAttention) continue;
                if (Vector3.Distance(transform.position, patients[i].transform.position) <= 22f)
                    if (patients[i].Stabilize() && transportPatients) patients[i].Transport();
            }
        }

        private void ExaminePatients()
        {
            MedicalPatient[] patients = FindObjectsByType<MedicalPatient>(FindObjectsSortMode.None);
            for (int i = 0; i < patients.Length; i++)
            {
                if (patients[i] == null || !patients[i].IsDeceased) continue;
                if (Vector3.Distance(transform.position, patients[i].transform.position) <= 22f)
                    patients[i].Examine();
            }
        }
    }

    /// <summary>Rotorcraft proxy with an elevated approach, hover, and departure flight profile.</summary>
    [DisallowMultipleComponent]
    public sealed class EmergencyHelicopterAI : MonoBehaviour
    {
        private Vector3 scenePosition;
        private Vector3 departurePosition;
        private float cruiseAltitude = 24f;
        private float flightSpeed = 18f;
        private float hoverTimer;
        private int phase;

        public void Dispatch(Vector3 target)
        {
            scenePosition = target + Vector3.up * cruiseAltitude;
            departurePosition = target + new Vector3(0f, cruiseAltitude + 18f, -70f);
            phase = 0;
        }

        private void Update()
        {
            if (phase == 0)
            {
                transform.position = Vector3.MoveTowards(transform.position, scenePosition,
                    flightSpeed * Time.deltaTime);
                FaceTarget(scenePosition);
                if (Vector3.Distance(transform.position, scenePosition) < 1.5f)
                {
                    phase = 1;
                    hoverTimer = 0f;
                }
            }
            else if (phase == 1)
            {
                hoverTimer += Time.deltaTime;
                if (hoverTimer >= 10f) phase = 2;
            }
            else
            {
                transform.position = Vector3.MoveTowards(transform.position, departurePosition,
                    flightSpeed * Time.deltaTime);
                FaceTarget(departurePosition);
                if (Vector3.Distance(transform.position, departurePosition) < 2f)
                    Destroy(gameObject);
            }
            Transform rotor = transform.Find("MainRotor");
            if (rotor != null) rotor.Rotate(Vector3.up, 1250f * Time.deltaTime, Space.Self);
            Transform tailRotor = transform.Find("TailRotor");
            if (tailRotor != null) tailRotor.Rotate(Vector3.forward, 1600f * Time.deltaTime, Space.Self);
        }

        private void FaceTarget(Vector3 target)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction.normalized, Vector3.up), 45f * Time.deltaTime);
        }
    }

    /// <summary>Player-requested EMS, doctor, air-medical and coroner response.</summary>
    [DisallowMultipleComponent]
    public sealed class EmergencyServicesManager : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Text status;
        [SerializeField] private MobileActionButton ambulanceButton;
        [SerializeField] private MobileActionButton doctorButton;
        [SerializeField] private MobileActionButton helicopterButton;
        [SerializeField] private MobileActionButton coronerButton;
        [SerializeField] private float groundSpawnDistance = 38f;
        private readonly List<GameObject> activeUnits = new List<GameObject>();

        private void Update()
        {
            if (ambulanceButton != null && ambulanceButton.WasPressedThisFrame) RequestGroundMedical(false);
            if (doctorButton != null && doctorButton.WasPressedThisFrame) RequestGroundMedical(true);
            if (helicopterButton != null && helicopterButton.WasPressedThisFrame) RequestAirMedical();
            if (coronerButton != null && coronerButton.WasPressedThisFrame) RequestCoroner();
            activeUnits.RemoveAll(unit => unit == null);
        }

        public void RequestGroundMedical(bool doctorOnly)
        {
            if (!TryGetScene(out Vector3 scene, out string reason)) { SetStatus(reason); return; }
            GameObject unit = CreateGroundUnit(doctorOnly ? "METRO EMS - Doctor Response" :
                "METRO EMS - Ambulance", scene, doctorOnly ? new Color(0.18f, 0.58f, 0.78f) :
                new Color(0.88f, 0.9f, 0.88f));
            unit.GetComponent<EmergencyGroundUnitAI>().Dispatch(scene, false, !doctorOnly);
            SetStatus(doctorOnly ? "Doctor response unit dispatched." : "Ambulance and paramedic unit dispatched.");
        }

        public void RequestAirMedical()
        {
            if (!TryGetScene(out Vector3 scene, out string reason)) { SetStatus(reason); return; }
            GameObject helicopter = CreateHelicopter(scene + Vector3.up * 45f);
            helicopter.GetComponent<EmergencyHelicopterAI>().Dispatch(scene);
            SetStatus("Air medical helicopter dispatched. Establish a clear landing zone.");
        }

        public void RequestCoroner()
        {
            if (!TryGetScene(out Vector3 scene, out string reason)) { SetStatus(reason); return; }
            MedicalPatient[] patients = FindObjectsByType<MedicalPatient>(FindObjectsSortMode.None);
            bool deceasedNearby = false;
            for (int i = 0; i < patients.Length; i++)
                if (patients[i] != null && patients[i].IsDeceased &&
                    Vector3.Distance(patients[i].transform.position, scene) <= 35f)
                    deceasedNearby = true;
            if (!deceasedNearby)
            {
                SetStatus("Coroner unavailable: no deceased person recorded at this scene.");
                return;
            }
            GameObject unit = CreateGroundUnit("METRO MEDICAL EXAMINER", scene,
                new Color(0.16f, 0.17f, 0.19f));
            unit.GetComponent<EmergencyGroundUnitAI>().Dispatch(scene, true);
            SetStatus("Medical examiner dispatched. Preserve the scene.");
        }

        private bool TryGetScene(out Vector3 scene, out string reason)
        {
            scene = player != null ? player.position : transform.position;
            reason = string.Empty;
            if (player == null) { reason = "Player position unavailable."; return false; }
            MedicalPatient[] patients = FindObjectsByType<MedicalPatient>(FindObjectsSortMode.None);
            float best = 150f * 150f;
            for (int i = 0; i < patients.Length; i++)
            {
                if (patients[i] == null) continue;
                float d = (patients[i].transform.position - player.position).sqrMagnitude;
                if (d < best) { best = d; scene = patients[i].transform.position; }
            }
            return true;
        }

        private GameObject CreateGroundUnit(string unitName, Vector3 target, Color color)
        {
            Vector3 direction = target - (player != null ? player.position : transform.position);
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) direction = Vector3.forward;
            Vector3 spawn = target - direction.normalized * groundSpawnDistance;
            GameObject root = new GameObject(unitName);
            root.transform.SetPositionAndRotation(spawn, Quaternion.LookRotation(direction.normalized));
            CreatePart(root.transform, "VehicleBody", new Vector3(0f, 0.8f, 0f),
                new Vector3(2.1f, 1.2f, 4.8f), color);
            CreatePart(root.transform, "VehicleCabin", new Vector3(0f, 1.55f, -0.25f),
                new Vector3(1.8f, 0.85f, 2.25f), new Color(0.12f, 0.16f, 0.19f));
            for (int side = -1; side <= 1; side += 2)
            for (int axle = -1; axle <= 1; axle += 2)
            {
                GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.transform.SetParent(root.transform, false);
                wheel.transform.localPosition = new Vector3(side * 1.08f, 0.38f, axle * 1.45f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.68f, 0.16f, 0.68f);
                Destroy(wheel.GetComponent<Collider>());
            }
            root.AddComponent<EmergencyGroundUnitAI>();
            activeUnits.Add(root);
            return root;
        }

        private GameObject CreateHelicopter(Vector3 position)
        {
            GameObject root = new GameObject("METRO AIR MEDICAL - Helicopter");
            root.transform.position = position;
            CreatePart(root.transform, "Fuselage", Vector3.zero, new Vector3(1.8f, 1.45f, 4.5f),
                new Color(0.88f, 0.88f, 0.82f));
            CreatePart(root.transform, "Cockpit", new Vector3(0f, 0.2f, 1.45f),
                new Vector3(1.55f, 1.0f, 1.35f), new Color(0.12f, 0.2f, 0.25f));
            CreatePart(root.transform, "TailBoom", new Vector3(0f, 0.2f, -2.8f),
                new Vector3(0.28f, 0.3f, 2.7f), new Color(0.82f, 0.82f, 0.78f));
            CreatePart(root.transform, "MainRotor", new Vector3(0f, 1.0f, 0f),
                new Vector3(0.22f, 0.08f, 8.2f), new Color(0.12f, 0.12f, 0.12f));
            CreatePart(root.transform, "TailRotor", new Vector3(0f, 0.25f, -4.05f),
                new Vector3(0.1f, 1.6f, 0.12f), new Color(0.12f, 0.12f, 0.12f));
            root.AddComponent<EmergencyHelicopterAI>();
            activeUnits.Add(root);
            return root;
        }

        private static void CreatePart(Transform parent, string name, Vector3 position,
            Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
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
            Destroy(part.GetComponent<Collider>());
        }

        private void SetStatus(string message)
        {
            if (status != null) status.text = message;
        }
    }
}
