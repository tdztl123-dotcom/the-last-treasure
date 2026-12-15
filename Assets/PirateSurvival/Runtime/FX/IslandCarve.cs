using System.Collections.Generic;
using UnityEngine;

namespace PirateSurvival
{
    /// <summary>
    /// Chữ và hình khắc chìm vào bề mặt vật: nét tối trong lòng rãnh, viền sáng ở mép dưới-phải
    /// tạo cảm giác lõm xuống. Nằm sát mặt vật, không quay theo camera, không xuyên tường.
    /// </summary>
    public static class IslandCarve
    {
        public static readonly Color Groove = new Color(.11f, .07f, .04f, .88f);
        public static readonly Color Rim = new Color(1f, .95f, .85f, .38f);
        public static readonly Color TextGroove = new Color(.06f, .035f, .02f, 1f);
        static Shader shader;
        static Material textDark, textRim;
        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();

        static Shader Shader_ { get { if (shader == null) shader = Resources.Load<Shader>("CarvedSurface"); if (shader == null) shader = Shader.Find("PirateSurvival/CarvedSurface"); return shader; } }

        static Material TextMat(bool rim)
        {
            var m = rim ? textRim : textDark;
            if (m != null) return m;
            m = new Material(Shader_); m.mainTexture = ToonUI.Font.material.mainTexture; m.SetFloat("_TexRGB", 0);
            m.renderQueue = rim ? 3001 : 3002; m = IslandBuild.Persist(m, "Materials", rim ? "Khac_Chu_Vien" : "Khac_Chu_Ranh");
            if (rim) textRim = m; else textDark = m;
            return m;
        }

        /// <summary>Khắc chữ lên mặt có pháp tuyến <paramref name="normal"/> (hướng ra ngoài), tâm chữ tại <paramref name="center"/>.</summary>
        public static Transform Text(Transform parent, Vector3 center, Vector3 normal, Vector3 up, string text, float height, Color? groove = null)
        {
            var root = new GameObject("Khac_" + text.Replace("\n", " ")).transform;
            root.position = center + normal.normalized * .006f; root.rotation = Quaternion.LookRotation(-normal, up);
            root.SetParent(parent, true);
            // Viền sáng lệch xuống-phải một chút, nét tối nằm trên.
            var off = (Vector3.right * .035f + Vector3.down * .035f) * height;
            Layer(root, text, height, rim: true, off);
            Layer(root, text, height, rim: false, Vector3.zero, groove);
            return root;
        }
        static void Layer(Transform root, string text, float height, bool rim, Vector3 localOffset, Color? groove = null)
        {
            var g = new GameObject(rim ? "Vien" : "Ranh"); g.transform.SetParent(root, false); g.transform.localPosition = localOffset;
            var tm = g.AddComponent<TextMesh>(); tm.font = ToonUI.Font; tm.fontSize = 64; tm.fontStyle = FontStyle.Bold;
            tm.characterSize = height / 6.4f * 1.0f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.lineSpacing = .95f;
            tm.text = text; var gc = groove ?? TextGroove; gc.a = 1; tm.color = rim ? Rim : gc; // TextMesh: alpha < 1 bị nhạt hẳn trong không gian màu Linear
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = TextMat(rim);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        /// <summary>Khắc một hình (cây dừa, xác thuyền, hải đăng, đầu lâu, mỏ neo, rùa, cờ, chìa, la bàn, thuyền buồm).</summary>
        public static Transform Icon(Transform parent, Vector3 center, Vector3 normal, Vector3 up, string icon, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); IslandBuild.Kill(q.GetComponent<Collider>());
            q.name = "Khac_Hinh_" + icon;
            q.transform.position = center + normal.normalized * .006f; q.transform.rotation = Quaternion.LookRotation(-normal, up);
            q.transform.localScale = Vector3.one * size; q.transform.SetParent(parent, true);
            var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = IconMaterial(icon); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return q.transform;
        }

