using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Traffic;

namespace MetroPolice.UI
{
    /// <summary>
    /// Projects active police road closures onto the upper-right minimap.
    /// Place this on a RectTransform stretched over the minimap RawImage.
    /// </summary>
    public sealed class RoadClosureMinimapOverlay : MonoBehaviour
    {
        [SerializeField] private Camera minimapCamera;
        [SerializeField] private RawImage mapDisplay;
        [SerializeField] private RectTransform markerRoot;
        [SerializeField] private Sprite markerSprite;
        [SerializeField] private Color markerColor = new Color(1f, 0.25f, 0.12f, 1f);
        [SerializeField, Min(4f)] private float markerSize = 12f;
        [SerializeField, Range(0f, 0.2f)] private float edgePadding = 0.06f;

        private readonly Dictionary<RoadClosureBarrier, RectTransform> markers =
            new Dictionary<RoadClosureBarrier, RectTransform>();
        private readonly seen.Clear();
        private readonly stale.Clear();

        private void LateUpdate()
        {
            if (minimapCamera == null || mapDisplay == null || markerRoot == null) return;
            IReadOnlyList<RoadClosureBarrier> active = RoadClosureBarrier.ActiveBarriers;
            HashSet<RoadClosureBarrier> seen = new HashSet<RoadClosureBarrier>();

            for (int i = 0; i < active.Count; i++)
            {
                RoadClosureBarrier barrier = active[i];
                if (barrier == null || !barrier.isActiveAndEnabled) continue;
                seen.Add(barrier);
                if (!markers.TryGetValue(barrier, out RectTransform marker) || marker == null)
                {
                    marker = CreateMarker(barrier);
                    markers[barrier] = marker;
                }

                Vector3 viewport = minimapCamera.WorldToViewportPoint(barrier.transform.position);
                bool visible = viewport.z > 0f;
                marker.gameObject.SetActive(visible);
                if (!visible) continue;

                float pad = edgePadding;
                Vector2 clamped = new Vector2(Mathf.Clamp(viewport.x, pad, 1f - pad),
                    Mathf.Clamp(viewport.y, pad, 1f - pad));
                Rect rect = mapDisplay.rectTransform.rect;
                marker.anchoredPosition = new Vector2(
                    (clamped.x - 0.5f) * rect.width,
                    (clamped.y - 0.5f) * rect.height);
            }

            List<RoadClosureBarrier> stale = new List<RoadClosureBarrier>();
            foreach (var pair in markers)
                if (pair.Key == null || !seen.Contains(pair.Key)) stale.Add(pair.Key);
            for (int i = 0; i < stale.Count; i++)
            {
                if (markers.TryGetValue(stale[i], out RectTransform marker) && marker != null)
                    Destroy(marker.gameObject);
                markers.Remove(stale[i]);
            }
        }

        private RectTransform CreateMarker(RoadClosureBarrier barrier)
        {
            GameObject markerObject = new GameObject("RoadClosure_MapMarker",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            markerObject.transform.SetParent(markerRoot, false);
            RectTransform rect = markerObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(markerSize, markerSize);
            Image image = markerObject.GetComponent<Image>();
            image.sprite = markerSprite;
            image.color = markerColor;
            image.raycastTarget = false;
            return rect;
        }
    }
}
