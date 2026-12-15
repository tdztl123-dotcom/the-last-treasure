#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu "Window > Nhi Tools > Tao Minimap": dung minimap (component "Minimap" Figma, 220x260)
/// vao HUD cua prefab Resources/Nhi_UI/Nhi_GameUI o goc tren phai.
/// Chi thay object "Minimap", khong dung toi cac phan UI khac.
/// </summary>
public static class NhiMinimapBuilder
{
    private const string Folder = "Assets/Resources/Nhi_UI";
    private const string PrefabPath = Folder + "/Nhi_GameUI.prefab";
    private const int UiLayer = 5;

    private static readonly Color Ink = Nhi_UITheme.Hex("3B1E0C");
    private static readonly Color Gold = Nhi_UITheme.Hex("F5B83D");
    private static readonly Color Sand = Nhi_UITheme.Hex("FFF6DD");
    private static readonly Color North = Nhi_UITheme.Hex("E8553D");
    private static readonly Color Ground = new(0.18f, 0.29f, 0.16f, 1f);

    [MenuItem("Window/Nhi Tools/Tao Minimap")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("NhiMinimapBuilder: hay thoat Play mode truoc.");
            return;
        }
        if (!File.Exists(PrefabPath))
        {
            Debug.LogWarning("NhiMinimapBuilder: chua co prefab Nhi_GameUI, hay chay \"Window > Nhi Tools > Tao UI Canvas\" truoc.");
            return;
        }

