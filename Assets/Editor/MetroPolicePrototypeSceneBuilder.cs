#if UNITY_EDITOR
using MetroPolice.Player;
using MetroPolice.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace MetroPolice.EditorTools
{
    public static class MetroPolicePrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MetroPolice_Prototype.unity";

        [MenuItem("METRO POLICE/Build Graybox Prototype Scene")]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLighting();
            CreateGroundAndStreet();
            var player = CreatePlayer();
            var cameraRig = CreateCamera(player.transform);
            CreateMobileUi(player, cameraRig);

            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = new Vector3(0f, 0.1f, -5f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            Selection.activeGameObject = player;
            Debug.Log("[METRO POLICE] Graybox prototype scene created at " + ScenePath);
        }

        private static void CreateLighting()
        {
            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        }

        private static void CreateGroundAndStreet()
        {
            CreateCube("Ground", new Vector3(0f, -0.25f, 0f), new Vector3(180f, 0.5f, 180f), new Color(0.22f, 0.27f, 0.23f));
            CreateCube("Main Road", new Vector3(0f, 0.01f, 0f), new Vector3(14f, 0.08f, 180f), new Color(0.12f, 0.13f, 0.14f));
            CreateCube("Cross Street", new Vector3(0f, 0.02f, 12f), new Vector3(180f, 0.08f, 12f), new Color(0.12f, 0.13f, 0.14f));
            for (int z = -80; z <= 80; z += 12)
                CreateCube("Road Marking", new Vector3(0f, 0.07f, z), new Vector3(0.18f, 0.025f, 5f), new Color(0.9f, 0.82f, 0.35f));

            for (int i = 0; i < 12; i++)
            {
                float z = -72f + i * 13f;
                CreateBuilding("West Block " + i, new Vector3(-18f - (i % 3) * 7f, 0f, z),
                    new Vector3(10f + (i % 2) * 4f, 8f + (i % 4) * 3f, 10f), i);
                CreateBuilding("East Block " + i, new Vector3(18f + (i % 2) * 8f, 0f, z + 4f),
                    new Vector3(12f, 10f + (i % 3) * 4f, 11f), i + 2);
            }
        }

        private static void CreateBuilding(string name, Vector3 position, Vector3 scale, int seed)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position + Vector3.up * (scale.y * 0.5f);
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            var shader = FindLitShader();
            var material = new Material(shader);
            float shade = 0.28f + (seed % 4) * 0.07f;
            material.color = new Color(shade, shade * 0.96f, shade * 0.9f);
            renderer.sharedMaterial = material;
        }

        private static Shader FindLitShader()
        {
            // The project scaffold does not yet ship a configured URP pipeline asset.
            // Match the active render pipeline so the generated scene is not rendered pink.
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            var shader = pipeline != null
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Standard");
            return shader;
        }

        private static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader);
            material.color = color;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static GameObject CreatePlayer()
        {
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player_Officer_Graybox";
            player.layer = 2;
            player.transform.position = new Vector3(0f, 1.05f, -5f);
            var oldCollider = player.GetComponent<CapsuleCollider>();
            Object.DestroyImmediate(oldCollider);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            player.AddComponent<ThirdPersonMobileController>();
            return player;
        }

        private static ThirdPersonCameraRig CreateCamera(Transform player)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.08f;
            cameraObject.AddComponent<AudioListener>();
            var rig = cameraObject.AddComponent<ThirdPersonCameraRig>();
            var serialized = new SerializedObject(rig);
            serialized.FindProperty("followTarget").objectReferenceValue = player;
            serialized.FindProperty("controlledCamera").objectReferenceValue = camera;
            serialized.FindProperty("height").floatValue = 1.55f;
            serialized.FindProperty("distance").floatValue = 4.3f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            cameraObject.transform.position = player.position + new Vector3(0f, 2f, -4f);
            return rig;
        }

        private static void CreateMobileUi(GameObject player, ThirdPersonCameraRig cameraRig)
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();

            var canvasObject = new GameObject("MobileHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2400f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var joystick = CreatePanel("MovementJoystick", canvas.transform, new Vector2(0.12f, 0.18f),
                new Vector2(220f, 220f), new Color(0.08f, 0.1f, 0.12f, 0.48f));
            var handle = CreatePanel("JoystickHandle", joystick.transform, new Vector2(0.5f, 0.5f),
                new Vector2(90f, 90f), new Color(0.8f, 0.84f, 0.88f, 0.8f));
            var joystickLogic = joystick.AddComponent<MobileJoystick>();
            var joystickSerialized = new SerializedObject(joystickLogic);
            joystickSerialized.FindProperty("background").objectReferenceValue = joystick.GetComponent<RectTransform>();
            joystickSerialized.FindProperty("handle").objectReferenceValue = handle.GetComponent<RectTransform>();
            joystickSerialized.ApplyModifiedPropertiesWithoutUndo();

            var look = CreatePanel("CameraLookArea", canvas.transform, new Vector2(0.72f, 0.5f),
                new Vector2(900f, 760f), new Color(0f, 0f, 0f, 0.015f));
            look.AddComponent<MobileLookArea>();
            var lookSerialized = new SerializedObject(cameraRig);
            lookSerialized.FindProperty("lookArea").objectReferenceValue = look.GetComponent<MobileLookArea>();
            lookSerialized.ApplyModifiedPropertiesWithoutUndo();

            var sprint = CreatePanel("SprintButton", canvas.transform, new Vector2(0.88f, 0.18f),
                new Vector2(150f, 110f), new Color(0.12f, 0.32f, 0.48f, 0.82f));
            sprint.AddComponent<MobileActionButton>();
            AddLabel(sprint.transform, "SPRINT");
            var playerController = player.GetComponent<ThirdPersonMobileController>();
            var playerSerialized = new SerializedObject(playerController);
            playerSerialized.FindProperty("cameraTransform").objectReferenceValue = cameraRig.transform;
            playerSerialized.FindProperty("movementJoystick").objectReferenceValue = joystickLogic;
            playerSerialized.FindProperty("sprintButton").objectReferenceValue = sprint.GetComponent<MobileActionButton>();
            playerSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            return go;
        }

        private static void AddLabel(Transform parent, string value)
        {
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var text = labelObject.GetComponent<Text>();
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 24;
            text.color = Color.white;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
