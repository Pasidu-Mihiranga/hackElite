using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SchoolWorldSetup
{
    const string ScenePath = "Assets/Scenes/SchoolOpenWorld.unity";
    const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    const string StudentGlbPath = "Assets/Characters/Student/studentpr.glb";
    const string UrpAssetPath = "Assets/Settings/URP_Asset.asset";
    const string UrpRendererPath = "Assets/Settings/URP_Renderer.asset";

    struct RoomDef
    {
        public string name;
        public string assetPath;
        public Vector3 position;
        public Vector3 rotation;
    }

    [MenuItem("Tools/School Explorer/Setup Project")]
    public static void SetupProject()
    {
        ConfigureAndroidSettings();
        ConfigureRenderPipeline();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        CreateSchoolWorldScene();
        Debug.Log("School Explorer setup complete.");
    }

    public static void SetupProjectBatch()
    {
        SetupProject();
        EditorApplication.Exit(0);
    }

    static void ConfigureAndroidSettings()
    {
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.hackelite.schoolexplorer");

        EditorUserBuildSettings.SwitchActiveBuildTarget(
            BuildTargetGroup.Android,
            BuildTarget.Android);
    }

    static void ConfigureRenderPipeline()
    {
        Directory.CreateDirectory("Assets/Settings");

        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(UrpRendererPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, UrpRendererPath);
        }

        var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
        if (urpAsset == null)
        {
            urpAsset = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            var serializedUrp = new SerializedObject(urpAsset);
            serializedUrp.FindProperty("m_RendererDataList").InsertArrayElementAtIndex(0);
            serializedUrp.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            serializedUrp.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
        }

        GraphicsSettings.defaultRenderPipeline = urpAsset;
        QualitySettings.renderPipeline = urpAsset;
    }

    static void CreateSchoolWorldScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var roomsRoot = new GameObject("Rooms");
        var roomDefs = new List<RoomDef>
        {
            new RoomDef { name = "Classroom", assetPath = "Assets/Environment/Classroom/classroom_demoscene.glb", position = Vector3.zero, rotation = Vector3.zero },
            new RoomDef { name = "Cafeteria", assetPath = "Assets/Environment/Cafeteria/CAFETERIAdemoscene.glb", position = new Vector3(28f, 0f, 0f), rotation = Vector3.zero },
            new RoomDef { name = "ChemistryLab", assetPath = "Assets/Environment/ChemistryLab/CHEMISTRYlabdemoscene.glb", position = new Vector3(-28f, 0f, 0f), rotation = Vector3.zero },
            new RoomDef { name = "ComputerRoom", assetPath = "Assets/Environment/ComputerRoom/COMPUTERdemoscene.glb", position = new Vector3(0f, 0f, 28f), rotation = new Vector3(0f, 180f, 0f) },
            new RoomDef { name = "PrincipalOffice", assetPath = "Assets/Environment/PrincipalOffice/PRINCIPALOFFICEdemoscene.glb", position = new Vector3(0f, 0f, -28f), rotation = Vector3.zero },
            new RoomDef { name = "Toilet", assetPath = "Assets/Environment/Toilet/toiletdemoscene.glb", position = new Vector3(22f, 0f, 22f), rotation = new Vector3(0f, -90f, 0f) },
            new RoomDef { name = "ArtRoom", assetPath = "Assets/Environment/ArtRoom/demoscene.glb", position = new Vector3(-22f, 0f, 22f), rotation = new Vector3(0f, 90f, 0f) }
        };

        foreach (var room in roomDefs)
        {
            var roomObject = InstantiateModel(room.assetPath, room.name);
            if (roomObject == null)
            {
                Debug.LogWarning($"Could not load room: {room.assetPath}");
                continue;
            }

            roomObject.transform.SetParent(roomsRoot.transform);
            roomObject.transform.position = room.position;
            roomObject.transform.rotation = Quaternion.Euler(room.rotation);
            NormalizeRoomScale(roomObject);
            AddColliders(roomObject);
            FixMaterials(roomObject);

            Directory.CreateDirectory("Assets/Prefabs/Rooms");
            PrefabUtility.SaveAsPrefabAsset(roomObject, $"Assets/Prefabs/Rooms/{room.name}.prefab");
        }

        CreateHallways(roomsRoot.transform);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 0.85f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

        var player = CreatePlayer();
        var camera = CreateCamera(player.transform);
        CreateMobileUi(player.GetComponent<ThirdPersonMover>());

        player.transform.position = new Vector3(0f, 0f, 0f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();

        var scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        EditorBuildSettings.scenes = scenes;
    }

    static GameObject InstantiateModel(string assetPath, string objectName)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (source == null)
        {
            Debug.LogWarning($"Missing asset at {assetPath}. Ensure glTFast imported the model.");
            return null;
        }

        var instance = Object.Instantiate(source);
        instance.name = objectName;
        return instance;
    }

    static void NormalizeRoomScale(GameObject room)
    {
        var renderers = room.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return;
        }

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        var size = bounds.size;
        var maxSize = Mathf.Max(size.x, size.y, size.z);
        if (maxSize > 0.01f && (maxSize < 2f || maxSize > 80f))
        {
            var scaleFactor = 12f / maxSize;
            room.transform.localScale *= scaleFactor;
        }

        AlignRoomToGround(room);
    }

    static void AlignRoomToGround(GameObject room)
    {
        var renderers = room.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return;
        }

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        var offsetY = room.transform.position.y - bounds.min.y;
        room.transform.position += new Vector3(0f, offsetY, 0f);
    }

    static void AddColliders(GameObject root)
    {
        foreach (var meshFilter in root.GetComponentsInChildren<MeshFilter>())
        {
            if (meshFilter.sharedMesh == null)
            {
                continue;
            }

            var meshCollider = meshFilter.gameObject.GetComponent<MeshCollider>();
            if (meshCollider == null)
            {
                meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
            }

            meshCollider.sharedMesh = meshFilter.sharedMesh;
            meshCollider.convex = false;
        }
    }

    [MenuItem("Tools/School Explorer/Fix Player Pink Material")]
    public static void FixPlayerPinkMaterial()
    {
        RebuildPlayerPrefab();
        ChibiAnimationSetup.RefreshScenePlayer();
        Debug.Log("Player prefab and scene rebuilt with glTF materials and animations.");
    }

    [MenuItem("Tools/School Explorer/Fix White Materials")]
    public static void FixWhiteMaterialsInOpenScene()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Fix White Materials",
                "Stop Play mode first.\n\nWhile playing, materials cannot be fixed by rebuilding the scene.\n\n" +
                "After stopping Play:\n" +
                "• Use Fix Player Materials — fixes only the character\n" +
                "• Use Fix White Materials — rebuilds the whole scene",
                "OK");
            return;
        }

        Debug.Log("Rebuilding scene with correct glTF materials...");
        CreateSchoolWorldScene();
    }

    [MenuItem("Tools/School Explorer/Fix Player Materials")]
    public static void FixPlayerMaterialsFromMenu()
    {
        ChibiAnimationSetup.FixPlayerPrefabMaterials();
    }

    public static void FixPlayerPinkMaterialBatch()
    {
        FixPlayerPinkMaterial();
        EditorApplication.Exit(0);
    }

    public static void FixWhiteMaterialsBatch()
    {
        CreateSchoolWorldScene();
        Debug.Log("Rebuilt SchoolOpenWorld with glTF materials.");
        EditorApplication.Exit(0);
    }

    // Styloo GLB assets use glTFast shaders with baseColorTexture.
    // Converting to URP Unlit strips those textures and causes all-white meshes.
    static int FixMaterials(GameObject root)
    {
        return 0;
    }

    static void CreateHallways(Transform parent)
    {
        var hallways = new GameObject("Hallways");
        hallways.transform.SetParent(parent);

        CreateHallway(hallways.transform, new Vector3(14f, 0.05f, 0f), new Vector3(10f, 0.1f, 3f));
        CreateHallway(hallways.transform, new Vector3(-14f, 0.05f, 0f), new Vector3(10f, 0.1f, 3f));
        CreateHallway(hallways.transform, new Vector3(0f, 0.05f, 14f), new Vector3(3f, 0.1f, 10f));
        CreateHallway(hallways.transform, new Vector3(0f, 0.05f, -14f), new Vector3(3f, 0.1f, 10f));
    }

    static void CreateHallway(Transform parent, Vector3 position, Vector3 scale)
    {
        var hallway = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hallway.name = "Hallway";
        hallway.transform.SetParent(parent);
        hallway.transform.position = position;
        hallway.transform.localScale = scale;

        var renderer = hallway.GetComponent<Renderer>();
        if (renderer != null)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = new Color(0.75f, 0.72f, 0.68f);
            renderer.sharedMaterial = material;
        }
    }

    static GameObject CreatePlayer()
    {
        RebuildPlayerPrefab();
        return PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath)) as GameObject;
    }

    static void RebuildPlayerPrefab()
    {
        if (ChibiAnimationSetup.TrySetup(out var animMessage, updateScene: false))
        {
            Debug.Log("Player prefab rebuilt with chibi animations: " + animMessage);
            return;
        }

        Debug.LogWarning("Chibi animation setup unavailable, rebuilding player from GLB only: " + animMessage);

        var student = InstantiateModel(StudentGlbPath, "Player");
        if (student == null)
        {
            Debug.LogError("Could not load student GLB.");
            return;
        }

        student.tag = "Player";

        var controller = student.GetComponent<CharacterController>();
        if (controller == null)
        {
            controller = student.AddComponent<CharacterController>();
        }

        controller.height = 1.2f;
        controller.radius = 0.3f;
        controller.center = new Vector3(0f, 0.6f, 0f);

        if (student.GetComponent<ThirdPersonMover>() == null)
        {
            student.AddComponent<ThirdPersonMover>();
        }

        if (student.GetComponent<PlayerAnimator>() == null)
        {
            student.AddComponent<PlayerAnimator>();
        }

        RelinkGltfMaterials(student, StudentGlbPath);

        Directory.CreateDirectory("Assets/Prefabs");
        if (File.Exists(PlayerPrefabPath))
        {
            AssetDatabase.DeleteAsset(PlayerPrefabPath);
        }

        PrefabUtility.SaveAsPrefabAsset(student, PlayerPrefabPath);
        Object.DestroyImmediate(student);
        AssetDatabase.SaveAssets();
    }

    static void RelinkGltfMaterials(GameObject root, string glbPath)
    {
        var reference = InstantiateModel(glbPath, "MaterialReference");
        if (reference == null)
        {
            return;
        }

        try
        {
            var referenceRenderers = reference.GetComponentsInChildren<Renderer>(true);
            var targetRenderers = root.GetComponentsInChildren<Renderer>(true);
            var referenceByPath = new Dictionary<string, Renderer>();

            foreach (var renderer in referenceRenderers)
            {
                referenceByPath[GetHierarchyPath(renderer.transform, reference.transform)] = renderer;
            }

            foreach (var renderer in targetRenderers)
            {
                var path = GetHierarchyPath(renderer.transform, root.transform);
                if (!referenceByPath.TryGetValue(path, out var referenceRenderer))
                {
                    continue;
                }

                renderer.sharedMaterials = referenceRenderer.sharedMaterials;
            }
        }
        finally
        {
            Object.DestroyImmediate(reference);
        }
    }

    static string GetHierarchyPath(Transform transform, Transform root)
    {
        var parts = new List<string>();
        var current = transform;
        while (current != null && current != root.parent)
        {
            parts.Add(current.name);
            current = current.parent;
        }

        parts.Reverse();
        return string.Join("/", parts);
    }

    static Camera CreateCamera(Transform target)
    {
        var cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        var camera = cameraGo.AddComponent<Camera>();
        cameraGo.AddComponent<AudioListener>();

        var follow = cameraGo.AddComponent<ThirdPersonCameraFollow>();
        follow.SetTarget(target);

        var mover = target.GetComponent<ThirdPersonMover>();
        if (mover != null)
        {
            var moverSettings = new SerializedObject(mover);
            moverSettings.FindProperty("cameraTransform").objectReferenceValue = cameraGo.transform;
            moverSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        cameraGo.transform.position = target.position + new Vector3(0f, 2.5f, -5f);
        cameraGo.transform.LookAt(target.position + Vector3.up * 1.2f);

        return camera;
    }

    static void CreateMobileUi(ThirdPersonMover mover)
    {
        var existingCanvas = GameObject.Find("MobileUI");
        if (existingCanvas != null)
        {
            WireAllJoysticksToPlayer();
            WirePlayerCameraReference();
            return;
        }

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        var canvasGo = new GameObject("MobileUI");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
        canvasGo.AddComponent<GraphicRaycaster>();

        var cameraFollow = GetPrimaryCameraFollow();
        RectTransform joystickBackgroundRect = null;

        var joystickRoot = new GameObject("Joystick", typeof(RectTransform));
        joystickRoot.transform.SetParent(canvasGo.transform, false);

        var rootRect = joystickRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 0f);
        rootRect.anchorMax = new Vector2(0f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = new Vector2(180f, 180f);
        rootRect.sizeDelta = new Vector2(220f, 220f);

        var background = CreateUiImage(joystickRoot.transform, "Background", new Color(1f, 1f, 1f, 0.25f));
        joystickBackgroundRect = background.GetComponent<RectTransform>();
        var backgroundRect = joystickBackgroundRect;
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        var handle = CreateUiImage(background.transform, "Handle", new Color(1f, 1f, 1f, 0.85f));
        var handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(80f, 80f);

        var joystick = joystickRoot.AddComponent<VirtualJoystick>();
        joystick.SetMover(mover);

        var serializedJoystick = new SerializedObject(joystick);
        serializedJoystick.FindProperty("background").objectReferenceValue = backgroundRect;
        serializedJoystick.FindProperty("handle").objectReferenceValue = handleRect;
        serializedJoystick.FindProperty("mover").objectReferenceValue = mover;
        serializedJoystick.ApplyModifiedPropertiesWithoutUndo();

        CreateCameraSwipeZone(canvasGo.transform, cameraFollow, joystickBackgroundRect);
    }

    [MenuItem("Tools/School Explorer/Add Camera Swipe Control")]
    public static void AddCameraSwipeControl()
    {
        FixCameraSwipeControl(showDialog: true, addMissingZones: true);
    }

    [MenuItem("Tools/School Explorer/Fix Camera Swipe Control")]
    public static void FixCameraSwipeControlMenu()
    {
        FixCameraSwipeControl(showDialog: true, addMissingZones: true);
    }

    [MenuItem("Tools/School Explorer/Fix Joystick & Mobile UI")]
    public static void FixJoystickAndMobileUiMenu()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Joystick Fix", "Stop Play mode first.", "OK");
            return;
        }

        var disabled = RemoveDuplicateMobileUi();
        var wired = WireAllJoysticksToPlayer();
        WirePlayerCameraReference();

        var scene = SceneManager.GetActiveScene();
        if (scene.isLoaded)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        EditorUtility.DisplayDialog(
            "Joystick Fix",
            $"Disabled {disabled} duplicate MobileUI canvas(es).\nWired {wired} joystick(s) to the Player.",
            "OK");
    }

    public static void FixCameraSwipeControl(bool showDialog, bool addMissingZones)
    {
        if (EditorApplication.isPlaying)
        {
            if (showDialog)
            {
                EditorUtility.DisplayDialog("Camera Swipe", "Stop Play mode first.", "OK");
            }

            return;
        }

        var removedCameras = RemoveDuplicateMainCameras();
        var disabledMobileUi = RemoveDuplicateMobileUi();
        var wiredJoysticks = WireAllJoysticksToPlayer();
        var cameraFollow = GetPrimaryCameraFollow();
        var wiredSwipe = 0;
        var addedZones = 0;

        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas.gameObject.name != "MobileUI")
            {
                continue;
            }

            RectTransform joystickBackground = null;
            var joystick = canvas.transform.Find("Joystick");
            if (joystick != null)
            {
                var bg = joystick.Find("Background");
                if (bg != null)
                {
                    joystickBackground = bg.GetComponent<RectTransform>();
                }
            }

            var swipeZone = canvas.transform.Find("CameraSwipeZone");
            if (swipeZone == null)
            {
                if (!addMissingZones)
                {
                    continue;
                }

                CreateCameraSwipeZone(canvas.transform, cameraFollow, joystickBackground);
                addedZones++;
                continue;
            }

            var swipeInput = swipeZone.GetComponent<CameraSwipeInput>();
            if (swipeInput == null)
            {
                continue;
            }

            swipeInput.SetCameraFollow(cameraFollow);
            swipeInput.SetJoystickExclusion(joystickBackground);

            var serializedSwipe = new SerializedObject(swipeInput);
            serializedSwipe.FindProperty("cameraFollow").objectReferenceValue = cameraFollow;
            serializedSwipe.FindProperty("joystickExclusion").objectReferenceValue = joystickBackground;
            serializedSwipe.ApplyModifiedPropertiesWithoutUndo();
            wiredSwipe++;
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.isLoaded)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        var message =
            $"Removed {removedCameras} duplicate Main Camera(s).\n" +
            $"Disabled {disabledMobileUi} duplicate MobileUI canvas(es).\n" +
            $"Wired {wiredJoysticks} joystick(s) to the Player.\n" +
            $"Wired {wiredSwipe} swipe zone(s), added {addedZones} new zone(s).\n" +
            (cameraFollow != null && cameraFollow.HasTarget
                ? "Camera follow target is set."
                : "Warning: no camera follow with a player target was found.");

        Debug.Log("School Explorer: " + message);

        if (showDialog)
        {
            EditorUtility.DisplayDialog("Camera Swipe", message, "OK");
        }
    }

    static int RemoveDuplicateMobileUi()
    {
        Canvas primaryCanvas = null;
        var mobileCanvases = new List<Canvas>();

        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas.gameObject.name != "MobileUI")
            {
                continue;
            }

            mobileCanvases.Add(canvas);
            if (primaryCanvas == null && canvas.transform.Find("CameraSwipeZone") != null)
            {
                primaryCanvas = canvas;
            }
        }

        if (primaryCanvas == null && mobileCanvases.Count > 0)
        {
            primaryCanvas = mobileCanvases[0];
        }

        var disabled = 0;
        foreach (var canvas in mobileCanvases)
        {
            if (canvas == primaryCanvas)
            {
                continue;
            }

            canvas.gameObject.SetActive(false);
            disabled++;
        }

        return disabled;
    }

    static int WireAllJoysticksToPlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            return 0;
        }

        var mover = player.GetComponent<ThirdPersonMover>();
        if (mover == null)
        {
            return 0;
        }

        var wired = 0;
        foreach (var joystick in Object.FindObjectsByType<VirtualJoystick>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            joystick.SetMover(mover);

            var joystickSettings = new SerializedObject(joystick);
            joystickSettings.FindProperty("mover").objectReferenceValue = mover;
            joystickSettings.ApplyModifiedPropertiesWithoutUndo();
            wired++;
        }

        return wired;
    }

    static void WirePlayerCameraReference()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        var mover = player != null ? player.GetComponent<ThirdPersonMover>() : null;
        var mainCamera = Camera.main;
        if (mover == null || mainCamera == null)
        {
            return;
        }

        var moverSettings = new SerializedObject(mover);
        moverSettings.FindProperty("cameraTransform").objectReferenceValue = mainCamera.transform;
        moverSettings.ApplyModifiedPropertiesWithoutUndo();
    }

    static int RemoveDuplicateMainCameras()
    {
        var removed = 0;
        ThirdPersonCameraFollow primaryFollow = null;
        var follows = Object.FindObjectsByType<ThirdPersonCameraFollow>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var follow in follows)
        {
            var targetProp = new SerializedObject(follow).FindProperty("target");
            if (targetProp != null && targetProp.objectReferenceValue != null)
            {
                primaryFollow = follow;
                break;
            }
        }

        foreach (var follow in follows)
        {
            if (follow == primaryFollow)
            {
                continue;
            }

            var camera = follow.GetComponent<Camera>();
            if (camera != null)
            {
                camera.enabled = false;
            }

            var listener = follow.GetComponent<AudioListener>();
            if (listener != null)
            {
                listener.enabled = false;
            }

            follow.enabled = false;
            removed++;
        }

        return removed;
    }

    static ThirdPersonCameraFollow GetPrimaryCameraFollow()
    {
        foreach (var follow in Object.FindObjectsByType<ThirdPersonCameraFollow>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var targetProp = new SerializedObject(follow).FindProperty("target");
            if (targetProp != null && targetProp.objectReferenceValue != null)
            {
                return follow;
            }
        }

        var mainCamera = Camera.main;
        if (mainCamera != null)
        {
            return mainCamera.GetComponent<ThirdPersonCameraFollow>();
        }

        return Object.FindAnyObjectByType<ThirdPersonCameraFollow>();
    }

    static void CreateCameraSwipeZone(
        Transform canvasTransform,
        ThirdPersonCameraFollow cameraFollow,
        RectTransform joystickExclusion)
    {
        var swipeRoot = new GameObject("CameraSwipeZone", typeof(RectTransform));
        swipeRoot.transform.SetParent(canvasTransform, false);
        swipeRoot.transform.SetAsFirstSibling();

        var swipeRect = swipeRoot.GetComponent<RectTransform>();
        swipeRect.anchorMin = Vector2.zero;
        swipeRect.anchorMax = Vector2.one;
        swipeRect.offsetMin = Vector2.zero;
        swipeRect.offsetMax = Vector2.zero;

        var swipeImage = swipeRoot.AddComponent<Image>();
        swipeImage.color = new Color(1f, 1f, 1f, 0f);
        swipeImage.raycastTarget = true;

        var swipeInput = swipeRoot.AddComponent<CameraSwipeInput>();
        swipeInput.SetCameraFollow(cameraFollow);
        swipeInput.SetJoystickExclusion(joystickExclusion);

        var serializedSwipe = new SerializedObject(swipeInput);
        serializedSwipe.FindProperty("cameraFollow").objectReferenceValue = cameraFollow;
        serializedSwipe.FindProperty("joystickExclusion").objectReferenceValue = joystickExclusion;
        serializedSwipe.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject CreateUiImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        return go;
    }
}
