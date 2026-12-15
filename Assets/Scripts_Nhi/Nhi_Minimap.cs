using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Minimap tron goc tren phai HUD (component "Minimap" trong Figma).
///
/// Ban do: luc bat dau, mot camera tam thoi chup TOAN BO terrain tu tren xuong
/// mot lan vao Render Texture (khong ve Player / cao / UI). Moi khung hinh chi
/// doi uvRect cua RawImage theo vi tri Player => gan nhu khong ton hieu nang.
/// Huong Bac co dinh o tren, mui ten Player xoay theo huong nhin.
///
/// Diem danh dau (tu tim, khong can gan gi vao scene):
///   - Da ma thuat, chia khoa, cua go: lay tu Nhi_MagicStoneMission, chi hien khi object dang bat.
///   - Ruong: Nhi_CollectibleItem, mat khi da nhat.
///   - Cao: Nhi_EnemyCombat (tim lai moi 0.5s), an khi chet.
///   - Muc tieu hien tai nhap nhay; muc tieu o xa duoc ghim o mep vong tron.
/// Dung bang menu "Window > Nhi Tools > Tao Minimap".
/// </summary>
public sealed class Nhi_Minimap : MonoBehaviour
{
    private enum Kind { Stone, Chest, Key, Door, Enemy }

    private sealed class Entry
    {
        public GameObject target;
        public Kind kind;
        public Image icon;
        public Nhi_Health health;
    }

    [Header("Thanh phan UI")]
    [SerializeField] private RawImage mapImage;
    [SerializeField] private RectTransform markerLayer;
    [SerializeField] private RectTransform playerArrow;
    [SerializeField] private Image markerTemplate;
    [SerializeField] private TMP_Text areaText;

    [Header("Icon")]
    [SerializeField] private Sprite stoneIcon;
    [SerializeField] private Sprite chestIcon;
    [SerializeField] private Sprite keyIcon;
    [SerializeField] private Sprite doorIcon;
    [SerializeField] private Sprite enemyIcon;

    [Header("Cai dat")]
    [SerializeField] private string areaName = "Rừng Suối";
    [Tooltip("Ban kinh vung the gioi hien tren minimap (met).")]
    [SerializeField, Min(5f)] private float viewRadius = 40f;
    [Tooltip("Do phan giai canh dai cua anh ban do.")]
    [SerializeField, Min(128)] private int mapResolution = 1024;
    [Tooltip("An cay khi chup ban do de thay ro mat dat, suoi va duong di.")]
    [SerializeField] private bool hideTreesInMap = false;
    [SerializeField] private bool showEnemies = true;
    [SerializeField] private Color backgroundColor = new(0.18f, 0.29f, 0.16f, 1f);
    [SerializeField] private Color lockedDoorTint = new(0.6f, 0.6f, 0.6f, 1f);

    private readonly List<Entry> entries = new();
    private Transform player;
    private Nhi_MagicStoneMission mission;
    private Terrain terrain;
    private Texture2D mapTexture;
    private float nextEnemyScan;

    private const float PinMargin = 13f;

    // ------------------------------------------------------------------ setup

    private void Start()
    {
        if (markerTemplate)
            markerTemplate.gameObject.SetActive(false);
        if (areaText)
            areaText.text = areaName;

        player = FindFirstObjectByType<Nhi_PlayerController>()?.transform;
        mission = Nhi_MagicStoneMission.Instance ?? FindFirstObjectByType<Nhi_MagicStoneMission>();
        terrain = Terrain.activeTerrain;

        RegisterStaticTargets();
        StartCoroutine(BakeMap());
    }

    private void OnDestroy()
    {
        if (mapTexture)
            Destroy(mapTexture);
    }

