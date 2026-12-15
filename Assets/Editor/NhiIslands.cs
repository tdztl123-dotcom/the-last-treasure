#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu "Window > Nhi Tools > Hon dao > Tao": bien map thanh hon dao noi (khong bien, khong cay).
///  - "Vach dao": khoi da low-poly treo duoi mep Terrain, thon dan xuong mot mui nhon,
///    de nhin tu mep map thay ca khu rung nam tren mot hon dao.
///  - "Dao nho": vai dao noi nho (mat co, day da) bay quanh map o xa.
/// Mesh / material luu trong Assets/NhiIslands. Chay lai se thay ban cu (cung seed).
/// "Window > Nhi Tools > Hon dao > Xoa" de go bo. Co the Ctrl+Z.
/// </summary>
public static class NhiIslands
{
    private const string Root = "Assets/NhiIslands";
    private const string RootName = "Hon dao";
    private const int Seed = 20261213;

    private static readonly Color Grass = new(0.30f, 0.52f, 0.18f);
    private static readonly Color Rock = new(0.47f, 0.40f, 0.33f);
    private static readonly Color DarkRock = new(0.33f, 0.28f, 0.24f);

    [MenuItem("Window/Nhi Tools/Hon dao/Tao")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("NhiIslands: hay thoat Play mode truoc.");
            return;
        }

        Terrain terrain = Terrain.activeTerrain;
        if (!terrain)
        {
            Debug.LogError("NhiIslands: scene khong co Terrain.");
            return;
        }

        foreach (string folder in new[] { Root, Root + "/Meshes", Root + "/Materials" })
            Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();

        Material grass = MaterialAsset("Island_Grass", Grass, 0.15f);
        Material rock = MaterialAsset("Island_Rock", Rock, 0.1f);
        Material darkRock = MaterialAsset("Island_DarkRock", DarkRock, 0.05f);

        GameObject old = GameObject.Find(RootName);
        if (old)
            Undo.DestroyObjectImmediate(old);

