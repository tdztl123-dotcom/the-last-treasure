using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Điều hướng chung cho 5 map của The Last Treasure.
/// Scene 4 (HAScenes) giữ UI chung: menu + bản đồ hành trình. Bấm đảo nào thì mở scene map đó;
/// từ các map khác có nút "VỀ BẢN ĐỒ" (hiện khi chuột đang mở, ví dụ sau khi bấm ESC) và tự quay về bản đồ khi thắng.
/// </summary>
public static class TLT_MapHub
{
    public const string HubScenePath = HAAdventureFlow.ScenePath;
    public const int HubIsland = 4;

    public sealed class Island
    {
        public readonly int Number;
        public readonly string Title;
        public readonly string ScenePath;
        public Island(int number, string title, string scenePath) { Number = number; Title = title; ScenePath = scenePath; }
    }

    public static readonly Island[] Islands =
    {
        new Island(1, "Bến Cảng", "Assets/ManChoi_TachRieng/Map1_Phanh.unity"),
        new Island(2, "Wind Land", "Assets/Scenes/Nhi_scene.unity"),
        new Island(3, "Hang Động Cổ", "Assets/ManChoi_TachRieng/Map2_Tuan.unity"),
        new Island(4, "Tàn tích thị trấn", HubScenePath),
        new Island(5, "Đảo Kho Báu", "Assets/PirateSurvival/Scenes/PirateSurvival.unity"),
    };

    /// <summary>HAAdventureFlow đọc cờ này khi HAScenes được nạp lại: mở thẳng trang Bản đồ thay vì màn mở đầu.</summary>
    internal static bool OpenMapOnHubLoad;

    public static Island Find(int number)
    {
        foreach (var island in Islands) if (island.Number == number) return island;
        return null;
    }

    public static Island FindByScene(string scenePath)
    {
        foreach (var island in Islands) if (island.ScenePath == scenePath) return island;
        return null;
    }

    public static bool IsCompleted(int number) => number == HubIsland
        ? PlayerPrefs.GetInt("HAHarbor.Completed", 0) == 1
        : PlayerPrefs.GetInt("TLT.Completed." + number, 0) == 1;

    public static void MarkCompleted(int number)
    {
        if (number == HubIsland || IsCompleted(number)) return;
        PlayerPrefs.SetInt("TLT.Completed." + number, 1);
        PlayerPrefs.Save();
    }

    public static void LoadIsland(int number)
    {
        var island = Find(number);
        if (island == null) return;
        if (island.ScenePath == HubScenePath) { ReturnToMap(); return; }
        Load(island.ScenePath);
    }

    public static void ReturnToMap()
    {
        OpenMapOnHubLoad = true;
        Load(HubScenePath);
    }

    private static void Load(string scenePath)
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
#if UNITY_EDITOR
        if (SceneUtility.GetBuildIndexByScenePath(scenePath) < 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(scenePath, LoadSceneMode.Single);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        OpenMapOnHubLoad = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static float? defaultShadowDistance;

    /// <summary>URP Asset dùng chung cho 5 map: map 4 (bến cảng rộng) cần bóng đổ xa hơn các map khác.</summary>
    private static void ApplyShadowDistance(string scenePath)
    {
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        if (urp == null) return;
        if (defaultShadowDistance == null)
        {
            defaultShadowDistance = urp.shadowDistance;
            Application.quitting += () => urp.shadowDistance = defaultShadowDistance.Value; // không để lại thay đổi trên asset trong Editor
        }
        urp.shadowDistance = scenePath == HubScenePath ? 410f : defaultShadowDistance.Value;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyShadowDistance(scene.path);
        var island = FindByScene(scene.path);
        if (island == null || island.Number == HubIsland) return;
        var root = new GameObject("TLT · Về bản đồ");
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<TLT_MapReturn>().Initialize(island);
    }
}

/// <summary>
/// Gắn tự động vào các map 1, 2, 3, 5: nút về bản đồ chung + ghi nhận hoàn thành + chuyển về bản đồ khi thắng.
/// </summary>
public sealed class TLT_MapReturn : MonoBehaviour
{
    private TLT_MapHub.Island island;
    private GameObject button;
    private bool leaving;

    public void Initialize(TLT_MapHub.Island owner)
    {
        island = owner;
        nextCheck = Time.unscaledTime + 1f;
        BuildButton();
        HookVictoryFlow();
    }

