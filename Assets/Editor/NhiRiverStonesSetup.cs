#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu "Window > Nhi Tools > Da qua suoi (phai nhay)": xep lai cac loi da buoc qua suoi de
/// Player phai NHAY len tung hon da moi qua duoc:
///   - Da duoc nang cao hon bo suoi (khong buoc len duoc, phai nhay).
///   - Moi loi chi giu 2-3 hon da, giua cac hon co khe nuoc (di bo se roi xuong suoi).
/// Cac hon da bi bo chi bi TAT (SetActive false), khong xoa. Co the Undo (Ctrl+Z).
/// Chay lai nhieu lan van cho cung ket qua.
/// </summary>
public static class NhiRiverStonesSetup
{
    private const string RowPrefix = "Loi qua suoi";
    private const string WaterName = "Suoi - Mat nuoc";

    // Mat da cao hon bo suoi bao nhieu (m). Player nhay cao ~0.64 m.
    private const float StoneTopAboveBank = 0.42f;
    // Be rong mat da (collider) de dap chan.
    private const float StoneWidth = 1.0f;
    private const string SlipperyPath = "Assets/Perfabs_Nhi/Da_KhongMaSat.physicMaterial";

    [MenuItem("Window/Nhi Tools/Da qua suoi (phai nhay)")]
    public static void Setup()
    {
        Terrain terrain = Terrain.activeTerrain;
        MeshFilter water = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(f => f.name == WaterName);
        if (!terrain || !water)
        {
            EditorUtility.DisplayDialog("Da qua suoi", "Khong tim thay Terrain hoac mat nuoc \"" + WaterName + "\".", "OK");
            return;
        }

        GameObject probe = new("Nhi_WaterProbe") { hideFlags = HideFlags.HideAndDontSave };
        MeshCollider waterCollider = probe.AddComponent<MeshCollider>();
        waterCollider.sharedMesh = water.sharedMesh;
        probe.transform.SetPositionAndRotation(water.transform.position, water.transform.rotation);
        probe.transform.localScale = water.transform.lossyScale;
        Physics.SyncTransforms();

        List<Transform> rows = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.name.StartsWith(RowPrefix) && t.childCount >= 4)
            .OrderBy(t => t.name.Length).ThenBy(t => t.name).ToList();

        PhysicsMaterial slippery = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(SlipperyPath);
        if (!slippery)
        {
            slippery = new PhysicsMaterial("Da_KhongMaSat")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounciness = 0f,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(slippery, SlipperyPath);
        }

        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Da qua suoi (phai nhay)");
        var report = new System.Text.StringBuilder();

