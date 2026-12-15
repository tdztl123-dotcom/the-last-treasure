#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu "Window > Nhi Tools > Ha object lo lung xuong dat":
///  - Cay, bui, da, hoa, co trong "Rung - Ban do" va cac vat nhiem vu (da phep, ruong):
///    neu day cach mat dat ben duoi qua 8 cm thi HA xuong (khong bao gio nang len).
///    Cay / bui / hoa / co moc giua dong suoi (dat ben duoi la long suoi) thi TAT di (khong xoa).
///    Mat dat lay ngay duoi tam vat (vd da ven suoi: ha xuong tan long suoi).
///  - Chia khoa Key_Nhi: nam phang tren dat, tat xoay / nhap nho (van giu den nhap nhay).
/// Loi da buoc qua suoi khong dong vao (do cao da phai giu de nhay). Co the Ctrl+Z.
/// </summary>
public static class NhiGroundSnap
{
    private const float Tolerance = 0.08f;
    private const float Sink = 0.04f;

    [MenuItem("Window/Nhi Tools/Ha object lo lung xuong dat")]
    public static void Snap()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (!terrain || EditorApplication.isPlaying)
            return;

        Undo.SetCurrentGroupName("Ha object lo lung xuong dat");
        int group = Undo.GetCurrentGroup();
        var log = new StringBuilder("NhiGroundSnap:\n");
        int moved = 0;

        float waterY = WaterLevel();
        int hidden = 0;
        foreach (Transform item in Candidates())
        {
            if (!item.gameObject.activeInHierarchy || !Bounds(item, out Bounds b))
                continue;
            // Dat ngay duoi tam vat (cay: duoi goc; da ven suoi: long suoi).
            float ground = terrain.SampleHeight(b.center) + terrain.transform.position.y;
            float gap = b.min.y - ground;
            if (gap <= Tolerance)
                continue;

            // Cay / bui / hoa / co moc giua dong suoi: tat di (khong xoa) thay vi dim duoi nuoc.
            bool inCreek = ground < waterY - 0.05f;
            bool plant = item.parent && item.parent.parent && item.parent.name != "03 Cum da";
            if (inCreek && plant)
            {
                Undo.RecordObject(item.gameObject, "Ha xuong dat");
                item.gameObject.SetActive(false);
                log.AppendLine($"  {Path(item)}: moc giua suoi -> tat");
                hidden++;
                moved++;
                continue;
            }

            Undo.RecordObject(item, "Ha xuong dat");
            item.position += Vector3.down * (gap + Sink);
            log.AppendLine($"  {Path(item)}: ha {gap + Sink:F2} m");
            moved++;
        }

        if (LayKeyOnGround(terrain, log))
            moved++;

        Undo.CollapseUndoOperations(group);
        if (moved > 0)
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log(log.Append($"Da sua {moved} object ({hidden} cay co giua suoi bi tat). Nhan Ctrl+S de luu scene.").ToString());
    }

    /// <summary>Mat nuoc suoi (thap nhat neu co nhieu); khong co suoi = rat thap.</summary>
    private static float WaterLevel()
    {
        float level = float.NegativeInfinity;
        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if (r.name == "Suoi - Mat nuoc")
                level = Mathf.Max(level, r.bounds.max.y);
        return level;
    }

    /// <summary>Tung cay / da / bui (con cua cac nhom trong "Rung - Ban do") + vat nhiem vu.</summary>
    private static IEnumerable<Transform> Candidates()
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            string n = root.name;
            if (n == "Rung - Ban do")
            {
                foreach (Transform groupTransform in root.transform)
                    foreach (Transform item in groupTransform)
                        yield return item;
            }
            else if (n.StartsWith("MagicStone") || n.StartsWith("CollectibleItem") ||
                     n == "Nhi_yellow" || n == "Red")
            {
                yield return root.transform;
            }
        }
    }

    /// <summary>Chia khoa: xoay cho nam phang (canh mong nhat huong len), dat sat dat, tat xoay/nhap nho.</summary>
    private static bool LayKeyOnGround(Terrain terrain, StringBuilder log)
    {
        Nhi_KeyItem key = Object.FindFirstObjectByType<Nhi_KeyItem>(FindObjectsInactive.Include);
        if (!key)
            return false;

        SerializedObject so = new(key);
        Transform pivot = so.FindProperty("model").objectReferenceValue as Transform;
        if (!pivot)
            return false;

        Undo.RecordObject(key, "Chia khoa nam tren dat");
        so.FindProperty("spinSpeed").floatValue = 0f;
        so.FindProperty("bobHeight").floatValue = 0f;
        so.ApplyModifiedProperties();

        Undo.RecordObject(pivot, "Chia khoa nam tren dat");
        if (!Bounds(pivot, out Bounds b))
            return false;

        // Truc mong nhat cua chia khoa -> huong len (nam phang).
        Vector3 size = b.size;
        if (size.x < size.y && size.x <= size.z)
            pivot.rotation = Quaternion.Euler(0f, 0f, 90f) * pivot.rotation;
        else if (size.z < size.y && size.z < size.x)
            pivot.rotation = Quaternion.Euler(90f, 0f, 0f) * pivot.rotation;

        Bounds(pivot, out b);
        float ground = terrain.SampleHeight(b.center) + terrain.transform.position.y;
        pivot.position += Vector3.down * (b.min.y - ground - 0.01f);

        // Den: dat tren chia khoa mot chut de van sang len xung quanh.
        Light glow = pivot.GetComponentInChildren<Light>(true);
        if (glow)
        {
            Undo.RecordObject(glow.transform, "Chia khoa nam tren dat");
            glow.transform.position = new Vector3(b.center.x, ground + 0.4f, b.center.z);
        }

        log.AppendLine($"  {key.name}: nam phang tren dat (truoc cach dat {b.min.y - ground:F2} m), tat xoay / nhap nho");
        return true;
    }

    private static bool Bounds(Transform t, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(false))
        {
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer)
                continue;
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    private static string Path(Transform t) => t.parent ? t.parent.name + "/" + t.name : t.name;
}
#endif
