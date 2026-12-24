#if UNITY_EDITOR
using System.Collections.Generic;
using MetroPolice.Dispatch;
using MetroPolice.Interaction;
using MetroPolice.Navigation;
using MetroPolice.Player;
using MetroPolice.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MetroPolice.EditorTools
{
    /// <summary>Checks the authored prototype scene's key serialized references before Play mode.</summary>
    public static class MetroPolicePrototypeSceneValidator
    {
        [MenuItem("METRO POLICE/Validate Active Prototype Scene")]
        public static void ValidateActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[METRO POLICE] Save/open a prototype scene before validation.");
                return;
            }

            int errors = 0;
            int warnings = 0;
            var player = Object.FindFirstObjectByType<ThirdPersonMobileController>();
            var camera = Object.FindFirstObjectByType<ThirdPersonCameraRig>();
            var graph = Object.FindFirstObjectByType<RoadNavigationGraph>();
            var minimap = Object.FindFirstObjectByType<MobileMinimapController>();
            var vehicle = Object.FindFirstObjectByType<VehicleInteractionManager>();
            var dispatch = Object.FindFirstObjectByType<DispatchSystem>();
            var dispatchHud = Object.FindFirstObjectByType<DispatchMobileHudController>();

            Check(player != null, "ThirdPersonMobileController exists", ref errors);
            Check(camera != null, "ThirdPersonCameraRig exists", ref errors);
            Check(graph != null, "RoadNavigationGraph exists", ref errors);
            Check(minimap != null, "MobileMinimapController exists", ref errors);
            Check(vehicle != null, "VehicleInteractionManager exists", ref errors);
            Check(dispatch != null, "DispatchSystem exists", ref errors);
            Check(dispatchHud != null, "DispatchMobileHudController exists", ref errors);

            if (player != null)
            {
                CheckReference(player, "movementJoystick", ref errors);
                CheckReference(player, "sprintButton", ref errors);
                CheckReference(player, "cameraTransform", ref errors);
            }
            if (camera != null)
            {
                CheckReference(camera, "followTarget", ref errors);
                CheckReference(camera, "firstPersonTarget", ref errors);
                CheckReference(camera, "controlledCamera", ref errors);
                CheckReference(camera, "lookArea", ref errors);
            }
            if (graph != null) CheckReference(graph, "roadNetworkJson", ref errors);
            if (minimap != null)
            {
                CheckReference(minimap, "player", ref errors);
                CheckReference(minimap, "minimapCamera", ref errors);
                CheckReference(minimap, "mapDisplay", ref errors);
                CheckReference(minimap, "playerMarker", ref errors);
                CheckReference(minimap, "waypointMarker", ref errors);
                CheckReference(minimap, "routeRenderer", ref errors);
            }
            if (vehicle != null)
            {
                CheckReference(vehicle, "playerRoot", ref errors);
                CheckReference(vehicle, "characterController", ref errors);
                CheckReference(vehicle, "playerController", ref errors);
                CheckReference(vehicle, "vehicleController", ref errors);
                CheckReference(vehicle, "vehicleBody", ref errors);
                CheckReference(vehicle, "driverSeat", ref errors);
                CheckReference(vehicle, "exitPoint", ref errors);
                CheckReference(vehicle, "cameraRig", ref errors);
                CheckReference(vehicle, "onFootFirstPersonTarget", ref errors);
            }
            if (dispatchHud != null)
            {
                CheckReference(dispatchHud, "dispatch", ref errors);
                CheckReference(dispatchHud, "navigation", ref errors);
                CheckReference(dispatchHud, "panel", ref errors);
                CheckReference(dispatchHud, "acceptButton", ref errors);
                CheckReference(dispatchHud, "declineButton", ref errors);
                CheckReference(dispatchHud, "onSceneButton", ref errors);
                CheckReference(dispatchHud, "resolveButton", ref errors);
            }

            var officerAnimator = player != null ? player.GetComponent<Animator>() : null;
            if (officerAnimator == null && player != null)
                officerAnimator = player.GetComponentInChildren<Animator>();
            if (officerAnimator != null)
            {
                if (officerAnimator.avatar == null)
                {
                    warnings++;
                    Debug.LogWarning("[METRO POLICE] Officer Animator has no Avatar. Run the generated asset importer and animation builder.");
                }
                if (officerAnimator.runtimeAnimatorController == null)
                {
                    warnings++;
                    Debug.LogWarning("[METRO POLICE] Officer Animator has no Controller. Run METRO POLICE/Build Officer Prototype Animations.");
                }
            }
            else
            {
                warnings++;
                Debug.LogWarning("[METRO POLICE] No officer Animator found; capsule fallback is active.");
            }

            int actionButtons = Object.FindObjectsByType<MobileActionButton>(FindObjectsSortMode.None).Length;
            Check(actionButtons >= 8, "Mobile action buttons are present (" + actionButtons + ")", ref errors);

            if (graph != null && graph.NodeCount == 0)
            {
                warnings++;
                Debug.LogWarning("[METRO POLICE] Road graph has not loaded yet; enter Play mode or verify RoadNetwork.json.");
            }

            string summary = "[METRO POLICE] Scene validation finished. Errors: " + errors +
                ", warnings: " + warnings + ".";
            if (errors == 0) Debug.Log(summary);
            else Debug.LogError(summary);
        }

        private static void CheckReference(Object target, string propertyName, ref int errors)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null || property.propertyType != SerializedPropertyType.ObjectReference ||
                property.objectReferenceValue == null)
            {
                errors++;
                Debug.LogError("[METRO POLICE] Missing serialized reference '" + propertyName +
                    "' on " + target.GetType().Name + ".", target);
            }
        }

        private static void Check(bool passed, string description, ref int errors)
        {
            if (passed) return;
            errors++;
            Debug.LogError("[METRO POLICE] Validation failed: " + description);
        }
    }
}
#endif
