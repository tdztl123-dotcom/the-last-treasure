using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Dieu kien THANG / THUA cua man choi.
///
/// THANG: hoan thanh chuoi da (Tim -> 3 ruong -> cau do da Xanh -> da Do)
///        va di qua cua go  (Nhi_MagicStoneMission.Completed).
/// THUA : Player het mau do bi cao can (Nhi_Health.Died),
///        roi xuong suoi (mat nuoc "Suoi - Mat nuoc") hoac roi ra khoi ban do.
///
/// Giao dien (HUD, man Chien thang / That bai) la Canvas "Nhi_GameUI" trong scene
/// (script Nhi_GameUI). Neu scene chua co Canvas do, script nap prefab
/// Resources/Nhi_UI/Nhi_GameUI. Tao Canvas bang menu "Window > Nhi Tools > Tao UI Canvas".
/// Ket thuc:
///  - THANG: hien bang ket qua, sau autoDelay giay tu sang man tiep theo (nextSceneName).
///  - THUA : hien bang that bai, sau autoDelay giay hoi sinh tai cho vua thua
///           (roi nuoc / roi khoi ban do thi ve cho dung an toan gan nhat),
///           giu nguyen vat pham + nhiem vu da xong, day mau.
/// Script tu tao khi vao scene co Nhi_MagicStoneMission, khong can keo vao scene.
/// </summary>
public sealed class Nhi_GameManager : MonoBehaviour
{
    public const string UiPrefabPath = "Nhi_UI/Nhi_GameUI";

    [Header("Thua khi roi thap hon mat terrain bao nhieu met")]
    [Min(1f)] public float fallLimit = 10f;

    [Header("Nuoc: roi xuong mat nuoc la thua")]
    public string[] waterObjectNames = { "Suoi - Mat nuoc" };
    [Tooltip("Day suoi phai thap hon mat nuoc it nhat bay nhieu met moi tinh la roi xuong nuoc (mep bo nong khong tinh)")]
    [Min(0f)] public float waterTolerance = 0.12f;

    [Header("Ket thuc man")]
    [Tooltip("So giay hien bang thang / thua truoc khi tu chuyen man / hoi sinh")]
    [Min(0f)] public float autoDelay = 5f;
    [Tooltip("Scene sang sau khi thang (phai co trong Build Profiles). De trong = scene ke tiep trong danh sach build")]
    public string nextSceneName = "";

    [Header("Khoang cach hien nhan nhat ruong (khi Player khong co Nhi_PlayerInteraction)")]
    [Min(0.5f)] public float pickupPromptDistance = 3f;

    private enum Result { Playing, Win, Lose }

    /// <summary>Che do demo tu choi: khong tinh thua do roi nuoc / roi khoi ban do.</summary>
    public static bool DemoMode;

    /// <summary>True khi da hien man hinh chien thang.</summary>
    public static bool HasWon { get; private set; }

    private Result result = Result.Playing;
    private Transform player;
    private Nhi_Health playerHealth;
    private Nhi_PlayerInteraction pickup;
    private Nhi_MagicStoneMission mission;
    private Nhi_InventoryManager inventory;
    private Nhi_GameUI ui;
    private float fallY = float.NegativeInfinity;
    private float startTime;
    private float nextPromptScan;
    private float endTimer;
    private Vector3 safePosition;
    private Quaternion safeRotation;
    private bool hasSafePosition;
    private bool respawnAtSafe;
    private float nextSafeScan;
    private readonly System.Collections.Generic.List<Collider> waterColliders = new();

