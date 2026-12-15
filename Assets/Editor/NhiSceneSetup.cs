#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu "Window > Nhi Tools > Dat san vao scene": dat san vao Hierarchy nhung object truoc day
/// chi duoc code tao ra luc bam Play, de nhin thay / chinh duoc o che do Edit:
///   - Nhi_GameManager, EventSystem
///   - Nhi_Sfx (3 AudioSource: hieu ung, buoc chan, nhac thang/thua)
///   - Con cao mau "Nhi_Fox (mau)" (dang tat) trong EnemySystem_Nhi: spawner nhan ban tu con nay
///   - Kiem cua Player "SM_Wep_Wooden_01_Equipped" (an cho toi khi tan cong), vat lieu URP Lit
///   - Den do "RedStoneGlow" trong da Do va tia do "RedStone_To_Door_Beam" (tat cho toi khi dung)
/// Chay lai khong tao trung. Co the Ctrl+Z. Nho Ctrl+S de luu scene.
/// Hieu ung mau, thanh mau quai, marker minimap van tao luc choi vi chung sinh / mat theo tung lan.
/// </summary>
public static class NhiSceneSetup
{
    private const string WeaponPath = "Assets/PolygonPirates/Prefabs/Weapons/SM_Wep_Wooden_01.prefab";
    private const string FoxTemplateName = "Nhi_Fox (mau)";
    private const string BeamMaterialPath = "Assets/Resources/Nhi_FX/Nhi_RedBeam.mat";

    [MenuItem("Window/Nhi Tools/Dat san vao scene")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("NhiSceneSetup: hay thoat Play mode truoc.");
            return;
        }

        Undo.SetCurrentGroupName("Dat san vao scene");
        int group = Undo.GetCurrentGroup();
        var log = new System.Text.StringBuilder("NhiSceneSetup:\n");

        // ---- Nhi_GameManager
        if (!Object.FindFirstObjectByType<Nhi_GameManager>(FindObjectsInactive.Include))
        {
            GameObject go = Create("Nhi_GameManager");
            go.AddComponent<Nhi_GameManager>();
            log.AppendLine("  + Nhi_GameManager");
        }

