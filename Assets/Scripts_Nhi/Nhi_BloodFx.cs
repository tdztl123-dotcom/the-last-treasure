using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Hieu ung mau khi danh bai quai (cao):
///  1. Tia mau ban ra (giot keo vet, roi xuong theo trong luc, dung lai khi cham dat).
///  2. Lan mau mo phut ra quanh than con vat.
///  3. Vung mau loang ra tren mat dat, giu vai giay roi mo dan.
/// Tao bang code, chi can texture + material trong Resources/Nhi_FX
/// (material do NhiBloodFxSetup tu tao trong Editor).
/// Goi: Nhi_BloodFx.SpawnForDeath(transformCuaQuai).
/// </summary>
public static class Nhi_BloodFx
{
    public const string Folder = "Nhi_FX";
    public const string DropMaterialName = "Nhi_BloodDrop";
    public const string SplatMaterialName = "Nhi_BloodSplat";
    public const string DropTextureName = "Blood_Drop";
    public const string SplatTextureName = "Blood_Splat";

    private const int WaterLayerMask = 1 << 4;
    private const int MaxPools = 12;

    private static readonly Color BrightBlood = new(0.62f, 0.02f, 0.03f, 1f);
    private static readonly Color DarkBlood = new(0.30f, 0.00f, 0.01f, 1f);
    private static readonly Color PoolBlood = new(0.40f, 0.01f, 0.02f, 0.92f);

    private static Material dropMaterial;
    private static Material splatMaterial;
    private static Mesh quad;
    private static readonly Queue<GameObject> pools = new();

