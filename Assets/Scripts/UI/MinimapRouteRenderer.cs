using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MetroPolice.UI
{
    /// <summary>
    /// Draws a world-space route over the minimap. Place this Graphic on a
    /// transparent UI object whose RectTransform exactly matches the map image.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinimapRouteRenderer : Graphic
    {
        [SerializeField] private Camera minimapCamera;
        [SerializeField, Min(1f)] private float lineThickness = 4f;
        [SerializeField] private Color routeColor = new Color(0.15f, 0.78f, 1f, 0.95f);

        private readonly List<Vector3> routePoints = new List<Vector3>();

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
        }

        public void SetCamera(Camera camera) { minimapCamera = camera; SetVerticesDirty(); }

        public void SetRoute(IList<Vector3> worldPoints)
        {
            routePoints.Clear();
            if (worldPoints != null)
                for (int i = 0; i < worldPoints.Count; i++)
                    routePoints.Add(worldPoints[i]);
            SetVerticesDirty();
        }

        public void ClearRoute()
        {
            routePoints.Clear();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (minimapCamera == null || routePoints.Count < 2) return;

            Rect rect = rectTransform.rect;
            float halfWidth = lineThickness * 0.5f;
            for (int i = 0; i < routePoints.Count - 1; i++)
            {
                Vector3 a = minimapCamera.WorldToViewportPoint(routePoints[i]);
                Vector3 b = minimapCamera.WorldToViewportPoint(routePoints[i + 1]);
                if (a.z <= 0f || b.z <= 0f) continue;

                Vector2 p0 = new Vector2(
                    Mathf.Clamp01(a.x) * rect.width + rect.xMin,
                    Mathf.Clamp01(a.y) * rect.height + rect.yMin);
                Vector2 p1 = new Vector2(
                    Mathf.Clamp01(b.x) * rect.width + rect.xMin,
                    Mathf.Clamp01(b.y) * rect.height + rect.yMin);
                Vector2 delta = p1 - p0;
                if (delta.sqrMagnitude < 0.01f) continue;

                Vector2 normal = new Vector2(-delta.y, delta.x).normalized * halfWidth;
                int index = vh.currentVertCount;
                AddVertex(vh, p0 - normal);
                AddVertex(vh, p0 + normal);
                AddVertex(vh, p1 + normal);
                AddVertex(vh, p1 - normal);
                vh.AddTriangle(index, index + 1, index + 2);
                vh.AddTriangle(index, index + 2, index + 3);
            }
        }

        private void AddVertex(VertexHelper vh, Vector2 position)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = routeColor;
            vh.AddVert(vertex);
        }
    }
}
