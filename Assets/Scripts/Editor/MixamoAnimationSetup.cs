using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class MixamoAnimationSetup
{
    const string MixamoFolder = "Assets/Animations/Mixamo";
    const string ControllerPath = "Assets/Animations/PlayerAnimator.controller";
    const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    const string StudentFbxPath = "Assets/Characters/Student/student.fbx";

    [MenuItem("Tools/School Explorer/Setup Mixamo Animator")]
    public static void SetupFromMenu()
    {
        if (!TrySetupAnimator(out var message))
        {
            EditorUtility.DisplayDialog("Mixamo Animator Setup", message, "OK");
            return;
        }

        EditorUtility.DisplayDialog("Mixamo Animator Setup", message, "OK");
    }

    public static void SetupBatch()
    {
        TrySetupAnimator(out _);
        EditorApplication.Exit(0);
    }

    public static bool TrySetupAnimator(out string message)
    {
        Directory.CreateDirectory(MixamoFolder);

        var idleClip = FindClip(new[] { "idle", "breathing" });
        var walkClip = FindClip(new[] { "walk", "walking", "run" });

        if (idleClip == null || walkClip == null)
        {
            message =
                "Missing animation clips.\n\n" +
                "1. Upload Assets/Characters/Student/student.fbx to mixamo.com\n" +
                "2. Auto-Rig the character\n" +
                "3. Download Idle + Walking (FBX for Unity, Without Skin)\n" +
                "4. Put FBX files in Assets/Animations/Mixamo/\n" +
                "5. Run this menu again.\n\n" +
                $"Found: Idle={(idleClip != null)}, Walk={(walkClip != null)}";
            return false;
        }

        var avatar = FindHumanoidAvatar();
        if (avatar == null)
        {
            message =
                "Animations found but no Humanoid Avatar.\n\n" +
                "Import your Mixamo character FBX (With Skin) and set:\n" +
                "Rig > Animation Type = Humanoid\n" +
                "Or upload student.fbx to Mixamo and import the rigged result.\n" +
                "Then run this again.";
            return false;
        }

        ConfigureClipImport(idleClip, avatar);
        ConfigureClipImport(walkClip, avatar);

        idleClip = FindClip(new[] { "idle", "breathing" });
        walkClip = FindClip(new[] { "walk", "walking", "run" });

        var controller = BuildController(idleClip, walkClip);

        if (!WirePlayerPrefab(controller, avatar, out message))
        {
            return false;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        message = "Animator ready.\n\nIdle: " + idleClip.name + "\nWalk: " + walkClip.name;
        return true;
    }

    static AnimationClip FindClip(string[] keywords)
    {
        var guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { MixamoFolder });
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                continue;
            }

            var name = clip.name.ToLowerInvariant();
            if (keywords.Any(keyword => name.Contains(keyword)))
            {
                return clip;
            }
        }

        var fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { MixamoFolder });
        foreach (var guid in fbxGuids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (!keywords.Any(keyword => fileName.Contains(keyword)))
            {
                continue;
            }

            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
        }

        return null;
    }

    static void ConfigureClipImport(AnimationClip clip, Avatar avatar)
    {
        var path = AssetDatabase.GetAssetPath(clip);
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;
        importer.importAnimation = true;
        importer.SaveAndReimport();
    }

    static Avatar FindHumanoidAvatar()
    {
        var searchPaths = new[] { MixamoFolder, "Assets/Characters/Student" };
        foreach (var folder in searchPaths)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }

                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.SaveAndReimport();
                }

                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Avatar avatar && avatar.isValid && avatar.isHuman)
                    {
                        return avatar;
                    }
                }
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

        var rootStateMachine = controller.layers[0].stateMachine;
        var blendTree = new BlendTree
        {
            name = "Locomotion",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed",
            useAutomaticThresholds = false
        };

        blendTree.AddChild(idleClip, 0f);
        blendTree.AddChild(walkClip, 4f);
        AssetDatabase.AddObjectToAsset(blendTree, controller);

        var locomotionState = rootStateMachine.AddState("Locomotion");
        locomotionState.motion = blendTree;
        rootStateMachine.defaultState = locomotionState;

        return controller;
    }

    static bool WirePlayerPrefab(RuntimeAnimatorController controller, Avatar avatar, out string message)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefab == null)
        {
            message = "Player prefab not found at " + PlayerPrefabPath;
            return false;
        }

        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            var animator = root.GetComponent<Animator>();
            if (animator == null)
            {
                animator = root.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = controller;
            animator.avatar = avatar;
            animator.applyRootMotion = false;

            if (root.GetComponent<PlayerAnimator>() == null)
            {
                root.AddComponent<PlayerAnimator>();
            }

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        message = "Player prefab wired with Animator + PlayerAnimator.";
        return true;
    }
}
