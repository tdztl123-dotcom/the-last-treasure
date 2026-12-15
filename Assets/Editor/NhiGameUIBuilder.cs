#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu "Window > Nhi Tools > Tao UI Canvas": dung giao dien man choi thanh Canvas THAT trong scene
/// (thay cho viec tao UI bang code luc chay game):
///   - Luu sprite bo goc / hinh tron thanh file PNG (Resources/Nhi_UI).
///   - Tao Canvas "Nhi_GameUI": HUD (thanh mau Figma, bo dem, nhan [E],
///     thanh mau quai), man Chien thang, man That bai.
///   - Gan san cac script (Nhi_GameUI, Nhi_HudHealthBar, Nhi_EnemyHealthBars,
///     Nhi_EnemyBarView) va keo san moi tham chieu.
///   - Luu thanh prefab Resources/Nhi_UI/Nhi_GameUI.prefab (dat trong scene).
///   - Ap giao dien the kem cho bang nhiem vu va bang cau do co san trong scene.
/// Chay lai menu se xoa Canvas cu va dung lai tu dau (mat cac chinh sua tay).
/// Sau khi chay: Ctrl+S de luu scene.
/// </summary>
public static class NhiGameUIBuilder
{
    private const string Folder = "Assets/Resources/Nhi_UI";
    private const string PrefabPath = Folder + "/Nhi_GameUI.prefab";
    private const string RoundedPath = Folder + "/UI_Rounded.png";
    private const string CirclePath = Folder + "/UI_Circle.png";
    private const string HeartPath = Folder + "/HUD_Heart.png";
    private const string FacePath = Folder + "/HUD_MiniFace.png";
    private const string MarkerPath = Folder + "/HUD_EnemyMarker.png";
    private const int UiLayer = 5;

    // Mau tu bien Figma cua component "HUD Health Bar"
    private static readonly Color Ink = Nhi_UITheme.Hex("3B1E0C");
    private static readonly Color Sand = Nhi_UITheme.Hex("FFF6DD");
    private static readonly Color RedBase = Nhi_UITheme.Hex("E5383B");
    private static readonly Color RedDark = Nhi_UITheme.Hex("8E1518");
    private static readonly Color Sun = Nhi_UITheme.Hex("FFC531");
    private static readonly Color HurtTint = new(0.898f, 0.22f, 0.231f, 0.4f); // #E5383B66

    [MenuItem("Window/Nhi Tools/Tao UI Canvas")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("NhiGameUIBuilder: hay thoat Play mode truoc.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        EnsureSprites();
        TMP_FontAsset font = FindSceneFont();

        foreach (Nhi_GameUI old in Object.FindObjectsByType<Nhi_GameUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Undo.DestroyObjectImmediate(old.gameObject);

        GameObject canvas = BuildCanvas(font);
        SetLayer(canvas.transform, UiLayer);
        PrefabUtility.SaveAsPrefabAssetAndConnect(canvas, PrefabPath, InteractionMode.AutomatedAction);
        Undo.RegisterCreatedObjectUndo(canvas, "Tao UI Canvas");

        EnsureEventSystem();
        RestyleScenePanels();

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = canvas;
        Debug.Log($"NhiGameUIBuilder: da tao Canvas Nhi_GameUI va prefab {PrefabPath}. Nhan Ctrl+S de luu scene.");
    }

    // ---------------------------------------------------------------- tai nguyen

    private static void EnsureSprites()
    {
        Directory.CreateDirectory(Folder);
        WritePngIfMissing(RoundedPath, Nhi_UITheme.CreateRoundedTexture());
        WritePngIfMissing(CirclePath, Nhi_UITheme.CreateCircleTexture());

        ConfigureSprite(RoundedPath, Vector4.one * Nhi_UITheme.RoundedRadius);
        ConfigureSprite(CirclePath, Vector4.zero);
        ConfigureUiTexture(HeartPath);
        ConfigureUiTexture(FacePath);
        ConfigureUiTexture(MarkerPath);

        Nhi_UITheme.UseSprites(
            AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPath),
            AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath));
    }

