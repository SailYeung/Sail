using UnityEngine;
using UnityEngine.EventSystems;

namespace MetroPolice.UI
{
    public class MobileLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [SerializeField] private float sensitivity = 0.12f;
        public Vector2 LookDelta { get; private set; }

        public void OnPointerDown(PointerEventData eventData) => LookDelta = Vector2.zero;

        public void OnDrag(PointerEventData eventData)
        {
            LookDelta = eventData.delta * sensitivity;
        }

        private void LateUpdate() => LookDelta = Vector2.zero;
    }
}