    private void RegisterStaticTargets()
    {
        var seen = new HashSet<GameObject>();
        if (mission)
        {
            foreach (GameObject stone in mission.Stones)
                Add(stone, Kind.Stone, seen);
            Add(mission.KeyItem, Kind.Key, seen);
            Add(mission.Door, Kind.Door, seen);
        }

        foreach (Nhi_CollectibleItem chest in
                 FindObjectsByType<Nhi_CollectibleItem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Add(chest.gameObject, Kind.Chest, seen);
    }

    private void Add(GameObject target, Kind kind, HashSet<GameObject> seen = null)
    {
        if (!target || !markerTemplate || (seen != null && !seen.Add(target)))
            return;

        Image icon = Instantiate(markerTemplate, markerLayer ? markerLayer : markerTemplate.transform.parent);
        icon.name = $"Marker_{kind}_{target.name}";
        icon.sprite = kind switch
        {
            Kind.Stone => stoneIcon,
            Kind.Chest => chestIcon,
            Kind.Key => keyIcon,
            Kind.Door => doorIcon,
            _ => enemyIcon
        };
        icon.gameObject.SetActive(false);
        if (kind == Kind.Enemy)
        {
            icon.rectTransform.sizeDelta *= 0.8f;
            icon.transform.SetAsFirstSibling(); // cao nam duoi cac icon khac
        }

        entries.Add(new Entry
        {
            target = target,
            kind = kind,
            icon = icon,
            health = kind == Kind.Enemy ? target.GetComponent<Nhi_Health>() : null
        });
    }

    // ------------------------------------------------------------- chup ban do

    private IEnumerator BakeMap()
    {
        if (!terrain || !mapImage)
            yield break;

        // Doi 1 khung hinh cho terrain / nuoc khoi tao xong.
        yield return null;

        TerrainData data = terrain.terrainData;
        Vector3 size = data.size;
        Vector3 origin = terrain.transform.position;
        float aspect = size.x / Mathf.Max(1f, size.z);
        int width = aspect >= 1f ? mapResolution : Mathf.RoundToInt(mapResolution * aspect);
        int height = aspect >= 1f ? Mathf.RoundToInt(mapResolution / aspect) : mapResolution;

        var bakeTarget = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "Nhi_MinimapBake" };
        bakeTarget.Create();

        var cameraObject = new GameObject("Nhi_MinimapBakeCamera");
        Camera bakeCamera = cameraObject.AddComponent<Camera>();
        bakeCamera.orthographic = true;
        bakeCamera.orthographicSize = size.z * 0.5f;
        bakeCamera.aspect = aspect;
        bakeCamera.clearFlags = CameraClearFlags.SolidColor;
        bakeCamera.backgroundColor = backgroundColor;
        bakeCamera.cullingMask = ~LayerMask.GetMask("UI");
        bakeCamera.nearClipPlane = 1f;
        bakeCamera.farClipPlane = size.y + 200f;
        bakeCamera.depth = -100f;
        bakeCamera.targetTexture = bakeTarget;
        cameraObject.transform.SetPositionAndRotation(
            new Vector3(origin.x + size.x * 0.5f, origin.y + size.y + 100f, origin.z + size.z * 0.5f),
            Quaternion.Euler(90f, 0f, 0f)); // nhin thang xuong, +Z (Bac) o phia tren anh

        UniversalAdditionalCameraData urp = bakeCamera.GetUniversalAdditionalCameraData();
        if (urp)
        {
            urp.renderShadows = false;
            urp.renderPostProcessing = false;
        }

        // Tam an nhung thu khong thuoc ban do trong khung hinh chup.
        var hidden = new List<Renderer>();
        HideForBake(player ? player.gameObject : null, hidden);
        foreach (Nhi_EnemyCombat enemy in FindObjectsByType<Nhi_EnemyCombat>(FindObjectsSortMode.None))
            HideForBake(enemy.gameObject, hidden);
        bool fog = RenderSettings.fog;
        bool trees = terrain.drawTreesAndFoliage;
        RenderSettings.fog = false;
        if (hideTreesInMap)
            terrain.drawTreesAndFoliage = false;

        yield return new WaitForEndOfFrame();

        RenderSettings.fog = fog;
        terrain.drawTreesAndFoliage = trees;
        foreach (Renderer r in hidden)
            if (r)
                r.enabled = true;

        // Chep sang Texture2D thuong: noi dung RenderTexture khong duoc giu lai
        // sau khung hinh chup (minimap chi con mau nen).
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = bakeTarget;
        mapTexture = new Texture2D(width, height, TextureFormat.RGB24, false)
        {
            name = "Nhi_MinimapTexture",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        mapTexture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        PaintBorder(mapTexture, backgroundColor, 2);
        mapTexture.Apply(false, true);
        RenderTexture.active = previous;
        bakeCamera.targetTexture = null;
        Destroy(cameraObject);
        bakeTarget.Release();
        Destroy(bakeTarget);

        mapImage.texture = mapTexture;
        mapImage.color = Color.white;
    }

    /// <summary>
    /// To vien anh bang mau nen: wrap Clamp lap lai pixel o mep, nen phan ngoai
    /// terrain se la mau tron thay vi vet keo dai.
    /// </summary>
    private static void PaintBorder(Texture2D texture, Color color, int thickness)
    {
        int w = texture.width, h = texture.height;
        var row = new Color[w * thickness];
        var column = new Color[thickness * h];
        System.Array.Fill(row, color);
        System.Array.Fill(column, color);
        texture.SetPixels(0, 0, w, thickness, row);
        texture.SetPixels(0, h - thickness, w, thickness, row);
        texture.SetPixels(0, 0, thickness, h, column);
        texture.SetPixels(w - thickness, 0, thickness, h, column);
    }

    /// <summary>Chi tat Renderer (khong SetActive) de khong dung toi logic cua object.</summary>
    private static void HideForBake(GameObject go, List<Renderer> hidden)
    {
        if (!go)
            return;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled)
                continue;
            r.enabled = false;
            hidden.Add(r);
        }
    }

    // ------------------------------------------------------------- cap nhat

    private void LateUpdate()
    {
        if (!player)
            return;

        if (showEnemies && Time.time >= nextEnemyScan)
        {
            nextEnemyScan = Time.time + 0.5f;
            ScanEnemies();
        }

        Vector3 center = player.position;
        UpdateMapWindow(center);


        if (playerArrow)
            playerArrow.localEulerAngles = new Vector3(0f, 0f, -player.eulerAngles.y);

        float radius = mapImage ? mapImage.rectTransform.rect.width * 0.5f : 100f;
        float pxPerMeter = radius / viewRadius;
        GameObject objective = mission ? mission.CurrentObjective : null;
        bool chestsAreGoal = mission && mission.IsSearchingChests;
        float pulse = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);

        for (int i = entries.Count - 1; i >= 0; i--)
        {
            Entry entry = entries[i];
            if (!entry.target)
            {
                // Ruong da nhat / cao da bi xoa.
                if (entry.icon)
                    Destroy(entry.icon.gameObject);
                entries.RemoveAt(i);
                continue;
            }

            bool visible = entry.target.activeInHierarchy &&
                           !(entry.health && entry.health.IsDead);
            bool isGoal = entry.target == objective || (chestsAreGoal && entry.kind == Kind.Chest);

            Vector3 offset = entry.target.transform.position - center;
            Vector2 local = new Vector2(offset.x, offset.z) * pxPerMeter;
            float limit = radius - PinMargin;
            bool outside = local.magnitude > limit;
            if (outside)
            {
                // Muc tieu / da / chia khoa / cua: ghim o mep. Ruong thuong & cao: an.
                bool pin = isGoal || entry.kind == Kind.Key || entry.kind == Kind.Door;
                if (pin)
                    local = local.normalized * limit;
                else
                    visible = false;
            }

            Image icon = entry.icon;
            if (icon.gameObject.activeSelf != visible)
                icon.gameObject.SetActive(visible);
            if (!visible)
                continue;

            icon.rectTransform.anchoredPosition = local;
            float scale = isGoal ? 1.2f * pulse : outside ? 0.8f : 1f;
            icon.rectTransform.localScale = Vector3.one * scale;

            Color tint = entry.kind == Kind.Door && mission && !mission.IsDoorUnlocked ? lockedDoorTint : Color.white;
            tint.a = outside && !isGoal ? 0.75f : 1f;
            icon.color = tint;

            if (isGoal)
                icon.transform.SetAsLastSibling();
        }
    }

    private void UpdateMapWindow(Vector3 center)
    {
        if (!mapImage || !terrain || !mapTexture)
            return;

        Vector3 size = terrain.terrainData.size;
        Vector3 origin = terrain.transform.position;
        float u = (center.x - origin.x) / size.x;
        float v = (center.z - origin.z) / size.z;
        float w = viewRadius * 2f / size.x;
        float h = viewRadius * 2f / size.z;
        mapImage.uvRect = new Rect(u - w * 0.5f, v - h * 0.5f, w, h);
    }

    private void ScanEnemies()
    {
        foreach (Nhi_EnemyCombat enemy in FindObjectsByType<Nhi_EnemyCombat>(FindObjectsSortMode.None))
        {
            bool known = false;
            foreach (Entry entry in entries)
            {
                if (entry.target == enemy.gameObject)
                {
                    known = true;
                    break;
                }
            }

            if (!known)
                Add(enemy.gameObject, Kind.Enemy);
        }
    }
}