    // ------------------------------------------------------------ tu khoi tao

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindFirstObjectByType<Nhi_GameManager>() ||
            !FindFirstObjectByType<Nhi_MagicStoneMission>(FindObjectsInactive.Include))
            return;

        new GameObject("Nhi_GameManager").AddComponent<Nhi_GameManager>();
    }

    // ------------------------------------------------------------------ setup

    private void Start()
    {
        Time.timeScale = 1f;
        startTime = Time.time;
        HasWon = false;

        Nhi_PlayerController controller = FindFirstObjectByType<Nhi_PlayerController>();
        if (controller)
        {
            player = controller.transform;
            playerHealth = controller.GetComponent<Nhi_Health>();
            pickup = controller.GetComponentInChildren<Nhi_PlayerInteraction>();
        }

        if (playerHealth)
            playerHealth.Died += OnPlayerDied;

        mission = Nhi_MagicStoneMission.Instance;
        if (mission)
            mission.Completed += OnMissionCompleted;

        inventory = Nhi_InventoryManager.Instance;
        if (inventory)
            inventory.ItemsChanged += OnItemsChanged;

        Terrain terrain = Terrain.activeTerrain;
        if (terrain)
            fallY = terrain.transform.position.y - fallLimit;

        SetupWater();
        SetupUi();

        OnItemsChanged(inventory ? inventory.totalItems : 0);

        if (player)
        {
            safePosition = player.position;
            safeRotation = player.rotation;
            hasSafePosition = true;
        }
    }

    private void OnDestroy()
    {
        if (playerHealth)
            playerHealth.Died -= OnPlayerDied;
        if (mission)
            mission.Completed -= OnMissionCompleted;
        if (inventory)
            inventory.ItemsChanged -= OnItemsChanged;
        if (ui)
        {
            ui.RestartClicked -= OnRestartClicked;
            ui.ContinueClicked -= GoToNextScene;
        }
    }

    /// <summary>Tim Canvas Nhi_GameUI trong scene, neu khong co thi nap prefab.</summary>
    private void SetupUi()
    {
        ui = FindFirstObjectByType<Nhi_GameUI>(FindObjectsInactive.Include);
        if (!ui)
        {
            Nhi_GameUI prefab = Resources.Load<Nhi_GameUI>(UiPrefabPath);
            if (prefab)
                ui = Instantiate(prefab);
            else
                Debug.LogError("Nhi_GameManager: chua co Canvas Nhi_GameUI. Hay chay menu \"Window > Nhi Tools > Tao UI Canvas\".");
        }

        if (ui)
        {
            ui.gameObject.SetActive(true);
            ui.RestartClicked += OnRestartClicked;
            ui.ContinueClicked += GoToNextScene;
            if (ui.HealthBar && playerHealth)
                ui.HealthBar.Bind(playerHealth);
        }

        if (!FindFirstObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ------------------------------------------------------------- dieu kien

    private void Update()
    {
        if (result != Result.Playing)
        {
            UpdateEndCountdown();
            return;
        }

        if (Time.time >= nextSafeScan)
        {
            nextSafeScan = Time.time + 0.25f;
            RememberSafePosition();
        }

        if (player && player.position.y < fallY)
        {
            Lose("Bạn đã rơi khỏi bản đồ!", true);
            return;
        }

        if (!DemoMode && IsPlayerInWater())
        {
            Lose("Bạn đã rơi xuống dòng suối!", true);
            return;
        }

        if (mission && ui)
        {
            ui.SetMissionSteps(mission.CompletedSteps, Nhi_MagicStoneMission.TotalSteps);
            // So ruong can thu chi hien sau khi cham vao da tim.
            ui.ShowChestCounter(mission.ChestsRevealed);
        }

        if (Time.unscaledTime >= nextPromptScan)
        {
            nextPromptScan = Time.unscaledTime + 0.15f;
            UpdatePrompt();
        }
    }

    private void OnMissionCompleted() => Win();

    private void OnPlayerDied() => Lose("Bạn đã bị bầy cáo đánh bại!", false);

    private void Win()
    {
        if (!BeginEnd(Result.Win))
            return;

        HasWon = true;

        // Khi tiep tuc kham pha sau chien thang: Player khong con mat mau
        // va cac con cao con lai bi xoa.
        if (playerHealth)
            playerHealth.MinimumHealth = Mathf.Max(1, playerHealth.CurrentHealth);
        foreach (Nhi_EnemyCombat enemy in FindObjectsByType<Nhi_EnemyCombat>(FindObjectsSortMode.None))
            Destroy(enemy.gameObject);

        // Phan thuong: 1 manh ban do khi hoan thanh khu vuc, chia khoa da nhat,
        // so ruong kho bau da thu.
        int chests = inventory ? inventory.totalItems : 0;
        int keys = mission && mission.HasKey ? 1 : 0;

        if (ui)
            ui.ShowWin(1, keys, chests);
        Nhi_Sfx.Play(Nhi_Sfx.Sound.Win);
    }

    /// <param name="fell">Roi nuoc / roi khoi ban do: hoi sinh o cho dung an toan gan nhat.</param>
    private void Lose(string reason, bool fell)
    {
        // Da thang roi thi khong the thua nua.
        if (HasWon || !BeginEnd(Result.Lose))
            return;

        respawnAtSafe = fell;
        Nhi_Sfx.Play(Nhi_Sfx.Sound.Lose);

        int chests = inventory ? inventory.totalItems : 0;
        int required = inventory ? inventory.requiredItems : 3;
        int steps = mission ? mission.CompletedSteps : 0;
        if (ui)
            ui.ShowLose(reason,
                $"Rương {chests}/{required}   |   Nhiệm vụ {steps}/{Nhi_MagicStoneMission.TotalSteps}");
    }

    private bool BeginEnd(Result outcome)
    {
        if (result != Result.Playing)
            return false;

        result = outcome;
        endTimer = autoDelay;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (ui)
        {
            ui.ShowHud(false);
            ui.SetPrompt(null);
        }
        if (mission)
            mission.HidePanel();
        Debug.Log($"Nhi_GameManager: {(outcome == Result.Win ? "CHIEN THANG" : "THAT BAI")}");
        return true;
    }

    /// <summary>Dem nguoc tren bang thang / thua (thoi gian thuc vi timeScale = 0).</summary>
    private void UpdateEndCountdown()
    {
        if (Keyboard.current?.rKey.wasPressedThisFrame == true)
        {
            OnRestartClicked();
            return;
        }

        endTimer -= Time.unscaledDeltaTime;
        int seconds = Mathf.Max(0, Mathf.CeilToInt(endTimer));
        if (ui)
            ui.SetEndCountdown(result == Result.Win
                ? $"Tự động sang màn tiếp theo sau {seconds} giây"
                : $"Hồi sinh tại chỗ sau {seconds} giây  (nhấn R để hồi sinh ngay)");

        if (endTimer > 0f)
            return;

        if (result == Result.Win)
            GoToNextScene();
        else
            Respawn();
    }

    /// <summary>Man thang: CHOI LAI (choi lai tu dau). Man thua: THU LAI (hoi sinh ngay).</summary>
    private void OnRestartClicked()
    {
        if (result == Result.Lose)
            Respawn();
        else
            Restart();
    }

    /// <summary>Sang man tiep theo sau khi thang (nut TIEP TUC hoac het dem nguoc).</summary>
    private void GoToNextScene()
    {
        if (result != Result.Win)
            return;
        result = Result.Playing; // chan goi 2 lan
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next > 0 && next < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(next);
            return;
        }

        Debug.LogWarning("Nhi_GameManager: chua co man tiep theo trong Build Profiles " +
                         $"(nextSceneName = \"{nextSceneName}\") - choi lai man hien tai.");
        Restart();
    }

    /// <summary>
    /// Hoi sinh sau khi thua: dat Player lai cho vua thua (hoac cho dung an toan
    /// gan nhat neu roi nuoc / roi khoi ban do), day mau, giu vat pham + nhiem vu.
    /// </summary>
    private void Respawn()
    {
        if (result != Result.Lose)
            return;

        Rigidbody body = player ? player.GetComponent<Rigidbody>() : null;
        if (body)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        if (player && respawnAtSafe && hasSafePosition)
        {
            Vector3 position = safePosition + Vector3.up * 0.1f;
            if (body)
            {
                body.position = position;
                body.rotation = safeRotation;
            }
            player.SetPositionAndRotation(position, safeRotation);
            Physics.SyncTransforms();
        }

        Nhi_Sfx.StopResult();
        if (playerHealth)
            playerHealth.ResetHealth();

        // Xoa bay cao dang vay Player de co thoi gian lay lai the; dot sau van xuat hien.
        foreach (Nhi_EnemyCombat enemy in FindObjectsByType<Nhi_EnemyCombat>(FindObjectsSortMode.None))
            Destroy(enemy.gameObject);

        if (ui)
        {
            ui.HideLose();
            ui.ShowHud(true);
        }

        result = Result.Playing;
        Time.timeScale = 1f;
        Debug.Log("Nhi_GameManager: HOI SINH");
    }

    /// <summary>Choi lai man hien tai tu dau.</summary>
    private void Restart()
    {
        Nhi_Sfx.StopResult();
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    /// <summary>Ghi lai cho Player dang dung vung tren mat dat (khong o duoi nuoc).</summary>
    private void RememberSafePosition()
    {
        if (!player || (playerHealth && playerHealth.IsDead) || IsPlayerInWater())
            return;

        const int waterMask = 1 << 4;
        RaycastHit[] hits = Physics.RaycastAll(player.position + Vector3.up * 0.3f, Vector3.down, 0.5f,
            ~waterMask, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == player || hit.transform.IsChildOf(player))
                continue;

            safePosition = player.position;
            safeRotation = player.rotation;
            hasSafePosition = true;
            return;
        }
    }
    // ------------------------------------------------------------------- HUD

    private void OnItemsChanged(int total)
    {
        if (ui)
            ui.SetChests(total, inventory ? inventory.requiredItems : 3);
    }

    private void UpdatePrompt()
    {
        if (!ui)
            return;

        string label = null;
        if (Time.timeScale > 0f && player)
        {
            bool panelOpen = mission && mission.IsPanelOpen;
            // Nhat ruong duoc uu tien hon goi y cua da (giong cach xu ly phim E).
            if (!panelOpen && HasCollectibleNearby())
                label = "Thu thập";
            else
                label = mission ? mission.GetInteractPrompt() : null;
        }

        ui.SetPrompt(label);
    }

    private bool HasCollectibleNearby()
    {
        // Dung dung tam nhat that cua Player neu co.
        if (pickup)
            return pickup.HasItemInReach;

        foreach (Nhi_CollectibleItem item in FindObjectsByType<Nhi_CollectibleItem>(FindObjectsSortMode.None))
        {
            if (Vector3.Distance(player.position, item.transform.position) <= pickupPromptDistance)
                return true;
        }

        return false;
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return $"{total / 60:00}:{total % 60:00}";
    }

    // ------------------------------------------------------------------ nuoc

    /// <summary>
    /// Tao collider an (chi de do) tu mesh mat nuoc. Collider dat o layer
    /// "Water" va khong va cham voi gi, nen Player/cao van roi xuyen qua nuoc.
    /// </summary>
    private void SetupWater()
    {
        const int waterLayer = 4; // layer "Water" co san cua Unity
        for (int layer = 0; layer < 32; layer++)
            Physics.IgnoreLayerCollision(waterLayer, layer, true);

        foreach (MeshFilter filter in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (!filter.sharedMesh || System.Array.IndexOf(waterObjectNames, filter.gameObject.name) < 0)
                continue;

            GameObject detector = new("WaterDetector") { layer = waterLayer };
            detector.transform.SetParent(filter.transform, false);
            MeshCollider collider = detector.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            waterColliders.Add(collider);
        }

        if (waterColliders.Count == 0)
            Debug.LogWarning("Nhi_GameManager: khong tim thay mat nuoc (" + string.Join(", ", waterObjectNames) + ")");
    }

    /// <summary>
    /// Player dang dung duoi nuoc: phia tren la mat nuoc va chan dang cham
    /// mat dat (terrain) cua long suoi. Dung tren da buoc qua suoi (collider
    /// khac terrain) hoac dang nhay qua thi khong tinh.
    /// </summary>
    private bool IsPlayerInWater()
    {
        if (!player || waterColliders.Count == 0)
            return false;

        Ray down = new(player.position + Vector3.up * 5f, Vector3.down);
        float waterY = float.NegativeInfinity;
        foreach (Collider water in waterColliders)
        {
            if (water && water.Raycast(down, out RaycastHit hit, 20f))
                waterY = Mathf.Max(waterY, hit.point.y);
        }

        if (float.IsNegativeInfinity(waterY))
            return false; // khong o tren suoi

        // Tim mat dat ngay duoi chan (bo qua collider cua chinh Player va layer Water)
        const int waterMask = 1 << 4;
        RaycastHit[] hits = Physics.RaycastAll(player.position + Vector3.up * 0.5f, Vector3.down, 1.2f,
            ~waterMask, QueryTriggerInteraction.Ignore);
        RaycastHit? ground = null;
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == player || hit.transform.IsChildOf(player))
                continue;
            if (ground == null || hit.distance < ground.Value.distance)
                ground = hit;
        }

        if (ground == null)
            return false; // dang o tren khong (nhay)

        // Chan chua cham day suoi (dang nhay qua tren mat nuoc) thi chua tinh.
        if (player.position.y - ground.Value.point.y > 0.2f)
            return false;

        bool onRiverBed = ground.Value.collider is TerrainCollider;
        return onRiverBed && ground.Value.point.y <= waterY - waterTolerance;
    }
}