        static readonly Dictionary<string, Material> iconMats = new Dictionary<string, Material>();
        static Material IconMaterial(string icon)
        {
            Material m; if (iconMats.TryGetValue(icon, out m) && m != null) return m;
            m = new Material(Shader_); m.mainTexture = IconTexture(icon); m.SetFloat("_TexRGB", 1); m.color = Color.white; m.renderQueue = 3002;
            m = IslandBuild.Persist(m, "Materials", "Khac_Hinh_" + icon); iconMats[icon] = m; return m;
        }

        static Material paperMat;
        /// <summary>Tờ giấy cũ: ố vàng, mép sẫm, góc rách, vết loang và vài dòng mực đã phai.</summary>
        public static Material OldPaperMaterial()
        {
            if (paperMat != null) return paperMat;
            const int W = 128, H = 160; var px = new Color32[W * H]; var rnd = new System.Random(7);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = (x + .5f) / W, v = (y + .5f) / H;
                // Góc rách dưới-phải và mép răng cưa.
                float tear = .08f + .03f * Mathf.Sin(y * .9f) + .02f * Mathf.Sin(x * 1.7f);
                bool torn = (u + (1 - v) > 1.78f + .04f * Mathf.Sin(x * 1.3f)) || u < .012f + .01f * Mathf.Abs(Mathf.Sin(y * .7f)) || v > .99f - .012f * Mathf.Abs(Mathf.Sin(x * .9f));
                if (torn) { px[y * W + x] = new Color32(0, 0, 0, 0); continue; }
                float n = Mathf.PerlinNoise(u * 6, v * 6) * .6f + Mathf.PerlinNoise(u * 22 + 3, v * 22) * .4f;
                float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)); float burn = Mathf.Clamp01(1 - edge / tear);
                var c = Color.Lerp(new Color(.86f, .76f, .55f), new Color(.68f, .55f, .34f), n * .7f);
                c = Color.Lerp(c, new Color(.42f, .3f, .17f), burn * burn * .85f);
                float stain = Mathf.PerlinNoise(u * 3 + 11, v * 3 + 5); if (stain > .68f) c = Color.Lerp(c, new Color(.6f, .45f, .25f), (stain - .68f) * 2.2f);
                // Dòng mực phai.
                for (int l = 0; l < 7; l++) { float ly = .78f - l * .09f; float len = l == 6 ? .45f : .78f; if (Mathf.Abs(v - ly) < .007f && u > .12f && u < .12f + len && Mathf.PerlinNoise(u * 40, l) > .3f) c = Color.Lerp(c, new Color(.22f, .15f, .1f), .55f); }
                px[y * W + x] = c;
            }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(true);
            t = IslandBuild.PersistTexture(t, "Giay_Cu");
            var m = new Material(Shader_); m.mainTexture = t; m.SetFloat("_TexRGB", 1); m.color = Color.white; m.renderQueue = 3000;
            paperMat = IslandBuild.Persist(m, "Materials", "Giay_Cu"); return paperMat;
        }

        public static readonly string[] StoneIcons = { "palm", "ship", "lighthouse", "skull", "anchor", "turtle" };
        public static readonly string[] StoneIconNames = { "Cây dừa", "Thuyền buồm", "Ngọn hải đăng", "Đầu lâu", "Mỏ neo", "Rùa biển" };

        // ---------------- vẽ hình bằng hàm khoảng cách ----------------
        const int N = 128;
        public static Texture2D IconTexture(string icon)
        {
            Texture2D t; if (icons.TryGetValue(icon, out t) && t != null) return t;
            var mask = new bool[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) mask[y * N + x] = Inside(icon, (x + .5f) / N, (y + .5f) / N);
            var px = new Color32[N * N]; int e = 3;
            System.Func<int, int, bool> at = (x, y) => x >= 0 && y >= 0 && x < N && y < N && mask[y * N + x];
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                Color c;
                if (at(x, y))
                {
                    // Lòng rãnh: mép trên-trái tối hơn (bóng đổ vào rãnh), mép dưới-phải hơi sáng.
                    if (!at(x - e, y + e)) c = new Color(.05f, .03f, .02f, .95f);
                    else if (!at(x + e, y - e)) c = new Color(.32f, .24f, .17f, .9f);
                    else c = Groove;
                }
                else if (at(x - e, y + e)) c = Rim; // gờ sáng bên ngoài mép dưới-phải
                else { px[y * N + x] = clear; continue; }
                px[y * N + x] = c;
            }
            t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels32(px); t.Apply(true, !IslandBuild.EditMode); t = IslandBuild.PersistTexture(t, "Khac_" + icon); icons[icon] = t; return t;
        }

        static float Seg(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, wx = px - ax, wy = py - ay;
            float k = Mathf.Clamp01((wx * vx + wy * vy) / Mathf.Max(1e-6f, vx * vx + vy * vy));
            float dx = wx - vx * k, dy = wy - vy * k; return Mathf.Sqrt(dx * dx + dy * dy);
        }
        static bool Line(float x, float y, float ax, float ay, float bx, float by, float w) { return Seg(x, y, ax, ay, bx, by) < w; }
        static bool Circle(float x, float y, float cx, float cy, float r) { return (x - cx) * (x - cx) + (y - cy) * (y - cy) < r * r; }
        static bool Ring(float x, float y, float cx, float cy, float r, float w) { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); return Mathf.Abs(d - r) < w; }
        static bool Ellipse(float x, float y, float cx, float cy, float rx, float ry, float rot)
        {
            float c = Mathf.Cos(rot), s = Mathf.Sin(rot); float dx = x - cx, dy = y - cy; float u = dx * c + dy * s, v = -dx * s + dy * c;
            return u * u / (rx * rx) + v * v / (ry * ry) < 1;
        }
        static bool Poly(float x, float y, params float[] p)
        {
            bool inside = false; int n = p.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                if (((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) inside = !inside;
            }
            return inside;
        }

        static bool Inside(string icon, float x, float y)
        {
            switch (icon)
            {
                case "palm":
                    {
                        bool trunk = Line(x, y, .46f, .08f, .52f, .35f, .045f) || Line(x, y, .52f, .35f, .55f, .62f, .04f);
                        float tx = .55f, ty = .64f;
                        bool leaves = Ellipse(x, y, .36f, .66f, .2f, .055f, .35f) || Ellipse(x, y, .74f, .66f, .2f, .055f, -.35f)
                                   || Ellipse(x, y, .42f, .78f, .17f, .05f, -.6f) || Ellipse(x, y, .68f, .79f, .17f, .05f, .6f)
                                   || Ellipse(x, y, .27f, .55f, .14f, .045f, .9f) || Ellipse(x, y, .83f, .55f, .14f, .045f, -.9f);
                        bool nuts = Circle(x, y, tx - .03f, ty - .04f, .035f) || Circle(x, y, tx + .04f, ty - .05f, .035f);
                        bool sand = Ellipse(x, y, .5f, .08f, .3f, .04f, 0);
                        return trunk || leaves || nuts || sand;
                    }
                case "ship":
                    {
                        bool hull = Poly(x, y, .1f, .34f, .9f, .34f, .76f, .14f, .24f, .14f);
                        bool mast = Line(x, y, .5f, .34f, .5f, .9f, .022f);
                        bool sail1 = Poly(x, y, .53f, .86f, .53f, .4f, .82f, .42f);
                        bool sail2 = Poly(x, y, .47f, .8f, .47f, .42f, .22f, .44f);
                        bool flag = Poly(x, y, .5f, .9f, .62f, .87f, .5f, .84f);
                        bool waves = Line(x, y, .08f, .08f, .3f, .08f, .018f) || Line(x, y, .4f, .07f, .62f, .07f, .018f) || Line(x, y, .72f, .08f, .92f, .08f, .018f);
                        return hull || mast || sail1 || sail2 || flag || waves;
                    }
                case "lighthouse":
                    {
                        bool tower = Poly(x, y, .36f, .1f, .64f, .1f, .59f, .62f, .41f, .62f);
                        bool band = (y > .3f && y < .36f) || (y > .48f && y < .54f);
                        bool lamp = x > .39f && x < .61f && y > .62f && y < .74f;
                        bool roof = Poly(x, y, .36f, .74f, .64f, .74f, .5f, .86f);
                        bool rays = Line(x, y, .66f, .69f, .9f, .78f, .018f) || Line(x, y, .66f, .66f, .92f, .62f, .018f) || Line(x, y, .34f, .69f, .1f, .78f, .018f) || Line(x, y, .34f, .66f, .08f, .62f, .018f);
                        bool rock = Ellipse(x, y, .5f, .09f, .34f, .05f, 0);
                        return (tower && !band) || lamp || roof || rays || rock;
                    }
                case "skull":
                    {
                        bool head = Circle(x, y, .5f, .6f, .27f) || (x > .36f && x < .64f && y > .26f && y < .44f);
                        bool eyes = Circle(x, y, .39f, .58f, .075f) || Circle(x, y, .61f, .58f, .075f);
                        bool nose = Poly(x, y, .5f, .5f, .46f, .42f, .54f, .42f);
                        bool teeth = y > .26f && y < .34f && (Mathf.Repeat(x - .36f, .07f) < .015f);
                        bool bones = Line(x, y, .14f, .12f, .86f, .3f, .035f) || Line(x, y, .14f, .3f, .86f, .12f, .035f);
                        return (head && !eyes && !nose && !teeth) || (bones && y < .25f);
                    }
                case "anchor":
                    {
                        bool ring = Ring(x, y, .5f, .84f, .07f, .025f);
                        bool shaft = Line(x, y, .5f, .76f, .5f, .17f, .035f);
                        bool bar = Line(x, y, .32f, .66f, .68f, .66f, .03f);
                        float dx = x - .5f, dy = y - .44f; float d = Mathf.Sqrt(dx * dx + dy * dy);
                        bool arc = Mathf.Abs(d - .3f) < .035f && dy < -.02f;
                        bool fl = Poly(x, y, .16f, .5f, .14f, .36f, .27f, .42f) || Poly(x, y, .84f, .5f, .86f, .36f, .73f, .42f);
                        return ring || shaft || bar || arc || fl;
                    }
                case "turtle":
                    {
                        bool shell = Ellipse(x, y, .5f, .48f, .25f, .21f, 0);
                        bool pattern = shell && (Ring(x, y, .5f, .48f, .1f, .015f) || Line(x, y, .5f, .58f, .5f, .69f, .012f) || Line(x, y, .4f, .43f, .3f, .36f, .012f) || Line(x, y, .6f, .43f, .7f, .36f, .012f));
                        bool head = Circle(x, y, .5f, .77f, .075f);
                        bool legs = Ellipse(x, y, .27f, .66f, .09f, .045f, .7f) || Ellipse(x, y, .73f, .66f, .09f, .045f, -.7f) || Ellipse(x, y, .29f, .27f, .08f, .045f, -.7f) || Ellipse(x, y, .71f, .27f, .08f, .045f, .7f);
                        bool tail = Poly(x, y, .47f, .28f, .53f, .28f, .5f, .2f);
                        return (shell && !pattern) || head || legs || tail;
                    }
                case "flag":
                    {
                        bool pole = Line(x, y, .22f, .08f, .22f, .92f, .03f);
                        float wave = Mathf.Sin((x - .25f) * 9f) * .03f;
                        bool cloth = x > .25f && x < .85f && y > .55f + wave && y < .88f + wave;
                        bool skull = Circle(x, y, .55f, .73f + Mathf.Sin(.3f * 9) * .03f, .07f);
                        return pole || (cloth && !skull);
                    }
                case "key":
                    {
                        bool bow = Ring(x, y, .27f, .55f, .13f, .04f);
                        bool shaft = Line(x, y, .4f, .55f, .88f, .55f, .035f);
                        bool teeth = (x > .7f && x < .76f && y > .38f && y < .55f) || (x > .81f && x < .87f && y > .42f && y < .55f);
                        return bow || shaft || teeth;
                    }
                case "compass":
                    {
                        bool ring = Ring(x, y, .5f, .5f, .38f, .03f);
                        bool ns = Poly(x, y, .5f, .9f, .57f, .5f, .5f, .1f, .43f, .5f);
                        bool ew = Poly(x, y, .1f, .5f, .5f, .56f, .9f, .5f, .5f, .44f);
                        bool hub = Circle(x, y, .5f, .5f, .05f);
                        return ring || (ns && !hub) || (ew && !hub && !ns);
                    }
            }
            return false;
        }
    }
}
