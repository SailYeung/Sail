using System.Collections.Generic;
using UnityEngine;
using MetroPolice.Vehicles;

namespace MetroPolice.Police
{
    /// <summary>
    /// Two-point police tape deployment. Press PlacePoint once at each end of the cordon.
    /// </summary>
    public sealed class BarricadeTapeDeploymentController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PoliceVehicleTrunkController trunk;
        [SerializeField] private Transform officer;
        [SerializeField] private Transform placementOrigin;
        [SerializeField] private GameObject postPrefab;
        [SerializeField] private Material tapeMaterial;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("Placement")]
        [SerializeField, Min(1f)] private float placementDistance = 2f;
        [SerializeField, Min(1f)] private float maximumTapeLength = 15f;
        [SerializeField, Min(0.2f)] private float postHeight = 1.05f;
        [SerializeField, Min(0.005f)] private float tapeWidth = 0.035f;

        private bool awaitingSecondPoint;
        private Vector3 firstPoint;
        private readonly List<GameObject> deployedObjects = new List<GameObject>();

        public bool IsAwaitingSecondPoint => awaitingSecondPoint;
        public event System.Action<string> StatusChanged;

        public void PlacePoint()
        {
            if (trunk == null || !trunk.IsHoldingEquipment("barricade_tape"))
            {
                Report("Take the barricade tape from the patrol vehicle first.");
                return;
            }

            if (!TryGetGroundPoint(out Vector3 point))
            {
                Report("No suitable ground point found.");
                return;
            }

            if (!awaitingSecondPoint)
            {
                firstPoint = point;
                awaitingSecondPoint = true;
                Report("First tape anchor set. Move to the other end and place the second anchor.");
                return;
            }

            float length = Vector3.Distance(firstPoint, point);
            if (length < 1f || length > maximumTapeLength)
            {
                Report("Tape span must be between 1 m and " + maximumTapeLength.ToString("0") + " m.");
                return;
            }

            DeploySegment(firstPoint, point);
            awaitingSecondPoint = false;
            trunk.ConsumeHeldEquipment("barricade_tape");
            Report("Police tape deployed.");
        }

        public void CancelPlacement()
        {
            awaitingSecondPoint = false;
            Report("Tape placement cancelled. The tape remains in your hands.");
        }

        public void ClearDeployedTape()
        {
            foreach (GameObject item in deployedObjects)
                if (item != null) Destroy(item);
            deployedObjects.Clear();
            awaitingSecondPoint = false;
            Report("Deployed tape removed.");
        }

        private bool TryGetGroundPoint(out Vector3 point)
        {
            Transform source = placementOrigin != null ? placementOrigin : officer;
            if (source == null)
            {
                point = default;
                return false;
            }

            Vector3 candidate = source.position + source.forward * placementDistance;
            if (Physics.Raycast(candidate + Vector3.up * 2f, Vector3.down,
                out RaycastHit hit, 5f, groundMask, QueryTriggerInteraction.Ignore))
            {
                point = hit.point;
                return true;
            }

            point = default;
            return false;
        }

        private void DeploySegment(Vector3 a, Vector3 b)
        {
            Vector3 direction = (b - a).normalized;
            Vector3 offset = Vector3.up * postHeight;
            CreatePost(a, direction);
            CreatePost(b, direction);

            GameObject tapeObject = new GameObject("Police_Barricade_Tape");
            deployedObjects.Add(tapeObject);
            LineRenderer line = tapeObject.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.SetPosition(0, a + offset);
            line.SetPosition(1, b + offset);
            line.startWidth = tapeWidth;
            line.endWidth = tapeWidth;
            line.useWorldSpace = true;
            line.numCapVertices = 2;
            if (tapeMaterial != null) line.sharedMaterial = tapeMaterial;
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    Material fallback = new Material(shader);
                    fallback.color = new Color(1f, 0.75f, 0.05f, 1f);
                    line.sharedMaterial = fallback;
                }
            }
        }

        private void CreatePost(Vector3 groundPoint, Vector3 direction)
        {
            GameObject post;
            if (postPrefab != null)
                post = Instantiate(postPrefab, groundPoint, Quaternion.LookRotation(direction, Vector3.up));
            else
            {
                post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.transform.SetPositionAndRotation(groundPoint + Vector3.up * (postHeight * 0.5f),
                    Quaternion.identity);
                post.transform.localScale = new Vector3(0.045f, postHeight * 0.5f, 0.045f);
                Renderer renderer = post.GetComponent<Renderer>();
                if (renderer != null) renderer.material.color = new Color(0.95f, 0.75f, 0.05f);
            }
            post.name = "Police_Tape_Anchor";
            deployedObjects.Add(post);
        }

        private void Report(string message)
        {
            StatusChanged?.Invoke(message);
            Debug.Log("[METRO POLICE] " + message, this);
        }
    }
}
