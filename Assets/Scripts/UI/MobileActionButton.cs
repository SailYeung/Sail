using UnityEngine;
using UnityEngine.EventSystems;

namespace MetroPolice.UI
{
    public class MobileActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool IsPressed { get; private set; }
        public bool WasPressedThisFrame { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsPressed = true;
            WasPressedThisFrame = true;
        }

        public void OnPointerUp(PointerEventData eventData) => IsPressed = false;

        private void LateUpdate() => WasPressedThisFrame = false;

        private void OnDisable()
        {
            IsPressed = false;
            WasPressedThisFrame = false;
        }
    }
}
