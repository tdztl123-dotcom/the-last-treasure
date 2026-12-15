using System.Collections;
using UnityEngine;

/// <summary>
/// Spawns one or two foxes per wave from opposite directions around the player.
/// Spawn positions are constrained to the active terrain and fox materials are
/// repaired only when the imported model has missing materials/shaders.
/// </summary>
public sealed class Nhi_EnemySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject foxPrefab;
    [SerializeField] private Transform player;
    [SerializeField] private Terrain terrain;

    [Header("Waves")]
    [Min(1)] public int minEnemiesPerWave = 1;
    [Range(1, 2)] public int maxEnemiesPerWave = 2;
    [Min(1)] public int maxAliveEnemies = 2;
    [Min(0f)] public float initialDelay = 4f;
    // Thoi gian giua hai dot cao (giay). Gia tri trong scene se ghi de mac dinh.
    // Cac dot cao cach nhau ngau nhien 30-50 giay.
    [Min(1f)] public float minWaveDelay = 30f;
    [Min(1f)] public float maxWaveDelay = 50f;
    [Tooltip("Dot co 2 cao: con thu hai xuat hien tre hon con dau bao nhieu giay.")]
    [Min(0f)] public float minSecondFoxDelay = 10f;
    [Min(0f)] public float maxSecondFoxDelay = 18f;

    [Header("Spawn distance")]
    [Min(1f)] public float minSpawnDistance = 13f;
    [Min(1f)] public float maxSpawnDistance = 22f;
    [Min(0f)] public float edgePadding = 3f;
    [Range(0.05f, 2f)] public float foxScale = 0.65f;

    public const string FoxResourcePath = "Nhi_enemy/Nhi_Fox";

    private Coroutine spawnRoutine;

    private void Start()
    {
        ResolveReferences();
        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    private void OnDisable()
    {
        if (spawnRoutine != null)
            StopCoroutine(spawnRoutine);
    }

    private void ResolveReferences()
    {
        // Uu tien con cao mau dat san trong scene (con cua EnemySystem_Nhi, dang tat,
        // dat bang menu "Window > Nhi Tools > Dat san vao scene"). Khong co thi nap prefab Nhi_Fox.
        bool sceneTemplate = foxPrefab != null && foxPrefab.scene.IsValid();
        if (!sceneTemplate)
        {
            GameObject nhiFox = Resources.Load<GameObject>(FoxResourcePath);
            if (nhiFox != null)
                foxPrefab = nhiFox;
        }

        if (player == null)
        {
            Nhi_PlayerController controller = FindFirstObjectByType<Nhi_PlayerController>();
            if (controller != null)
                player = controller.transform;
        }

        if (terrain == null)
            terrain = Terrain.activeTerrain;
    }

    private IEnumerator SpawnLoop()
    {
        if (initialDelay > 0f)
            yield return new WaitForSeconds(initialDelay);

        while (enabled && gameObject.activeInHierarchy)
        {
            // Da thang thi khong sinh them cao (che do "Tiep tuc kham pha").
            if (Nhi_GameManager.HasWon)
                yield break;

            // Khoang cach giua cac dot tinh tu luc bat dau dot truoc.
            float interval = Random.Range(minWaveDelay, Mathf.Max(minWaveDelay, maxWaveDelay));
            float waveStart = Time.time;
            yield return SpawnWave();
            float remaining = interval - (Time.time - waveStart);
            if (remaining > 0f)
                yield return new WaitForSeconds(remaining);
        }
    }

    private IEnumerator SpawnWave()
    {
        GameObject sourceFox = foxPrefab;

        if (sourceFox == null || player == null)
        {
            Debug.LogWarning("Nhi_EnemySpawner: chưa có foxPrefab hoặc player, không thể spawn fox.", this);
            yield break;
        }

        int alive = FindObjectsByType<Nhi_EnemyCombat>(FindObjectsSortMode.None).Length;
        int available = Mathf.Max(0, maxAliveEnemies - alive);
        if (available <= 0)
            yield break;

        // So cao moi dot nam trong [minEnemiesPerWave, maxEnemiesPerWave],
        // khong vuot qua so cho con trong (maxAliveEnemies - so cao dang song).
        int minCount = Mathf.Clamp(minEnemiesPerWave, 1, 2);
        int maxCount = Mathf.Clamp(maxEnemiesPerWave, minCount, 2);
        int count = Mathf.Min(Random.Range(minCount, maxCount + 1), available);
        float angle = Random.Range(0f, 360f);
        Vector3 firstDirection = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

        for (int index = 0; index < count; index++)
        {
            // Con thu hai ra sau mot luc, khong xuat hien cung luc voi con dau.
            if (index > 0)
            {
                yield return new WaitForSeconds(Random.Range(minSecondFoxDelay,
                    Mathf.Max(minSecondFoxDelay, maxSecondFoxDelay)));
                if (Nhi_GameManager.HasWon || player == null ||
                    FindObjectsByType<Nhi_EnemyCombat>(FindObjectsSortMode.None).Length >= maxAliveEnemies)
                    yield break;
            }

            Vector3 direction = index == 0 ? firstDirection : -firstDirection;
            Vector3 position = FindSpawnPosition(direction);
            Quaternion rotation = Quaternion.LookRotation(-direction, Vector3.up);
            GameObject enemy = null;
            try
            {
                enemy = Instantiate(sourceFox, position, rotation);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"Nhi_EnemySpawner: không thể instantiate fox.glb ({exception.GetType().Name}), bỏ qua đợt này.", this);
            }
            if (!enemy)
                yield break;
            enemy.name = "Fox_Enemy";
            enemy.SetActive(true); // cao mau trong scene dang tat
            ConfigureEnemy(enemy);
            Debug.Log("Nhi_EnemySpawner: đã spawn Fox_Enemy.", enemy);
        }
    }

    private Vector3 FindSpawnPosition(Vector3 direction)
    {
        float distance = Random.Range(minSpawnDistance, Mathf.Max(minSpawnDistance, maxSpawnDistance));
        Vector3 position = player.position + direction.normalized * distance;
        position += Vector3.Cross(Vector3.up, direction).normalized * Random.Range(-2.5f, 2.5f);

        if (terrain != null && terrain.terrainData != null)
        {
            Vector3 terrainMin = terrain.transform.position;
            Vector3 terrainMax = terrainMin + terrain.terrainData.size;
            position.x = Mathf.Clamp(position.x, terrainMin.x + edgePadding, terrainMax.x - edgePadding);
            position.z = Mathf.Clamp(position.z, terrainMin.z + edgePadding, terrainMax.z - edgePadding);
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y + 0.05f;
        }
        else
        {
            position.y = player.position.y;
        }

        return position;
    }

    private void ConfigureEnemy(GameObject enemy)
    {
        MatchFoxScale(enemy);
        RepairFoxMaterials(enemy);

        // Imported models can use a centered pivot. Lift/lower the instance so
        // the visible feet rest on the terrain instead of being buried.
        if (terrain != null && RendererBounds(enemy, out Bounds visibleBounds))
        {
            float groundY = terrain.SampleHeight(enemy.transform.position) + terrain.transform.position.y;
            enemy.transform.position += Vector3.up * (groundY - visibleBounds.min.y);
        }

        Collider[] colliders = enemy.GetComponentsInChildren<Collider>(true);
        if (colliders.Length == 0)
        {
            RendererBounds(enemy, out Bounds bounds);
            CapsuleCollider capsule = enemy.AddComponent<CapsuleCollider>();
            float height = Mathf.Max(0.5f, bounds.size.y);
            capsule.height = height;
            capsule.radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z), 0.15f, height * 0.35f);
            capsule.center = new Vector3(0f, height * 0.5f, 0f);
        }

        Rigidbody body = enemy.GetComponent<Rigidbody>();
        if (body == null)
            body = enemy.AddComponent<Rigidbody>();
        // Kinematic: cao di xuyen cay / da / cao khac, chi Player (Rigidbody thuong)
        // bi collider cua cao chan. Nhi_EnemyCombat di chuyen cao bam theo terrain.
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        Nhi_Health health = enemy.GetComponent<Nhi_Health>();
        if (health == null)
            health = enemy.AddComponent<Nhi_Health>();
        health.maxHealth = 100;
        health.IsPlayer = false;
        health.ResetHealth();

        Nhi_EnemyCombat combat = enemy.GetComponent<Nhi_EnemyCombat>();
        if (combat == null)
            combat = enemy.AddComponent<Nhi_EnemyCombat>();
        combat.SetTarget(player);
    }

    private void MatchFoxScale(GameObject enemy)
    {
        if (!RendererBounds(enemy, out Bounds foxBounds))
            return;

        float targetHeight = foxScale;
        if (player != null && RendererBounds(player.gameObject, out Bounds playerBounds))
            targetHeight = Mathf.Max(0.35f, playerBounds.size.y * foxScale);

        float currentHeight = Mathf.Max(0.001f, foxBounds.size.y);
        float multiplier = Mathf.Clamp(targetHeight / currentHeight, 0.05f, 3f);
        enemy.transform.localScale *= multiplier;
    }

    private static bool RendererBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        bounds = default;
        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy)
                continue;

            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return found && bounds.size.sqrMagnitude > 0.0001f;
    }

    private static void RepairFoxMaterials(GameObject enemy)
    {
        Renderer[] renderers = enemy.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.sharedMaterials;
            bool needsFallback = materials == null || materials.Length == 0;
            if (!needsFallback)
            {
                for (int index = 0; index < materials.Length; index++)
                {
                    if (materials[index] == null || materials[index].shader == null)
                    {
                        materials[index] = CreateFoxFallbackMaterial();
                        needsFallback = true;
                    }
                }
            }

            if (needsFallback)
            {
                if (materials == null || materials.Length == 0)
                    materials = new[] { CreateFoxFallbackMaterial() };
                renderer.sharedMaterials = materials;
            }
        }
    }

    private static Material CreateFoxFallbackMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material material = new(shader);
        Color fur = new(0.55f, 0.20f, 0.06f, 1f);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", fur);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", fur);
        return material;
    }
}