        // ---- EventSystem
        if (!Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include))
        {
            GameObject go = Create("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
            log.AppendLine("  + EventSystem");
        }

        // ---- Nhi_Sfx
        if (!Object.FindFirstObjectByType<Nhi_Sfx>(FindObjectsInactive.Include))
        {
            GameObject go = Create("Nhi_Sfx");
            go.AddComponent<Nhi_Sfx>();
            for (int i = 0; i < 3; i++)
            {
                AudioSource source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.ignoreListenerPause = true;
            }
            log.AppendLine("  + Nhi_Sfx (AudioSource: hieu ung / buoc chan / nhac thang-thua)");
        }

        // ---- Cao mau cho spawner
        Nhi_EnemySpawner spawner = Object.FindFirstObjectByType<Nhi_EnemySpawner>(FindObjectsInactive.Include);
        GameObject foxPrefab = Resources.Load<GameObject>(Nhi_EnemySpawner.FoxResourcePath);
        if (spawner && foxPrefab)
        {
            Transform template = spawner.transform.Find(FoxTemplateName);
            if (!template)
            {
                GameObject fox = (GameObject)PrefabUtility.InstantiatePrefab(foxPrefab, spawner.transform);
                Undo.RegisterCreatedObjectUndo(fox, "Dat san vao scene");
                fox.name = FoxTemplateName;
                fox.transform.localPosition = Vector3.zero;
                fox.SetActive(false);
                template = fox.transform;
                log.AppendLine($"  + {spawner.name}/{FoxTemplateName} (dang tat, spawner nhan ban tu day)");
            }

            SerializedObject so = new(spawner);
            so.FindProperty("foxPrefab").objectReferenceValue = template.gameObject;
            so.ApplyModifiedProperties();
        }
        else
        {
            log.AppendLine("  ! Khong thay Nhi_EnemySpawner hoac prefab Nhi_Fox (chay \"Window > Nhi Tools > Tao cao Nhi_fox\" truoc)");
        }

        // ---- Kiem cua Player
        Nhi_PlayerCombat combat = Object.FindFirstObjectByType<Nhi_PlayerCombat>(FindObjectsInactive.Include);
        Nhi_PlayerController controller = Object.FindFirstObjectByType<Nhi_PlayerController>(FindObjectsInactive.Include);
        Transform player = controller ? controller.transform : combat ? combat.transform : null;
        GameObject weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPath);
        if (player && weaponPrefab && !player.Find(Nhi_PlayerCombat.EquippedWeaponName))
        {
            GameObject weapon = (GameObject)PrefabUtility.InstantiatePrefab(weaponPrefab, player);
            Undo.RegisterCreatedObjectUndo(weapon, "Dat san vao scene");
            weapon.name = Nhi_PlayerCombat.EquippedWeaponName;
            Vector3 parentScale = player.lossyScale;
            Vector3 prefabScale = weaponPrefab.transform.localScale;
            weapon.transform.localScale = new Vector3(
                prefabScale.x / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                prefabScale.y / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
                prefabScale.z / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
            weapon.transform.localPosition = new Vector3(0.35f, 1f, 0.2f);
            weapon.SetActive(false);
            log.AppendLine($"  + {player.name}/{weapon.name} (an, hien khi tan cong)");
        }

        // ---- Vat lieu kiem: ban goc dung shader Standard (hien hong trong URP) -> doi sang URP Lit
        Transform equipped = player ? player.Find(Nhi_PlayerCombat.EquippedWeaponName) : null;
        if (equipped)
        {
            int fixedCount = ApplyUrpMaterials(equipped.gameObject);
            if (fixedCount > 0)
                log.AppendLine($"  * {equipped.name}: ap lai {fixedCount} vat lieu URP");
        }

        // ---- Den + tia do cua da Do
        GameObject red = FindInScene("Red");
        if (red)
        {
            Light glow = red.GetComponentInChildren<Light>(true);
            if (!glow)
            {
                GameObject light = new(Nhi_MagicStoneMission.RedGlowName);
                Undo.RegisterCreatedObjectUndo(light, "Dat san vao scene");
                light.transform.SetParent(red.transform, false);
                light.transform.localPosition = Vector3.up * 0.8f;
                glow = light.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = Color.red;
                glow.intensity = 5f;
                glow.range = 6f;
                glow.enabled = false;
                log.AppendLine($"  + Red/{light.name} (tat cho toi buoc da Do)");
            }

            if (!FindInScene(Nhi_MagicStoneMission.RedBeamName))
            {
                GameObject beamGo = Create(Nhi_MagicStoneMission.RedBeamName);
                LineRenderer beam = beamGo.AddComponent<LineRenderer>();
                beam.positionCount = 2;
                beam.widthMultiplier = 0.08f;
                beam.numCapVertices = 4;
                beam.sharedMaterial = BeamMaterial();
                beam.startColor = Color.red;
                beam.endColor = new Color(1f, 0.35f, 0.05f, 0.9f);
                Vector3 start = red.transform.position + Vector3.up * 1.2f;
                GameObject door = FindInScene("Wooden Door (Animated)");
                beam.SetPosition(0, start);
                beam.SetPosition(1, door ? door.transform.position + Vector3.up * 1.2f : start);
                beam.enabled = false;
                log.AppendLine($"  + {beamGo.name} (tat cho toi khi nhat chia khoa)");
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log(log.Append("Nhan Ctrl+S de luu scene.").ToString());
    }

    private static GameObject Create(string name)
    {
        GameObject go = new(name);
        Undo.RegisterCreatedObjectUndo(go, "Dat san vao scene");
        return go;
    }

    /// <summary>Tim ca object dang tat trong scene.</summary>
    private static GameObject FindInScene(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == name)
                return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t.gameObject;
        }
        return null;
    }

    /// <summary>
    /// Doi moi vat lieu shader Standard / loi tren object sang ban URP Lit (luu thanh asset
    /// "&lt;ten&gt;_URP.mat" canh vat lieu goc, giu texture + mau). Tra ve so vat lieu da doi.
    /// </summary>
    private static int ApplyUrpMaterials(GameObject target)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (!lit)
            return 0;

        int count = 0;
        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material source = materials[i];
                if (source && source.shader && source.shader.name.StartsWith("Universal Render Pipeline"))
                    continue;

                materials[i] = UrpCopy(source, lit);
                changed = true;
                count++;
            }

            if (changed)
            {
                Undo.RecordObject(renderer, "Ap vat lieu kiem");
                renderer.sharedMaterials = materials;
            }
        }
        return count;
    }

    private static Material UrpCopy(Material source, Shader lit)
    {
        string sourcePath = source ? AssetDatabase.GetAssetPath(source) : "";
        string folder = string.IsNullOrEmpty(sourcePath) ? "Assets/Perfabs_Nhi" : System.IO.Path.GetDirectoryName(sourcePath).Replace('\\', '/');
        string name = (source ? source.name : "Weapon") + "_URP";
        string path = $"{folder}/{name}.mat";

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(lit) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }

        Texture texture = source && source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
        Color color = source && source.HasProperty("_Color") ? source.GetColor("_Color") : new Color(0.45f, 0.3f, 0.18f);
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.25f);
        material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static Material BeamMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(BeamMaterialPath);
        if (material)
            return material;
        material = new Material(Shader.Find("Sprites/Default")) { name = "Nhi_RedBeam" };
        AssetDatabase.CreateAsset(material, BeamMaterialPath);
        return material;
    }
}
#endif
