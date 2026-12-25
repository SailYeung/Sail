using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Vehicles
{
    [Serializable]
    public sealed class TrunkEquipment
    {
        public string id;
        public string displayName;
        public GameObject storedVisual;
        public GameObject handPrefab;
        [Min(0)] public int quantity = 1;
        [NonSerialized] public int remaining;
    }

    /// <summary>
    /// Interactive patrol-car trunk with visible stored equipment and simple take/place flow.
    /// Hook Interact, TakeEquipment and PlaceHeldEquipment to contextual mobile UI buttons.
    /// </summary>
    public sealed class PoliceVehicleTrunkController : MonoBehaviour
    {
        [Header("Access")]
        [SerializeField] private Transform player;
        [SerializeField] private Transform trunkInteractionPoint;
        [SerializeField, Min(0.5f)] private float interactionDistance = 2.5f;
        [SerializeField] private Transform hatch;
        [SerializeField] private Vector3 hatchOpenLocalEuler = new Vector3(-65f, 0f, 0f);
        [SerializeField, Min(0.1f)] private float hatchAnimationTime = 0.65f;

        [Header("Equipment")]
        [SerializeField] private TrunkEquipment[] equipment;
        [SerializeField] private Transform handSocket;
        [SerializeField] private Transform placementOrigin;
        [SerializeField] private float placementForwardDistance = 1.4f;
        [SerializeField] private LayerMask placementGroundMask = ~0;

        public bool IsOpen { get; private set; }
        public bool IsPlayerInRange => CanReachTrunk();
        public int EquipmentTypeCount => equipmentById.Count;
        public string HeldEquipmentId { get; private set; }
        public bool IsHoldingEquipment(string id) => heldObject != null && HeldEquipmentId == id;
        public event Action<bool> TrunkStateChanged;
        public event Action<string, int> EquipmentChanged;
        public event Action<string> InteractionMessage;

        private Quaternion hatchClosedRotation;
        private Coroutine hatchRoutine;
        private GameObject heldObject;
        private readonly Dictionary<string, TrunkEquipment> equipmentById =
            new Dictionary<string, TrunkEquipment>();

        private void Awake()
        {
            if (hatch != null) hatchClosedRotation = hatch.localRotation;
            if (equipment == null) return;

            foreach (TrunkEquipment item in equipment)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.id)) continue;
                item.remaining = Mathf.Max(0, item.quantity);
                equipmentById[item.id] = item;
                if (item.storedVisual != null)
                    item.storedVisual.SetActive(item.remaining > 0);
            }
        }

        public void Interact()
        {
            if (!CanReachTrunk())
            {
                Notify("Move closer to the rear of the patrol vehicle.");
                return;
            }

            SetOpen(!IsOpen);
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            if (!open && heldObject != null)
            {
                Notify("Return or place the equipment before closing the trunk.");
                return;
            }

            IsOpen = open;
            if (hatchRoutine != null) StopCoroutine(hatchRoutine);
            if (hatch != null)
                hatchRoutine = StartCoroutine(AnimateHatch(open));
            TrunkStateChanged?.Invoke(IsOpen);
            Notify(open ? "Patrol trunk opened." : "Patrol trunk closed.");
        }

        public bool TakeEquipment(string id)
        {
            if (!IsOpen || !CanReachTrunk())
            {
                Notify("Open the trunk and stand beside it first.");
                return false;
            }
            if (heldObject != null)
            {
                Notify("Your hands are already occupied.");
                return false;
            }
            if (!equipmentById.TryGetValue(id, out TrunkEquipment item) ||
                item.remaining <= 0 || item.handPrefab == null)
            {
                Notify("This equipment is unavailable.");
                return false;
            }
            if (handSocket == null)
            {
                Notify("Hand socket is not configured.");
                return false;
            }

            heldObject = Instantiate(item.handPrefab, handSocket);
            heldObject.transform.localPosition = Vector3.zero;
            heldObject.transform.localRotation = Quaternion.identity;
            Collider[] heldColliders = heldObject.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < heldColliders.Length; i++) heldColliders[i].enabled = false;
            item.remaining--;
            HeldEquipmentId = item.id;
            if (item.storedVisual != null)
                item.storedVisual.SetActive(item.remaining > 0);
            EquipmentChanged?.Invoke(item.id, item.remaining);
            Notify("Taken: " + item.displayName);
            return true;
        }

        public bool PlaceHeldEquipment()
        {
            if (heldObject == null || string.IsNullOrEmpty(HeldEquipmentId)) return false;
            if (!IsOpen || !CanReachTrunk())
            {
                Notify("Return equipment beside the open trunk.");
                return false;
            }

            if (!equipmentById.TryGetValue(HeldEquipmentId, out TrunkEquipment item))
                return false;

            Destroy(heldObject);
            heldObject = null;
            HeldEquipmentId = null;
            item.remaining = Mathf.Min(item.quantity, item.remaining + 1);
            if (item.storedVisual != null) item.storedVisual.SetActive(true);
            EquipmentChanged?.Invoke(item.id, item.remaining);
            Notify("Equipment returned: " + item.displayName);
            return true;
        }

        public bool DeployHeldEquipment()
        {
            Vector3 origin = placementOrigin != null ? placementOrigin.position : transform.position;
            Vector3 forward = placementOrigin != null ? placementOrigin.forward : transform.forward;
            Vector3 candidate = origin + forward * placementForwardDistance;
            if (!Physics.Raycast(candidate + Vector3.up * 2f, Vector3.down, out RaycastHit hit,
                5f, placementGroundMask, QueryTriggerInteraction.Ignore))
            {
                Notify("No suitable ground found.");
                return false;
            }
            return TryDeployHeldEquipmentAt(hit.point, Quaternion.LookRotation(
                Vector3.ProjectOnPlane(forward, Vector3.up).normalized, Vector3.up), out _);
        }

        public bool TryDeployHeldEquipmentAt(Vector3 position, Quaternion rotation, out GameObject deployed)
        {
            deployed = null;
            if (heldObject == null || string.IsNullOrEmpty(HeldEquipmentId)) return false;
            if (!equipmentById.TryGetValue(HeldEquipmentId, out TrunkEquipment item)) return false;
            if (item.id != "traffic_cone" && item.id != "road_flare" && item.id != "portable_work_light")
            {
                Notify("This equipment cannot be deployed on the ground.");
                return false;
            }
            if (item.handPrefab == null) return false;

            deployed = Instantiate(item.handPrefab, position, rotation);
            deployed.transform.SetParent(null);
            Destroy(heldObject);
            heldObject = null;
            HeldEquipmentId = null;
            Notify(item.id == "traffic_cone" ? "Traffic cone placed." :
                item.id == "road_flare" ? "Road flare deployed." : "Portable work light deployed.");
            return true;
        }

        public bool ConsumeHeldEquipment(string expectedId)
        {
            if (heldObject == null || HeldEquipmentId != expectedId) return false;
            Destroy(heldObject);
            heldObject = null;
            HeldEquipmentId = null;
            Notify("Used: " + expectedId);
            return true;
        }

        public int GetRemaining(string id)
        {
            return equipmentById.TryGetValue(id, out TrunkEquipment item) ? item.remaining : 0;
        }

        private bool CanReachTrunk()
        {
            if (player == null) return true;
            Vector3 point = trunkInteractionPoint != null
                ? trunkInteractionPoint.position : transform.position;
            return Vector3.Distance(player.position, point) <= interactionDistance;
        }

        private IEnumerator AnimateHatch(bool open)
        {
            Quaternion from = hatch.localRotation;
            Quaternion to = open
                ? hatchClosedRotation * Quaternion.Euler(hatchOpenLocalEuler)
                : hatchClosedRotation;
            float elapsed = 0f;
            while (elapsed < hatchAnimationTime)
            {
                elapsed += Time.deltaTime;
                hatch.localRotation = Quaternion.Slerp(from, to,
                    Mathf.Clamp01(elapsed / hatchAnimationTime));
                yield return null;
            }
            hatch.localRotation = to;
            hatchRoutine = null;
        }

        private void Notify(string message)
        {
            InteractionMessage?.Invoke(message);
            Debug.Log("[METRO POLICE] " + message, this);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 point = trunkInteractionPoint != null
                ? trunkInteractionPoint.position : transform.position;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(point, interactionDistance);
        }
    }
}
