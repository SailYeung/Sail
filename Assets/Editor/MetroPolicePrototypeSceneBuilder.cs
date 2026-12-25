#if UNITY_EDITOR
using MetroPolice.Player;
using MetroPolice.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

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

            string[] requiredCharacterModels =
            {
                "Assets/Generated/Officer_Proxy.fbx",
                "Assets/Generated/Civilian_Proxy.fbx",
                "Assets/Generated/Civilian_Alt_Proxy.fbx",
                "Assets/Generated/Driver_Proxy.fbx",
                "Assets/Generated/Suspect_Proxy.fbx"
            };
            bool allCharacterModelsPresent = true;
            foreach (string modelPath in requiredCharacterModels)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) == null)
                    allCharacterModelsPresent = false;

            string[] requiredCharacterPrefabs =
            {
                "Assets/Generated/Prefabs/Officer_Proxy.prefab",
                "Assets/Generated/Prefabs/Civilian_Proxy.prefab",
                "Assets/Generated/Prefabs/Civilian_Alt_Proxy.prefab",
                "Assets/Generated/Prefabs/Driver_Proxy.prefab",
                "Assets/Generated/Prefabs/Suspect_Proxy.prefab"
            };
            bool allCharacterPrefabsReady = true;
            foreach (string prefabPath in requiredCharacterPrefabs)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                    allCharacterPrefabsReady = false;

            if (!allCharacterPrefabsReady && allCharacterModelsPresent)
            {
                MetroPoliceCharacterAssetPipeline.BuildAll();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            else if (!allCharacterPrefabsReady)
            {
                Debug.LogWarning("[METRO POLICE] Character FBX variants or prefabs are missing. Scene generation will use available fallback assets.");
            }

            EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLighting();
            bool importedCity = CreateGroundAndStreet();
            var roadGraph = CreateRoadNavigationGraph();
            MetroPoliceNavigationMeshBuilder.BuildForScene(scene);
            var player = CreatePlayer(importedCity);
            CreatePedestrianPopulation(player);
            var cameraRig = CreateCamera(player.transform);
            CreateMobileUi(player, cameraRig, roadGraph);
            CreateCivilianTraffic(roadGraph);

            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = player.transform.position;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            bool prototypeSceneAdded = false;
            foreach (var buildScene in EditorBuildSettings.scenes)
            {
                if (buildScene.path == ScenePath)
                {
                    buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                    prototypeSceneAdded = true;
                }
                else
                {
                    buildScenes.Add(buildScene);
                }
            }
            if (!prototypeSceneAdded)
                buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
            Selection.activeGameObject = player;
            Debug.Log("[METRO POLICE] Graybox prototype scene created at " + ScenePath);
        }

        private static void CreatePedestrianPopulation(GameObject player)
        {
            const string civilianPrefabPath = "Assets/Generated/Prefabs/Civilian_Proxy.prefab";
            var civilianPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(civilianPrefabPath);
            if (civilianPrefab == null)
            {
                Debug.LogWarning("[METRO POLICE] Civilian prefab not found. Pedestrian population is disabled until generated assets are imported.");
                return;
            }

            var population = new GameObject("PedestrianPopulation");
            var spawner = population.AddComponent<MetroPolice.Characters.PedestrianPopulationSpawner>();
            var serialized = new SerializedObject(spawner);
            serialized.FindProperty("player").objectReferenceValue = player.transform;
            serialized.FindProperty("civilianPrefab").objectReferenceValue = civilianPrefab;
            var alternate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Prefabs/Civilian_Alt_Proxy.prefab");
            serialized.FindProperty("civilianVariants").arraySize = alternate != null ? 2 : 1;
            serialized.FindProperty("civilianVariants").GetArrayElementAtIndex(0).objectReferenceValue = civilianPrefab;
            if (alternate != null)
                serialized.FindProperty("civilianVariants").GetArrayElementAtIndex(1).objectReferenceValue = alternate;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateCivilianTraffic(MetroPolice.Navigation.RoadNavigationGraph roadGraph)
        {
            if (roadGraph == null)
            {
                Debug.LogWarning("[METRO POLICE] Road graph unavailable. Civilian road traffic was not created.");
                return;
            }

            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/Prefabs");
            const string prefabPath = "Assets/Generated/Prefabs/Civilian_Sedan_Proxy.prefab";
            GameObject template = new GameObject("Civilian_Sedan_Proxy");
            template.SetActive(false);

            var body = template.AddComponent<Rigidbody>();
            body.mass = 1450f;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var chassis = template.AddComponent<BoxCollider>();
            chassis.center = new Vector3(0f, 0.72f, 0f);
            chassis.size = new Vector3(1.9f, 0.9f, 4.35f);

            CreateTrafficVehiclePart(template.transform, "SedanBody",
                new Vector3(0f, 0.72f, 0f), new Vector3(1.9f, 0.72f, 4.35f),
                new Color(0.18f, 0.28f, 0.42f));
            CreateTrafficVehiclePart(template.transform, "SedanRoof",
                new Vector3(0f, 1.62f, -0.22f), new Vector3(1.62f, 0.16f, 2.05f),
                new Color(0.07f, 0.12f, 0.16f));
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
                CreateTrafficVehiclePart(template.transform, "CabinPillar",
                    new Vector3(side * 0.72f, 1.28f, -0.22f + end * 0.82f),
                    new Vector3(0.12f, 0.62f, 0.12f), new Color(0.06f, 0.08f, 0.10f));

            var driverPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Generated/Prefabs/Driver_Proxy.prefab");
            if (driverPrefab != null)
            {
                var driverVisual = (GameObject)PrefabUtility.InstantiatePrefab(driverPrefab, template.scene);
                if (driverVisual != null)
                {
                    driverVisual.name = "CivilianDriverVisual";
                    driverVisual.transform.SetParent(template.transform, false);
                    driverVisual.transform.localPosition = new Vector3(-0.42f, 0.68f, 0.12f);
                    driverVisual.transform.localRotation = Quaternion.identity;
                    driverVisual.transform.localScale = Vector3.one * 0.42f;
                }
            }
            CreateTrafficVehiclePart(template.transform, "FrontBumper",
                new Vector3(0f, 0.42f, 2.18f), new Vector3(1.92f, 0.2f, 0.16f),
                new Color(0.08f, 0.08f, 0.09f));
            CreateTrafficVehiclePart(template.transform, "RearBumper",
                new Vector3(0f, 0.42f, -2.18f), new Vector3(1.92f, 0.2f, 0.16f),
                new Color(0.08f, 0.08f, 0.09f));

            for (int side = -1; side <= 1; side += 2)
            for (int axle = -1; axle <= 1; axle += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "CivilianWheel";
                wheel.transform.SetParent(template.transform, false);
                wheel.transform.localPosition = new Vector3(side * 0.96f, 0.38f, axle * 1.42f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.56f, 0.16f, 0.56f);
                Object.DestroyImmediate(wheel.GetComponent<Collider>());
                wheel.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.055f, 0.055f, 0.06f));
            }

            template.AddComponent<MetroPolice.Traffic.CivilianDriverProfile>();
            var trafficAI = template.AddComponent<MetroPolice.Traffic.CivilianRoadTrafficAI>();
            trafficAI.enabled = true;
            template.SetActive(true);
            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(template, prefabPath);
            Object.DestroyImmediate(template);
            if (savedPrefab == null)
            {
                Debug.LogError("[METRO POLICE] Failed to create civilian sedan proxy prefab.");
                return;
            }

            var routeObject = new GameObject("CivilianTrafficRouteBuilder");
            var routeBuilder = routeObject.AddComponent<MetroPolice.Traffic.RoadTrafficRouteBuilder>();
            var routeSerialized = new SerializedObject(routeBuilder);
            routeSerialized.FindProperty("roadGraph").objectReferenceValue = roadGraph;
            routeSerialized.ApplyModifiedPropertiesWithoutUndo();

            var spawnerObject = new GameObject("CivilianRoadTraffic");
            var spawner = spawnerObject.AddComponent<MetroPolice.Traffic.RoadTrafficSpawner>();
            var spawnerSerialized = new SerializedObject(spawner);
            spawnerSerialized.FindProperty("routeBuilder").objectReferenceValue = routeBuilder;
            spawnerSerialized.FindProperty("vehiclePrefab").objectReferenceValue =
                savedPrefab.GetComponent<MetroPolice.Traffic.CivilianRoadTrafficAI>();
            spawnerSerialized.FindProperty("roadGraph").objectReferenceValue = roadGraph;
            spawnerSerialized.FindProperty("initialVehicleCount").intValue = 10;
            spawnerSerialized.FindProperty("maximumActiveVehicles").intValue = 16;
            spawnerSerialized.FindProperty("spawnInterval").floatValue = 5f;
            spawnerSerialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[METRO POLICE] Bounded civilian road traffic spawner configured (10 initial, 16 maximum).");
        }

        private static GameObject CreateTrafficVehiclePart(Transform parent, string name,
            Vector3 localPosition, Vector3 localScale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color);
            return part;
        }

        private static MetroPolice.Navigation.RoadNavigationGraph CreateRoadNavigationGraph()
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Generated/RoadNetwork.json");
            if (source == null)
            {
                Debug.LogWarning("[METRO POLICE] RoadNetwork.json not found in Assets/Generated. Navigation graph was not created.");
                return null;
            }

            var graphObject = new GameObject("RoadNavigationGraph");
            var graph = graphObject.AddComponent<MetroPolice.Navigation.RoadNavigationGraph>();
            var serialized = new SerializedObject(graph);
            serialized.FindProperty("roadNetworkJson").objectReferenceValue = source;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var signalSeeder = graphObject.AddComponent<MetroPolice.Traffic.TrafficSignalNetworkSeeder>();
            var seederSerialized = new SerializedObject(signalSeeder);
            seederSerialized.FindProperty("roadGraph").objectReferenceValue = graph;
            seederSerialized.ApplyModifiedPropertiesWithoutUndo();
            return graph;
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
            float shade = 0.28f + (seed % 4) * 0.07f;
            renderer.sharedMaterial = CreateMaterial(new Color(shade, shade * 0.96f, shade * 0.9f));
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
            go.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color);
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
            var firstPersonTarget = new GameObject("PlayerFirstPersonTarget");
            firstPersonTarget.transform.SetParent(player, false);
            firstPersonTarget.transform.localPosition = new Vector3(0f, 1.55f, 0.12f);
            serialized.FindProperty("firstPersonTarget").objectReferenceValue = firstPersonTarget.transform;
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

        private static void CreateMobileUi(GameObject player, ThirdPersonCameraRig cameraRig,
            MetroPolice.Navigation.RoadNavigationGraph roadGraph)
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
            CreatePatrolVehicle(canvas.transform, player, cameraRig);
            CreateDispatchHud(canvas.transform, player.transform, roadGraph);
            CreateTrafficStopHud(canvas.transform, player.transform);
            CreatePursuitHud(canvas.transform);
            CreateTowServiceHud(canvas.transform, player.transform);
            CreateBackupSupportHud(canvas.transform, player.transform);
            CreateSuspectInteractionHud(canvas.transform, player.transform);
            CreateMdtHud(canvas.transform);
            var roadblockHud = canvas.gameObject.AddComponent<MetroPolice.HUD.RoadblockDeploymentHudController>();
            var roadblockSerialized = new SerializedObject(roadblockHud);
            roadblockSerialized.FindProperty("player").objectReferenceValue = player;
            roadblockSerialized.ApplyModifiedPropertiesWithoutUndo();
            var detaineeTransport = canvas.gameObject.AddComponent<MetroPolice.HUD.DetaineeTransportHudController>();
            var detaineeSerialized = new SerializedObject(detaineeTransport);
            detaineeSerialized.FindProperty("player").objectReferenceValue = player;
            detaineeSerialized.FindProperty("roadGraph").objectReferenceValue = roadGraph;
            detaineeSerialized.FindProperty("minimap").objectReferenceValue = Object.FindFirstObjectByType<MetroPolice.UI.MobileMinimapController>();
            detaineeSerialized.ApplyModifiedPropertiesWithoutUndo();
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
            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/Minimap");
            const string texturePath = "Assets/Generated/Minimap/METRO_POLICE_Minimap_RT.renderTexture";
            var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(texturePath);
            if (texture == null)
            {
                texture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
                {
                    name = "METRO_POLICE_Minimap_RT",
                    useMipMap = false,
                    autoGenerateMips = false
                };
                AssetDatabase.CreateAsset(texture, texturePath);
            }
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

        private static void CreateDispatchHud(Transform canvas, Transform player,
            MetroPolice.Navigation.RoadNavigationGraph roadGraph)
        {
            if (roadGraph == null) return;
            var minimapObject = canvas.Find("MinimapDisplay");
            var minimap = minimapObject != null ? minimapObject.GetComponent<MobileMinimapController>() : null;
            if (minimap == null) return;

            var dispatchObject = new GameObject("DispatchSystem");
            var dispatch = dispatchObject.AddComponent<MetroPolice.Dispatch.DispatchSystem>();
            var dispatchSerialized = new SerializedObject(dispatch);
            dispatchSerialized.FindProperty("playerTransform").objectReferenceValue = player;
            dispatchSerialized.ApplyModifiedPropertiesWithoutUndo();

            var navigation = dispatchObject.AddComponent<MetroPolice.Dispatch.DispatchNavigationBridge>();
            var navigationSerialized = new SerializedObject(navigation);
            navigationSerialized.FindProperty("dispatch").objectReferenceValue = dispatch;
            navigationSerialized.FindProperty("roadGraph").objectReferenceValue = roadGraph;
            navigationSerialized.FindProperty("minimap").objectReferenceValue = minimap;
            navigationSerialized.FindProperty("player").objectReferenceValue = player;
            navigationSerialized.ApplyModifiedPropertiesWithoutUndo();

            var seeder = dispatchObject.AddComponent<MetroPolice.World.DispatchSpawnPointSeeder>();
            var seederSerialized = new SerializedObject(seeder);
            seederSerialized.FindProperty("roadGraph").objectReferenceValue = roadGraph;
            seederSerialized.FindProperty("dispatch").objectReferenceValue = dispatch;
            seederSerialized.ApplyModifiedPropertiesWithoutUndo();

            var panel = CreatePanel("DispatchCalloutPanel", canvas, new Vector2(0.18f, 0.79f),
                new Vector2(560f, 280f), new Color(0.045f, 0.065f, 0.085f, 0.94f));
            var heading = CreateTextLabel(panel.transform, "IncidentHeading", "DISPATCH", new Vector2(0.5f, 0.88f),
                new Vector2(520f, 42f), 22, TextAnchor.MiddleLeft);
            var description = CreateTextLabel(panel.transform, "IncidentDescription", "Awaiting calls...",
                new Vector2(0.5f, 0.58f), new Vector2(520f, 105f), 17, TextAnchor.UpperLeft);
            var status = CreateTextLabel(panel.transform, "IncidentStatus", "AVAILABLE",
                new Vector2(0.5f, 0.31f), new Vector2(520f, 28f), 15, TextAnchor.MiddleLeft);

            var accept = CreateVehicleButton("AcceptCalloutButton", panel.transform,
                new Vector2(0.14f, 0.12f), new Vector2(125f, 62f), "ACCEPT");
            var decline = CreateVehicleButton("DeclineCalloutButton", panel.transform,
                new Vector2(0.38f, 0.12f), new Vector2(125f, 62f), "DECLINE");
            var onScene = CreateVehicleButton("OnSceneCalloutButton", panel.transform,
                new Vector2(0.62f, 0.12f), new Vector2(125f, 62f), "ON SCENE");
            var resolve = CreateVehicleButton("ResolveCalloutButton", panel.transform,
                new Vector2(0.86f, 0.12f), new Vector2(125f, 62f), "RESOLVE");
            onScene.SetActive(false);
            resolve.SetActive(false);

            var hud = canvas.gameObject.AddComponent<MetroPolice.UI.DispatchMobileHudController>();
            var hudSerialized = new SerializedObject(hud);
            hudSerialized.FindProperty("dispatch").objectReferenceValue = dispatch;
            hudSerialized.FindProperty("navigation").objectReferenceValue = navigation;
            hudSerialized.FindProperty("player").objectReferenceValue = player;
            hudSerialized.FindProperty("panel").objectReferenceValue = panel;
            hudSerialized.FindProperty("heading").objectReferenceValue = heading;
            hudSerialized.FindProperty("description").objectReferenceValue = description;
            hudSerialized.FindProperty("status").objectReferenceValue = status;
            hudSerialized.FindProperty("acceptButton").objectReferenceValue = accept.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("declineButton").objectReferenceValue = decline.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("onSceneButton").objectReferenceValue = onScene.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("resolveButton").objectReferenceValue = resolve.GetComponent<MobileActionButton>();
            hudSerialized.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);
        }

        private static void CreateTrafficStopHud(Transform canvas, Transform player)
        {
            var panel = CreatePanel("TrafficStopPanel", canvas, new Vector2(0.5f, 0.22f),
                new Vector2(620f, 250f), new Color(0.035f, 0.055f, 0.07f, 0.96f));
            var heading = CreateTextLabel(panel.transform, "TrafficStopHeading", "TRAFFIC STOP",
                new Vector2(0.5f, 0.84f), new Vector2(570f, 38f), 21, TextAnchor.MiddleLeft);
            var details = CreateTextLabel(panel.transform, "TrafficStopDetails",
                "Approach a vehicle that has pulled over.", new Vector2(0.5f, 0.58f),
                new Vector2(570f, 70f), 16, TextAnchor.UpperLeft);
            var status = CreateTextLabel(panel.transform, "TrafficStopStatus", "WAITING",
                new Vector2(0.5f, 0.32f), new Vector2(570f, 30f), 15, TextAnchor.MiddleLeft);
            var action = CreateVehicleButton("TrafficStopActionButton", panel.transform,
                new Vector2(0.5f, 0.10f), new Vector2(250f, 58f), "MAKE CONTACT");
            var warning = CreateVehicleButton("TrafficStopWarningButton", panel.transform,
                new Vector2(0.125f, 0.10f), new Vector2(145f, 48f), "WARNING");
            var citation = CreateVehicleButton("TrafficStopCitationButton", panel.transform,
                new Vector2(0.375f, 0.10f), new Vector2(145f, 48f), "CITATION");
            var investigation = CreateVehicleButton("TrafficStopInvestigationButton", panel.transform,
                new Vector2(0.625f, 0.10f), new Vector2(145f, 48f), "INVESTIGATE");
            var noAction = CreateVehicleButton("TrafficStopNoActionButton", panel.transform,
                new Vector2(0.875f, 0.10f), new Vector2(145f, 48f), "NO ACTION");

            var manager = canvas.gameObject.AddComponent<MetroPolice.Traffic.TrafficStopSessionManager>();
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("player").objectReferenceValue = player;
            serialized.FindProperty("panel").objectReferenceValue = panel;
            serialized.FindProperty("heading").objectReferenceValue = heading;
            serialized.FindProperty("details").objectReferenceValue = details;
            serialized.FindProperty("status").objectReferenceValue = status;
            serialized.FindProperty("actionButton").objectReferenceValue =
                action.GetComponent<MobileActionButton>();
            serialized.FindProperty("warningButton").objectReferenceValue = warning.GetComponent<MobileActionButton>();
            serialized.FindProperty("citationButton").objectReferenceValue = citation.GetComponent<MobileActionButton>();
            serialized.FindProperty("investigationButton").objectReferenceValue = investigation.GetComponent<MobileActionButton>();
            serialized.FindProperty("noActionButton").objectReferenceValue = noAction.GetComponent<MobileActionButton>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);
        }

        private static void CreatePursuitHud(Transform canvas)
        {
            var panel = CreatePanel("PursuitPanel", canvas, new Vector2(0.5f, 0.91f),
                new Vector2(620f, 150f), new Color(0.055f, 0.035f, 0.035f, 0.94f));
            var heading = CreateTextLabel(panel.transform, "PursuitHeading", "ACTIVE VEHICLE PURSUIT",
                new Vector2(0.5f, 0.78f), new Vector2(570f, 30f), 20, TextAnchor.MiddleLeft);
            var status = CreateTextLabel(panel.transform, "PursuitStatus", "ACTIVE  |  RISK: LOW",
                new Vector2(0.5f, 0.53f), new Vector2(570f, 26f), 15, TextAnchor.MiddleLeft);
            var details = CreateTextLabel(panel.transform, "PursuitDetails", "ELAPSED 0 SEC",
                new Vector2(0.38f, 0.23f), new Vector2(390f, 28f), 14, TextAnchor.MiddleLeft);
            var airStatus = CreateTextLabel(panel.transform, "PoliceAirStatus", "AIR UNIT NOT REQUESTED",
                new Vector2(0.5f, 0.08f), new Vector2(570f, 20f), 11, TextAnchor.MiddleLeft);
            var airSupport = CreateVehicleButton("RequestPoliceAirSupportButton", panel.transform,
                new Vector2(0.61f, 0.20f), new Vector2(190f, 44f), "REQUEST AIR");
            var terminate = CreateVehicleButton("TerminatePursuitButton", panel.transform,
                new Vector2(0.88f, 0.20f), new Vector2(140f, 44f), "TERMINATE");
            var airManager = canvas.gameObject.AddComponent<MetroPolice.Support.PoliceAirSupportManager>();
            var airSerialized = new SerializedObject(airManager);
            airSerialized.FindProperty("requestButton").objectReferenceValue =
                airSupport.GetComponent<MobileActionButton>();
            airSerialized.FindProperty("statusText").objectReferenceValue = airStatus;
            airSerialized.ApplyModifiedPropertiesWithoutUndo();
            var hud = canvas.gameObject.AddComponent<MetroPolice.HUD.PursuitMobileHudController>();
            var serialized = new SerializedObject(hud);
            serialized.FindProperty("panel").objectReferenceValue = panel;
            serialized.FindProperty("heading").objectReferenceValue = heading;
            serialized.FindProperty("details").objectReferenceValue = details;
            serialized.FindProperty("status").objectReferenceValue = status;
            serialized.FindProperty("terminateButton").objectReferenceValue =
                terminate.GetComponent<MobileActionButton>();
            serialized.FindProperty("airSupportButton").objectReferenceValue =
                airSupport.GetComponent<MobileActionButton>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);
        }

        private static void CreateTowServiceHud(Transform canvas, Transform player)
        {
            var panel = CreatePanel("TowServicePanel", canvas, new Vector2(0.5f, 0.36f),
                new Vector2(560f, 190f), new Color(0.07f, 0.065f, 0.035f, 0.95f));
            var heading = CreateTextLabel(panel.transform, "TowServiceHeading", "ROADSIDE RECOVERY",
                new Vector2(0.5f, 0.80f), new Vector2(520f, 32f), 20, TextAnchor.MiddleLeft);
            var details = CreateTextLabel(panel.transform, "TowServiceDetails",
                "Stopped vehicle nearby. Request a flatbed tow unit.", new Vector2(0.5f, 0.52f),
                new Vector2(520f, 54f), 15, TextAnchor.MiddleLeft);
            var status = CreateTextLabel(panel.transform, "TowServiceStatus", "READY",
                new Vector2(0.5f, 0.30f), new Vector2(520f, 28f), 14, TextAnchor.MiddleLeft);
            var request = CreateVehicleButton("RequestTowButton", panel.transform,
                new Vector2(0.5f, 0.08f), new Vector2(220f, 48f), "REQUEST TOW");
            var manager = canvas.gameObject.AddComponent<MetroPolice.Towing.TowServiceManager>();
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("player").objectReferenceValue = player;
            serialized.FindProperty("panel").objectReferenceValue = panel;
            serialized.FindProperty("heading").objectReferenceValue = heading;
            serialized.FindProperty("details").objectReferenceValue = details;
            serialized.FindProperty("status").objectReferenceValue = status;
            serialized.FindProperty("requestButton").objectReferenceValue =
                request.GetComponent<MobileActionButton>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);
        }

        private static void CreateMdtHud(Transform canvas)
        {
            var database = canvas.gameObject.AddComponent<MetroPolice.MDT.MDTRecordDatabase>();
            var terminal = canvas.gameObject.AddComponent<MetroPolice.MDT.MDTTerminalController>();
            var terminalSerialized = new SerializedObject(terminal);
            terminalSerialized.FindProperty("database").objectReferenceValue = database;
            terminalSerialized.ApplyModifiedPropertiesWithoutUndo();

            var open = CreateVehicleButton("OpenMdtButton", canvas,
                new Vector2(0.08f, 0.91f), new Vector2(130f, 52f), "MDT");
            var panel = CreatePanel("MDTTerminalPanel", canvas, new Vector2(0.5f, 0.5f),
                new Vector2(680f, 500f), new Color(0.025f, 0.045f, 0.06f, 0.98f));
            CreateTextLabel(panel.transform, "MDTHeading", "MOBILE DATA TERMINAL",
                new Vector2(0.5f, 0.91f), new Vector2(620f, 36f), 22, TextAnchor.MiddleLeft);
            var close = CreateVehicleButton("CloseMdtButton", panel.transform,
                new Vector2(0.91f, 0.91f), new Vector2(70f, 38f), "CLOSE");

            var inputBackground = CreatePanel("MDTSearchInput", panel.transform,
                new Vector2(0.5f, 0.78f), new Vector2(590f, 48f), new Color(0.12f, 0.15f, 0.18f, 1f));
            var inputText = CreateTextLabel(inputBackground.transform, "MDTInputText", "",
                new Vector2(0.5f, 0.5f), new Vector2(560f, 40f), 18, TextAnchor.MiddleLeft);
            var placeholder = CreateTextLabel(inputBackground.transform, "MDTInputPlaceholder",
                "ENTER PLATE / LICENSE / DRIVER NAME", new Vector2(0.5f, 0.5f),
                new Vector2(560f, 40f), 16, TextAnchor.MiddleLeft);
            placeholder.color = new Color(0.65f, 0.7f, 0.74f, 0.8f);
            inputText.raycastTarget = false;
            placeholder.raycastTarget = false;
            var input = inputBackground.AddComponent<InputField>();
            input.textComponent = inputText;
            input.placeholder = placeholder;
            input.targetGraphic = inputBackground.GetComponent<Image>();
            input.contentType = InputField.ContentType.Standard;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = 40;

            var result = CreateTextLabel(panel.transform, "MDTResult",
                "FICTIONAL GAME RECORDS — QUERY THE ACTIVE TRAFFIC DATABASE.",
                new Vector2(0.5f, 0.45f), new Vector2(610f, 210f), 15, TextAnchor.UpperLeft);
            var plate = CreateVehicleButton("MDTPlateSearchButton", panel.transform,
                new Vector2(0.18f, 0.08f), new Vector2(170f, 48f), "PLATE");
            var license = CreateVehicleButton("MDTLicenseSearchButton", panel.transform,
                new Vector2(0.50f, 0.08f), new Vector2(170f, 48f), "LICENSE");
            var name = CreateVehicleButton("MDTNameSearchButton", panel.transform,
                new Vector2(0.82f, 0.08f), new Vector2(170f, 48f), "NAME");

            var hud = canvas.gameObject.AddComponent<MetroPolice.HUD.MDTMobileHudController>();
            var hudSerialized = new SerializedObject(hud);
            hudSerialized.FindProperty("terminal").objectReferenceValue = terminal;
            hudSerialized.FindProperty("panel").objectReferenceValue = panel;
            hudSerialized.FindProperty("searchInput").objectReferenceValue = input;
            hudSerialized.FindProperty("resultText").objectReferenceValue = result;
            hudSerialized.FindProperty("openButton").objectReferenceValue = open.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("closeButton").objectReferenceValue = close.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("plateButton").objectReferenceValue = plate.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("licenseButton").objectReferenceValue = license.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("nameButton").objectReferenceValue = name.GetComponent<MobileActionButton>();
            hudSerialized.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);
        }

        private static void CreateSuspectInteractionHud(Transform canvas, Transform player)
        {
            var commandController = canvas.gameObject.AddComponent<MetroPolice.Police.SuspectCommandController>();
            var commandSerialized = new SerializedObject(commandController);
            commandSerialized.FindProperty("playerTransform").objectReferenceValue = player;
            commandSerialized.ApplyModifiedPropertiesWithoutUndo();

            var panel = CreatePanel("SuspectInteractionPanel", canvas, new Vector2(0.27f, 0.24f),
                new Vector2(520f, 250f), new Color(0.035f, 0.055f, 0.07f, 0.96f));
            CreateTextLabel(panel.transform, "SuspectHeading", "SUBJECT INTERACTION",
                new Vector2(0.5f, 0.86f), new Vector2(480f, 30f), 18, TextAnchor.MiddleLeft);
            var status = CreateTextLabel(panel.transform, "SuspectStatus", "NO SUBJECT IN RANGE",
                new Vector2(0.5f, 0.67f), new Vector2(480f, 24f), 12, TextAnchor.MiddleLeft);
            var hands = CreateVehicleButton("SuspectShowHandsButton", panel.transform,
                new Vector2(0.18f, 0.48f), new Vector2(145f, 40f), "SHOW HANDS");
            var turn = CreateVehicleButton("SuspectTurnAroundButton", panel.transform,
                new Vector2(0.50f, 0.48f), new Vector2(145f, 40f), "TURN");
            var kneel = CreateVehicleButton("SuspectKneelButton", panel.transform,
                new Vector2(0.82f, 0.48f), new Vector2(145f, 40f), "KNEEL");
            var detain = CreateVehicleButton("SuspectDetainButton", panel.transform,
                new Vector2(0.18f, 0.25f), new Vector2(145f, 40f), "DETAIN");
            var follow = CreateVehicleButton("SuspectFollowButton", panel.transform,
                new Vector2(0.50f, 0.25f), new Vector2(145f, 40f), "FOLLOW");
            var stay = CreateVehicleButton("SuspectStayButton", panel.transform,
                new Vector2(0.82f, 0.25f), new Vector2(145f, 40f), "STAY");
            var release = CreateVehicleButton("SuspectReleaseButton", panel.transform,
                new Vector2(0.50f, 0.10f), new Vector2(180f, 36f), "RELEASE");
            var hud = canvas.gameObject.AddComponent<MetroPolice.HUD.SuspectInteractionHudController>();
            var serialized = new SerializedObject(hud);
            serialized.FindProperty("player").objectReferenceValue = player;
            serialized.FindProperty("commands").objectReferenceValue = commandController;
            serialized.FindProperty("panel").objectReferenceValue = panel;
            serialized.FindProperty("heading").objectReferenceValue = panel.transform.Find("SuspectHeading").GetComponent<Text>();
            serialized.FindProperty("status").objectReferenceValue = status;
            serialized.FindProperty("showHandsButton").objectReferenceValue = hands.GetComponent<MobileActionButton>();
            serialized.FindProperty("turnAroundButton").objectReferenceValue = turn.GetComponent<MobileActionButton>();
            serialized.FindProperty("kneelButton").objectReferenceValue = kneel.GetComponent<MobileActionButton>();
            serialized.FindProperty("detainButton").objectReferenceValue = detain.GetComponent<MobileActionButton>();
            serialized.FindProperty("followButton").objectReferenceValue = follow.GetComponent<MobileActionButton>();
            serialized.FindProperty("stayButton").objectReferenceValue = stay.GetComponent<MobileActionButton>();
            serialized.FindProperty("releaseButton").objectReferenceValue = release.GetComponent<MobileActionButton>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);
        }

        private static void CreateBackupSupportHud(Transform canvas, Transform player)
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/Prefabs");
            const string prefabPath = "Assets/Generated/Prefabs/Backup_Officer_Proxy.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                var officer = new GameObject("Backup_Officer_Proxy");
                var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.name = "OfficerVisual";
                visual.transform.SetParent(officer.transform, false);
                visual.transform.localPosition = Vector3.up;
                visual.transform.localScale = new Vector3(0.55f, 0.95f, 0.55f);
                visual.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.08f, 0.12f, 0.18f));
                Object.DestroyImmediate(visual.GetComponent<CapsuleCollider>());
                var agent = officer.AddComponent<NavMeshAgent>();
                agent.speed = 3.6f;
                agent.angularSpeed = 240f;
                agent.acceleration = 10f;
                agent.stoppingDistance = 1.5f;
                officer.AddComponent<MetroPolice.Support.BackupUnitAI>();
                prefab = PrefabUtility.SaveAsPrefabAsset(officer, prefabPath);
                Object.DestroyImmediate(officer);
            }

            var spawnPoints = new Transform[4];
            Vector3[] offsets =
            {
                new Vector3(-12f, 0f, -10f), new Vector3(12f, 0f, -10f),
                new Vector3(-12f, 0f, 10f), new Vector3(12f, 0f, 10f)
            };
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                var point = new GameObject("BackupSpawnPoint_" + (i + 1));
                point.transform.position = player.position + offsets[i];
                spawnPoints[i] = point.transform;
            }

            var manager = canvas.gameObject.AddComponent<MetroPolice.Support.BackupRequestManager>();
            var managerSerialized = new SerializedObject(manager);
            managerSerialized.FindProperty("backupPrefab").objectReferenceValue =
                prefab != null ? prefab.GetComponent<MetroPolice.Support.BackupUnitAI>() : null;
            managerSerialized.FindProperty("spawnPoints").arraySize = spawnPoints.Length;
            for (int i = 0; i < spawnPoints.Length; i++)
                managerSerialized.FindProperty("spawnPoints").GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
            managerSerialized.FindProperty("playerTransform").objectReferenceValue = player;
            managerSerialized.FindProperty("returnPoint").objectReferenceValue = spawnPoints[0];
            managerSerialized.ApplyModifiedPropertiesWithoutUndo();

            var toggle = CreateVehicleButton("OpenBackupPanelButton", canvas,
                new Vector2(0.22f, 0.91f), new Vector2(150f, 52f), "BACKUP");
            var panel = CreatePanel("BackupSupportPanel", canvas, new Vector2(0.5f, 0.43f),
                new Vector2(650f, 118f), new Color(0.035f, 0.065f, 0.085f, 0.94f));
            CreateTextLabel(panel.transform, "BackupHeading", "POLICE BACKUP",
                new Vector2(0.5f, 0.78f), new Vector2(610f, 25f), 16, TextAnchor.MiddleLeft);
            var status = CreateTextLabel(panel.transform, "BackupStatus", "BACKUP READY",
                new Vector2(0.5f, 0.53f), new Vector2(610f, 22f), 12, TextAnchor.MiddleLeft);
            var request = CreateVehicleButton("RequestBackupButton", panel.transform,
                new Vector2(0.14f, 0.16f), new Vector2(145f, 38f), "REQUEST");
            var follow = CreateVehicleButton("BackupFollowButton", panel.transform,
                new Vector2(0.38f, 0.16f), new Vector2(145f, 38f), "FOLLOW");
            var hold = CreateVehicleButton("BackupHoldButton", panel.transform,
                new Vector2(0.62f, 0.16f), new Vector2(145f, 38f), "HOLD");
            var standDown = CreateVehicleButton("BackupStandDownButton", panel.transform,
                new Vector2(0.86f, 0.16f), new Vector2(145f, 38f), "STAND DOWN");
            var hud = canvas.gameObject.AddComponent<MetroPolice.HUD.BackupMobileHudController>();
            var hudSerialized = new SerializedObject(hud);
            hudSerialized.FindProperty("backup").objectReferenceValue = manager;
            hudSerialized.FindProperty("player").objectReferenceValue = player;
            hudSerialized.FindProperty("panel").objectReferenceValue = panel;
            hudSerialized.FindProperty("status").objectReferenceValue = status;
            hudSerialized.FindProperty("toggleButton").objectReferenceValue = toggle.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("requestButton").objectReferenceValue = request.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("followButton").objectReferenceValue = follow.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("holdButton").objectReferenceValue = hold.GetComponent<MobileActionButton>();
            hudSerialized.FindProperty("standDownButton").objectReferenceValue = standDown.GetComponent<MobileActionButton>();
            hudSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateEmergencyServicesHud(Transform canvas, Transform player)
        {
            var panel = CreatePanel("EmergencyServicesPanel", canvas, new Vector2(0.5f, 0.57f),
                new Vector2(660f, 150f), new Color(0.035f, 0.07f, 0.09f, 0.94f));
            CreateTextLabel(panel.transform, "EmergencyServicesHeading", "EMERGENCY SERVICES",
                new Vector2(0.5f, 0.78f), new Vector2(620f, 28f), 18, TextAnchor.MiddleLeft);
            var status = CreateTextLabel(panel.transform, "EmergencyServicesStatus",
                "EMS / AIR MEDICAL / MEDICAL EXAMINER", new Vector2(0.5f, 0.52f),
                new Vector2(620f, 26f), 13, TextAnchor.MiddleLeft);
            var ambulance = CreateVehicleButton("RequestAmbulanceButton", panel.transform,
                new Vector2(0.14f, 0.18f), new Vector2(142f, 42f), "AMBULANCE");
            var doctor = CreateVehicleButton("RequestDoctorButton", panel.transform,
                new Vector2(0.38f, 0.18f), new Vector2(142f, 42f), "DOCTOR");
            var coroner = CreateVehicleButton("RequestCoronerButton", panel.transform,
                new Vector2(0.74f, 0.18f), new Vector2(180f, 42f), "CORONER");
            var manager = canvas.gameObject.AddComponent<MetroPolice.Emergency.EmergencyServicesManager>();
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("player").objectReferenceValue = player;
            serialized.FindProperty("status").objectReferenceValue = status;
            serialized.FindProperty("ambulanceButton").objectReferenceValue = ambulance.GetComponent<MobileActionButton>();
            serialized.FindProperty("doctorButton").objectReferenceValue = doctor.GetComponent<MobileActionButton>();
            serialized.FindProperty("coronerButton").objectReferenceValue = coroner.GetComponent<MobileActionButton>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Text CreateTextLabel(Transform parent, string name, string value,
            Vector2 anchor, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var labelObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            var text = labelObject.GetComponent<Text>();
            text.text = value;
            text.alignment = alignment;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static void CreatePatrolVehicle(Transform canvas, GameObject player,
            ThirdPersonCameraRig cameraRig)
        {
            var footGroup = new GameObject("OnFootControls", typeof(RectTransform));
            footGroup.transform.SetParent(canvas, false);
            StretchRect(footGroup.GetComponent<RectTransform>());

            var drivingGroup = new GameObject("DrivingControls", typeof(RectTransform));
            drivingGroup.transform.SetParent(canvas, false);
            StretchRect(drivingGroup.GetComponent<RectTransform>());
            drivingGroup.SetActive(false);

            // Move the existing foot HUD into its visibility group, preserving screen positions.
            Transform joystick = canvas.Find("MovementJoystick");
            Transform look = canvas.Find("CameraLookArea");
            Transform sprintTransform = canvas.Find("SprintButton");
            if (joystick != null) joystick.SetParent(footGroup.transform, true);
            if (look != null) look.SetParent(footGroup.transform, true);
            if (sprintTransform != null) sprintTransform.SetParent(footGroup.transform, true);

            var car = new GameObject("PatrolVehicle_Prototype");
            car.transform.SetPositionAndRotation(player.transform.position + player.transform.forward * 8f,
                player.transform.rotation);
            var body = car.AddComponent<Rigidbody>();
            body.mass = 1550f;
            body.linearDamping = 0.08f;
            body.angularDamping = 1.8f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            var box = car.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.82f, 0f);
            box.size = new Vector3(2.05f, 0.72f, 4.55f);

            var paint = new Color(0.83f, 0.85f, 0.87f);
            var dark = new Color(0.07f, 0.09f, 0.12f);
            var glass = new Color(0.08f, 0.18f, 0.24f);
            CreateVehiclePart("Body", car.transform, new Vector3(0f, 0.82f, 0f),
                new Vector3(2.05f, 0.72f, 4.55f), paint);
            CreateVehiclePart("Hood", car.transform, new Vector3(0f, 1.12f, 1.45f),
                new Vector3(1.9f, 0.35f, 1.45f), paint);
            CreateVehiclePart("Cabin", car.transform, new Vector3(0f, 1.48f, -0.2f),
                new Vector3(1.72f, 0.72f, 2.05f), glass);
            CreateVehiclePart("FrontBumper", car.transform, new Vector3(0f, 0.48f, 2.28f),
                new Vector3(2.0f, 0.22f, 0.18f), dark);
            CreateVehiclePart("RearBumper", car.transform, new Vector3(0f, 0.48f, -2.28f),
                new Vector3(2.0f, 0.22f, 0.18f), dark);

            for (int side = -1; side <= 1; side += 2)
            for (int axle = -1; axle <= 1; axle += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = side < 0 ? "LeftWheel" : "RightWheel";
                wheel.transform.SetParent(car.transform, false);
                wheel.transform.localPosition = new Vector3(side * 1.02f, 0.42f, axle * 1.45f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.62f, 0.17f, 0.62f);
                // The chassis owns the vehicle's single collision volume. Wheels are visual
                // meshes only; primitive wheel colliders cause snagging and unstable contacts.
                Object.DestroyImmediate(wheel.GetComponent<Collider>());
                wheel.GetComponent<Renderer>().sharedMaterial = CreateMaterial(dark);
            }

            CreateVehiclePart("EmergencyLightBar", car.transform,
                new Vector3(0f, 1.9f, -0.15f), new Vector3(1.1f, 0.12f, 0.28f), dark);
            var red = CreateEmergencyLamp("RedEmergencyLamp", car.transform,
                new Vector3(-0.32f, 2.0f, -0.15f), new Color(1f, 0.04f, 0.03f));
            var blue = CreateEmergencyLamp("BlueEmergencyLamp", car.transform,
                new Vector3(0.32f, 2.0f, -0.15f), new Color(0.03f, 0.25f, 1f));

            var detaineeSeat = new GameObject("DetaineeSeat");
            detaineeSeat.transform.SetParent(car.transform, false);
            detaineeSeat.transform.localPosition = new Vector3(0.35f, 0.95f, -1.05f);
            var seat = new GameObject("DriverSeat");
            seat.transform.SetParent(car.transform, false);
            seat.transform.localPosition = new Vector3(-0.42f, 0.9f, 0.1f);
            var exit = new GameObject("DriverExitPoint");
            exit.transform.SetParent(car.transform, false);
            exit.transform.localPosition = new Vector3(-1.8f, 0.08f, 0.2f);
            var vehicleCamera = new GameObject("VehicleCameraTarget");
            vehicleCamera.transform.SetParent(car.transform, false);
            vehicleCamera.transform.localPosition = new Vector3(0f, 1.2f, -1.2f);
            var firstPerson = new GameObject("VehicleFirstPersonTarget");
            firstPerson.transform.SetParent(car.transform, false);
            firstPerson.transform.localPosition = new Vector3(0f, 1.55f, 0.45f);

            var vehicleSteering = CreatePanel("VehicleSteeringJoystick", drivingGroup.transform,
                new Vector2(0.14f, 0.22f), new Vector2(220f, 220f), new Color(0.08f, 0.1f, 0.12f, 0.58f));
            var vehicleSteeringHandle = CreatePanel("VehicleSteeringHandle", vehicleSteering.transform,
                new Vector2(0.5f, 0.5f), new Vector2(90f, 90f), new Color(0.8f, 0.84f, 0.88f, 0.8f));
            var vehicleSteeringLogic = vehicleSteering.AddComponent<MobileJoystick>();
            var vehicleSteeringSerialized = new SerializedObject(vehicleSteeringLogic);
            vehicleSteeringSerialized.FindProperty("background").objectReferenceValue = vehicleSteering.GetComponent<RectTransform>();
            vehicleSteeringSerialized.FindProperty("handle").objectReferenceValue = vehicleSteeringHandle.GetComponent<RectTransform>();
            vehicleSteeringSerialized.ApplyModifiedPropertiesWithoutUndo();

            CreatePatrolTrunkEquipment(car, player, canvas);

            var vehicleController = car.AddComponent<MetroPolice.Vehicles.PoliceVehicleController>();
            car.AddComponent<MetroPolice.Traffic.PoliceSignalEmitter>();
            var vehicleSerialized = new SerializedObject(vehicleController);
            vehicleSerialized.FindProperty("steeringJoystick").objectReferenceValue = vehicleSteeringLogic;
            vehicleSerialized.FindProperty("throttleButton").objectReferenceValue =
                CreateVehicleButton("ThrottleButton", drivingGroup.transform, new Vector2(0.88f, 0.25f),
                    new Vector2(150f, 130f), "GAS").GetComponent<MobileActionButton>();
            vehicleSerialized.FindProperty("brakeButton").objectReferenceValue =
                CreateVehicleButton("BrakeButton", drivingGroup.transform, new Vector2(0.72f, 0.25f),
                    new Vector2(150f, 130f), "BRAKE").GetComponent<MobileActionButton>();
            vehicleSerialized.FindProperty("handbrakeButton").objectReferenceValue =
                CreateVehicleButton("HandbrakeButton", drivingGroup.transform, new Vector2(0.58f, 0.25f),
                    new Vector2(125f, 110f), "PARK").GetComponent<MobileActionButton>();
            vehicleSerialized.FindProperty("emergencyLights").arraySize = 2;
            vehicleSerialized.FindProperty("emergencyLights").GetArrayElementAtIndex(0).objectReferenceValue = red;
            vehicleSerialized.FindProperty("emergencyLights").GetArrayElementAtIndex(1).objectReferenceValue = blue;
            vehicleSerialized.ApplyModifiedPropertiesWithoutUndo();

            var manager = player.AddComponent<MetroPolice.Interaction.VehicleInteractionManager>();
            var managerSerialized = new SerializedObject(manager);
            managerSerialized.FindProperty("playerRoot").objectReferenceValue = player.transform;
            managerSerialized.FindProperty("characterController").objectReferenceValue = player.GetComponent<CharacterController>();
            managerSerialized.FindProperty("playerController").objectReferenceValue = player.GetComponent<ThirdPersonMobileController>();
            managerSerialized.FindProperty("playerRenderers").arraySize = player.GetComponentsInChildren<Renderer>(true).Length;
            var renderers = player.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
                managerSerialized.FindProperty("playerRenderers").GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            managerSerialized.FindProperty("vehicleController").objectReferenceValue = vehicleController;
            managerSerialized.FindProperty("vehicleBody").objectReferenceValue = body;
            managerSerialized.FindProperty("driverSeat").objectReferenceValue = seat.transform;
            managerSerialized.FindProperty("exitPoint").objectReferenceValue = exit.transform;
            managerSerialized.FindProperty("vehicleCameraTarget").objectReferenceValue = vehicleCamera.transform;
            managerSerialized.FindProperty("vehicleFirstPersonTarget").objectReferenceValue = firstPerson.transform;
            managerSerialized.FindProperty("onFootFirstPersonTarget").objectReferenceValue = player.transform.Find("PlayerFirstPersonTarget");
            managerSerialized.FindProperty("cameraRig").objectReferenceValue = cameraRig;
            managerSerialized.ApplyModifiedPropertiesWithoutUndo();

            var enterButton = CreateVehicleButton("EnterVehicleButton", footGroup.transform,
                new Vector2(0.88f, 0.34f), new Vector2(155f, 110f), "ENTER");
            var exitButton = CreateVehicleButton("ExitVehicleButton", drivingGroup.transform,
                new Vector2(0.88f, 0.42f), new Vector2(155f, 105f), "EXIT");
            var lightsButton = CreateVehicleButton("EmergencyLightsButton", drivingGroup.transform,
                new Vector2(0.72f, 0.43f), new Vector2(145f, 95f), "LIGHTS");
            var sirenButton = CreateVehicleButton("SirenButton", drivingGroup.transform,
                new Vector2(0.58f, 0.43f), new Vector2(145f, 95f), "SIREN");
            var cameraButton = CreateVehicleButton("CameraModeButton", canvas,
                new Vector2(0.50f, 0.92f), new Vector2(150f, 82f), "CAMERA");

            var bridge = player.AddComponent<MetroPolice.Vehicles.VehicleMobileInputBridge>();
            var bridgeSerialized = new SerializedObject(bridge);
            bridgeSerialized.FindProperty("interaction").objectReferenceValue = manager;
            bridgeSerialized.FindProperty("vehicle").objectReferenceValue = vehicleController;
            bridgeSerialized.FindProperty("enterButton").objectReferenceValue = enterButton.GetComponent<MobileActionButton>();
            bridgeSerialized.FindProperty("exitButton").objectReferenceValue = exitButton.GetComponent<MobileActionButton>();
            bridgeSerialized.FindProperty("lightsButton").objectReferenceValue = lightsButton.GetComponent<MobileActionButton>();
            bridgeSerialized.FindProperty("sirenButton").objectReferenceValue = sirenButton.GetComponent<MobileActionButton>();
            bridgeSerialized.FindProperty("cameraModeButton").objectReferenceValue = cameraButton.GetComponent<MobileActionButton>();
            bridgeSerialized.FindProperty("cameraRig").objectReferenceValue = cameraRig;
            bridgeSerialized.ApplyModifiedPropertiesWithoutUndo();

            var visibility = canvas.gameObject.AddComponent<MetroPolice.UI.VehicleHudVisibilityController>();
            var visibilitySerialized = new SerializedObject(visibility);
            visibilitySerialized.FindProperty("vehicleInteraction").objectReferenceValue = manager;
            visibilitySerialized.FindProperty("enterVehicleControl").objectReferenceValue = enterButton;
            visibilitySerialized.FindProperty("exitVehicleControl").objectReferenceValue = exitButton;
            visibilitySerialized.FindProperty("onFootControls").objectReferenceValue = footGroup;
            visibilitySerialized.FindProperty("drivingControls").objectReferenceValue = drivingGroup;
            visibilitySerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreatePatrolTrunkEquipment(GameObject car, GameObject player, Transform canvas)
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/Prefabs");
            EnsureFolder("Assets/Generated/Prefabs/Equipment");

            Transform trunkPoint = new GameObject("TrunkInteractionPoint").transform;
            trunkPoint.SetParent(car.transform, false);
            trunkPoint.localPosition = new Vector3(0f, 0.75f, -2.65f);

            Transform hatch = new GameObject("TrunkHatchPivot").transform;
            hatch.SetParent(car.transform, false);
            hatch.localPosition = new Vector3(0f, 1.2f, -1.85f);
            GameObject hatchLid = CreateVehiclePart("TrunkHatchLid", hatch,
                new Vector3(0f, 0.02f, -0.42f), new Vector3(1.75f, 0.12f, 0.9f),
                new Color(0.68f, 0.71f, 0.74f));
            Object.DestroyImmediate(hatchLid.GetComponent<Collider>());

            Transform storage = new GameObject("TrunkEquipmentStorage").transform;
            storage.SetParent(car.transform, false);
            storage.localPosition = new Vector3(0f, 1.28f, -1.55f);
            string[] ids = { "traffic_cone", "fire_extinguisher", "road_flare", "portable_work_light" };
            string[] names = { "Traffic Cone", "Fire Extinguisher", "Road Flare", "Portable Work Light" };
            PrimitiveType[] shapes = { PrimitiveType.Cylinder, PrimitiveType.Cylinder, PrimitiveType.Cylinder, PrimitiveType.Cube };
            Vector3[] scales = {
                new Vector3(0.22f, 0.28f, 0.22f), new Vector3(0.18f, 0.36f, 0.18f),
                new Vector3(0.07f, 0.22f, 0.07f), new Vector3(0.32f, 0.18f, 0.22f)
            };
            Color[] colors = {
                new Color(1f, 0.28f, 0.03f), new Color(0.8f, 0.08f, 0.04f),
                new Color(1f, 0.12f, 0.03f), new Color(0.92f, 0.72f, 0.12f)
            };
            var trunk = car.AddComponent<MetroPolice.Vehicles.PoliceVehicleTrunkController>();
            var serialized = new SerializedObject(trunk);
            serialized.FindProperty("player").objectReferenceValue = player.transform;
            serialized.FindProperty("trunkInteractionPoint").objectReferenceValue = trunkPoint;
            serialized.FindProperty("hatch").objectReferenceValue = hatch;
            serialized.FindProperty("handSocket").objectReferenceValue =
                CreateChild(player.transform, "EquipmentHandSocket", new Vector3(0.32f, 1.18f, 0.42f));
            serialized.FindProperty("placementOrigin").objectReferenceValue = player.transform;
            serialized.FindProperty("equipment").arraySize = ids.Length;

            for (int i = 0; i < ids.Length; i++)
            {
                string path = "Assets/Generated/Prefabs/Equipment/" + names[i].Replace(" ", "_") + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    GameObject source = GameObject.CreatePrimitive(shapes[i]);
                    source.name = names[i] + "_HandPrefab";
                    source.transform.localScale = scales[i];
                    Renderer sourceRenderer = source.GetComponent<Renderer>();
                    if (sourceRenderer != null) sourceRenderer.sharedMaterial = CreateMaterial(colors[i]);
                    prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
                    Object.DestroyImmediate(source);
                }

                GameObject stored = prefab != null
                    ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, car.scene)
                    : GameObject.CreatePrimitive(shapes[i]);
                stored.name = names[i] + "_Stored";
                stored.transform.SetParent(storage, false);
                stored.transform.localPosition = new Vector3(-0.58f + i * 0.38f, 0f, 0f);
                stored.transform.localScale = scales[i] * 0.9f;
                Renderer storedRenderer = stored.GetComponent<Renderer>();
                if (storedRenderer != null) storedRenderer.sharedMaterial = CreateMaterial(colors[i]);

                SerializedProperty item = serialized.FindProperty("equipment").GetArrayElementAtIndex(i);
                item.FindPropertyRelative("id").stringValue = ids[i];
                item.FindPropertyRelative("displayName").stringValue = names[i];
                item.FindPropertyRelative("storedVisual").objectReferenceValue = stored;
                item.FindPropertyRelative("handPrefab").objectReferenceValue = prefab;
                item.FindPropertyRelative("quantity").intValue = i == 0 ? 6 : 1;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Transform sprayRoot = CreateChild(player.transform, "ExtinguisherSprayOrigin",
                new Vector3(0.32f, 1.18f, 0.82f));
            ParticleSystem particles = sprayRoot.gameObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.55f;
            main.startSpeed = 5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new Color(0.9f, 0.94f, 1f, 0.72f);
            var emission = particles.emission;
            emission.rateOverTime = 42f;
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.08f;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var extinguisherUse = player.AddComponent<MetroPolice.Vehicles.FireExtinguisherUseController>();
            var useSerialized = new SerializedObject(extinguisherUse);
            useSerialized.FindProperty("trunk").objectReferenceValue = trunk;
            useSerialized.FindProperty("dischargeParticles").objectReferenceValue = particles;
            useSerialized.ApplyModifiedPropertiesWithoutUndo();

            var hud = canvas.gameObject.AddComponent<MetroPolice.HUD.PoliceTrunkMobileHudController>();
            var hudSerialized = new SerializedObject(hud);
            hudSerialized.FindProperty("player").objectReferenceValue = player.transform;
            hudSerialized.FindProperty("trunk").objectReferenceValue = trunk;
            hudSerialized.FindProperty("extinguisher").objectReferenceValue = extinguisherUse;
            hudSerialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static Transform CreateChild(Transform parent, string name, Vector3 localPosition)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        private static GameObject CreateVehicleButton(string name, Transform parent, Vector2 anchor,
            Vector2 size, string label)
        {
            var button = CreatePanel(name, parent, anchor, size, new Color(0.08f, 0.13f, 0.18f, 0.82f));
            button.AddComponent<MobileActionButton>();
            AddLabel(button.transform, label);
            return button;
        }

        private static GameObject CreateVehiclePart(string name, Transform parent, Vector3 localPosition,
            Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        private static Light CreateEmergencyLamp(string name, Transform parent, Vector3 localPosition, Color color)
        {
            var lamp = new GameObject(name);
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = localPosition;
            var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.transform.SetParent(lamp.transform, false);
            mesh.transform.localScale = new Vector3(0.28f, 0.1f, 0.2f);
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 7f;
            light.intensity = 5f;
            light.enabled = false;
            return light;
        }

        private static Material CreateMaterial(Color color)
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/Materials");
            string path = "Assets/Generated/Materials/MP_" + ColorUtility.ToHtmlStringRGBA(color) + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(FindLitShader());
                material.name = System.IO.Path.GetFileNameWithoutExtension(path);
                material.color = color;
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != FindLitShader())
            {
                material.shader = FindLitShader();
                material.color = color;
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        private static void StretchRect(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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
