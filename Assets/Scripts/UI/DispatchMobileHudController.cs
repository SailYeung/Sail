using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Dispatch;

namespace MetroPolice.UI
{
    /// <summary>Minimal touch callout panel for accepting, declining and resolving dispatch incidents.</summary>
    [DisallowMultipleComponent]
    public sealed class DispatchMobileHudController : MonoBehaviour
    {
        [SerializeField] private DispatchSystem dispatch;
        [SerializeField] private DispatchNavigationBridge navigation;
        [SerializeField] private Transform player;
        [SerializeField, Min(5f)] private float arrivalDistance = 25f;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text heading;
        [SerializeField] private Text description;
        [SerializeField] private Text status;
        [SerializeField] private MobileActionButton acceptButton;
        [SerializeField] private MobileActionButton declineButton;
        [SerializeField] private MobileActionButton onSceneButton;
        [SerializeField] private MobileActionButton resolveButton;

        private string selectedIncidentId;

        private void OnEnable()
        {
            if (dispatch != null)
            {
                dispatch.IncidentCreated += OnIncidentChanged;
                dispatch.IncidentChanged += OnIncidentChanged;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (dispatch != null)
            {
                dispatch.IncidentCreated -= OnIncidentChanged;
                dispatch.IncidentChanged -= OnIncidentChanged;
            }
        }

        private void Update()
        {
            if (acceptButton != null && acceptButton.WasPressedThisFrame) AcceptSelected();
            if (declineButton != null && declineButton.WasPressedThisFrame) DeclineSelected();
            if (onSceneButton != null && onSceneButton.WasPressedThisFrame) MarkOnScene();
            if (resolveButton != null && resolveButton.WasPressedThisFrame) ResolveSelected();
        }

        public void AcceptSelected()
        {
            PoliceIncident incident = FindSelected();
            if (incident == null || incident.state != IncidentState.Available) return;
            if (!dispatch.AcceptIncident(incident.incidentId)) return;
            if (navigation != null) navigation.TrackIncident(incident.incidentId);
            Refresh();
        }

        public void DeclineSelected()
        {
            PoliceIncident incident = FindSelected();
            if (incident == null || incident.state != IncidentState.Available) return;
            dispatch.DeclineIncident(incident.incidentId);
            if (navigation != null && navigation.TrackedIncidentId == incident.incidentId)
                navigation.ClearTrackedIncident();
            selectedIncidentId = null;
            Refresh();
        }

        public void MarkOnScene()
        {
            PoliceIncident incident = FindSelected();
            if (incident == null || incident.state != IncidentState.Responding) return;
            if (player != null && Vector3.Distance(player.position, incident.worldPosition) > arrivalDistance)
            {
                if (status != null) status.text = "TOO FAR FROM SCENE — FOLLOW THE ROUTE";
                return;
            }
            if (navigation != null && navigation.TrackedIncidentId == incident.incidentId)
                navigation.MarkTrackedIncidentOnScene();
            else
                dispatch.MarkOnScene(incident.incidentId);
            Refresh();
        }

        public void ResolveSelected()
        {
            PoliceIncident incident = FindSelected();
            if (incident == null || incident.state != IncidentState.OnScene) return;
            dispatch.ResolveIncident(incident.incidentId);
            if (navigation != null && navigation.TrackedIncidentId == incident.incidentId)
                navigation.ClearTrackedIncident();
            selectedIncidentId = null;
            Refresh();
        }

        private void OnIncidentChanged(PoliceIncident incident)
        {
            if (incident == null) return;
            if (string.IsNullOrEmpty(selectedIncidentId) ||
                incident.state == IncidentState.Available ||
                incident.incidentId == selectedIncidentId)
                Refresh();
        }

        private void Refresh()
        {
            PoliceIncident selected = FindSelected();
            if (selected == null)
            {
                selected = FindNextOpenIncident();
                selectedIncidentId = selected != null ? selected.incidentId : null;
            }

            bool visible = selected != null;
            if (panel != null) panel.SetActive(visible);
            if (!visible) return;

            if (heading != null)
                heading.text = selected.priority.ToString().ToUpperInvariant() + "  |  " +
                    selected.type.ToString().Replace("Complaint", " Complaint").Replace("Report", " Report");
            if (description != null)
                description.text = selected.description + "\n" + selected.district + "  •  #" + selected.incidentId;
            if (status != null) status.text = selected.state.ToString().ToUpperInvariant();

            bool available = selected.state == IncidentState.Available;
            bool responding = selected.state == IncidentState.Responding;
            if (acceptButton != null) acceptButton.gameObject.SetActive(available);
            if (declineButton != null) declineButton.gameObject.SetActive(available);
            if (onSceneButton != null) onSceneButton.gameObject.SetActive(responding);
            if (resolveButton != null) resolveButton.gameObject.SetActive(selected.state == IncidentState.OnScene);
        }

        private PoliceIncident FindSelected()
        {
            if (dispatch == null || string.IsNullOrEmpty(selectedIncidentId)) return null;
            var incidents = dispatch.ActiveIncidents;
            for (int i = 0; i < incidents.Count; i++)
                if (incidents[i] != null && incidents[i].incidentId == selectedIncidentId)
                    return incidents[i];
            return null;
        }

        private PoliceIncident FindNextOpenIncident()
        {
            if (dispatch == null) return null;
            var incidents = dispatch.ActiveIncidents;
            for (int i = 0; i < incidents.Count; i++)
                if (incidents[i] != null && incidents[i].state != IncidentState.Resolved &&
                    incidents[i].state != IncidentState.Cancelled)
                    return incidents[i];
            return null;
        }
    }
}