    private static void WritePngIfMissing(string path, Texture2D texture)
    {
        if (!File.Exists(path))
        {
            File.WriteAllBytes(path, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        Object.DestroyImmediate(texture);
    }

    private static void ConfigureSprite(string path, Vector4 border)
    {
        if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        TextureImporterSettings settings = new();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteBorder = border;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    private static void ConfigureUiTexture(string path)
    {
        if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
        {
            Debug.LogWarning($"NhiGameUIBuilder: khong tim thay {path}");
            return;
        }

        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
    }

    /// <summary>Dung lai font cua MissionText (da ho tro tieng Viet).</summary>
    private static TMP_FontAsset FindSceneFont()
    {
        foreach (TMP_Text text in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (text.gameObject.scene.IsValid() && text.name == "MissionText" && text.font)
                return text.font;
        }

        return TMP_Settings.defaultFontAsset;
    }

    // ------------------------------------------------------------------- canvas

    private static GameObject BuildCanvas(TMP_FontAsset font)
    {
        GameObject root = new("Nhi_GameUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Nhi_GameUI ui = root.AddComponent<Nhi_GameUI>();
        Transform t = root.transform;

        BuildHud(t, font, ui);
        BuildWinScreen(t, font, ui);
        BuildLoseScreen(t, font, ui);
        return root;
    }

    /// <summary>HUD: thanh mau goc tren trai, bo dem ben duoi, nhan [E] goc duoi phai.</summary>
    private static void BuildHud(Transform canvas, TMP_FontAsset font, Nhi_GameUI ui)
    {
        RectTransform hud = Nhi_UITheme.Rect(canvas, "HUD");
        Nhi_UITheme.Stretch(hud);

        BuildEnemyBars(hud, font);
        Nhi_HudHealthBar healthBar = BuildHealthBar(hud, font);

        TMP_Text chestText = Nhi_UITheme.Pill(hud, "ChestCounter", font, 28, out RectTransform chestPill);
        Nhi_UITheme.Place(chestPill, new Vector2(0f, 1f), new Vector2(24f, -184f), new Vector2(200f, 48f));
        chestText.text = "Rương 0/3";

        TMP_Text stepText = Nhi_UITheme.Pill(hud, "MissionCounter", font, 28, out RectTransform stepPill);
        Nhi_UITheme.Place(stepPill, new Vector2(0f, 1f), new Vector2(236f, -184f), new Vector2(240f, 48f));
        stepText.text = "Nhiệm vụ 0/5";

        TMP_Text promptText = Nhi_UITheme.Pill(hud, "InteractPrompt", font, 32, out RectTransform promptRoot);
        Nhi_UITheme.Place(promptRoot, new Vector2(1f, 0f), new Vector2(-48f, 140f), new Vector2(300f, 64f));
        promptText.text = "<color=#FFC83D>[E]</color>  Thu thập";
        promptRoot.gameObject.SetActive(false);

        Assign(ui,
            ("hudRoot", hud.gameObject),
            ("healthBar", healthBar),
            ("chestText", chestText),
            ("missionStepText", stepText),
            ("promptRoot", promptRoot.gameObject),
            ("promptText", promptText));
    }

    /// <summary>Thanh mau quai: container trai het HUD + mot thanh mau mau (dang tat).</summary>
    private static void BuildEnemyBars(RectTransform hud, TMP_FontAsset font)
    {
        RectTransform container = Nhi_UITheme.Rect(hud, "EnemyHealthBars");
        Nhi_UITheme.Stretch(container);
        container.SetAsFirstSibling(); // nam duoi cac phan HUD khac
        Nhi_EnemyHealthBars bars = container.gameObject.AddComponent<Nhi_EnemyHealthBars>();

        Nhi_EnemyBarView view = BuildEnemyBarTemplate(container, font);
        Assign(bars, ("template", view));
    }

    /// <summary>
    /// Menu "Window > Nhi Tools > Cap nhat thanh mau quai": chi thay thanh mau quai mau trong
    /// prefab Nhi_GameUI (giu nguyen cac phan khac cua Canvas).
    /// </summary>
    [MenuItem("Window/Nhi Tools/Cap nhat thanh mau quai")]
    public static void RebuildEnemyBar()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("NhiGameUIBuilder: hay thoat Play mode truoc.");
            return;
        }
        if (!File.Exists(PrefabPath))
        {
            Debug.LogWarning("NhiGameUIBuilder: chua co prefab Nhi_GameUI, hay chay \"Window > Nhi Tools > Tao UI Canvas\" truoc.");
            return;
        }

        EnsureSprites();
        TMP_FontAsset font = FindSceneFont();
        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Nhi_EnemyHealthBars bars = contents.GetComponentInChildren<Nhi_EnemyHealthBars>(true);
            if (!bars)
            {
                Debug.LogError("NhiGameUIBuilder: prefab khong co Nhi_EnemyHealthBars.");
                return;
            }

            if (new SerializedObject(bars).FindProperty("template").objectReferenceValue is Nhi_EnemyBarView old)
                Object.DestroyImmediate(old.gameObject);

            Nhi_EnemyBarView view = BuildEnemyBarTemplate((RectTransform)bars.transform, font);
            SetLayer(view.transform, UiLayer);
            Assign(bars, ("template", view));
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            Debug.Log("NhiGameUIBuilder: da cap nhat thanh mau quai (4 o) trong prefab Nhi_GameUI.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    /// <summary>
    /// Component "Enemy Health Bar / Full" (Figma), chia 4 o thay vi 5.
    /// Don vi thiet ke, phong to 1.5 lan cho canvas 1920x1080.
    ///   Ten : nen #4C1D95 bo 4, pl 6 / pr 8 / py 1, icon ke dich 16 + chu 13 dam.
    ///   Track: nen #3B1E0C, vien 1.5 #DDD6FE, bo 3, padding 2, o 26x8 cach 2, bo 1.
    /// </summary>
    private static Nhi_EnemyBarView BuildEnemyBarTemplate(RectTransform container, TMP_FontAsset font)
    {
        const int segmentCount = 4;
        const float segmentWidth = 26f, segmentHeight = 8f, gap = 2f, padding = 2f, border = 1.5f;
        float trackWidth = border * 2f + padding * 2f + segmentCount * segmentWidth + (segmentCount - 1) * gap;
        float trackHeight = border * 2f + padding * 2f + segmentHeight;

        RectTransform root = Nhi_UITheme.Rect(container, "EnemyBarTemplate");
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0f);
        root.sizeDelta = new Vector2(trackWidth, 20f + 4f + trackHeight);
        root.localScale = Vector3.one * 1.5f;

        // --- Ten: tu co theo do dai chu
        RectTransform tag = Nhi_UITheme.Rect(root, "Tên");
        tag.anchorMin = tag.anchorMax = tag.pivot = new Vector2(0.5f, 1f);
        tag.anchoredPosition = Vector2.zero;
        Rounded(tag, Nhi_UITheme.Hex("4C1D95"), 4f);
        HorizontalLayoutGroup layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(6, 8, 1, 1);
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = tag.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform icon = Nhi_UITheme.Rect(tag, "Map Marker");
        RawImage iconImage = icon.gameObject.AddComponent<RawImage>();
        iconImage.raycastTarget = false;
        iconImage.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerPath);
        LayoutElement iconLayout = icon.gameObject.AddComponent<LayoutElement>();
        iconLayout.preferredWidth = iconLayout.preferredHeight = 16f;

        TMP_Text nameText = Nhi_UITheme.Text(tag, "Name", font, 13f, Color.white, TextAlignmentOptions.Left, true);
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.characterSpacing = 1f;
        nameText.text = "Cáo hoang";
        nameText.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

        // --- Track: vien tim nhat, nen nau, cac o
        RectTransform track = Nhi_UITheme.Rect(root, "Track");
        track.anchorMin = track.anchorMax = track.pivot = new Vector2(0.5f, 0f);
        track.anchoredPosition = Vector2.zero;
        track.sizeDelta = new Vector2(trackWidth, trackHeight);
        Rounded(track, Nhi_UITheme.Hex("DDD6FE"), 3f);

        RectTransform inner = Nhi_UITheme.Rect(track, "Fill");
        Nhi_UITheme.Stretch(inner, border);
        Rounded(inner, Ink, 1.5f);

        Image[] segments = new Image[segmentCount];
        for (int i = 0; i < segmentCount; i++)
        {
            RectTransform segment = Nhi_UITheme.Rect(track, $"Seg {i + 1}");
            MiddleLeft(segment, border + padding + i * (segmentWidth + gap), segmentWidth, segmentHeight);
            segments[i] = Rounded(segment, Nhi_UITheme.Hex("8B5CF6"), 1f);
        }

        Nhi_EnemyBarView view = root.gameObject.AddComponent<Nhi_EnemyBarView>();
        SerializedObject serialized = new(view);
        serialized.FindProperty("nameText").objectReferenceValue = nameText;
        SerializedProperty list = serialized.FindProperty("segments");
        list.arraySize = segmentCount;
        for (int i = 0; i < segmentCount; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = segments[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();

        root.gameObject.SetActive(false);
        return view;
    }

    /// <summary>
    /// Component "HUD Health Bar" (Figma), don vi thiet ke 440 x 120, phong to 1.25
    /// cho canvas 1920x1080.
    /// </summary>
    private static Nhi_HudHealthBar BuildHealthBar(RectTransform hud, TMP_FontAsset font)
    {
        RectTransform root = Nhi_UITheme.Rect(hud, "HUD Health Bar");
        Nhi_UITheme.Place(root, new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(500f, 120f));
        root.localScale = Vector3.one * 1.25f;

        // --- Plate: left 68, top 30, cao 56, bo tron hoan toan
        RectTransform plate = Nhi_UITheme.Rect(root, "Plate");
        TopLeft(plate, 68f, 30f, 430f, 56f);
        Image plateBorder = Rounded(plate, Sand, 28f);

        RectTransform plateInner = Nhi_UITheme.Rect(plate, "Fill");
        Nhi_UITheme.Stretch(plateInner, 2f);
        Rounded(plateInner, Ink, 26f);

        // Icon tim 28px
        RectTransform heart = Nhi_UITheme.Rect(plate, "Icon/heart");
        MiddleLeft(heart, 74f, 28f, 28f);
        RawImage heartImage = heart.gameObject.AddComponent<RawImage>();
        heartImage.raycastTarget = false;
        heartImage.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(HeartPath);

        // Thanh: 200 x 26, nen kem, vien nau 3px
        RectTransform barRect = Nhi_UITheme.Rect(plate, "Bar");
        MiddleLeft(barRect, 114f, 200f, 26f);
        Rounded(barRect, Ink, 13f);
        RectTransform track = Nhi_UITheme.Rect(barRect, "Track");
        Nhi_UITheme.Stretch(track, 3f);
        Rounded(track, Sand, 10f);
        track.gameObject.AddComponent<Mask>().showMaskGraphic = true;

        // Fill do, bong trong: duoi #8E1518 4px, tren trang 50% 4px
        RectTransform fill = Nhi_UITheme.Rect(track, "Fill");
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(0f, 0.5f);
        fill.anchoredPosition = Vector2.zero;
        fill.sizeDelta = new Vector2(194f, 0f);
        Rounded(fill, RedBase, 10f);
        fill.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        Band(fill, "InsetBottom", RedDark, true);
        Band(fill, "InsetTop", new Color(1f, 1f, 1f, 0.5f), false);

        // So mau: 22px, dam, trang, bong nau (0, 2)
        TMP_Text valueShadow = ValueText(plate, font, "ValueShadow", Ink, -2f);
        TMP_Text valueText = ValueText(plate, font, "Value", Color.white, 0f);

        // --- Mini Face: 112px tai (4, 4), nam tren plate
        RectTransform shadow = Nhi_UITheme.Rect(root, "MiniFaceShadow");
        TopLeft(shadow, 4f, 13f, 112f, 112f);
        Circle(shadow, Ink);

        RectTransform face = Nhi_UITheme.Rect(root, "Mini Face");
        TopLeft(face, 4f, 4f, 112f, 112f);
        Image faceRing = Circle(face, Sun);

        RectTransform clip = Nhi_UITheme.Rect(face, "Clip");
        Nhi_UITheme.Stretch(clip, 6f);
        Circle(clip, Color.white);
        clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;

        RectTransform photo = Nhi_UITheme.Rect(clip, "Photo");
        Nhi_UITheme.Stretch(photo);
        RawImage photoImage = photo.gameObject.AddComponent<RawImage>();
        photoImage.raycastTarget = false;
        photoImage.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(FacePath);

        RectTransform hurt = Nhi_UITheme.Rect(clip, "Hurt");
        Nhi_UITheme.Stretch(hurt);
        Image hurtOverlay = hurt.gameObject.AddComponent<Image>();
        hurtOverlay.color = HurtTint;
        hurtOverlay.raycastTarget = false;
        hurtOverlay.enabled = false;

        Nhi_HudHealthBar bar = root.gameObject.AddComponent<Nhi_HudHealthBar>();
        Assign(bar,
            ("fill", fill),
            ("valueText", valueText),
            ("valueShadow", valueShadow),
            ("plateBorder", plateBorder),
            ("plateInner", plateInner),
            ("faceRing", faceRing),
            ("hurtOverlay", hurtOverlay));
        return bar;
    }

    private const string RewardMapPath = Folder + "/Reward_Map.png";
    private const string RewardKeyPath = Folder + "/Reward_Key.png";
    private const string RewardChestPath = Folder + "/Reward_Chest.png";
    private const string SunlightPath = Folder + "/Win_Sunlight.png";
    private static readonly Color SlotFill = Nhi_UITheme.Hex("FFFAEE");

    /// <summary>
    /// Menu "Window > Nhi Tools > Cap nhat man chien thang": chi thay WinScreen trong prefab
    /// Nhi_GameUI (giu nguyen HUD, minimap, man that bai).
    /// </summary>
    [MenuItem("Window/Nhi Tools/Cap nhat man thang - thua")]
    public static void RebuildWinScreen()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("NhiGameUIBuilder: hay thoat Play mode truoc.");
            return;
        }
        if (!File.Exists(PrefabPath))
        {
            Debug.LogWarning("NhiGameUIBuilder: chua co prefab Nhi_GameUI, hay chay \"Window > Nhi Tools > Tao UI Canvas\" truoc.");
            return;
        }

        EnsureSprites();
        TMP_FontAsset font = FindSceneFont();
        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Nhi_GameUI ui = contents.GetComponent<Nhi_GameUI>();
            Transform old = contents.transform.Find("WinScreen");
            int index = old ? old.GetSiblingIndex() : contents.transform.childCount;
            if (old)
                Object.DestroyImmediate(old.gameObject);

            BuildWinScreen(contents.transform, font, ui);
            Transform created = contents.transform.Find("WinScreen");
            created.SetSiblingIndex(index);
            SetLayer(created, UiLayer);

            // Man that bai: dung lai cung luc (chu hoi sinh + dem nguoc).
            Transform oldLose = contents.transform.Find("LoseScreen");
            int loseIndex = oldLose ? oldLose.GetSiblingIndex() : contents.transform.childCount;
            if (oldLose)
                Object.DestroyImmediate(oldLose.gameObject);
            BuildLoseScreen(contents.transform, font, ui);
            Transform lose = contents.transform.Find("LoseScreen");
            lose.SetSiblingIndex(loseIndex);
            SetLayer(lose, UiLayer);
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            Debug.Log("NhiGameUIBuilder: da cap nhat man chien thang + that bai trong prefab Nhi_GameUI.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    /// <summary>
    /// "Chien thang · Hoan thien" (Figma): anh nang sau tieu de, HOAN THANH KHU VUC,
    /// the "Phan thuong nhan duoc" voi 3 o (manh ban do, chia khoa, ruong kho bau), 2 nut.
    /// </summary>
    private static void BuildWinScreen(Transform canvas, TMP_FontAsset font, Nhi_GameUI ui)
    {
        foreach (string path in new[] { RewardMapPath, RewardKeyPath, RewardChestPath, SunlightPath })
            ConfigureSprite(path, Vector4.zero);

        GameObject screen = Overlay(canvas, "WinScreen", Nhi_UITheme.Overlay);
        Transform root = screen.transform;

        // Anh nang: vang toa sang phia sau tieu de
        RectTransform sunRect = Nhi_UITheme.Rect(root, "AnhNang");
        Nhi_UITheme.Place(sunRect, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1500f, 900f));
        Image sun = sunRect.gameObject.AddComponent<Image>();
        sun.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SunlightPath);
        sun.color = new Color(1f, 1f, 1f, 0.75f);
        sun.raycastTarget = false;

        RectTransform content = Nhi_UITheme.Rect(root, "NoiDung");
        Nhi_UITheme.Stretch(content);

        TMP_Text title = Nhi_UITheme.Text(content, "Title", font, 104, Nhi_UITheme.Gold, TextAlignmentOptions.Center, true);
        title.text = "HOÀN THÀNH KHU VỰC";
        Nhi_UITheme.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 320f), new Vector2(1500f, 140f));
        Nhi_UITheme.AddTitleOutline(title, Nhi_UITheme.Brown);

        TMP_Text subtitle = Nhi_UITheme.Text(content, "Subtitle", font, 34, Color.white, TextAlignmentOptions.Center, true);
        subtitle.text = "Bạn đã khám phá hết khu vực này!";
        Nhi_UITheme.Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 232f), new Vector2(1400f, 56f));

        Image card = Nhi_UITheme.Panel(content, "RewardCard", Nhi_UITheme.Cream, Nhi_UITheme.Brown, 6f);
        RectTransform cardRect = (RectTransform)card.transform.parent;
        Nhi_UITheme.Place(cardRect, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(640f, 330f));

        TMP_Text header = Nhi_UITheme.Text(cardRect, "Header", font, 28, Nhi_UITheme.BrownSoft, TextAlignmentOptions.Center, true);
        header.text = "PHẦN THƯỞNG NHẬN ĐƯỢC";
        Nhi_UITheme.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(600f, 44f));

        TMP_Text maps = RewardSlot(cardRect, font, "Mảnh bản đồ", RewardMapPath, -190f);
        TMP_Text keys = RewardSlot(cardRect, font, "Chìa khóa", RewardKeyPath, 0f);
        TMP_Text chests = RewardSlot(cardRect, font, "Rương kho báu", RewardChestPath, 190f);

        Button replay = Nhi_UITheme.Button(content, "ReplayButton", "CHƠI LẠI", font, Nhi_UITheme.Blue, Color.white, null);
        Nhi_UITheme.Place((RectTransform)replay.transform, new Vector2(0.5f, 0.5f), new Vector2(-190f, -250f), new Vector2(340f, 96f));

        Button next = Nhi_UITheme.Button(content, "ContinueButton", "TIẾP TỤC", font, Nhi_UITheme.Yellow, Nhi_UITheme.Brown, null);
        Nhi_UITheme.Place((RectTransform)next.transform, new Vector2(0.5f, 0.5f), new Vector2(190f, -250f), new Vector2(340f, 96f));

        TMP_Text hint = Nhi_UITheme.Text(content, "Hint", font, 24, new Color(1f, 1f, 1f, 0.85f));
        hint.text = "Tự động sang màn tiếp theo sau 5 giây";
        Nhi_UITheme.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(800f, 40f));

        screen.SetActive(false);
        Assign(ui,
            ("winScreen", screen),
            ("winMaps", maps),
            ("winKeys", keys),
            ("winChests", chests),
            ("replayButton", replay),
            ("continueButton", next));
    }

    /// <summary>O phan thuong: khung vuong + icon, nhan so luong "x1" o goc duoi phai, ten ben duoi.</summary>
    private static TMP_Text RewardSlot(RectTransform card, TMP_FontAsset font, string label, string iconPath, float x)
    {
        RectTransform slotRoot = Nhi_UITheme.Rect(card, label);
        Nhi_UITheme.Place(slotRoot, new Vector2(0.5f, 0.5f), new Vector2(x, -22f), new Vector2(170f, 210f));

        Image box = Nhi_UITheme.Panel(slotRoot, "Khung", SlotFill, Nhi_UITheme.Brown, 5f);
        RectTransform boxRect = (RectTransform)box.transform.parent;
        Nhi_UITheme.Place(boxRect, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(140f, 140f));

        RectTransform iconRect = Nhi_UITheme.Rect(boxRect, "Icon");
        Nhi_UITheme.Place(iconRect, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(100f, 100f));
        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Image badge = Nhi_UITheme.Panel(boxRect, "SoLuong", Nhi_UITheme.Brown, Nhi_UITheme.Brown, 0f);
        RectTransform badgeRect = (RectTransform)badge.transform.parent;
        Nhi_UITheme.Place(badgeRect, new Vector2(1f, 0f), new Vector2(-6f, 6f), new Vector2(52f, 32f));
        TMP_Text count = Nhi_UITheme.Text(badgeRect, "Text", font, 22, Color.white, TextAlignmentOptions.Center, true);
        count.text = "x1";
        Nhi_UITheme.Stretch(count.rectTransform);

        TMP_Text caption = Nhi_UITheme.Text(slotRoot, "Caption", font, 24, Nhi_UITheme.Brown);
        caption.text = label;
        Nhi_UITheme.Place(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(200f, 40f));
        return count;
    }
    /// <summary>"That bai": nen toi, THAT BAI do, vat pham da thu thap, THU LAI.</summary>
    private static void BuildLoseScreen(Transform canvas, TMP_FontAsset font, Nhi_GameUI ui)
    {
        GameObject screen = Overlay(canvas, "LoseScreen", Nhi_UITheme.DefeatOverlay);
        Transform root = screen.transform;

        TMP_Text title = Nhi_UITheme.Text(root, "Title", font, 120, Nhi_UITheme.Red, TextAlignmentOptions.Center, true);
        title.text = "THẤT BẠI";
        Nhi_UITheme.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1200f, 150f));
        Nhi_UITheme.AddTitleOutline(title, Nhi_UITheme.Brown);

        TMP_Text message = Nhi_UITheme.Text(root, "Message", font, 34, Color.white);
        message.text = "Vật phẩm và nhiệm vụ đã hoàn thành vẫn được giữ nguyên.";
        Nhi_UITheme.Place(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(1300f, 110f));

        TMP_Text collectedHeader = Nhi_UITheme.Text(root, "CollectedHeader", font, 24, Nhi_UITheme.Gold, TextAlignmentOptions.Center, true);
        collectedHeader.text = "VẬT PHẨM ĐÃ THU THẬP";
        Nhi_UITheme.Place(collectedHeader.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(600f, 40f));

        TMP_Text stats = Nhi_UITheme.Pill(root, "Collected", font, 30, out RectTransform statsPill);
        stats.text = "Rương 0/3   |   Nhiệm vụ 0/5";
        Nhi_UITheme.Place(statsPill, new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(520f, 60f));

        Button retry = Nhi_UITheme.Button(root, "RetryButton", "HỒI SINH", font, Nhi_UITheme.Yellow, Nhi_UITheme.Brown, null);
        Nhi_UITheme.Place((RectTransform)retry.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(420f, 96f));

        TMP_Text hint = Nhi_UITheme.Text(root, "Hint", font, 24, new Color(1f, 1f, 1f, 0.75f));
        hint.text = "Hồi sinh tại chỗ sau 5 giây  (nhấn R để hồi sinh ngay)";
        Nhi_UITheme.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -235f), new Vector2(800f, 40f));

        screen.SetActive(false);
        Assign(ui,
            ("loseScreen", screen),
            ("loseMessage", message),
            ("loseStats", stats),
            ("retryButton", retry));
    }

    // ------------------------------------------------------------ scene co san

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include))
            return;

        GameObject eventSystem = new("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        Undo.RegisterCreatedObjectUndo(eventSystem, "Tao EventSystem");
    }

    /// <summary>Ap giao dien the kem / vien nau cho bang nhiem vu va bang cau do trong scene.</summary>
    private static void RestyleScenePanels()
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.scene.IsValid() && candidate.name == "MissionPanel_Nhi")
                Restyle(candidate);
        }

        foreach (Nhi_PurpleStoneQuiz quiz in Object.FindObjectsByType<Nhi_PurpleStoneQuiz>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedProperty panel = new SerializedObject(quiz).FindProperty("quizPanel");
            if (panel?.objectReferenceValue is GameObject quizPanel)
                Restyle(quizPanel);
        }
    }

    private static void Restyle(GameObject panel)
    {
        Undo.RegisterFullObjectHierarchyUndo(panel, "Ap giao dien bang");
        Nhi_UITheme.RestylePanel(panel);
        foreach (Component component in panel.GetComponentsInChildren<Component>(true))
        {
            if (!component)
                continue;
            EditorUtility.SetDirty(component);
            if (PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
    }

    // ---------------------------------------------------------------- tien ich

    private static void Assign(Object target, params (string field, Object value)[] values)
    {
        SerializedObject serialized = new(target);
        foreach ((string field, Object value) in values)
        {
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"NhiGameUIBuilder: {target.GetType().Name} khong co truong '{field}'.");
                continue;
            }
            property.objectReferenceValue = value;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject Overlay(Transform canvas, string name, Color color)
    {
        RectTransform rect = Nhi_UITheme.Rect(canvas, name);
        Nhi_UITheme.Stretch(rect);
        rect.gameObject.AddComponent<Image>().color = color;
        return rect.gameObject;
    }

    private static TMP_Text ValueText(RectTransform plate, TMP_FontAsset font, string name, Color color, float offsetY)
    {
        TMP_Text text = Nhi_UITheme.Text(plate, name, font, 22f, color, TextAlignmentOptions.Left, true);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.characterSpacing = 1.5f;
        text.text = "100/100";
        MiddleLeft(text.rectTransform, 326f, 96f, 26f);
        text.rectTransform.anchoredPosition += new Vector2(0f, offsetY);
        return text;
    }

    private static void Band(RectTransform parent, string name, Color color, bool bottom)
    {
        RectTransform band = Nhi_UITheme.Rect(parent, name);
        band.anchorMin = new Vector2(0f, bottom ? 0f : 1f);
        band.anchorMax = new Vector2(1f, bottom ? 0f : 1f);
        band.pivot = new Vector2(0.5f, bottom ? 0f : 1f);
        band.anchoredPosition = Vector2.zero;
        band.sizeDelta = new Vector2(0f, 4f);
        Image image = band.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    /// <summary>Image bo goc voi ban kinh goc (don vi thiet ke).</summary>
    private static Image Rounded(RectTransform rect, Color color, float radius)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = Nhi_UITheme.Rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = Nhi_UITheme.RoundedRadius / Mathf.Max(1f, radius);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Image Circle(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = Nhi_UITheme.Circle;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void TopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void MiddleLeft(RectTransform rect, float x, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void SetLayer(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root)
            SetLayer(child, layer);
    }
}
#endif
