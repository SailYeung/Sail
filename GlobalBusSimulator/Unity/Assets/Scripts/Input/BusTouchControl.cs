using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Add this component to a UI button and select its action in the Inspector.
/// Hold actions stay active while the pointer is down and reset on release.
/// </summary>
public sealed class BusTouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public enum ControlAction { Throttle, Brake, SteerLeft, SteerRight }

    [SerializeField] private BusController target;
    [SerializeField] private ControlAction action;

    public void OnPointerDown(PointerEventData eventData) => Apply(true);
    public void OnPointerUp(PointerEventData eventData) => Apply(false);
    public void OnPointerExit(PointerEventData eventData) => Apply(false);

    private void Apply(bool pressed)
    {
        if (target == null) return;

        switch (action)
        {
            case ControlAction.Throttle:
                target.SetThrottle(pressed ? 1f : 0f);
                break;
            case ControlAction.Brake:
                target.SetBrake(pressed ? 1f : 0f);
                break;
            case ControlAction.SteerLeft:
                target.SetSteering(pressed ? -1f : 0f);
                break;
            case ControlAction.SteerRight:
                target.SetSteering(pressed ? 1f : 0f);
                break;
        }
    }

    private void OnDisable()
    {
        if (target != null) target.ReleaseAllControls();
    }
}
