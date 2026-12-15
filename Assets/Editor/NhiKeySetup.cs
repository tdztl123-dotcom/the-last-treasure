#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu "Window > Nhi Tools > Them chia khoa":
///   1. Import "Nhi_animation/Picking Up.fbx" dang Humanoid (khong loop, khong root motion).
///   2. Them trigger "PickKey" + state "pickKey" (Any State -> pickKey -> Idel) vao Nhi_PlayerAnimator.
///   3. Tao prefab Perfabs_Nhi/Key_Nhi tu key/source/key.fbx (xoay, nhap nho, den vang).
///   4. Dat Key_Nhi vao scene canh da Do (Red) va gan vao Nhi_MagicStoneMission.
/// Chay lai bao nhieu lan cung duoc; Key_Nhi da co trong scene giu nguyen vi tri.
/// </summary>
public static class NhiKeySetup
{
    private const string PickAnimPath = "Assets/Nhi_animation/Picking Up.fbx";
    private const string ControllerPath = "Assets/Nhi_chuyendong/Nhi_PlayerAnimator.controller";
    private const string KeyModelPath = "Assets/key/source/key.fbx";
    private const string KeyPrefabPath = "Assets/Perfabs_Nhi/Key_Nhi.prefab";
    private const string KeyObjectName = "Key_Nhi";
    private const string PickKeyParam = "PickKey";
    private const string PickKeyState = "pickKey";

    private const string PickTake = "mixamo.com";
    private const string PickClipName = "PickingUp";
    private const float PickLastFrame = 165f;   // dung day xong
    private const float PickGrabFrame = 75f;    // tay cham chia khoa
    private const float PickSpeed = 1.5f;       // phat nhanh hon cho gon

    private const float KeySize = 0.5f;     // canh dai nhat cua chia khoa (m)
    private const float FloatHeight = 0.8f;  // do cao lo lung so voi mat dat (m)

    [MenuItem("Window/Nhi Tools/Them chia khoa")]
    public static void Run()
    {
        AnimationClip clip = SetupPickAnimation();
        if (!clip)
            return;

        SetupAnimator(clip);
        GameObject prefab = BuildKeyPrefab();
        if (!prefab)
            return;

        // Thoi gian dung yen / luc chia khoa bien mat khop voi animation.
        float fps = clip.frameRate > 0f ? clip.frameRate : 30f;
        float duration = clip.length / PickSpeed;
        float grab = PickGrabFrame / fps / PickSpeed;
        PlaceInScene(prefab, duration, grab);
        Debug.Log($"Nhi: da them chia khoa. Animation '{clip.name}' dai {clip.length:0.00}s, trigger '{PickKeyParam}'.");
    }

    // ------------------------------------------------------------ animation

    private static AnimationClip SetupPickAnimation()
    {
        if (AssetImporter.GetAtPath(PickAnimPath) is not ModelImporter importer)
        {
            Debug.LogError($"Khong tim thay {PickAnimPath}");
            return null;
        }

        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            changed = true;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            if (changed)
            {
                // Phai import Humanoid mot lan de co danh sach clip mac dinh.
                importer.SaveAndReimport();
                changed = false;
            }
            clips = importer.defaultClipAnimations;
        }

