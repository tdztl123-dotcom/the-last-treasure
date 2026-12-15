using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Phong cach "Toon UI Kit" lay tu file Figma "Ui game":
/// the mau kem, vien nau dam bo goc, nut vang / xanh, chu tieu de co vien.
/// Cac ham o day duoc cong cu Editor "Window > Nhi Tools > Tao UI Canvas" (NhiGameUIBuilder)
/// dung de dung Canvas trong scene; luc choi game UI khong con tao bang code.
/// </summary>
public static class Nhi_UITheme
{
    // Bang mau (lay mau tu thiet ke Figma)
    public static readonly Color Cream = Hex("FFF4DC");
    public static readonly Color CreamDark = Hex("F4E2B8");
    public static readonly Color Brown = Hex("3A2416");
    public static readonly Color BrownSoft = Hex("7A5A3A");
    public static readonly Color HudDark = new(0.16f, 0.1f, 0.07f, 0.82f);
    public static readonly Color Yellow = Hex("FFC83D");
    public static readonly Color Blue = Hex("2F8FE0");
    public static readonly Color Red = Hex("E8453C");
    public static readonly Color HealthRed = Hex("E53935");
    public static readonly Color Gold = Hex("FFD54A");
    public static readonly Color Overlay = new(0.05f, 0.08f, 0.12f, 0.6f);
    public static readonly Color DefeatOverlay = new(0.12f, 0.07f, 0.04f, 0.72f);

    private static Sprite rounded;

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    /// <summary>Duong dan (Resources) cua sprite bo goc / tron da luu thanh file PNG.</summary>
    public const string RoundedSpritePath = "Nhi_UI/UI_Rounded";
    public const string CircleSpritePath = "Nhi_UI/UI_Circle";

    /// <summary>
    /// Dung sprite la file trong project (cong cu Editor goi truoc khi dung Canvas,
    /// de prefab luu duoc tham chieu toi sprite).
    /// </summary>
    public static void UseSprites(Sprite roundedSprite, Sprite circleSprite)
    {
        rounded = roundedSprite;
        circle = circleSprite;
    }

    /// <summary>Kich thuoc va ban kinh goc cua sprite bo goc (9-slice).</summary>
    public const int RoundedSize = 64;
    public const float RoundedRadius = 20f;

    /// <summary>Sprite bo goc (9-slice): uu tien file PNG trong Resources, neu khong co thi tao bang code.</summary>
    public static Sprite Rounded
    {
        get
        {
            if (rounded)
                return rounded;

            rounded = Resources.Load<Sprite>(RoundedSpritePath);
            if (rounded)
                return rounded;

            Texture2D texture = CreateRoundedTexture();
            rounded = Sprite.Create(texture, new Rect(0, 0, RoundedSize, RoundedSize), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, Vector4.one * RoundedRadius);
            return rounded;
        }
    }

    /// <summary>Texture trang bo goc 64x64, goc 20px (dung de luu file PNG hoac tao sprite).</summary>
    public static Texture2D CreateRoundedTexture()
    {
        const int size = RoundedSize;
        const float radius = RoundedRadius;
        Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    public static readonly Color Purple = Hex("5B3FA8");

    private static Sprite circle;

    /// <summary>Sprite hinh tron (khung avatar, mat na anh): uu tien file PNG trong Resources.</summary>
    public static Sprite Circle
    {
        get
        {
            if (circle)
                return circle;

            circle = Resources.Load<Sprite>(CircleSpritePath);
            if (circle)
                return circle;

            Texture2D texture = CreateCircleTexture();
            circle = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            return circle;
        }
    }

    /// <summary>Texture trang hinh tron 128x128.</summary>
    public static Texture2D CreateCircleTexture()
    {
        const int size = 128;
        Texture2D texture = new(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color32[] pixels = new Color32[size * size];
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d) * 255));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    // ---------------------------------------------------------------- layout

