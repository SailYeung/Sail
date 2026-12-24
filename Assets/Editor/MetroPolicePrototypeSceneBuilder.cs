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
            bool importedCity = CreateGroundAndStreet();
            CreateRoadNavigationGraph();
            var player = CreatePlayer(importedCity);
            var cameraRig = CreateCamera(player.transform);
            CreateMobileUi(player, cameraRig);

            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = player.transform.position;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            Selection.activeGameObject = player;
            Debug.Log("[METRO POLICE] Graybox prototype scene created at " + ScenePath);
        }

        private static void CreateRoadNavigationGraph()
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Generated/RoadNetwork.json");
            if (source == null)
            {
                Debug.LogWarning("[METRO POLICE] RoadNetwork.json not found in Assets/Generated. Navigation graph was not created.");
                return;
            }

            var graphObject = new GameObject("RoadNavigationGraph");
            var graph = graphObject.AddComponent<MetroPolice.Navigation.RoadNavigationGraph>();
            var serialized = new SerializedObject(graph);
            serialized.FindProperty("roadNetworkJson").objectReferenceValue = source;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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

        private static bool CreateGroundAndStreet()
        {
            const string cityPrefabPath = "Assets/Generated/Prefabs/MetroCity_Blockout.prefab";
            var cityPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(cityPrefabPath);
            if (cityPrefab != null)
            {
                var city = (GameObject)PrefabUtility.InstantiatePrefab(cityPrefab);
                city.name = "MetroCity_Blockout";
                return true;
            }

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
            return false;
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
            var material = new Material(FindLitShader());
            material.color = color;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static GameObject CreatePlayer(bool importedCity)
        {
            const string officerPrefabPath = "Assets/Generated/Prefabs/Officer_Proxy.prefab";
            var officerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(officerPrefabPath);
            GameObject player;
            if (officerPrefab != null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(officerPrefab);
                player.name = "Player_Officer_Proxy";
                SetLayerRecursively(player, 2);
                var animator = player.GetComponent<Animator>();
                if (animator == null) animator = player.AddComponent<Animator>();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Officer_Proxy.fbx");
                if (model != null)
                {
                    foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Generated/Officer_Proxy.fbx"))
                    {
                        if (asset is Avatar avatar) { animator.avatar = avatar; break; }
                    }
                }
                if (player.GetComponent<MetroPolice.Characters.HumanoidAnimationDriver>() == null)
                    player.AddComponent<MetroPolice.Characters.HumanoidAnimationDriver>();
            }
            else
            {
                player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                player.name = "Player_Officer_Graybox";
                player.layer = 2;
                var oldCollider = player.GetComponent<CapsuleCollider>();
                Object.DestroyImmediate(oldCollider);
            }
            player.transform.position = importedCity ? new Vector3(-420f, 1.05f, -20f) : new Vector3(0f, 1.05f, -5f);
            var controller = player.GetComponent<CharacterController>();
            if (controller == null) controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            if (player.GetComponent<ThirdPersonMobileController>() == null)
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
            serialized.FindProperty("collisionMask").intValue = ~(1 << 2);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            cameraObject.transform.position = player.position + new Vector3(0f, 2f, -4f);
            return rig;
        }

        private static void SetLayerRecursively(GameObject target, int layer)
        {
            target.layer = layer;
            foreach (Transform child in target.transform) SetLayerRecursively(child.gameObject, layer);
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

            CreateMinimap(canvas.transform, player.transform);
        }

        private static void CreateMinimap(Transform canvas, Transform player)
        {
            var mapObject = CreatePanel("MinimapDisplay", canvas, new Vector2(0.88f, 0.80f),
                new Vector2(300f, 300f), new Color(0.08f, 0.10f, 0.12f, 1f));
            var panelImage = mapObject.GetComponent<Image>();
            Object.DestroyImmediate(panelImage);
            var rawImage = mapObject.AddComponent<RawImage>();
            rawImage.color = Color.white;
            rawImage.raycastTarget = false;

            var routeObject = new GameObject("MinimapRoute", typeof(RectTransform), typeof(CanvasRenderer));
            routeObject.transform.SetParent(mapObject.transform, false);
            var routeRect = routeObject.GetComponent<RectTransform>();
            routeRect.anchorMin = Vector2.zero;
            routeRect.anchorMax = Vector2.one;
            routeRect.offsetMin = Vector2.zero;
            routeRect.offsetMax = Vector2.zero;
            var routeRenderer = routeObject.AddComponent<MinimapRouteRenderer>();

            var playerMarker = CreatePanel("PlayerDirection", mapObject.transform,
                new Vector2(0.5f, 0.5f), new Vector2(18f, 24f), new Color(0.2f, 0.85f, 1f, 1f));
            playerMarker.GetComponent<RectTransform>().SetAsLastSibling();

            var waypointMarker = CreatePanel("WaypointMarker", mapObject.transform,
                new Vector2(0.5f, 0.5f), new Vector2(18f, 18f), new Color(1f, 0.72f, 0.12f, 1f));
            waypointMarker.GetComponent<RectTransform>().SetAsLastSibling();

            var cameraObject = new GameObject("MinimapCamera");
            var mapCamera = cameraObject.AddComponent<Camera>();
            mapCamera.orthographic = true;
            mapCamera.orthographicSize = 75f;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(0.10f, 0.13f, 0.15f, 1f);
            mapCamera.cullingMask = ~(1 << 2);
            mapCamera.depth = -2f;
            var texture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
            {
                name = "METRO_POLICE_Minimap_RT",
                useMipMap = false,
                autoGenerateMips = false
            };
            texture.Create();
            mapCamera.targetTexture = texture;

            var minimap = mapObject.AddComponent<MobileMinimapController>();
            var serialized = new SerializedObject(minimap);
            serialized.FindProperty("player").objectReferenceValue = player;
            serialized.FindProperty("minimapCamera").objectReferenceValue = mapCamera;
            serialized.FindProperty("mapDisplay").objectReferenceValue = rawImage;
            serialized.FindProperty("playerMarker").objectReferenceValue = playerMarker.GetComponent<RectTransform>();
            serialized.FindProperty("waypointMarker").objectReferenceValue = waypointMarker.GetComponent<RectTransform>();
            serialized.FindProperty("routeRenderer").objectReferenceValue = routeRenderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
