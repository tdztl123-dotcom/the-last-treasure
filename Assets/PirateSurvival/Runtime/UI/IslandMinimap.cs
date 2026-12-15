using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PirateSurvival
{
    /// <summary>
    /// Minimap tròn góc phải trên (camera nhìn từ trên xuống, hướng Bắc lên trên)
    /// và bản đồ lớn toàn đảo dùng trong bảng hướng dẫn (phím J).
    /// Điểm đánh dấu dùng ảnh từ Figma: người chơi, mục tiêu, kẻ địch, câu đố đã giải.
    /// </summary>
    public class IslandMinimap : MonoBehaviour
    {
        public float viewRadius = 38f;           // bán kính (m) minimap thấy quanh người chơi
        public static Rect IslandBounds = new Rect(-96, -99, 192, 192); // vùng bản đồ lớn (x,z)
        const int Mask = ~((1 << 28) | (1 << 29) | (1 << 5));

        Camera miniCam, bigCam; RenderTexture miniRT, bigRT;
        RectTransform miniArea, bigArea; RectTransform playerMini, targetMini, playerBig, targetBig;
        readonly List<RectTransform> enemyDots = new List<RectTransform>();
        readonly List<RectTransform> puzzleDots = new List<RectTransform>();
        Sprite enemySprite, objectiveSprite, checkSprite;
        float renderAt, bigRenderAt = -1;
        IslandGuide guide;

        public static Sprite Load(string name) { return Resources.Load<Sprite>("UI/Figma/" + name); }

        Camera MakeCamera(string name, RenderTexture rt)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false);
            var c = g.AddComponent<Camera>();
            c.orthographic = true; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.2f, .62f, .78f);
            c.cullingMask = Mask; c.nearClipPlane = 1; c.farClipPlane = 400; c.targetTexture = rt; c.enabled = false; c.allowHDR = false; c.allowMSAA = false;
            c.transform.rotation = Quaternion.Euler(90, 0, 0);
            return c;
        }

        /// <summary>Tạo minimap trong khung cha (góc phải trên của HUD).</summary>
        public void BuildMini(RectTransform parent, Font font)
        {
            miniRT = new RenderTexture(384, 384, 16) { name = "MinimapRT" };
            miniCam = MakeCamera("Minimap_Camera", miniRT);
            enemySprite = Load("marker_enemy"); objectiveSprite = Load("marker_objective"); checkSprite = Load("marker_checkpoint");

            const float size = 210;
            var ring = Img("Viền minimap", parent, new Vector2(1, 1), new Vector2(-96, -20), new Vector2(size + 16, size + 16), ToonUI.Circle, ToonUI.Brown);
            var gold = Img("Vòng vàng", ring.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(size + 8, size + 8), ToonUI.Circle, ToonUI.Gold);
            var maskImg = Img("Mặt nạ", gold.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(size - 6, size - 6), ToonUI.Circle, Color.white);
            maskImg.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            var raw = new GameObject("Bản đồ", typeof(RectTransform), typeof(RawImage)); raw.transform.SetParent(maskImg.transform, false);
            var rr = raw.GetComponent<RectTransform>(); rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = rr.offsetMax = Vector2.zero;
            var ri = raw.GetComponent<RawImage>(); ri.texture = miniRT; ri.raycastTarget = false;
            miniArea = maskImg.rectTransform;
            targetMini = Img("Mục tiêu", miniArea, new Vector2(.5f, .5f), Vector2.zero, new Vector2(26, 26), objectiveSprite, Color.white).rectTransform;
            playerMini = Img("Người chơi", miniArea, new Vector2(.5f, .5f), Vector2.zero, new Vector2(28, 28), Load("marker_player"), Color.white).rectTransform;
            // Chữ "B" chỉ hướng Bắc trên vòng.
            var north = Img("Bắc", ring.transform, new Vector2(.5f, 1), new Vector2(0, 14), new Vector2(34, 34), ToonUI.Circle, ToonUI.Orange);
            var nt = Text(north.transform, "B", font, 18, Color.white); nt.fontStyle = FontStyle.Bold;
            // Nhãn tên khu vực.
            var label = Img("Nhãn", ring.transform, new Vector2(.5f, 0), new Vector2(0, -20), new Vector2(170, 34), null, Color.white);
            ToonUI.Shape(label, ToonUI.Brown, ToonUI.Cream, 16, 3, false);
            Text(label.transform, "Đảo Hải Tặc  [J]", font, 16, ToonUI.Cream);
        }

        /// <summary>Tạo bản đồ lớn trong khung cha (tab Bản đồ của bảng J).</summary>
        public void BuildBig(RectTransform parent, Vector2 size)
        {
            bigRT = new RenderTexture(1024, 1024, 16) { name = "BigMapRT" };
            bigCam = MakeCamera("BigMap_Camera", bigRT);
            var frame = Img("Khung bản đồ", parent, new Vector2(.5f, .5f), Vector2.zero, size + new Vector2(10, 10), null, Color.white);
            ToonUI.Shape(frame, ToonUI.Cream, ToonUI.Brown, 14, 4, false);
            var raw = new GameObject("Bản đồ lớn", typeof(RectTransform), typeof(RawImage)); raw.transform.SetParent(frame.transform, false);
            var rr = raw.GetComponent<RectTransform>(); rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(.5f, .5f); rr.sizeDelta = size;
            raw.GetComponent<RawImage>().texture = bigRT; raw.GetComponent<RawImage>().raycastTarget = false;
            bigArea = rr;
            targetBig = Img("Mục tiêu", bigArea, new Vector2(.5f, .5f), Vector2.zero, new Vector2(34, 34), objectiveSprite, Color.white).rectTransform;
            playerBig = Img("Người chơi", bigArea, new Vector2(.5f, .5f), Vector2.zero, new Vector2(36, 36), Load("marker_player"), Color.white).rectTransform;
        }

        void Start() { guide = FindAnyObjectByType<IslandGuide>(); }

        void LateUpdate()
        {
            var s = IslandSession.Main; if (s == null || s.player == null || miniCam == null) return;
            if (guide == null) guide = FindAnyObjectByType<IslandGuide>();
            var p = s.player.transform.position;
            var cam = s.player.cameraRig != null ? s.player.cameraRig.transform : null;
            float yaw = cam != null ? cam.eulerAngles.y : s.player.transform.eulerAngles.y;

            // Minimap: vẽ lại 10 lần/giây cho nhẹ.
            if (Time.unscaledTime > renderAt)
            {
                renderAt = Time.unscaledTime + .1f;
                miniCam.orthographicSize = viewRadius; miniCam.transform.position = new Vector3(p.x, p.y + 120, p.z);
                RenderNoShadow(miniCam);
            }
            playerMini.localRotation = Quaternion.Euler(0, 0, -yaw);
            Vector3? target = guide != null && guide.guideVisible ? guide.CurrentTarget : null;
            PlaceOnMini(targetMini, target, p, true);
            UpdateEnemies(s, p);

            // Bản đồ lớn chỉ cập nhật khi đang mở.
            if (bigArea != null && bigArea.gameObject.activeInHierarchy)
            {
                if (bigRenderAt < 0 || Time.unscaledTime > bigRenderAt) { bigRenderAt = Time.unscaledTime + 5f; RenderBig(); }
                playerBig.anchoredPosition = BigPos(p); playerBig.localRotation = Quaternion.Euler(0, 0, -yaw);
                targetBig.gameObject.SetActive(target.HasValue); if (target.HasValue) targetBig.anchoredPosition = BigPos(target.Value);
                UpdatePuzzleDots(s);
            }
        }

        void RenderBig()
        {
            var c = IslandBounds.center;
            bigCam.orthographicSize = Mathf.Max(IslandBounds.width, IslandBounds.height) * .5f;
            bigCam.transform.position = new Vector3(c.x, 160, c.y);
            RenderNoShadow(bigCam);
        }

        static void RenderNoShadow(Camera c)
        {
            float d = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 0;
            c.Render();
            QualitySettings.shadowDistance = d;
        }

        Vector2 MiniPos(Vector3 world, Vector3 center)
        {
            float half = miniArea.rect.width * .5f;
            return new Vector2(world.x - center.x, world.z - center.z) / viewRadius * half;
        }
        void PlaceOnMini(RectTransform dot, Vector3? world, Vector3 center, bool clampEdge)
        {
            if (!world.HasValue) { dot.gameObject.SetActive(false); return; }
            var v = MiniPos(world.Value, center); float half = miniArea.rect.width * .5f - 12;
            bool outside = v.magnitude > half;
            if (outside && !clampEdge) { dot.gameObject.SetActive(false); return; }
            if (outside) v = v.normalized * half;
            dot.gameObject.SetActive(true); dot.anchoredPosition = v;
        }
        Vector2 BigPos(Vector3 world)
        {
            var c = IslandBounds.center; float span = Mathf.Max(IslandBounds.width, IslandBounds.height);
            return new Vector2(world.x - c.x, world.z - c.y) / span * bigArea.rect.width;
        }

        void UpdateEnemies(IslandSession s, Vector3 center)
        {
            var list = s.enemies; int n = 0;
            if (list != null)
                foreach (var e in list)
                {
                    if (e == null || e.Dead || !e.gameObject.activeInHierarchy) continue;
                    if (n >= enemyDots.Count) enemyDots.Add(Img("Kẻ địch", miniArea, new Vector2(.5f, .5f), Vector2.zero, new Vector2(20, 20), enemySprite, Color.white).rectTransform);
                    PlaceOnMini(enemyDots[n], e.transform.position, center, false); n++;
                }
            for (int i = n; i < enemyDots.Count; i++) enemyDots[i].gameObject.SetActive(false);
            targetMini.SetAsLastSibling(); playerMini.SetAsLastSibling();
        }

        void UpdatePuzzleDots(IslandSession s)
        {
            int n = 0;
            foreach (var q in s.puzzles)
            {
                if (q == null || q.site == null || !q.Solved || !IslandSession.IsActivePuzzle(q.id)) continue;
                if (n >= puzzleDots.Count) puzzleDots.Add(Img("Đã giải", bigArea, new Vector2(.5f, .5f), Vector2.zero, new Vector2(28, 28), checkSprite, Color.white).rectTransform);
                puzzleDots[n].gameObject.SetActive(true); puzzleDots[n].anchoredPosition = BigPos(q.site.transform.position); n++;
            }
            for (int i = n; i < puzzleDots.Count; i++) puzzleDots[i].gameObject.SetActive(false);
            targetBig.SetAsLastSibling(); playerBig.SetAsLastSibling();
        }

        void OnDestroy() { if (miniRT) miniRT.Release(); if (bigRT) bigRT.Release(); }

        // ---- helpers ----
        static Image Img(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Sprite sprite, Color color)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Image)); g.transform.SetParent(parent, false);
            var r = g.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
            var im = g.GetComponent<Image>(); im.sprite = sprite; im.color = color; im.raycastTarget = false; return im;
        }
        static Text Text(Transform parent, string text, Font font, int pts, Color color)
        {
            var g = new GameObject("Chữ", typeof(RectTransform), typeof(Text)); g.transform.SetParent(parent, false);
            var r = g.GetComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var t = g.GetComponent<Text>(); t.font = font; t.fontSize = pts; t.color = color; t.alignment = TextAnchor.MiddleCenter; t.text = text; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
    }
}