        GameObject root = new(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Tao hon dao");
        System.Random rng = new(Seed);

        // ---- Vach da duoi map chinh
        TerrainData data = terrain.terrainData;
        Vector3 o = terrain.transform.position;
        Vector3 size = data.size;
        Vector3 center = o + new Vector3(size.x * 0.5f, 0f, size.z * 0.5f);

        List<Vector3> rim = new();
        const int perSide = 60;
        Vector3[] corners =
        {
            new(o.x, 0f, o.z), new(o.x + size.x, 0f, o.z),
            new(o.x + size.x, 0f, o.z + size.z), new(o.x, 0f, o.z + size.z),
        };
        for (int side = 0; side < 4; side++)
        {
            for (int i = 0; i < perSide; i++)
            {
                Vector3 p = Vector3.Lerp(corners[side], corners[(side + 1) % 4], i / (float)perSide);
                // Lui vao 0.05 m de khong lo khe giua Terrain va doi.
                Vector3 inward = (center - p);
                inward.y = 0f;
                p += inward.normalized * 0.05f;
                p.y = terrain.SampleHeight(p) + o.y - 0.05f;
                rim.Add(p);
            }
        }
        center.y = o.y + data.GetInterpolatedHeight(0.5f, 0.5f);

        // ---- Day doi bao quanh map (noi lien mep terrain), mat ngoai la vach da
        MeshBuilder hills = new(3);
        List<Vector3> outerRim = HillRing(hills, rim, center, rng);
        Underside(hills, 1, 2, outerRim, center, Mathf.Max(size.x, size.z) * 0.6f, rng, 0f);
        GameObject ring = CreateObject("Doi bao quanh", root.transform, hills.ToMesh("Island_Hills"),
            new[] { grass, rock, darkRock }, Vector3.zero);
        ring.AddComponent<MeshCollider>().sharedMesh = ring.GetComponent<MeshFilter>().sharedMesh;

        // ---- Tuong vo hinh o mep map: Player khong treo len doi / roi ra ngoai
        Transform walls = new GameObject("Tuong vo hinh").transform;
        walls.SetParent(root.transform, false);
        const float wallHeight = 60f, wallThickness = 2f, wallGap = 1f;
        float wallY = center.y + wallHeight * 0.5f - 5f;
        AddWall(walls, "Tuong Nam", new Vector3(center.x, wallY, o.z - wallGap - wallThickness * 0.5f), new Vector3(size.x + 10f, wallHeight, wallThickness));
        AddWall(walls, "Tuong Bac", new Vector3(center.x, wallY, o.z + size.z + wallGap + wallThickness * 0.5f), new Vector3(size.x + 10f, wallHeight, wallThickness));
        AddWall(walls, "Tuong Tay", new Vector3(o.x - wallGap - wallThickness * 0.5f, wallY, center.z), new Vector3(wallThickness, wallHeight, size.z + 10f));
        AddWall(walls, "Tuong Dong", new Vector3(o.x + size.x + wallGap + wallThickness * 0.5f, wallY, center.z), new Vector3(wallThickness, wallHeight, size.z + 10f));

        // ---- Dao nho bay xung quanh, ben ngoai day doi
        Transform group = new GameObject("Dao nho").transform;
        group.SetParent(root.transform, false);
        float ringRadius = 0f;
        foreach (Vector3 p in outerRim)
            ringRadius = Mathf.Max(ringRadius, new Vector2(p.x - center.x, p.z - center.z).magnitude);
        const int count = 8;
        float spin = Range(rng, 0f, 360f);
        for (int i = 0; i < count; i++)
        {
            float angle = (spin + i * 360f / count + Range(rng, -14f, 14f)) * Mathf.Deg2Rad;
            float radius = Range(rng, 9f, 24f);
            float distance = ringRadius + radius + Range(rng, 12f, 40f);
            Vector3 pos = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            pos.y = o.y + Range(rng, 5f, 35f);

            MeshBuilder mb = new(3);
            SmallIsland(mb, rng, radius);
            CreateObject($"Dao nho {i + 1}", group, mb.ToMesh($"Island_Small_{i + 1:00}"),
                new[] { grass, rock, darkRock }, pos, Range(rng, 0f, 360f));
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log($"NhiIslands: da tao \"{RootName}\" (day doi bao quanh + tuong vo hinh + {count} dao nho). Nhan Ctrl+S de luu scene.");
    }

    [MenuItem("Window/Nhi Tools/Hon dao/Xoa")]
    public static void Remove()
    {
        GameObject old = GameObject.Find(RootName);
        if (old)
        {
            Undo.DestroyObjectImmediate(old);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
    }

    // ============================================================ hinh khoi

    /// <summary>
    /// Phan day da: tu vong mep (rim) di xuong, moi tang thu hep vao tam va lech
    /// ngau nhien, cuoi cung chum lai thanh mui nhon. Tang tren mau da sang,
    /// tang duoi mau da toi.
    /// </summary>
    private static void Underside(MeshBuilder mb, int lightSub, int darkSub, List<Vector3> rim, Vector3 center,
        float depth, System.Random rng, float noiseSeed)
    {
        int n = rim.Count;
        const int layers = 7;
        float topY = 0f;
        foreach (Vector3 p in rim)
            topY += p.y;
        topY /= n;

        List<Vector3> prev = rim;
        float seed = noiseSeed + Range(rng, 0f, 100f);
        for (int l = 1; l <= layers; l++)
        {
            float t = l / (float)layers;
            // Tang dau hoi phinh ra (gờ vach), sau do thu hep nhanh dan.
            float shrink = l == 1 ? 1.03f : 1f - Mathf.Pow(t, 1.25f) * 0.92f;
            List<Vector3> cur = new(n);
            for (int i = 0; i < n; i++)
            {
                Vector3 offset = rim[i] - center;
                offset.y = 0f;
                float u = i / (float)n;
                float wobble = 1f + (Mathf.PerlinNoise(u * 9f + seed, l * 0.7f) - 0.5f) * 0.3f * t;
                float drop = depth * Mathf.Pow(t, 0.9f) * (1f + (Mathf.PerlinNoise(u * 13f, seed + l) - 0.5f) * 0.35f);
                Vector3 p = center + offset * shrink * wobble;
                p.y = topY - (l == 1 ? depth * 0.06f : drop);
                cur.Add(p);
            }

            int sub = t <= 0.45f ? lightSub : darkSub;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 outward = ((prev[i] + cur[j]) * 0.5f - new Vector3(center.x, topY - depth * t, center.z));
                mb.Quad(sub, prev[i], prev[j], cur[j], cur[i], outward);
            }
            prev = cur;
        }

        Vector3 tip = new(center.x, topY - depth * 1.15f, center.z);
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            mb.Tri(darkSub, prev[i], prev[j], tip, ((prev[i] + prev[j]) * 0.5f - tip) + Vector3.down * depth * 0.2f);
        }
    }

