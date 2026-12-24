using UnityEngine;
using UnityEngine.UI;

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

        [Header("Map")]
        [SerializeField] private MapOrientation orientation = MapOrientation.NorthUp;
        [SerializeField, Min(10f)] private float viewHeight = 90f;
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

            if (playerMarker != null)
                playerMarker.gameObject.SetActive(showPlayerMarker);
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
        }

        public void SetPlayer(Transform target) { player = target; }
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
