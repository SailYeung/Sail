using System;
using System.Collections.Generic;
using UnityEngine;
using MetroPolice.Navigation;
using MetroPolice.UI;

namespace MetroPolice.Dispatch
{
    /// <summary>
    /// Connects accepted dispatch incidents to the road graph and minimap route.
    /// The dispatch UI should call TrackIncident after AcceptIncident succeeds.
    /// </summary>
    public sealed class DispatchNavigationBridge : MonoBehaviour
    {
        [SerializeField] private DispatchSystem dispatch;
        [SerializeField] private RoadNavigationGraph roadGraph;
        [SerializeField] private MobileMinimapController minimap;
        [SerializeField] private Transform player;
        [SerializeField, Min(0.5f)] private float routeRefreshInterval = 2f;

        private string trackedIncidentId;
        private float nextRefresh;
        private bool routeUnavailable;
        private readonly List<Vector3> route = new List<Vector3>();

        public string TrackedIncidentId => trackedIncidentId;
        public event Action<string> NavigationMessage;

        private void OnEnable()
        {
            if (dispatch != null) dispatch.IncidentChanged += OnIncidentChanged;
        }

        private void OnDisable()
        {
            if (dispatch != null) dispatch.IncidentChanged -= OnIncidentChanged;
        }

        private void Update()
        {
            if (string.IsNullOrEmpty(trackedIncidentId) || Time.time < nextRefresh) return;
            nextRefresh = Time.time + routeRefreshInterval;
            RefreshRoute();
        }

        public bool TrackIncident(string incidentId)
        {
            if (dispatch == null || roadGraph == null || minimap == null || player == null)
                return Reject("Dispatch navigation references are incomplete.");

            PoliceIncident incident = FindIncident(incidentId);
            if (incident == null || incident.state != IncidentState.Responding)
                return Reject("Only an accepted incident can be tracked.");

            trackedIncidentId = incident.incidentId;
            minimap.SetWaypointPosition(incident.worldPosition);
            RefreshRoute();
            NavigationMessage?.Invoke("Route set to dispatch incident " + incident.incidentId + ".");
            return true;
        }

        public void ClearTrackedIncident()
        {
            trackedIncidentId = null;
            routeUnavailable = false;
            route.Clear();
            if (minimap != null)
            {
                minimap.ClearRoute();
                minimap.ClearWaypoint();
            }
            NavigationMessage?.Invoke("Dispatch route cleared.");
        }

        public void MarkTrackedIncidentOnScene()
        {
            if (dispatch == null || string.IsNullOrEmpty(trackedIncidentId)) return;
            string incidentId = trackedIncidentId;
            if (!dispatch.MarkOnScene(incidentId)) return;
            if (!string.IsNullOrEmpty(trackedIncidentId)) ClearTrackedIncident();
        }

        private void RefreshRoute()
        {
            PoliceIncident incident = FindIncident(trackedIncidentId);
            if (incident == null || incident.state != IncidentState.Responding)
            {
                ClearTrackedIncident();
                return;
            }

            if (roadGraph.TryFindRouteAvoidingClosures(player.position,
                incident.worldPosition, route))
            {
                routeUnavailable = false;
                minimap.SetRoute(route);
            }
            else
            {
                minimap.ClearRoute();
                if (!routeUnavailable)
                    NavigationMessage?.Invoke("No road route is currently available to this incident.");
                routeUnavailable = true;
            }
        }

        private PoliceIncident FindIncident(string id)
        {
            if (dispatch == null || string.IsNullOrWhiteSpace(id)) return null;
            IReadOnlyList<PoliceIncident> incidents = dispatch.ActiveIncidents;
            for (int i = 0; i < incidents.Count; i++)
                if (incidents[i] != null && incidents[i].incidentId == id)
                    return incidents[i];
            return null;
        }

        private void OnIncidentChanged(PoliceIncident incident)
        {
            if (incident == null || incident.incidentId != trackedIncidentId) return;
            if (incident.state == IncidentState.Resolved || incident.state == IncidentState.Cancelled ||
                incident.state == IncidentState.OnScene)
                ClearTrackedIncident();
        }

        private bool Reject(string message)
        {
            NavigationMessage?.Invoke(message);
            Debug.LogWarning("[METRO POLICE DISPATCH] " + message, this);
            return false;
        }
    }
}