        Sprite player = IconSprite("Map_Player");
        Sprite stone = IconSprite("Map_Stone");
        Sprite chest = IconSprite("Map_Chest");
        Sprite key = IconSprite("Map_Key");
        Sprite door = IconSprite("Map_Door");
        Sprite enemy = IconSprite("Map_Enemy");
        Nhi_UITheme.UseSprites(AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "/UI_Rounded.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "/UI_Circle.png"));
        TMP_FontAsset font = FindSceneFont();

        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform hud = contents.transform.Find("HUD");
            if (!hud)
            {
                Debug.LogError("NhiMinimapBuilder: prefab khong co HUD.");
                return;
            }

            Transform old = hud.Find("Minimap");
            if (old)
                Object.DestroyImmediate(old.gameObject);

            Nhi_Minimap minimap = BuildMinimap(hud, font, player);
            SerializedObject so = new(minimap);
            so.FindProperty("stoneIcon").objectReferenceValue = stone;
            so.FindProperty("chestIcon").objectReferenceValue = chest;
            so.FindProperty("keyIcon").objectReferenceValue = key;
            so.FindProperty("doorIcon").objectReferenceValue = door;
            so.FindProperty("enemyIcon").objectReferenceValue = enemy;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayer(minimap.transform, UiLayer);
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            Debug.Log("NhiMinimapBuilder: da tao Minimap trong prefab Nhi_GameUI (HUD, goc tren phai).");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    /// <summary>
    /// Don vi thiet ke Figma (220x260), phong to 1.1 cho canvas 1920x1080.
    ///   Ban do tron 208 tai (6,12): vien muc + vien vang + mat na tron.
    ///   Huong Bac: huy hieu 32 tai (94,0), chu "B".
    ///   Ten khu vuc: vien thuoc 99x34 tai (51.5,226).
    /// </summary>
    private static Nhi_Minimap BuildMinimap(Transform hud, TMP_FontAsset font, Sprite playerSprite)
    {
        RectTransform root = Nhi_UITheme.Rect(hud, "Minimap");
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 1f);
        root.anchoredPosition = new Vector2(-28f, -20f);
        root.sizeDelta = new Vector2(220f, 260f);
        root.localScale = Vector3.one * 1.1f;
        Nhi_Minimap minimap = root.gameObject.AddComponent<Nhi_Minimap>();

        const float cx = 110f, cy = 116f;
        Circle(Centered(root, "Shadow", cx, cy + 4f, 222f), new Color(0f, 0f, 0f, 0.35f));
        Circle(Centered(root, "RingInk", cx, cy, 220f), Ink);
        Circle(Centered(root, "RingGold", cx, cy, 212f), Gold);
        Circle(Centered(root, "RingInner", cx, cy, 200f), Ink);

        RectTransform mask = Centered(root, "MapMask", cx, cy, 196f);
        Circle(mask, Ground);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;

        RectTransform mapRect = Nhi_UITheme.Rect(mask, "MapImage");
        Nhi_UITheme.Stretch(mapRect);
        RawImage map = mapRect.gameObject.AddComponent<RawImage>();
        map.color = Ground;
        map.raycastTarget = false;

        RectTransform markers = Nhi_UITheme.Rect(mask, "Markers");
        Nhi_UITheme.Stretch(markers);

        RectTransform templateRect = Nhi_UITheme.Rect(markers, "MarkerTemplate");
        templateRect.anchorMin = templateRect.anchorMax = templateRect.pivot = new Vector2(0.5f, 0.5f);
        templateRect.sizeDelta = new Vector2(24f, 24f);
        Image template = templateRect.gameObject.AddComponent<Image>();
        template.raycastTarget = false;
        template.preserveAspect = true;
        templateRect.gameObject.SetActive(false);

        RectTransform arrow = Nhi_UITheme.Rect(mask, "PlayerArrow");
        arrow.anchorMin = arrow.anchorMax = arrow.pivot = new Vector2(0.5f, 0.5f);
        arrow.sizeDelta = new Vector2(28f, 28f);
        Image arrowImage = arrow.gameObject.AddComponent<Image>();
        arrowImage.sprite = playerSprite;
        arrowImage.preserveAspect = true;
        arrowImage.raycastTarget = false;

        // Huong Bac.
        Circle(Centered(root, "NorthInk", cx, 16f, 36f), Ink);
        RectTransform northFill = Centered(root, "North", cx, 16f, 30f);
        Circle(northFill, North);
        TMP_Text b = Nhi_UITheme.Text(northFill, "B", font, 18f, Sand, TextAlignmentOptions.Center, true);
        Nhi_UITheme.Stretch(b.rectTransform);
        b.text = "B";

        // Ten khu vuc.
        TMP_Text area = Nhi_UITheme.Pill(root, "AreaName", font, 20f, out RectTransform pill);
        pill.anchorMin = pill.anchorMax = new Vector2(0f, 1f);
        pill.pivot = new Vector2(0.5f, 0.5f);
        pill.anchoredPosition = new Vector2(cx, -243f);
        pill.sizeDelta = new Vector2(140f, 36f);
        area.text = "Rừng Suối";

        SerializedObject so = new(minimap);
        so.FindProperty("mapImage").objectReferenceValue = map;
        so.FindProperty("markerLayer").objectReferenceValue = markers;
        so.FindProperty("playerArrow").objectReferenceValue = arrow;
        so.FindProperty("markerTemplate").objectReferenceValue = template;
        so.FindProperty("areaText").objectReferenceValue = area;
        so.ApplyModifiedPropertiesWithoutUndo();
        return minimap;
    }

    // ---------------------------------------------------------------- tien ich

    private static Sprite IconSprite(string name)
    {
        string path = $"{Folder}/{name}.png";
        if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
            (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite)
            Debug.LogWarning($"NhiMinimapBuilder: khong tim thay icon {path}");
        return sprite;
    }

    private static TMP_FontAsset FindSceneFont()
    {
        foreach (TMP_Text text in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (text.gameObject.scene.IsValid() && text.name == "MissionText" && text.font)
                return text.font;
        }

        return TMP_Settings.defaultFontAsset;
    }

    /// <summary>Hinh vuong canh <paramref name="size"/>, tam tai (x, y) tinh tu goc tren trai.</summary>
    private static RectTransform Centered(RectTransform parent, string name, float x, float y, float size)
    {
        RectTransform rect = Nhi_UITheme.Rect(parent, name);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(size, size);
        return rect;
    }

    private static Image Circle(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = Nhi_UITheme.Circle;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void SetLayer(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root)
            SetLayer(child, layer);
    }
}
#endif