    /// <summary>
    /// Day doi: tu mep terrain (rim) toa ra ngoai 45-75 m. Doc len nhanh toi dinh
    /// (10-30 m, nhap nho theo Perlin) roi thoai xuong mep ngoai. Cho con suoi
    /// chay ra mep map (mep thap hon mat dat) ha thap thanh thung lung.
    /// Mat doc (> ~57 do) to mau da, con lai la co. Tra ve vong mep ngoai.
    /// </summary>
    private static List<Vector3> HillRing(MeshBuilder mb, List<Vector3> rim, Vector3 center, System.Random rng)
    {
        int n = rim.Count;
        const int rows = 14;
        float seed = Range(rng, 0f, 100f);

        // Do cao mep pho bien; diem thap hon ro rang = long suoi.
        List<float> heights = new(n);
        foreach (Vector3 p in rim)
            heights.Add(p.y);
        heights.Sort();
        float ground = heights[n / 2];

        List<int> creek = new();
        for (int i = 0; i < n; i++)
            if (rim[i].y < ground - 0.12f)
                creek.Add(i);

        float[] valley = new float[n];
        for (int i = 0; i < n; i++)
        {
            int best = int.MaxValue;
            foreach (int c in creek)
            {
                int d = Mathf.Abs(i - c);
                best = Mathf.Min(best, Mathf.Min(d, n - d));
            }
            valley[i] = creek.Count == 0 ? 1f : Mathf.SmoothStep(0.04f, 1f, (best - 2f) / 9f);
        }

        Vector3[,] grid = new Vector3[rows + 1, n];
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)n * 40f;
            Vector3 dir = rim[i] - center;
            dir.y = 0f;
            dir.Normalize();
            float width = Mathf.Lerp(45f, 75f, Mathf.PerlinNoise(u * 0.35f + seed, seed * 0.5f));
            float peak = Mathf.Lerp(10f, 30f,
                Mathf.Clamp01(Mathf.PerlinNoise(u * 0.5f + seed * 2f, 3.1f) * 0.75f + Mathf.PerlinNoise(u * 1.7f, seed) * 0.35f))
                * valley[i];
            float crest = Mathf.Lerp(0.28f, 0.45f, Mathf.PerlinNoise(u * 0.6f, seed + 7f));