        try
        {
            foreach (Transform row in rows)
            {
                Transform[] stones = row.Cast<Transform>().OrderBy(s => s.name).ToArray();
                Vector3 rowCenter = stones.Aggregate(Vector3.zero, (sum, s) => sum + Center(s)) / stones.Length;
                Vector3 dir = Vector3.ProjectOnPlane(Center(stones[^1]) - Center(stones[0]), Vector3.up).normalized;
                if (dir.sqrMagnitude < 0.5f)
                    dir = Vector3.right;

                if (!MeasureWater(terrain, waterCollider, rowCenter, dir, out float start, out float end, out float bankY))
                {
                    report.AppendLine($"{row.name}: khong thay nuoc, bo qua");
                    continue;
                }

                float width = end - start;
                Vector3 mid = rowCenter + dir * ((start + end) * 0.5f);

                // Suoi rong: 3 hon (2 sat bo + 1 giua). Suoi hep: 2 hon cach nhau.
                float[] offsets;
                int[] keep;
                if (width >= 2.75f)
                {
                    float edge = width * 0.5f - 0.1f;
                    offsets = new[] { -edge, 0f, edge };
                    keep = new[] { 0, 2, 4 };
                }
                else
                {
                    float spread = Mathf.Max(0.65f, width * 0.28f);
                    offsets = new[] { -spread, spread };
                    keep = new[] { 1, 3 };
                }

                float targetTop = bankY + StoneTopAboveBank;
                for (int i = 0; i < stones.Length; i++)
                {
                    int slot = System.Array.IndexOf(keep, i);
                    Undo.RecordObject(stones[i].gameObject, "Da qua suoi");
                    Undo.RecordObject(stones[i], "Da qua suoi");
                    if (slot < 0)
                    {
                        stones[i].gameObject.SetActive(false);
                        continue;
                    }

                    stones[i].gameObject.SetActive(true);
                    // Khong ma sat: Player khong bi "dinh" vao hong da (lo lung, khong nhay duoc).
                    foreach (Collider col in stones[i].GetComponentsInChildren<Collider>(true))
                    {
                        Undo.RecordObject(col, "Da qua suoi");
                        col.sharedMaterial = slippery;
                    }
                    // Mat da rong ~StoneWidth de de dap chan (chay lai van ra cung kich thuoc).
                    Collider footprint = stones[i].GetComponentInChildren<Collider>();
                    if (footprint)
                    {
                        float size = Mathf.Max(footprint.bounds.size.x, footprint.bounds.size.z);
                        if (size > 0.01f && Mathf.Abs(size - StoneWidth) > 0.02f)
                        {
                            float k = StoneWidth / size;
                            // Phong deu (truc cua model co the bi xoay), do cao duoc dat lai ben duoi.
                            stones[i].localScale *= k;
                            Physics.SyncTransforms();
                        }
                    }
                    Vector3 c = Center(stones[i]);
                    Vector3 target = mid + dir * offsets[slot];
                    Vector3 move = new(target.x - c.x, targetTop - Top(stones[i]), target.z - c.z);
                    stones[i].position += move;
                }

                report.AppendLine($"{row.name}: suoi rong {width:F2} m, giu {keep.Length} da, mat da y={targetTop:F2}");
            }
        }
        finally
        {
            Object.DestroyImmediate(probe);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Nhi: da xep lai da qua suoi (phai nhay)\n" + report);
    }

    /// <summary>Do khoang co nuoc doc theo loi da (tinh tu rowCenter, theo huong dir).</summary>
    private static bool MeasureWater(Terrain terrain, Collider water, Vector3 rowCenter, Vector3 dir,
        out float start, out float end, out float bankY)
    {
        start = float.NaN;
        end = float.NaN;
        bankY = float.NegativeInfinity;
        for (float s = -6f; s <= 6f; s += 0.05f)
        {
            Vector3 p = rowCenter + dir * s;
            float ground = terrain.SampleHeight(p) + terrain.transform.position.y;
            bool wet = water.Raycast(new Ray(new Vector3(p.x, 50f, p.z), Vector3.down), out RaycastHit hit, 100f) &&
                       ground < hit.point.y;
            if (!wet)
                continue;
            if (float.IsNaN(start))
                start = s;
            end = s;
        }

        if (float.IsNaN(start))
            return false;

        // Do cao bo suoi: lay cao hon trong hai bo, ngay ngoai mep nuoc.
        foreach (float s in new[] { start - 0.6f, end + 0.6f })
        {
            Vector3 p = rowCenter + dir * s;
            bankY = Mathf.Max(bankY, terrain.SampleHeight(p) + terrain.transform.position.y);
        }
        return true;
    }

    private static Vector3 Center(Transform stone)
    {
        Renderer r = stone.GetComponentInChildren<Renderer>(true);
        return r ? r.bounds.center : stone.position;
    }

    private static float Top(Transform stone)
    {
        Collider c = stone.GetComponentInChildren<Collider>(true);
        if (c && c.enabled && c.gameObject.activeInHierarchy)
            return c.bounds.max.y;
        Renderer r = stone.GetComponentInChildren<Renderer>(true);
        return r ? r.bounds.max.y : stone.position.y;
    }
}
#endif
