using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Traffic;
using MetroPolice.Vehicles;

namespace MetroPolice.HUD
{
    /// <summary>Deploys or removes a compact roadblock from beside a patrol vehicle.</summary>
    [DisallowMultipleComponent]
    public sealed class RoadblockDeploymentHudController : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField, Min(3f)] private float vehicleAccessDistance = 8f;
        private GameObject deployed;
        private GameObject panel;
        private GameObject panel;
        private Button button;
        private Text label;

        private void Start()
        {
            panel = new GameObject("RoadblockControl", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.84f, 0.42f);
            rect.sizeDelta = new Vector2(190f, 66f);
            panel.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.15f, 0.88f);
            button = panel.AddComponent<Button>();
            button.onClick.AddListener(ToggleRoadblock);
            var textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(panel.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            label = textObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 18;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
        }

        private void Update()
        {
            PoliceVehicleController nearest = null;
            float best = vehicleAccessDistance * vehicleAccessDistance;
            foreach (var patrol in PoliceVehicleController.ActivePatrolVehicles)
            {
                if (patrol == null || !patrol.isActiveAndEnabled) continue;
                float distance = player != null ?
                    (patrol.transform.position - player.position).sqrMagnitude : float.MaxValue;
                if (distance < best) { best = distance; nearest = patrol; }
            }
            bool canUse = nearest != null;
            if (panel != null) panel.SetActive(canUse || deployed != null);
            if (button != null) button.interactable = deployed != null || canUse;
            if (label != null) label.text = deployed != null ? "REMOVE ROADBLOCK" :
                canUse ? "DEPLOY ROADBLOCK" : "NEAR PATROL CAR";
        }

        private void ToggleRoadblock()
        {
            if (deployed != null)
            {
                Destroy(deployed);
                deployed = null;
                return;
            }

            PoliceVehicleController nearest = null;
            float best = vehicleAccessDistance * vehicleAccessDistance;
            foreach (var patrol in PoliceVehicleController.ActivePatrolVehicles)
            {
                if (patrol == null || !patrol.isActiveAndEnabled || player == null) continue;
                float distance = (patrol.transform.position - player.position).sqrMagnitude;
                if (distance < best) { best = distance; nearest = patrol; }
            }
            if (nearest == null) return;

            Vector3 forward = nearest.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            Vector3 position = nearest.transform.position + forward.normalized * 8f;
            deployed = new GameObject("Police Portable Roadblock");
            deployed.transform.SetPositionAndRotation(
                nearest.transform.position + forward.normalized * 8f,
                Quaternion.LookRotation(forward.normalized, Vector3.up));
            var barrierCollider = deployed.AddComponent<BoxCollider>();
            barrierCollider.size = new Vector3(6.5f, 1.1f, 0.35f);
            deployed.AddComponent<RoadClosureBarrier>().Configure(6.5f, 0.35f, 1.1f, 35f);
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "Roadblock Beam";
            beam.transform.SetParent(deployed.transform, false);
            beam.transform.localPosition = Vector3.up * 0.55f;
            beam.transform.localScale = new Vector3(6.5f, 1.1f, 0.35f);
            Collider beamCollider = beam.GetComponent<Collider>();
            if (beamCollider != null) Destroy(beamCollider);
            Renderer renderer = beam.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (renderer != null && shader != null)
            {
                var material = new Material(shader);
                material.color = new Color(0.9f, 0.55f, 0.08f);
                renderer.sharedMaterial = material;
            }
            CreateCone(deployed.transform, new Vector3(-2.7f, 0.45f, 0f));
            CreateCone(deployed.transform, new Vector3(2.7f, 0.45f, 0f));
        }

        private static void CreateCone(Transform parent, Vector3 localPosition)
        {
            GameObject cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cone.name = "Roadblock Safety Cone";
            cone.transform.SetParent(parent, false);
            cone.transform.localPosition = localPosition;
            cone.transform.localScale = new Vector3(0.32f, 0.45f, 0.32f);
            Renderer renderer = cone.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (renderer != null && shader != null)
            {
                var material = new Material(shader);
                material.color = new Color(1f, 0.28f, 0.03f);
                renderer.sharedMaterial = material;
            }
            Collider collider = cone.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }
    }
}