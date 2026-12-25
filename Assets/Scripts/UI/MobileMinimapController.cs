using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Pursuit;

namespace MetroPolice.UI
{
    /// <summary>
    /// Top-down minimap camera driver for a RawImage in the upper-right HUD.
    /// Assign a dedicated orthographic camera and a RenderTexture in the Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public class MobileMinimapController : MonoBehaviour
    {
        public enum MapOrientation { NorthUp, PlayerUp }

        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private Camera minimapCamera;
        [SerializeField] private RawImage mapDisplay;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private RectTransform waypointMarker;
        [SerializeField] private MinimapRouteRenderer routeRenderer;
        [SerializeField] private RectTransform pursuitMarker;
        [SerializeField, Range(0f, 0.2f)] private float markerEdgePadding = 0.08f;

        [Header("Map")]
        [SerializeField] private MapOrientation orientation = MapOrientation.NorthUp;
        [SerializeField, Min(20f)] private float orthographicSize = 75f;
        [SerializeField, Min(0f)] private float followSharpness = 12f;
        [SerializeField] private float cameraHeight = 120f;
        [SerializeField] private bool showPlayerMarker = true;

        private void Awake()
        {
            if (minimapCamera != null)
            {
                minimapCamera.orthographic = true;
                minimapCamera.orthographicSize = orthographicSize;
                minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }

            if (mapDisplay != null && minimapCamera != null &&
                minimapCamera.targetTexture != null)
                mapDisplay.texture = minimapCamera.targetTexture;

            if (routeRenderer != null) routeRenderer.SetCamera(minimapCamera);

            if (pursuitMarker == null && mapDisplay != null)
            {
                GameObject markerObject = new GameObject("Pursuit_LastKnown_Marker",
                    typeof(RectTransform), typeof(Image));
                markerObject.transform.SetParent(mapDisplay.rectTransform, false);
                pursuitMarker = markerObject.GetComponent<RectTransform>();
                pursuitMarker.anchorMin = new Vector2(0.5f, 0.5f);
                pursuitMarker.anchorMax = new Vector2(0.5f, 0.5f);
                pursuitMarker.pivot = new Vector2(0.5f, 0.5f);
                pursuitMarker.sizeDelta = new Vector2(13f, 13f);
                pursuitMarkerImage = markerObject.GetComponent<Image>();
                pursuitMarkerImage.color = new Color(1f, 0.22f, 0.12f, 1f);
                pursuitMarkerImage.raycastTarget = false;
            }
            else if (pursuitMarker != null)
            {
                pursuitMarkerImage = pursuitMarker.GetComponent<Image>();
            }
            if (pursuitMarker != null) pursuitMarker.gameObject.SetActive(false);

            if (playerMarker != null)
                playerMarker.gameObject.SetActive(showPlayerMarker);
            if (waypointMarker != null)
                waypointMarker.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (player == null || minimapCamera == null) return;

            Vector3 desired = new Vector3(player.position.x,
                player.position.y + cameraHeight, player.position.z);
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            minimapCamera.transform.position = Vector3.Lerp(
                minimapCamera.transform.position, desired, blend);

            float yaw = orientation == MapOrientation.PlayerUp
                ? player.eulerAngles.y : 0f;
            minimapCamera.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            minimapCamera.orthographicSize = orthographicSize;

            if (playerMarker != null)
            {
                playerMarker.gameObject.SetActive(showPlayerMarker);
                // In PlayerUp mode the map rotates with the player, so keep the arrow upright.
                // In NorthUp mode the arrow indicates the player's world heading.
                playerMarker.localEulerAngles = new Vector3(0f, 0f,
                    orientation == MapOrientation.NorthUp ? -player.eulerAngles.y : 0f);
            }
            UpdateWaypointMarker();
            UpdatePursuitMarker();
        }

        public void SetPlayer(Transform target) { player = target; }
        public void SetRoute(System.Collections.Generic.IList<Vector3> worldPoints)
        {
            if (routeRenderer != null) routeRenderer.SetRoute(worldPoints);
        }

        public void ClearRoute()
        {
            if (routeRenderer != null) routeRenderer.ClearRoute();
        }


        public void SetWaypoint(Transform target)
        {
            waypointTarget = target;
            waypointPosition = target != null ? target.position : Vector3.zero;
            hasWaypoint = target != null;
        }

        public void SetWaypointPosition(Vector3 worldPosition)
        {
            waypointTarget = null;
            waypointPosition = worldPosition;
            hasWaypoint = true;
        }

        public void ClearWaypoint()
        {
            waypointTarget = null;
            hasWaypoint = false;
            if (waypointMarker != null) waypointMarker.gameObject.SetActive(false);
        }

        private Transform waypointTarget;
        private Vector3 waypointPosition;
        private bool hasWaypoint;
        private Image pursuitMarkerImage;
        private PursuitManager trackedPursuit;
        private float nextPursuitSearchTime;

        private void UpdateWaypointMarker()
        {
            if (waypointMarker == null || mapDisplay == null || !hasWaypoint)
            {
                if (waypointMarker != null) waypointMarker.gameObject.SetActive(false);
                return;
            }

            Vector3 worldPosition = waypointTarget != null ? waypointTarget.position : waypointPosition;
            Vector3 viewport = minimapCamera.WorldToViewportPoint(worldPosition);
            if (viewport.z <= 0f)
            {
                waypointMarker.gameObject.SetActive(false);
                return;
            }

            waypointMarker.gameObject.SetActive(true);
            float pad = markerEdgePadding;
            Vector2 clamped = new Vector2(Mathf.Clamp(viewport.x, pad, 1f - pad),
                Mathf.Clamp(viewport.y, pad, 1f - pad));
            Rect rect = mapDisplay.rectTransform.rect;
            waypointMarker.anchoredPosition = new Vector2(
                (clamped.x - 0.5f) * rect.width, (clamped.y - 0.5f) * rect.height);

            Vector2 direction = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
            if (direction.sqrMagnitude > 0.0001f)
                waypointMarker.localEulerAngles = new Vector3(0f, 0f,
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        }

        private void UpdatePursuitMarker()
        {
            if (pursuitMarker == null || mapDisplay == null || minimapCamera == null)
                return;

            if (trackedPursuit == null && Time.time >= nextPursuitSearchTime)
            {
                nextPursuitSearchTime = Time.time + 0.5f;
                PursuitManager[] managers =
                    FindObjectsByType<PursuitManager>(FindObjectsSortMode.None);
                for (int i = 0; i < managers.Length; i++)
                {
                    if (managers[i] != null &&
                        (managers[i].State == PursuitState.Active ||
                         managers[i].State == PursuitState.TargetStopped))
                    {
                        trackedPursuit = managers[i];
                        break;
                    }
                }
            }

            bool show = trackedPursuit != null &&
                trackedPursuit.State == PursuitState.Active &&
                !trackedPursuit.HasVisualContact;
            if (!show)
            {
                pursuitMarker.gameObject.SetActive(false);
                if (trackedPursuit != null &&
                    trackedPursuit.State == PursuitState.Inactive)
                    trackedPursuit = null;
                return;
            }

            Vector3 viewport = minimapCamera.WorldToViewportPoint(
                trackedPursuit.LastKnownTargetPosition);
            if (viewport.z <= 0f)
            {
                pursuitMarker.gameObject.SetActive(false);
                return;
            }

            pursuitMarker.gameObject.SetActive(true);
            float pad = markerEdgePadding;
            Vector2 clamped = new Vector2(Mathf.Clamp(viewport.x, pad, 1f - pad),
                Mathf.Clamp(viewport.y, pad, 1f - pad));
            Rect rect = mapDisplay.rectTransform.rect;
            pursuitMarker.anchoredPosition = new Vector2(
                (clamped.x - 0.5f) * rect.width, (clamped.y - 0.5f) * rect.height);

            Vector2 direction = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
            if (direction.sqrMagnitude > 0.0001f)
                pursuitMarker.localEulerAngles = new Vector3(0f, 0f,
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        }

        public void SetMapVisible(bool visible)
        {
            if (mapDisplay != null) mapDisplay.gameObject.SetActive(visible);
        }
        public void SetOrientation(MapOrientation value) { orientation = value; }
        public void SetZoom(float size)
        {
            orthographicSize = Mathf.Clamp(size, 20f, 250f);
        }
    }
}
