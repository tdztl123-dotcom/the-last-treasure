using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PirateSurvival
{
    /// <summary>
    /// Bộ style "Toon UI Kit" theo thiết kế Figma: khung nâu đậm bo tròn viền kem,
    /// thẻ kem viền nâu, nút vàng / xanh / đỏ / xám có viền nâu và bóng đổ.
    /// Sprite bo góc được vẽ bằng code (9-slice) nên không cần ảnh ngoài.
    /// </summary>
    public static class ToonUI
    {
        public static readonly Color Brown = new Color32(58, 35, 19, 255);
        public static readonly Color BrownSoft = new Color32(58, 35, 19, 235);
        public static readonly Color Cream = new Color32(255, 243, 217, 255);
        public static readonly Color CreamDark = new Color32(242, 221, 176, 255);
        public static readonly Color Gold = new Color32(255, 197, 49, 255);
        public static readonly Color Orange = new Color32(201, 113, 26, 255);
        public static readonly Color Blue = new Color32(43, 143, 216, 255);
        public static readonly Color Red = new Color32(229, 64, 60, 255);
        public static readonly Color Green = new Color32(59, 181, 74, 255);
        public static readonly Color Grey = new Color32(167, 177, 187, 255);
        public static readonly Color Track = new Color32(30, 17, 9, 255);

        static Font font;
        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.Load<Font>("UI/ToonFont");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>Sprite bo góc có viền, 9-slice. radius/border tính theo pixel của texture 64×64.</summary>
        public static Sprite Rounded(Color fill, Color border, int radius = 22, int borderWidth = 4)
        {
            string key = ColorUtility.ToHtmlStringRGBA(fill) + ColorUtility.ToHtmlStringRGBA(border) + radius + "_" + borderWidth;
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Toon_" + key };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // Khoảng cách có dấu tới cạnh hình chữ nhật bo góc.
                    float cx = Mathf.Max(Mathf.Abs(x + .5f - N / 2f) - (N / 2f - radius), 0);
                    float cy = Mathf.Max(Mathf.Abs(y + .5f - N / 2f) - (N / 2f - radius), 0);
                    float d = Mathf.Sqrt(cx * cx + cy * cy) - radius; // <0 bên trong
                    float outer = Mathf.Clamp01(.5f - d);
                    float inner = Mathf.Clamp01(.5f - (d + borderWidth));
                    Color c = Color.Lerp(border, fill, borderWidth > 0 ? inner : 1);
                    c.a *= outer;
                    px[y * N + x] = c;
                }
            tex.SetPixels(px); tex.Apply();
            int b = radius + 2;
            s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            cache[key] = s;
            return s;
        }

        static Sprite circle;
        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(N / 2f, N / 2f)) - (N / 2f - 1);
                        px[y * N + x] = new Color(1, 1, 1, Mathf.Clamp01(.5f - d));
                    }
                tex.SetPixels(px); tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100);
                return circle;
            }
        }

        static Sprite heart;
        /// <summary>Hình trái tim trắng (tô màu bằng Image.color).</summary>
        public static Sprite Heart
        {
            get
            {
                if (heart != null) return heart;
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        // Phương trình trái tim (x²+y²−1)³ − x²y³ ≤ 0, lấy mẫu 4× để mịn cạnh.
                        float a = 0;
                        for (int sy = 0; sy < 2; sy++)
                            for (int sx = 0; sx < 2; sx++)
                            {
                                float u = ((x + .25f + sx * .5f) / N - .5f) * 2.6f, v = ((y + .25f + sy * .5f) / N - .45f) * 2.6f;
                                float q = u * u + v * v - 1;
                                if (q * q * q - u * u * v * v * v <= 0) a += .25f;
                            }
                        px[y * N + x] = new Color(1, 1, 1, a);
                    }
                tex.SetPixels(px); tex.Apply();
                heart = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100);
                return heart;
            }
        }

        public static void Shape(Image img, Color fill, Color border, int radius = 22, int borderWidth = 4, bool shadow = true)
        {
            if (img == null) return;
            img.sprite = Rounded(fill, border, radius, borderWidth);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.6f;
            img.color = Color.white;
            if (shadow && img.GetComponent<Shadow>() == null)
            {
                var sh = img.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, .35f);
                sh.effectDistance = new Vector2(0, -5);
            }
        }

        /// <summary>Khung HUD: nâu đậm, viền kem.</summary>
        public static void DarkPanel(Image img) { Shape(img, BrownSoft, Cream, 24, 4); }
        /// <summary>Thẻ kem viền nâu (bảng menu, hộp thoại).</summary>
        public static void CreamCard(Image img) { Shape(img, Cream, Brown, 24, 5); }

        public enum ButtonKind { Yellow, Blue, Red, Grey, Cream }

        public static void StyleButton(Button b, ButtonKind kind)
        {
            if (b == null) return;
            var img = b.GetComponent<Image>();
            Color fill = kind == ButtonKind.Yellow ? Gold : kind == ButtonKind.Blue ? Blue : kind == ButtonKind.Red ? Red : kind == ButtonKind.Grey ? Grey : CreamDark;
            Shape(img, fill, Brown, 20, 4);
            b.transition = Selectable.Transition.ColorTint;
            var c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1.1f, 1.08f, 1f);
            c.pressedColor = new Color(.82f, .78f, .72f);
            c.selectedColor = Color.white;
            c.disabledColor = new Color(.62f, .62f, .62f, .75f);
            c.fadeDuration = .08f;
            b.colors = c;
            b.targetGraphic = img;
            foreach (var t in b.GetComponentsInChildren<Text>(true))
            {
                if (t.transform.parent != b.transform) continue;
                bool dark = kind == ButtonKind.Yellow || kind == ButtonKind.Cream;
                t.color = dark ? Brown : Color.white;
                t.fontStyle = FontStyle.Bold;
                if (!dark && t.GetComponent<Outline>() == null)
                {
                    var o = t.gameObject.AddComponent<Outline>();
                    o.effectColor = new Color(.1f, .05f, .02f, .6f);
                    o.effectDistance = new Vector2(1.2f, -1.2f);
                }
            }
        }

        /// <summary>Thanh tiến độ bo tròn: rãnh tối và phần đầy màu.</summary>
        public static void Bar(Image track, Image fill, Color color)
        {
            if (track != null) Shape(track, Track, Cream, 8, 2, false);
            if (fill != null) { Shape(fill, color, new Color(0, 0, 0, 0), 8, 0, false); fill.type = Image.Type.Sliced; }
        }

        /// <summary>Chuyển chữ trên nền kem sang màu nâu cho dễ đọc (bỏ qua chữ trên nút).</summary>
        public static void RecolorForCream(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Text>(true))
            {
                if (t.GetComponentInParent<Button>() != null) continue;
                var c = t.color;
                if (c.r > .9f && c.g > .9f && c.b > .9f) t.color = Brown;                       // trắng → nâu
                else if (c.r > .85f && c.g > .65f && c.b < .55f) t.color = Orange;               // vàng → cam đậm
                else t.color = new Color(Brown.r, Brown.g, Brown.b, .78f);                      // xanh nhạt → nâu nhạt
                foreach (var o in t.GetComponents<Shadow>()) Object.Destroy(o);
            }
        }

        public static void Outline(Text t, float alpha = .85f)
        {
            if (t == null || t.GetComponent<Outline>() != null) return;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(.12f, .06f, .02f, alpha);
            o.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }
}
