#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Menu "Window > Nhi Tools > Tao cao Nhi_fox": dung con cao tu Assets/Nhi_enemy/Nhi_fox.fbx
/// (chuyen tu Nhi_fox.glb bang Blender):
///   - Import Generic, clip idle / walk lap lai, clip hit (trung don, nga xuong) chay 1 lan.
///   - Animator Controller Nhi_Fox.controller: Idle <-> Walk (Speed), Die (trigger) -> nga xuong.
///   - Prefab Resources/Nhi_enemy/Nhi_Fox.prefab (Nhi_EnemySpawner tu nap).
/// </summary>
public static class NhiFoxSetup
{
    private const string ModelPath = "Assets/Nhi_enemy/Nhi_fox.fbx";
    private const string ControllerPath = "Assets/Nhi_enemy/Nhi_Fox.controller";
    private const string PrefabFolder = "Assets/Resources/Nhi_enemy";
    public const string PrefabPath = PrefabFolder + "/Nhi_Fox.prefab";

    [Tooltip("Xoay model quanh truc Y de mom cao huong ve +Z (huong di chuyen).")]
    public static float ModelYaw = 0f;

    [MenuItem("Window/Nhi Tools/Tao cao Nhi_fox")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("NhiFoxSetup: hay thoat Play mode truoc.");
            return;
        }

        if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter importer)
        {
            Debug.LogError($"NhiFoxSetup: khong tim thay {ModelPath}");
            return;
        }

        ConfigureImporter(importer);
        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToArray();
        Debug.Log("NhiFoxSetup: clip = " + string.Join(", ", clips.Select(c => $"{c.name} ({c.length:F2}s, loop={c.isLooping})")));

        AnimationClip idle = Find(clips, "idle");
        AnimationClip walk = Find(clips, "walk");
        AnimationClip hit = Find(clips, "hit");
        AnimatorController controller = BuildController(idle, walk, hit);
        BuildPrefab(controller);
    }

    private static AnimationClip Find(AnimationClip[] clips, string key) =>
        clips.FirstOrDefault(c => c.name.Equals(key, System.StringComparison.OrdinalIgnoreCase)) ??
        clips.FirstOrDefault(c => c.name.EndsWith("|" + key, System.StringComparison.OrdinalIgnoreCase)) ??
        clips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains(key) && !c.name.ToLowerInvariant().Contains("left"));

    private static void ConfigureImporter(ModelImporter importer)
    {
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();

        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            string name = clip.name.ToLowerInvariant();
            if (name.Contains("|"))
                clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
            clip.loopTime = !name.EndsWith("hit");
            clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
            clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip hit)
    {
        if (File.Exists(ControllerPath))
            AssetDatabase.DeleteAsset(ControllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idle;
        AnimatorState walkState = sm.AddState("Walk");
        walkState.motion = walk;
        AnimatorState dieState = sm.AddState("Die");
        dieState.motion = hit;
        sm.defaultState = idleState;

        AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.duration = 0.15f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.2f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        // Bi ha: nga xuong va nam yen (khong quay lai Idle).
        AnimatorStateTransition die = sm.AddAnyStateTransition(dieState);
        die.hasExitTime = false;
        die.duration = 0.1f;
        die.canTransitionToSelf = false;
        die.AddCondition(AnimatorConditionMode.If, 0f, "Die");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static void BuildPrefab(AnimatorController controller)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Directory.CreateDirectory(PrefabFolder);

        GameObject root = new("Nhi_Fox");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
        instance.name = "Model";
        instance.transform.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);

        Animator animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.Refresh();
        Debug.Log($"NhiFoxSetup: da tao {PrefabPath} va {ControllerPath}");
    }
}
#endif
