using UnityEngine;
using UnityEngine.EventSystems;

namespace MetroPolice.UI
{
    public class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField, Range(0.1f, 1f)] private float handleRange = 0.65f;

        public Vector2 Value { get; private set; }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null || handle == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    background, eventData.position, eventData.pressEventCamera, out var localPoint))
                return;

            var halfSize = background.rect.size * 0.5f;
            var normalized = new Vector2(
                halfSize.x > 0 ? localPoint.x / halfSize.x : 0,
                halfSize.y > 0 ? localPoint.y / halfSize.y : 0);

            Value = Vector2.ClampMagnitude(normalized, 1f);
            handle.anchoredPosition = new Vector2(
                Value.x * halfSize.x * handleRange,
                Value.y * halfSize.y * handleRange);
        }

        public void OnPointerUp(PointerEventData eventData) => ResetValue();

        private void OnDisable() => ResetValue();

        private void ResetValue()
        {
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
    }
}