    public static RectTransform Rect(Transform parent, string name)
    {
        GameObject go = new(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    // ------------------------------------------------------------- thanh phan

    /// <summary>Khung bo goc: lop vien nau ben ngoai + lop mau ben trong.</summary>
    public static Image Panel(Transform parent, string name, Color fill, Color border, float borderWidth = 5f)
    {
        RectTransform outer = Rect(parent, name);
        Image outline = outer.gameObject.AddComponent<Image>();
        outline.sprite = Rounded;
        outline.type = Image.Type.Sliced;
        outline.color = border;

        RectTransform inner = Rect(outer, "Fill");
        Stretch(inner, borderWidth);
        Image fillImage = inner.gameObject.AddComponent<Image>();
        fillImage.sprite = Rounded;
        fillImage.type = Image.Type.Sliced;
        fillImage.color = fill;
        fillImage.raycastTarget = false;
        return fillImage;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool bold = false)
    {
        TextMeshProUGUI text = Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
        if (font)
            text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        if (bold)
            text.fontStyle = FontStyles.Bold;
        return text;
    }

    /// <summary>Chu tieu de lon co vien dam (HOAN THANH KHU VUC / THAT BAI).</summary>
    /// <remarks>
    /// Ve vien bang 8 ban sao chu mau nau dat phia sau, de dung duoc voi moi
    /// font (khong phu thuoc shader cua font).
    /// </remarks>
    public static void AddTitleOutline(TMP_Text text, Color outline, float thickness = 5f)
    {
        Transform parent = text.transform.parent;
        int index = text.transform.GetSiblingIndex();
        RectTransform source = text.rectTransform;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            TMP_Text copy = Object.Instantiate(text, parent);
            copy.name = text.name + "_Outline";
            copy.color = outline;
            RectTransform rect = copy.rectTransform;
            rect.anchorMin = source.anchorMin;
            rect.anchorMax = source.anchorMax;
            rect.pivot = source.pivot;
            rect.sizeDelta = source.sizeDelta;
            rect.anchoredPosition = source.anchoredPosition +
                new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * thickness;
            copy.transform.SetSiblingIndex(index);
        }
    }

    public static Button Button(Transform parent, string name, string label, TMP_FontAsset font, Color fill,
        Color labelColor, UnityAction onClick)
    {
        Image background = Panel(parent, name, fill, Brown, 5f);
        GameObject root = background.transform.parent.gameObject;
        root.GetComponent<Image>().raycastTarget = true;

        Button button = root.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        button.colors = colors;
        if (onClick != null)
            button.onClick.AddListener(onClick);

        TextMeshProUGUI text = Text(root.transform, "Label", font, 38, labelColor, TextAlignmentOptions.Center, true);
        text.text = label;
        Stretch(text.rectTransform);
        return button;
    }

    /// <summary>Nhan "[E] Hanh dong" kieu vien thuoc (pill) mau toi.</summary>
    public static TextMeshProUGUI Pill(Transform parent, string name, TMP_FontAsset font, float fontSize,
        out RectTransform root)
    {
        Image fill = Panel(parent, name, HudDark, Brown, 3f);
        root = (RectTransform)fill.transform.parent;
        TextMeshProUGUI text = Text(root, "Text", font, fontSize, Color.white, TextAlignmentOptions.Center, true);
        Stretch(text.rectTransform, 6f);
        return text;
    }

    /// <summary>Ap phong cach the kem / vien nau cho UI cu dang co trong scene.</summary>
    public static void RestylePanel(GameObject panel)
    {
        if (!panel)
            return;

        if (panel.TryGetComponent(out Image image))
        {
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.color = Cream;
        }

        if (panel.TryGetComponent(out Outline outline))
        {
            outline.effectColor = Brown;
            outline.effectDistance = new Vector2(5f, -5f);
        }

        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
        {
            if (button.TryGetComponent(out Image buttonImage))
            {
                buttonImage.sprite = Rounded;
                buttonImage.type = Image.Type.Sliced;
                buttonImage.color = Yellow;
            }

            if (button.TryGetComponent(out Outline buttonOutline))
            {
                buttonOutline.effectColor = Brown;
                buttonOutline.effectDistance = new Vector2(3f, -3f);
            }
        }

        foreach (Graphic text in panel.GetComponentsInChildren<Graphic>(true))
        {
            if (text is TMP_Text || text is UnityEngine.UI.Text)
                text.color = text.name.StartsWith("Phan hoi") ? Red : Brown;
        }
    }
}