        // File nay chua nhieu take (Idel, Jumping, pick, Walk, mixamo.com);
        // dong tac "Picking Up" la take mixamo.com. Chi sua take do.
        foreach (ModelImporterClipAnimation c in clips)
        {
            if (c.takeName != PickTake)
                continue;

            // Cat bo doan dung yen phia sau (frame 165 -> het).
            c.name = PickClipName;
            c.firstFrame = 0f;
            c.lastFrame = PickLastFrame;
            // Nhat tai cho: khong loop, xoay / do cao / vi tri goc gan vao pose.
            c.loopTime = false;
            c.lockRootRotation = true;
            c.keepOriginalOrientation = true;
            c.lockRootHeightY = true;
            c.keepOriginalPositionY = true;
            c.lockRootPositionXZ = true;
            c.keepOriginalPositionXZ = true;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();

        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(PickAnimPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(a => a.name == PickClipName);
        if (!clip)
            Debug.LogError($"{PickAnimPath} khong co AnimationClip.");
        else if (!clip.isHumanMotion)
            Debug.LogWarning($"{PickAnimPath}: clip chua phai Humanoid, avatar co the chua map duoc xuong.");
        return clip;
    }

    private static void SetupAnimator(AnimationClip clip)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (!controller)
        {
            Debug.LogError($"Khong tim thay {ControllerPath}");
            return;
        }

        if (controller.parameters.All(p => p.name != PickKeyParam))
            controller.AddParameter(PickKeyParam, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Idel") ??
                             machine.defaultState;

        AnimatorState pick = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == PickKeyState);
        if (pick == null)
            pick = machine.AddState(PickKeyState, new Vector3(280f, 420f, 0f));
        pick.motion = clip;
        pick.speed = PickSpeed;
        pick.writeDefaultValues = true;

        // Any State -> pickKey khi co trigger PickKey.
        foreach (AnimatorStateTransition old in machine.anyStateTransitions.Where(t => t.destinationState == pick).ToArray())
            machine.RemoveAnyStateTransition(old);
        AnimatorStateTransition enter = machine.AddAnyStateTransition(pick);
        enter.AddCondition(AnimatorConditionMode.If, 0f, PickKeyParam);
        enter.hasExitTime = false;
        enter.hasFixedDuration = true;
        enter.duration = 0.1f;
        enter.canTransitionToSelf = false;

        // pickKey -> Idel khi animation gan xong.
        foreach (AnimatorStateTransition old in pick.transitions.ToArray())
            pick.RemoveTransition(old);
        if (idle != null)
        {
            AnimatorStateTransition exit = pick.AddTransition(idle);
            exit.hasExitTime = true;
            exit.exitTime = 0.92f;
            exit.hasFixedDuration = true;
            exit.duration = 0.2f;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------ prefab

    private static GameObject BuildKeyPrefab()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(KeyModelPath);
        if (!model)
        {
            Debug.LogError($"Khong tim thay {KeyModelPath}");
            return null;
        }

        var root = new GameObject(KeyObjectName);
        try
        {
            var item = root.AddComponent<Nhi_KeyItem>();

            // Pivot cua chia khoa xoay / nhap nho, nam o do cao FloatHeight.
            var pivot = new GameObject("Model").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = Vector3.up * FloatHeight;

            var mesh = (GameObject)PrefabUtility.InstantiatePrefab(model);
            mesh.transform.SetParent(pivot, false);
            foreach (Collider c in mesh.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            // Thu nho ve KeySize va dua tam hinh ve dung pivot.
            Renderer[] renderers = mesh.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer r in renderers)
                    bounds.Encapsulate(r.bounds);
                float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (longest > 0.0001f)
                    mesh.transform.localScale *= KeySize / longest;

                bounds = renderers[0].bounds;
                foreach (Renderer r in renderers)
                    bounds.Encapsulate(r.bounds);
                mesh.transform.position -= bounds.center - pivot.position;

                Material gold = GoldMaterial();
                foreach (Renderer r in renderers)
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    if (gold)
                        r.sharedMaterials = Enumerable.Repeat(gold, r.sharedMaterials.Length).ToArray();
                }
            }

            // Den vang nhap nhay de de thay tu xa.
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(pivot, false);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.8f, 0.3f);
            glow.intensity = 3f;
            glow.range = 3.5f;
            glow.shadows = LightShadows.None;

            var so = new SerializedObject(item);
            so.FindProperty("model").objectReferenceValue = pivot;
            so.FindProperty("glow").objectReferenceValue = glow;
            so.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(root, KeyPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Chat lieu vang kim, hoi phat sang (model goc chi co mau xam).</summary>
    private static Material GoldMaterial()
    {
        const string path = "Assets/Perfabs_Nhi/Key_Nhi_Gold.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (!shader)
                return null;
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        var gold = new Color(1f, 0.76f, 0.24f);
        material.SetColor("_BaseColor", gold);
        material.SetColor("_Color", gold);
        material.SetFloat("_Metallic", 0.85f);
        material.SetFloat("_Smoothness", 0.65f);
        material.SetFloat("_Glossiness", 0.65f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", new Color(0.55f, 0.38f, 0.08f));
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        return material;
    }

    // ------------------------------------------------------------ scene

    private static void PlaceInScene(GameObject prefab, float pickDuration, float grabTime)
    {
        var scene = EditorSceneManager.GetActiveScene();
        Transform[] all = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
        Transform Find(string n) => all.FirstOrDefault(t => t.name == n);

        Transform existing = Find(KeyObjectName);
        Vector3 position;
        Quaternion rotation = Quaternion.identity;
        Transform parent = null;
        if (existing)
        {
            // Giu vi tri ban da dat, chi thay noi dung bang prefab moi.
            position = existing.position;
            rotation = existing.rotation;
            parent = existing.parent;
            Undo.DestroyObjectImmediate(existing.gameObject);
        }
        else
        {
            Transform red = Find("Red");
            Transform door = Find("Wooden Door (Animated)");
            Vector3 origin = red ? red.position : door ? door.position : Vector3.zero;
            // Lech 2.5m khoi da Do, ve phia cua go (de theo tia dan duong).
            Vector3 toward = door && red ? Vector3.ProjectOnPlane(door.position - red.position, Vector3.up) : Vector3.forward;
            position = origin + (toward.sqrMagnitude > 0.01f ? toward.normalized : Vector3.forward) * 2.5f;
            Terrain terrain = Terrain.activeTerrain;
            if (terrain)
                position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
        }

        var key = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        Undo.RegisterCreatedObjectUndo(key, "Them chia khoa");
        key.transform.SetParent(parent, false);
        key.transform.SetPositionAndRotation(position, rotation);

        Nhi_MagicStoneMission mission = all
            .Select(t => t ? t.GetComponent<Nhi_MagicStoneMission>() : null)
            .FirstOrDefault(m => m && m.gameObject.name == "MagicStone_Nhi");
        if (mission)
        {
            var so = new SerializedObject(mission);
            so.FindProperty("keyItem").objectReferenceValue = key;
            so.FindProperty("keyPickDuration").floatValue = pickDuration;
            so.FindProperty("keyHideDelay").floatValue = grabTime;
            so.ApplyModifiedProperties();
        }

        Selection.activeGameObject = key;
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
#endif
