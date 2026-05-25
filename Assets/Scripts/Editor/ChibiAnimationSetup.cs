using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ChibiAnimationSetup
{
    const string StudentGlbPath = "Assets/Characters/Student/studentpr.glb";
    const string StudentFbxPath = "Assets/Characters/Student/student.fbx";
    const string ControllerPath = "Assets/Animations/ChibiPlayer.controller";
    const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    const string ScenePath = "Assets/Scenes/SchoolOpenWorld.unity";

    static bool setupInProgress;

    static ChibiAnimationSetup()
    {
        EditorApplication.delayCall += TryAutoFixBrokenSceneReferences;
    }

    static void TryAutoFixBrokenSceneReferences()
    {
        if (setupInProgress || EditorApplication.isPlaying || EditorApplication.isCompiling)
        {
            return;
        }

        if (!File.Exists(ScenePath))
        {
            return;
        }

        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != ScenePath)
        {
            return;
        }

        if (!SceneHasBrokenPlayerReferences())
        {
            return;
        }

        Debug.LogWarning("School Explorer: Player scene references are broken. Auto-rebuilding player...");
        TrySetup(out var message);
        Debug.Log(message);
    }

    static bool SceneHasBrokenPlayerReferences()
    {
        var players = GameObject.FindGameObjectsWithTag("Player");
        if (players.Length == 0)
        {
            return true;
        }

        var joysticks = Object.FindObjectsByType<VirtualJoystick>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (joysticks.Length == 0)
        {
            return false;
        }

        foreach (var joystick in joysticks)
        {
            if (!joystick.gameObject.activeInHierarchy)
            {
                continue;
            }

            var joystickSettings = new SerializedObject(joystick);
            if (joystickSettings.FindProperty("mover").objectReferenceValue == null)
            {
                return true;
            }
        }

        return false;
    }

    [MenuItem("Tools/School Explorer/Setup Chibi Animations")]
    public static void SetupFromMenu()
    {
        if (TrySetup(out var message))
        {
            EditorUtility.DisplayDialog("Chibi Animations", message, "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Chibi Animations", message, "OK");
        }
    }

    [MenuItem("Tools/School Explorer/Fix Player Movement & Animations")]
    public static void FixPlayerAndSceneFromMenu()
    {
        if (TrySetup(out var message))
        {
            EditorUtility.DisplayDialog("Player Fix", message, "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Player Fix", message, "OK");
        }
    }

    public static void SetupBatch()
    {
        if (!TrySetup(out var message))
        {
            Debug.LogError("ChibiAnimationSetup failed: " + message);
        }

        EditorApplication.Exit(0);
    }

    public static bool TrySetup(out string message)
    {
        return TrySetup(out message, updateScene: true);
    }

    public static bool TrySetup(out string message, bool updateScene)
    {
        if (setupInProgress)
        {
            message = "Setup is already running.";
            return false;
        }

        setupInProgress = true;
        try
        {
            Vector3 spawnPosition = Vector3.zero;
            if (updateScene)
            {
                EnsureSceneOpen();
                spawnPosition = RemoveAllPlayerObjectsFromScene();
            }

            ConfigureModelImport(StudentFbxPath);

            AssetDatabase.ImportAsset(StudentFbxPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var idleClip = BakeClipAsset("ChibiIdle", new[] { "idle", "anim_iddle", "iddle" }, new[] { "crouch", "alt" });
            var walkClip = BakeClipAsset("ChibiWalk", new[] { "walk", "anim_walk" });
            var avatar = FindAvatar();

            if (idleClip == null || walkClip == null)
            {
                var clipNames = ListAllClipNames();
                message =
                    "Could not find built-in idle/walk clips.\n\n" +
                    "Available clips:\n" + clipNames;
                return false;
            }

            if (avatar == null)
            {
                message = "No Avatar found on student.fbx. Check Rig is Generic.";
                return false;
            }

            if (idleClip.length < 0.01f || walkClip.length < 0.01f)
            {
                message =
                    "Animation clips imported with zero length.\n\n" +
                    $"Idle: {idleClip.length:F3}s\n" +
                    $"Walk: {walkClip.length:F3}s\n\n" +
                    "Run setup again after the FBX import fix, or check student.fbx in the Inspector.";
                return false;
            }

            BuildController(idleClip, walkClip);
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (controller == null)
            {
                message = "Failed to create ChibiPlayer.controller.";
                return false;
            }

            PublishControllerToResources(controller);

            if (!RebuildAndWirePlayer(controller, avatar, out message))
            {
                return false;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (updateScene)
            {
                AddScenePlayer(spawnPosition);
                message =
                    "Chibi animations ready.\n\n" +
                    "Idle: " + idleClip.name + " (" + idleClip.length.ToString("F2") + "s)\n" +
                    "Walk: " + walkClip.name + " (" + walkClip.length.ToString("F2") + "s)\n\n" +
                    "Player rebuilt from GLB (materials) with FBX avatar/clips.\n" +
                    "Scene player, camera, and joystick re-wired.";
            }
            else
            {
                message =
                    "Chibi animations ready (prefab only).\n\n" +
                    "Idle: " + idleClip.name + " (" + idleClip.length.ToString("F2") + "s)\n" +
                    "Walk: " + walkClip.name + " (" + walkClip.length.ToString("F2") + "s)";
            }

            Debug.Log("ChibiAnimationSetup: " + message);
            return true;
        }
        finally
        {
            setupInProgress = false;
        }
    }

    static void EnsureSceneOpen()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path == ScenePath)
        {
            return;
        }

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    [MenuItem("Tools/School Explorer/Remove Duplicate Player")]
    public static void RemoveDuplicatePlayerFromMenu()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Remove Duplicate Player", "Stop Play mode first.", "OK");
            return;
        }

        EnsureSceneOpen();
        var removed = RemoveAllPlayerObjectsFromScene();
        AddScenePlayer(Vector3.zero);

        EditorUtility.DisplayDialog(
            "Remove Duplicate Player",
            $"Removed {removed} player object(s) and placed one fresh Player prefab.",
            "OK");
    }

    static Vector3 RemoveAllPlayerObjectsFromScene()
    {
        var spawnPosition = Vector3.zero;
        var toRemove = new HashSet<GameObject>();

        foreach (var tagged in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (tagged != null)
            {
                toRemove.Add(tagged);
            }
        }

        foreach (var mover in Object.FindObjectsByType<ThirdPersonMover>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mover != null)
            {
                toRemove.Add(mover.gameObject);
            }
        }

        foreach (var animator in Object.FindObjectsByType<PlayerAnimator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (animator != null)
            {
                toRemove.Add(animator.gameObject);
            }
        }

        foreach (var armature in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (armature == null || armature.name != "root_armature_student")
            {
                continue;
            }

            var root = armature.root;
            if (root == null)
            {
                continue;
            }

            if (root.GetComponent<CharacterController>() != null
                || root.GetComponent<Animator>() != null
                || root.name == "Player"
                || root.name.StartsWith("Player "))
            {
                toRemove.Add(root.gameObject);
            }
        }

        foreach (var candidate in toRemove.ToList())
        {
            if (candidate == null)
            {
                continue;
            }

            spawnPosition = candidate.transform.position;
            Object.DestroyImmediate(candidate);
        }

        return spawnPosition;
    }

    static void ConfigureModelImport(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = true;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.clipAnimations = System.Array.Empty<ModelImporterClipAnimation>();
        importer.SaveAndReimport();

        importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        var defaultClips = importer.defaultClipAnimations;
        if (defaultClips == null || defaultClips.Length == 0)
        {
            Debug.LogWarning("ChibiAnimationSetup: No animation takes found on " + path);
            ApplyManualClipMappings(importer);
            return;
        }

        var configuredClips = BuildConfiguredClips(defaultClips);
        if (configuredClips.Length == 0)
        {
            Debug.LogWarning("ChibiAnimationSetup: Could not map idle/walk takes. Using all FBX takes.");
            importer.clipAnimations = FilterValidClips(defaultClips);
        }
        else
        {
            importer.clipAnimations = configuredClips;
        }

        importer.SaveAndReimport();
    }

    static void ApplyManualClipMappings(ModelImporter importer)
    {
        var manualClips = new[]
        {
            CreateManualClip("Idle", "root_armature_student|anim_iddle", true),
            CreateManualClip("Walk", "root_armature_student|anim_walk", true),
            CreateManualClip("Run", "root_armature_student|anim_run", true),
            CreateManualClip("Jump", "root_armature_student|anim_jump", false),
            CreateManualClip("Crouch", "root_armature_student|anim_crouch", false),
            CreateManualClip("Dying", "root_armature_student|anim_dying", false)
        };

        importer.clipAnimations = manualClips;
        importer.SaveAndReimport();
    }

    static ModelImporterClipAnimation CreateManualClip(string clipName, string takeName, bool loop)
    {
        return new ModelImporterClipAnimation
        {
            name = clipName,
            takeName = takeName,
            firstFrame = 0,
            lastFrame = -1,
            loopTime = loop
        };
    }

    static ModelImporterClipAnimation[] FilterValidClips(ModelImporterClipAnimation[] clips)
    {
        var valid = new List<ModelImporterClipAnimation>();
        foreach (var clip in clips)
        {
            if (string.IsNullOrEmpty(clip.takeName))
            {
                continue;
            }

            valid.Add(CopyClipSettings(clip));
        }

        return valid.ToArray();
    }

    static ModelImporterClipAnimation[] BuildConfiguredClips(IEnumerable<ModelImporterClipAnimation> defaultClips)
    {
        var rules = new (string outputName, string[] keywords, string[] exclude, bool loop)[]
        {
            ("Idle", new[] { "anim_iddle", "idle", "iddle" }, new[] { "crouch", ".001" }, true),
            ("Walk", new[] { "anim_walk", "walk" }, null, true),
            ("Run", new[] { "anim_run", "run" }, null, true),
            ("Jump", new[] { "anim_jump", "jump" }, null, false),
            ("Crouch", new[] { "anim_crouch" }, new[] { "iddle", "uncrouch" }, false),
            ("Dying", new[] { "anim_dying", "dying" }, null, false)
        };

        var configured = new List<ModelImporterClipAnimation>();
        foreach (var rule in rules)
        {
            if (!TryFindMatchingDefaultClip(defaultClips, rule.keywords, rule.exclude, out var match))
            {
                continue;
            }

            var clip = CopyClipSettings(match);
            if (string.IsNullOrEmpty(clip.takeName))
            {
                continue;
            }

            clip.name = rule.outputName;
            clip.loopTime = rule.loop;
            configured.Add(clip);
        }

        return configured.ToArray();
    }

    static bool TryFindMatchingDefaultClip(
        IEnumerable<ModelImporterClipAnimation> defaultClips,
        string[] keywords,
        string[] exclude,
        out ModelImporterClipAnimation matchedClip)
    {
        foreach (var clip in defaultClips)
        {
            var label = (clip.name + "|" + clip.takeName).ToLowerInvariant();
            if (exclude != null && exclude.Any(ex => label.Contains(ex)))
            {
                continue;
            }

            if (keywords.Any(keyword => label.Contains(keyword)))
            {
                matchedClip = clip;
                return true;
            }
        }

        matchedClip = default;
        return false;
    }

    static ModelImporterClipAnimation CopyClipSettings(ModelImporterClipAnimation source)
    {
        return new ModelImporterClipAnimation
        {
            name = source.name,
            takeName = source.takeName,
            firstFrame = source.firstFrame,
            lastFrame = source.lastFrame,
            loopTime = source.loopTime
        };
    }

    static AnimationClip BakeClipAsset(string clipName, string[] keywords, string[] exclude = null)
    {
        Directory.CreateDirectory("Assets/Animations");
        var path = "Assets/Animations/" + clipName + ".anim";

        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null && existing.length >= 0.01f)
        {
            return existing;
        }

        var source = FindClip(keywords, exclude);
        if (source == null)
        {
            return null;
        }

        var baked = new AnimationClip();
        EditorUtility.CopySerialized(source, baked);
        baked.name = clipName;

        if (clipName is "ChibiIdle" or "ChibiWalk")
        {
            var settings = AnimationUtility.GetAnimationClipSettings(baked);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(baked, settings);
        }

        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        AssetDatabase.CreateAsset(baked, path);
        AssetDatabase.SaveAssets();

        return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
    }

    static AnimationClip FindClip(string[] keywords, string[] exclude = null)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(StudentFbxPath))
        {
            if (asset is not AnimationClip clip || clip.name.StartsWith("__preview__"))
            {
                continue;
            }

            var lower = clip.name.ToLowerInvariant();
            if (!keywords.Any(keyword => lower.Contains(keyword)))
            {
                continue;
            }

            if (exclude != null && exclude.Any(ex => lower.Contains(ex)))
            {
                continue;
            }

            return clip;
        }

        return null;
    }

    static void PublishControllerToResources(RuntimeAnimatorController controller)
    {
        if (controller == null)
        {
            return;
        }

        Directory.CreateDirectory("Assets/Resources");
        var resourcesPath = "Assets/Resources/ChibiPlayer.controller";
        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(resourcesPath) == null)
        {
            AssetDatabase.CopyAsset(ControllerPath, resourcesPath);
        }
        else
        {
            AssetDatabase.DeleteAsset(resourcesPath);
            AssetDatabase.CopyAsset(ControllerPath, resourcesPath);
        }

        AssetDatabase.SaveAssets();
    }

    static string ListAllClipNames()
    {
        var names = new List<string>();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(StudentFbxPath))
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                names.Add(clip.name);
            }
        }

        return names.Count > 0 ? string.Join("\n", names) : "(none imported yet)";
    }

    static Avatar FindAvatar()
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(StudentFbxPath))
        {
            if (asset is Avatar avatar && avatar.isValid)
            {
                return avatar;
            }
        }

        return null;
    }

    static AnimatorController BuildController(AnimationClip idleClip, AnimationClip walkClip)
    {
        if (File.Exists(ControllerPath))
        {
            AssetDatabase.DeleteAsset(ControllerPath);
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

        var blendTree = new BlendTree
        {
            name = "Locomotion",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed",
            useAutomaticThresholds = false
        };

        blendTree.AddChild(idleClip, 0f);
        blendTree.AddChild(walkClip, 1f);
        AssetDatabase.AddObjectToAsset(blendTree, controller);

        var serializedTree = new SerializedObject(blendTree);
        serializedTree.FindProperty("m_MaxThreshold").floatValue = 1f;
        serializedTree.FindProperty("m_MinThreshold").floatValue = 0f;
        serializedTree.ApplyModifiedPropertiesWithoutUndo();

        var stateMachine = controller.layers[0].stateMachine;
        var state = stateMachine.AddState("Locomotion");
        state.motion = blendTree;
        stateMachine.defaultState = state;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
    }

    static void WireAnimator(GameObject player, RuntimeAnimatorController controller, Avatar avatar, out Animator animator)
    {
        foreach (var extraAnimator in player.GetComponentsInChildren<Animator>(true))
        {
            Object.DestroyImmediate(extraAnimator);
        }

        animator = player.GetComponent<Animator>();
        if (animator == null)
        {
            animator = player.AddComponent<Animator>();
        }

        animator.runtimeAnimatorController = controller;
        animator.avatar = avatar;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.updateMode = AnimatorUpdateMode.Normal;
    }

    static float GetLowestFootBoneY(GameObject player)
    {
        var minY = float.PositiveInfinity;

        foreach (var bone in player.GetComponentsInChildren<Transform>(true))
        {
            if (!IsLegBone(bone.name))
            {
                continue;
            }

            minY = Mathf.Min(minY, bone.position.y);
        }

        return minY;
    }

    static bool IsLegBone(string boneName)
    {
        return boneName.Contains("DEF-foot")
            || boneName.Contains("DEF-toe")
            || boneName.Contains("DEF-shin");
    }

    static void AlignPlayerModelFeet(GameObject player)
    {
        const float feetPadding = 0.03f;
        const float maxEditorLift = 0.45f;

        player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        var armature = player.transform.Find("root_armature_student");
        if (armature != null)
        {
            armature.localPosition = Vector3.zero;
        }

        var animator = player.GetComponent<Animator>();
        if (animator != null)
        {
            animator.Update(0f);
        }

        foreach (var skinnedMesh in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            skinnedMesh.updateWhenOffscreen = true;
        }

        var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/ChibiIdle.anim");
        var walkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/ChibiWalk.anim");

        var minWorldY = SampleLowestMeshY(player, idleClip, walkClip);
        var minFootY = GetLowestFootBoneY(player);
        minWorldY = Mathf.Min(minWorldY, minFootY);

        if (float.IsPositiveInfinity(minWorldY))
        {
            return;
        }

        var feetBelowFloor = minWorldY - player.transform.position.y;
        if (feetBelowFloor < -feetPadding && armature != null)
        {
            var lift = Mathf.Min(-feetBelowFloor + feetPadding, maxEditorLift);
            armature.localPosition += new Vector3(0f, lift, 0f);
        }

        var renderers = player.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return;
        }

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        var controller = player.GetComponent<CharacterController>();
        if (controller == null)
        {
            return;
        }

        var localBottom = bounds.min.y - player.transform.position.y + feetPadding;
        var localTop = bounds.max.y - player.transform.position.y;
        var height = Mathf.Clamp(localTop - localBottom, 1f, 2f);
        var centerY = localBottom + height * 0.5f;
        var radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.35f, 0.25f, 0.45f);

        controller.height = height;
        controller.center = new Vector3(0f, centerY, 0f);
        controller.radius = radius;
    }

    static float SampleLowestMeshY(GameObject player, AnimationClip idleClip, AnimationClip walkClip)
    {
        var minY = GetRendererBoundsMinY(player);

        if (idleClip != null)
        {
            minY = Mathf.Min(minY, SampleClipLowestY(player, idleClip));
        }

        if (walkClip != null)
        {
            minY = Mathf.Min(minY, SampleClipLowestY(player, walkClip));
        }

        return minY;
    }

    static float GetRendererBoundsMinY(GameObject player)
    {
        var minY = float.PositiveInfinity;
        foreach (var renderer in player.GetComponentsInChildren<Renderer>(true))
        {
            minY = Mathf.Min(minY, renderer.bounds.min.y);
        }

        return minY;
    }

    static float SampleClipLowestY(GameObject player, AnimationClip clip)
    {
        if (clip == null || clip.length <= 0f)
        {
            return float.PositiveInfinity;
        }

        var minY = float.PositiveInfinity;
        AnimationMode.StartAnimationMode();

        try
        {
            var steps = Mathf.Max(4, Mathf.CeilToInt(clip.length * 8f));
            for (var i = 0; i <= steps; i++)
            {
                var time = clip.length * i / steps;
                AnimationMode.SampleAnimationClip(player, clip, time);
                minY = Mathf.Min(minY, GetRendererBoundsMinY(player));
            }
        }
        finally
        {
            AnimationMode.StopAnimationMode();
        }

        return minY;
    }

    static void EnsureVisualGrounding(GameObject player)
    {
        var grounding = player.GetComponent<PlayerVisualGrounding>();
        if (grounding == null)
        {
            grounding = player.AddComponent<PlayerVisualGrounding>();
        }

        var armature = player.transform.Find("root_armature_student");
        var serializedGrounding = new SerializedObject(grounding);
        serializedGrounding.FindProperty("visualRoot").objectReferenceValue = armature;
        serializedGrounding.ApplyModifiedPropertiesWithoutUndo();
        grounding.ResolveVisualRoot();
    }

    static bool RebuildAndWirePlayer(RuntimeAnimatorController controller, Avatar avatar, out string message)
    {
        var fbxSource = AssetDatabase.LoadAssetAtPath<GameObject>(StudentFbxPath);
        if (fbxSource == null)
        {
            message = "Missing " + StudentFbxPath;
            return false;
        }

        var player = Object.Instantiate(fbxSource);
        player.name = "Player";
        player.tag = "Player";

        WireAnimator(player, controller, avatar, out var animator);

        RelinkMaterialsFromGlb(player);

        var characterController = player.GetComponent<CharacterController>();
        if (characterController == null)
        {
            characterController = player.AddComponent<CharacterController>();
        }

        characterController.height = 1.2f;
        characterController.radius = 0.3f;
        characterController.center = new Vector3(0f, 0.6f, 0f);

        AlignPlayerModelFeet(player);

        EnsureVisualGrounding(player);

        if (player.GetComponent<ThirdPersonMover>() == null)
        {
            player.AddComponent<ThirdPersonMover>();
        }

        var playerAnimator = player.GetComponent<PlayerAnimator>();
        if (playerAnimator == null)
        {
            playerAnimator = player.AddComponent<PlayerAnimator>();
        }

        var serializedAnimator = new SerializedObject(playerAnimator);
        serializedAnimator.FindProperty("animator").objectReferenceValue = animator;
        serializedAnimator.FindProperty("controller").objectReferenceValue = controller;
        serializedAnimator.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory("Assets/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
        Object.DestroyImmediate(player);

        VerifyAndFixSavedPrefab(controller, avatar);

        message = "Player rebuilt from student.fbx (matching rig) with GLB materials.";
        return true;
    }

    static void RelinkMaterialsFromGlb(GameObject target)
    {
        var reference = AssetDatabase.LoadAssetAtPath<GameObject>(StudentGlbPath);
        if (reference == null)
        {
            Debug.LogWarning("ChibiAnimationSetup: Missing " + StudentGlbPath);
            return;
        }

        var referenceInstance = Object.Instantiate(reference);
        try
        {
            var referenceByName = new Dictionary<string, Renderer>();
            foreach (var renderer in referenceInstance.GetComponentsInChildren<Renderer>(true))
            {
                referenceByName[renderer.gameObject.name] = renderer;
            }

            var matched = 0;
            foreach (var renderer in target.GetComponentsInChildren<Renderer>(true))
            {
                if (!referenceByName.TryGetValue(renderer.gameObject.name, out var referenceRenderer))
                {
                    continue;
                }

                renderer.sharedMaterials = referenceRenderer.sharedMaterials;
                matched++;
            }

            Debug.Log($"ChibiAnimationSetup: Relinked materials on {matched} renderers from GLB.");
        }
        finally
        {
            Object.DestroyImmediate(referenceInstance);
        }
    }

    public static void FixPlayerPrefabMaterials()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Fix Player Materials",
                "Stop Play mode first, then run this tool again.",
                "OK");
            return;
        }

        if (!File.Exists(PlayerPrefabPath))
        {
            EditorUtility.DisplayDialog("Fix Player Materials", "Player prefab not found. Run Setup Chibi Animations first.", "OK");
            return;
        }

        var prefabRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            RelinkMaterialsFromGlb(prefabRoot);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        AssetDatabase.SaveAssets();

        if (SceneManager.GetActiveScene().path == ScenePath)
        {
            RefreshScenePlayer();
        }

        Debug.Log("Player materials relinked from studentpr.glb.");
    }

    static void VerifyAndFixSavedPrefab(RuntimeAnimatorController controller, Avatar avatar)
    {
        var prefabRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            WireAnimator(prefabRoot, controller, avatar, out var animator);

            RelinkMaterialsFromGlb(prefabRoot);

            AlignPlayerModelFeet(prefabRoot);

            EnsureVisualGrounding(prefabRoot);

            var playerAnimator = prefabRoot.GetComponent<PlayerAnimator>();
            if (playerAnimator != null)
            {
                var serializedAnimator = new SerializedObject(playerAnimator);
                serializedAnimator.FindProperty("animator").objectReferenceValue = animator;
                serializedAnimator.FindProperty("controller").objectReferenceValue = controller;
                serializedAnimator.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    static void AddScenePlayer(Vector3 spawnPosition)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("ChibiAnimationSetup: Player prefab missing, scene not updated.");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        var player = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (player == null)
        {
            Debug.LogWarning("ChibiAnimationSetup: Could not instantiate Player prefab in scene.");
            return;
        }

        player.transform.position = spawnPosition;
        WireSceneReferences(player);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ChibiAnimationSetup: Scene player, camera, and joystick re-wired.");
    }

    static void WireSceneReferences(GameObject player)
    {
        var mover = player.GetComponent<ThirdPersonMover>();
        var mainCamera = Camera.main;

        if (mover != null && mainCamera != null)
        {
            var moverSettings = new SerializedObject(mover);
            moverSettings.FindProperty("cameraTransform").objectReferenceValue = mainCamera.transform;
            moverSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        var cameraFollow = FindPrimaryCameraFollow();
        if (cameraFollow != null)
        {
            cameraFollow.SetTarget(player.transform);

            var cameraSettings = new SerializedObject(cameraFollow);
            cameraSettings.FindProperty("target").objectReferenceValue = player.transform;
            cameraSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        WireCameraSwipeInputs(cameraFollow);

        WireAllJoysticks(mover);
    }

    static void WireAllJoysticks(ThirdPersonMover mover)
    {
        if (mover == null)
        {
            return;
        }

        foreach (var joystick in Object.FindObjectsByType<VirtualJoystick>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            joystick.SetMover(mover);

            var joystickSettings = new SerializedObject(joystick);
            joystickSettings.FindProperty("mover").objectReferenceValue = mover;
            joystickSettings.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static ThirdPersonCameraFollow FindPrimaryCameraFollow()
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
        return mainCamera != null ? mainCamera.GetComponent<ThirdPersonCameraFollow>() : null;
    }

    static void WireCameraSwipeInputs(ThirdPersonCameraFollow cameraFollow)
    {
        if (cameraFollow == null)
        {
            return;
        }

        foreach (var cameraSwipe in Object.FindObjectsByType<CameraSwipeInput>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            cameraSwipe.SetCameraFollow(cameraFollow);

            var swipeSettings = new SerializedObject(cameraSwipe);
            swipeSettings.FindProperty("cameraFollow").objectReferenceValue = cameraFollow;
            swipeSettings.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    public static void RefreshScenePlayer()
    {
        if (!File.Exists(ScenePath))
        {
            return;
        }

        EnsureSceneOpen();
        var spawnPosition = RemoveAllPlayerObjectsFromScene();
        AddScenePlayer(spawnPosition);
    }
}