    /// <summary>Hieu ung mau tai cho con quai vua bi ha (mau bay ra xa phia Player).</summary>
    public static void SpawnForDeath(Transform victim)
    {
        if (!victim || !Application.isPlaying)
            return;

        Vector3 center = victim.position + Vector3.up * 0.5f;
        float size = 1f;
        Renderer[] renderers = victim.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers)
                bounds.Encapsulate(r.bounds);
            center = bounds.center;
            size = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z) * 0.9f, 0.7f, 1.6f);
        }

        Vector3 away = Vector3.zero;
        Nhi_PlayerController player = Object.FindFirstObjectByType<Nhi_PlayerController>();
        if (player)
            away = Vector3.ProjectOnPlane(victim.position - player.transform.position, Vector3.up).normalized;

        Spawn(center, away, size, victim);
    }

    /// <param name="away">Huong mau bay (ngang), zero = bay deu len tren.</param>
    /// <param name="ignore">Collider cua con quai (bo qua khi tim mat dat).</param>
    public static void Spawn(Vector3 center, Vector3 away, float size, Transform ignore = null)
    {
        if (!LoadMaterials())
            return;

        Vector3 sprayDirection = (Vector3.up * 1.1f + away * 0.8f).normalized;
        CreateSpray(center, sprayDirection, size);
        CreateMist(center, size);

        if (FindGround(center, ignore, out RaycastHit ground))
            CreatePool(ground.point, ground.normal, size);
    }

    // ------------------------------------------------------------ particle

    private static void CreateSpray(Vector3 position, Vector3 direction, float size)
    {
        ParticleSystem ps = NewSystem("Nhi_BloodSpray", position, Quaternion.LookRotation(direction));

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f * size, 5.2f * size);
        main.startSize = new ParticleSystem.MinMaxCurve(0.09f * size, 0.22f * size);
        main.startColor = new ParticleSystem.MinMaxGradient(BrightBlood, DarkBlood);
        main.gravityModifier = 1.6f;
        main.maxParticles = 200;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)(60 * size), (short)(80 * size)),
            new ParticleSystem.Burst(0.08f, (short)(20 * size), (short)(28 * size)),
        });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 38f;
        shape.radius = 0.12f * size;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.55f));

        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true;
        color.color = FadeOut(0.75f);

        // Giot mau dung lai tren mat dat / da thay vi roi xuyen qua.
        ParticleSystem.CollisionModule collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.collidesWith = ~WaterLayerMask;
        collision.dampen = 0.95f;
        collision.bounce = 0.05f;
        collision.lifetimeLoss = 0f;
        collision.quality = ParticleSystemCollisionQuality.Medium;

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = dropMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.045f;
        renderer.lengthScale = 1.3f;
        renderer.sortMode = ParticleSystemSortMode.Distance;

        ps.Play();
    }

    private static void CreateMist(Vector3 position, float size)
    {
        ParticleSystem ps = NewSystem("Nhi_BloodMist", position, Quaternion.identity);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f * size, 1.3f * size);
        main.startSize = new ParticleSystem.MinMaxCurve(0.5f * size, 1.0f * size);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        Color mistBright = BrightBlood; mistBright.a = 0.7f;
        Color mistDark = DarkBlood; mistDark.a = 0.6f;
        main.startColor = new ParticleSystem.MinMaxGradient(mistBright, mistDark);
        main.gravityModifier = 0.15f;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)8, (short)12) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f * size;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));

        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true;
        color.color = FadeOut(0.2f);

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = dropMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortMode = ParticleSystemSortMode.Distance;

        ps.Play();
    }

    private static ParticleSystem NewSystem(string name, Vector3 position, Quaternion rotation)
    {
        GameObject go = new(name);
        go.transform.SetPositionAndRotation(position, rotation);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.stopAction = ParticleSystemStopAction.Destroy;
        return ps;
    }

    /// <summary>Giu nguyen do dam den <paramref name="holdUntil"/> roi mo dan ve 0.</summary>
    private static ParticleSystem.MinMaxGradient FadeOut(float holdUntil)
    {
        Gradient gradient = new();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, holdUntil), new GradientAlphaKey(0f, 1f) });
        return new ParticleSystem.MinMaxGradient(gradient);
    }

    // --------------------------------------------------------------- vung mau

    private static bool FindGround(Vector3 from, Transform ignore, out RaycastHit ground)
    {
        ground = default;
        RaycastHit[] hits = Physics.RaycastAll(from + Vector3.up * 0.2f, Vector3.down, 4f, ~WaterLayerMask,
            QueryTriggerInteraction.Ignore);
        float best = float.PositiveInfinity;
        bool found = false;
        foreach (RaycastHit hit in hits)
        {
            if (ignore && (hit.transform == ignore || hit.transform.IsChildOf(ignore)))
                continue;
            if (hit.rigidbody && hit.rigidbody.GetComponent<Nhi_Health>())
                continue; // khong ve len Player / con quai khac
            if (hit.distance < best)
            {
                best = hit.distance;
                ground = hit;
                found = true;
            }
        }
        return found;
    }

    private static void CreatePool(Vector3 point, Vector3 normal, float size)
    {
        while (pools.Count >= MaxPools)
        {
            GameObject oldest = pools.Dequeue();
            if (oldest)
                Object.Destroy(oldest);
        }

        GameObject go = new("Nhi_BloodPool");
        go.transform.SetPositionAndRotation(point + normal * 0.025f,
            Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        go.AddComponent<MeshFilter>().sharedMesh = Quad;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = splatMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        Nhi_BloodPool pool = go.AddComponent<Nhi_BloodPool>();
        pool.Begin(Random.Range(1.8f, 2.3f) * size, PoolBlood);
        pools.Enqueue(go);
    }

    /// <summary>Hinh vuong nam ngang 1x1 m, mau dinh trang (shader particle nhan mau dinh).</summary>
    private static Mesh Quad
    {
        get
        {
            if (quad)
                return quad;

            quad = new Mesh { name = "Nhi_BloodQuad" };
            quad.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f),
            };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            quad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            quad.RecalculateBounds();
            return quad;
        }
    }

    // --------------------------------------------------------------- material

    private static bool LoadMaterials()
    {
        if (!dropMaterial)
            dropMaterial = Resources.Load<Material>($"{Folder}/{DropMaterialName}")
                           ?? CreateMaterial(Resources.Load<Texture2D>($"{Folder}/{DropTextureName}"), DropMaterialName);
        if (!splatMaterial)
            splatMaterial = Resources.Load<Material>($"{Folder}/{SplatMaterialName}")
                            ?? CreateMaterial(Resources.Load<Texture2D>($"{Folder}/{SplatTextureName}"), SplatMaterialName);
        return dropMaterial && splatMaterial;
    }

    /// <summary>Material trong suot (URP Particles/Unlit) - dung chung cho Editor tao asset.</summary>
    public static Material CreateMaterial(Texture2D texture, string name)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (!shader)
            shader = Shader.Find("Sprites/Default");
        if (!shader)
            return null;

        Material material = new(shader) { name = name };
        if (texture)
        {
            material.mainTexture = texture;
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", texture);
        }
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", Color.white);

        // Trong suot, tron alpha binh thuong, khong ghi depth.
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetFloat("_Cull", (float)CullMode.Off);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }
}

/// <summary>Vung mau tren dat: loang ra, giu mot luc, roi mo dan va tu xoa.</summary>
public sealed class Nhi_BloodPool : MonoBehaviour
{
    private const float Delay = 0.15f;   // cho giot mau dau tien cham dat
    private const float GrowTime = 0.6f;
    private const float StayTime = 8f;
    private const float FadeTime = 2.5f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private float targetSize;
    private Color color;
    private float age;
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock block;

    public void Begin(float size, Color tint)
    {
        targetSize = size;
        color = tint;
        meshRenderer = GetComponent<MeshRenderer>();
        block = new MaterialPropertyBlock();
        transform.localScale = Vector3.zero;
        Apply(0f, 0f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = age - Delay;
        if (t < 0f)
            return;

        float grow = Mathf.Clamp01(t / GrowTime);
        grow = 1f - (1f - grow) * (1f - grow) * (1f - grow); // nhanh luc dau, cham dan
        float fade = 1f - Mathf.Clamp01((t - GrowTime - StayTime) / FadeTime);
        Apply(Mathf.Lerp(0.25f, 1f, grow) * targetSize, fade);

        if (fade <= 0f)
            Destroy(gameObject);
    }

    private void Apply(float size, float alpha)
    {
        transform.localScale = new Vector3(size, 1f, size);
        if (!meshRenderer)
            return;
        Color c = color;
        c.a *= alpha;
        block.SetColor(BaseColorId, c);
        meshRenderer.SetPropertyBlock(block);
    }
}