    private void HookVictoryFlow()
    {
        switch (island.Number)
        {
            case 1:
                var phanh = FindFirstObjectByType<Phanh_ManHinhChienThang>(FindObjectsInactive.Include);
                if (phanh != null) { phanh.tenSceneTiepTheo = ""; phanh.khiTiepTuc.AddListener(Leave); }
                break;
            case 3:
                var tuan = FindFirstObjectByType<Tuan_ManHinhChienThang>(FindObjectsInactive.Include);
                if (tuan != null) { tuan.tenSceneTiepTheo = ""; tuan.khiTiepTuc.AddListener(Leave); }
                break;
            case 2:
                // Nhi_GameManager tự nạp nextSceneName sau khi thắng; trỏ nó về HAScenes.
                var nhi = FindFirstObjectByType<Nhi_GameManager>(FindObjectsInactive.Include);
                if (nhi != null) nhi.nextSceneName = System.IO.Path.GetFileNameWithoutExtension(TLT_MapHub.HubScenePath);
                victoryHooked = nhi != null;
                return;
        }
    }

    private bool HasWon()
    {
        switch (island.Number)
        {
            case 1:
                var phanh = FindFirstObjectByType<Phanh_ManHinhChienThang>();
                return phanh != null && phanh.DangHien;
            case 2:
                return Nhi_GameManager.HasWon;
            case 3:
                var tuan = FindFirstObjectByType<Tuan_ManHinhChienThang>();
                return tuan != null && tuan.DangHien;
            case 5:
                var session = PirateSurvival.IslandSession.Main;
                return session != null && session.SolvedActive >= PirateSurvival.IslandSession.ActiveOrder.Length;
        }
        return false;
    }

    private float nextCheck;
    private bool victoryHooked = true;

    private void Update()
    {
        if (leaving) return;
        bool cursorFree = Cursor.lockState != CursorLockMode.Locked || Cursor.visible;
        if (button.activeSelf != cursorFree) button.SetActive(cursorFree);

        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + .5f;
        if (!victoryHooked) HookVictoryFlow(); // Nhi_GameManager có thể được tạo trễ lúc nạp scene
        if (!TLT_MapHub.IsCompleted(island.Number) && HasWon())
        {
            TLT_MapHub.MarkCompleted(island.Number);
            // Nhi tự chuyển scene sau autoDelay: đặt cờ để HAScenes mở thẳng trang bản đồ.
            if (island.Number == 2) TLT_MapHub.OpenMapOnHubLoad = true;
        }
    }

    private void Leave()
    {
        if (leaving) return;
        leaving = true;
        if (HasWon()) TLT_MapHub.MarkCompleted(island.Number);
        TLT_MapHub.ReturnToMap();
    }

    private void BuildButton()
    {
        var canvasGo = new GameObject("TLT Map Return UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1440, 1024);
        scaler.matchWidthOrHeight = .5f;

        // Cùng bảng màu với UI chung của HAScenes.
        var ink = new Color32(52, 37, 28, 255);
        var gold = new Color32(255, 192, 47, 255);

        button = new GameObject("Ve Ban Do", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)button.transform;
        rect.SetParent(canvasGo.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -18);
        rect.sizeDelta = new Vector2(250, 56);
        var frame = button.GetComponent<Image>();
        frame.color = ink;

        var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
        var faceRect = (RectTransform)face.transform;
        faceRect.SetParent(rect, false);
        faceRect.anchorMin = Vector2.zero; faceRect.anchorMax = Vector2.one;
        faceRect.offsetMin = new Vector2(3, 5); faceRect.offsetMax = new Vector2(-3, -3);
        var faceImage = face.GetComponent<Image>();
        faceImage.color = gold;
        faceImage.raycastTarget = false;

        var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
        var labelRect = (RectTransform)label.transform;
        labelRect.SetParent(faceRect, false);
        labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var text = label.GetComponent<Text>();
        text.font = Resources.Load<Font>("HAHarbor/Body");
        if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = "‹  VỀ BẢN ĐỒ";
        text.fontSize = 24;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = ink;
        text.raycastTarget = false;

        var btn = button.GetComponent<Button>();
        btn.targetGraphic = frame;
        btn.onClick.AddListener(Leave);
        button.SetActive(false);

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("TLT UI Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }
    }
}