            for (int k = 0; k <= rows; k++)
            {
                float s = k / (float)rows;
                Vector3 p = rim[i] + dir * width * s;
                float profile = s < crest
                    ? Mathf.SmoothStep(0f, 1f, s / crest)
                    : 1f - Mathf.SmoothStep(0f, 1f, (s - crest) / (1f - crest)) * 0.85f;
                p.y = rim[i].y + peak * profile;
                if (k > 0 && k < rows)
                {
                    p += new Vector3(Range(rng, -0.8f, 0.8f), Range(rng, -0.6f, 0.6f) * Mathf.Max(0.3f, valley[i]), Range(rng, -0.8f, 0.8f));
                }
                if (k > 0 && valley[i] < 0.3f)
                    p.y = Mathf.Max(p.y, rim[i].y - 0.05f); // day thung lung khong thap hon long suoi
                grid[k, i] = p;
            }
        }

        for (int k = 0; k < rows; k++)
        {
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                SlopeTri(mb, grid[k, i], grid[k + 1, i], grid[k + 1, j]);
                SlopeTri(mb, grid[k, i], grid[k + 1, j], grid[k, j]);
            }
        }

        List<Vector3> outer = new(n);
        for (int i = 0; i < n; i++)
            outer.Add(grid[rows, i]);
        return outer;
    }

    /// <summary>Tam giac mat doi: phang thi co (sub 0), doc thi da (sub 1).</summary>
    private static void SlopeTri(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a);
        if (normal.y < 0f)
            normal = -normal;
        int sub = normal.normalized.y < 0.55f ? 1 : 0;
        mb.Tri(sub, a, b, c, Vector3.up);
    }

    private static void AddWall(Transform parent, string name, Vector3 position, Vector3 size)
    {
        GameObject wall = new(name);
        wall.transform.SetParent(parent, false);
        wall.transform.position = position;
        wall.AddComponent<BoxCollider>().size = size;
    }

    /// <summary>Dao nho: mat co go doi thap, mep loi lom, day da nhon.</summary>
    private static void SmallIsland(MeshBuilder mb, System.Random rng, float radius)
    {
        const int segments = 24;
        const int rings = 4;
        float seed = Range(rng, 0f, 100f);
        float hill = radius * Range(rng, 0.12f, 0.3f);
        Vector2 peak = Random2(rng) * radius * 0.3f;

        float EdgeRadius(int s) => radius * (0.8f + Mathf.PerlinNoise(s * 0.35f + seed, seed) * 0.4f);

        Vector3 Top(int ring, int s)
        {
            float a = s * Mathf.PI * 2f / segments;
            float rr = EdgeRadius(s % segments) * ring / rings;
            Vector3 p = new(Mathf.Cos(a) * rr, 0f, Mathf.Sin(a) * rr);
            float d = (new Vector2(p.x, p.z) - peak).magnitude / radius;
            p.y = hill * Mathf.Clamp01(1f - d * d) + (ring > 0 && ring < rings ? Range(rng, -0.25f, 0.25f) : 0f);
            return p;
        }

        // Luoi mat tren (tinh truoc de dinh chung giua cac tam giac).
        Vector3[,] grid = new Vector3[rings + 1, segments];
        for (int r = 0; r <= rings; r++)
            for (int s = 0; s < segments; s++)
                grid[r, s] = r == 0 ? Top(0, 0) : Top(r, s);

        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < segments; s++)
            {
                int s1 = (s + 1) % segments;
                if (r == 0)
                    mb.Tri(0, grid[0, 0], grid[1, s], grid[1, s1], Vector3.up);
                else
                    mb.Quad(0, grid[r, s], grid[r + 1, s], grid[r + 1, s1], grid[r, s1], Vector3.up);
            }
        }

        List<Vector3> rim = new(segments);
        for (int s = 0; s < segments; s++)
            rim.Add(grid[rings, s]);
        Underside(mb, 1, 2, rim, Vector3.zero, radius * Range(rng, 0.9f, 1.3f), rng, seed);
    }

    private static Vector2 Random2(System.Random rng) =>
        new(Range(rng, -1f, 1f), Range(rng, -1f, 1f));

    private static float Range(System.Random rng, float min, float max) =>
        min + (float)rng.NextDouble() * (max - min);

    // ============================================================ asset

    private static Material MaterialAsset(string name, Color color, float smoothness)
    {
        string path = $"{Root}/Materials/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        material.color = color;
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject CreateObject(string name, Transform parent, Mesh mesh, Material[] materials, Vector3 position, float yaw = 0f)
    {
        string meshPath = $"{Root}/Meshes/{mesh.name}.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existing)
        {
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            mesh = existing;
        }
        else
        {
            AssetDatabase.CreateAsset(mesh, meshPath);
        }

        GameObject go = new(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    // ============================================================ mesh builder

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<int>[] triangles;

        public MeshBuilder(int submeshes)
        {
            triangles = new List<int>[submeshes];
            for (int i = 0; i < submeshes; i++)
                triangles[i] = new List<int>();
        }

        public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Tri(sub, a, b, c, outward);
            Tri(sub, a, c, d, outward);
        }

        /// <summary>Tam giac phang; tu dao chieu de mat huong ra ngoai (outward).</summary>
        public void Tri(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-10f)
                return;
            if (Vector3.Dot(normal, outward) < 0f)
                (b, c) = (c, b);
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles[sub].Add(i);
            triangles[sub].Add(i + 1);
            triangles[sub].Add(i + 2);
        }

        public Mesh ToMesh(string name)
        {
            Mesh mesh = new() { name = name };
            if (vertices.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++)
                mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
#endif
