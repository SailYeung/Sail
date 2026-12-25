using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Vehicles;
using MetroPolice.UI;

namespace MetroPolice.HUD
{
    /// <summary>Contextual mobile controls for patrol-car trunk inventory and extinguisher use.</summary>
    [DisallowMultipleComponent]
    public sealed class PoliceTrunkMobileHudController : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private PoliceVehicleTrunkController trunk;
        [SerializeField] private FireExtinguisherUseController extinguisher;
        private GameObject panel;
        private Button toggleButton;
        private Button coneButton;
        private Button extinguisherButton;
        private Button flareButton;
        private Button workLightButton;
        private Button deployButton;
        private Button returnButton;
        private MobileActionButton sprayButton;
        private Text toggleLabel;
        private Text coneLabel;
        private Text extinguisherLabel;
        private Text flareLabel;
        private Text workLightLabel;
        private Text deployLabel;
        private Text returnLabel;

        private void Start()
        {
            BuildPanel();
        }

        private void Update()
        {
            if (panel == null || trunk == null) return;
            bool held = !string.IsNullOrEmpty(trunk.HeldEquipmentId);
            bool visible = trunk.IsPlayerInRange || held;
            panel.SetActive(visible);
            if (!visible) return;

            bool open = trunk.IsOpen && trunk.IsPlayerInRange;
            SetVisible(toggleButton, trunk.IsPlayerInRange);
            if (toggleLabel != null) toggleLabel.text = trunk.IsOpen ? "CLOSE TRUNK" : "OPEN TRUNK";
            SetVisible(coneButton, open && !held);
            SetVisible(extinguisherButton, open && !held);
            SetVisible(flareButton, open && !held);
            SetVisible(workLightButton, open && !held);
            SetVisible(deployButton, held && trunk.HeldEquipmentId != "fire_extinguisher");
            SetVisible(returnButton, held && open);
            SetVisible(sprayButton != null ? sprayButton.gameObject : null,
                held && trunk.HeldEquipmentId == "fire_extinguisher");
            if (coneLabel != null) coneLabel.text = "CONE (" + trunk.GetRemaining("traffic_cone") + ")";
            if (extinguisherLabel != null) extinguisherLabel.text = "EXTINGUISHER (" + trunk.GetRemaining("fire_extinguisher") + ")";
            if (flareLabel != null) flareLabel.text = "FLARE (" + trunk.GetRemaining("road_flare") + ")";
            if (workLightLabel != null) workLightLabel.text = "WORK LIGHT (" + trunk.GetRemaining("portable_work_light") + ")";
            if (deployLabel != null) deployLabel.text = held ? "DEPLOY " + trunk.HeldEquipmentId.ToUpperInvariant() : "DEPLOY";
            if (returnLabel != null) returnLabel.text = "RETURN EQUIPMENT";

            if (extinguisher != null)
            {
                if (sprayButton != null && sprayButton.IsPressed) extinguisher.BeginSpray();
                else extinguisher.EndSpray();
            }
        }

        private void BuildPanel()
        {
            panel = new GameObject("PoliceTrunkMobilePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(transform, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.98f, 0.12f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(270f, 330f);
            panel.GetComponent<Image>().color = new Color(0.035f, 0.07f, 0.09f, 0.9f);

            toggleButton = MakeButton("TrunkToggle", "OPEN TRUNK", 0, out toggleLabel);
            coneButton = MakeButton("TakeCone", "CONE", 1, out coneLabel);
            extinguisherButton = MakeButton("TakeExtinguisher", "EXTINGUISHER", 2, out extinguisherLabel);
            flareButton = MakeButton("TakeFlare", "FLARE", 3, out flareLabel);
            workLightButton = MakeButton("TakeWorkLight", "WORK LIGHT", 4, out workLightLabel);
            deployButton = MakeButton("DeployEquipment", "DEPLOY", 5, out deployLabel);
            returnButton = MakeButton("ReturnEquipment", "RETURN", 6, out returnLabel);
            GameObject spray = MakeButton("ExtinguisherSpray", "HOLD TO SPRAY", 7, out _).gameObject;
            sprayButton = spray.AddComponent<MobileActionButton>();
            spray.GetComponent<Button>().interactable = true;

            toggleButton.onClick.AddListener(() => trunk.Interact());
            coneButton.onClick.AddListener(() => trunk.TakeEquipment("traffic_cone"));
            extinguisherButton.onClick.AddListener(() => trunk.TakeEquipment("fire_extinguisher"));
            flareButton.onClick.AddListener(() => trunk.TakeEquipment("road_flare"));
            workLightButton.onClick.AddListener(() => trunk.TakeEquipment("portable_work_light"));
            deployButton.onClick.AddListener(() => trunk.DeployHeldEquipment());
            returnButton.onClick.AddListener(() => trunk.PlaceHeldEquipment());
            panel.SetActive(false);
        }

        private Button MakeButton(string name, string caption, int index, out Text label)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            item.transform.SetParent(panel.transform, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -8f - index * 40f);
            rect.sizeDelta = new Vector2(244f, 34f);
            item.GetComponent<Image>().color = new Color(0.12f, 0.23f, 0.29f, 0.98f);
            Button button = item.GetComponent<Button>();
            GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(item.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            label = textObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 16;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.text = caption;
            return button;
        }

        private static void SetVisible(Behaviour control, bool visible)
        {
            if (control != null) control.gameObject.SetActive(visible);
        }

        private void OnDisable()
        {
            if (extinguisher != null) extinguisher.EndSpray();
        }
    }
}