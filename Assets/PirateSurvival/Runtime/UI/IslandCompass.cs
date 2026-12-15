using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PirateSurvival
{
    /// <summary>
    /// La bàn tròn ở góc dưới bên phải, bật/tắt bằng phím K. Mặt la bàn xoay theo hướng nhìn của camera:
    /// kim đỏ luôn chỉ phương Bắc, tam giác vàng phía trên là hướng đang nhìn. Dùng cho các câu đố về phương hướng.
    /// </summary>
    public class IslandCompass : MonoBehaviour
    {
        const float Size = 210;
        IslandSession s; RectTransform root, rose; Text heading;
        static readonly string[] Full = { "Bắc", "Đông Bắc", "Đông", "Đông Nam", "Nam", "Tây Nam", "Tây", "Tây Bắc" };
        public bool Visible { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { Attach(); SceneManager.sceneLoaded += (a, b) => Attach(); }
        static void Attach()
        {
            var session = IslandSession.Main;
            if (session != null && session.GetComponent<IslandCompass>() == null) session.gameObject.AddComponent<IslandCompass>();
        }

        void Start()
        {
            s = IslandSession.Main;
            var cg = new GameObject("Compass_Canvas", typeof(RectTransform)); cg.transform.SetParent(transform, false);
            var c = cg.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 41;
            var sc = cg.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
            root = Img(cg.transform, "La_Ban", new Vector2(1, 0), new Vector2(-34, 50), new Vector2(Size, Size + 34)).rectTransform; root.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var ring = Img(root, "Vanh", new Vector2(.5f, 1), Vector2.zero, new Vector2(Size, Size)); ring.sprite = ToonUI.Circle; ring.color = ToonUI.Gold;
            var face = Img(ring.transform, "Mat", new Vector2(.5f, .5f), Vector2.zero, new Vector2(Size - 12, Size - 12)); face.sprite = ToonUI.Circle; face.color = new Color32(58, 35, 19, 240);
            rose = Img(face.transform, "Mat_Xoay", new Vector2(.5f, .5f), Vector2.zero, new Vector2(Size - 12, Size - 12)).rectTransform; rose.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            for (int d = 0; d < 360; d += 15)
            {
                var tick = Img(rose, "Vach", new Vector2(.5f, .5f), Vector2.zero, new Vector2(d % 45 == 0 ? 3 : 2, d % 90 == 0 ? 14 : 8));
                tick.color = new Color(1, .95f, .85f, d % 45 == 0 ? .9f : .45f); tick.rectTransform.pivot = new Vector2(.5f, 0);
                tick.rectTransform.localRotation = Quaternion.Euler(0, 0, -d); tick.rectTransform.anchoredPosition = Rot(d) * (Size * .5f - 24);
            }
            string[] letters = { "B", "ĐB", "Đ", "ĐN", "N", "TN", "T", "TB" };
            for (int k = 0; k < 8; k++)
            {
                var t = Txt(rose, letters[k], k % 2 == 0 ? 24 : 15, k == 0 ? ToonUI.Red : ToonUI.Cream);
                t.rectTransform.anchoredPosition = Rot(k * 45) * (Size * .5f - (k % 2 == 0 ? 46 : 42)); t.name = "Chu_" + letters[k];
            }
            var north = Img(rose, "Kim_Bac", new Vector2(.5f, .5f), Vector2.zero, new Vector2(10, 52)); north.color = ToonUI.Red; north.rectTransform.pivot = new Vector2(.5f, 0);
            var south = Img(rose, "Kim_Nam", new Vector2(.5f, .5f), Vector2.zero, new Vector2(10, 46)); south.color = ToonUI.Cream; south.rectTransform.pivot = new Vector2(.5f, 1);
            var hub = Img(face.transform, "Truc", new Vector2(.5f, .5f), Vector2.zero, new Vector2(16, 16)); hub.sprite = ToonUI.Circle; hub.color = ToonUI.Gold;
            var tri = Txt((RectTransform)ring.transform, "▼", 28, ToonUI.Gold); tri.rectTransform.anchorMin = tri.rectTransform.anchorMax = new Vector2(.5f, 1); tri.rectTransform.anchoredPosition = new Vector2(0, 8); ToonUI.Outline(tri);
            heading = Txt(root, "", 17, ToonUI.Gold); heading.rectTransform.anchorMin = heading.rectTransform.anchorMax = new Vector2(.5f, 0);
            heading.rectTransform.anchoredPosition = new Vector2(0, 12); heading.rectTransform.sizeDelta = new Vector2(Size + 40, 26); ToonUI.Outline(heading);
            root.gameObject.SetActive(false);
        }

        static Vector2 Rot(float deg) { float r = deg * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(r), Mathf.Cos(r)); }

        Image Img(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(parent, false); var r = (RectTransform)g.transform;
            r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
            var i = g.AddComponent<Image>(); i.raycastTarget = false; return i;
        }
        Text Txt(RectTransform parent, string text, int size, Color color)
        {
            var g = new GameObject("Chu", typeof(RectTransform)); g.transform.SetParent(parent, false); var t = g.AddComponent<Text>();
            t.font = ToonUI.Font; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.color = color; t.alignment = TextAnchor.MiddleCenter; t.text = text; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.rectTransform.sizeDelta = new Vector2(48, 30); return t;
        }

        void Update()
        {
            if (s == null || root == null) return;
            if (Input.GetKeyDown(KeyCode.K) && !s.UIBlocked) { Visible = !Visible; s.Notify(Visible ? "Bật la bàn (K)" : "Tắt la bàn (K)", 1.5f); IslandAudio.Ui("click"); }
        }

        void LateUpdate()
        {
            if (s == null || root == null) return;
            bool show = Visible && !IslandWow.CinematicPlaying && !s.InventoryOpen && !s.Paused;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            var f = s.player.cameraRig.transform.forward; float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; if (yaw < 0) yaw += 360;
            rose.localRotation = Quaternion.Euler(0, 0, yaw); // nhìn hướng Đông (90°) thì chữ B quay sang trái
            heading.text = "Đang nhìn: " + Full[Mathf.RoundToInt(yaw / 45f) % 8] + "  " + Mathf.RoundToInt(yaw) + "°";
        }
    }
}
