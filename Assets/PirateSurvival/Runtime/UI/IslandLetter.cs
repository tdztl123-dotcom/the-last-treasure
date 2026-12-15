using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PirateSurvival
{
    /// <summary>
    /// Bức thư mở ra sau mỗi câu đố: giải thích ý nghĩa của câu đố trong cốt truyện và chỉ hướng tiếp theo.
    /// Đóng bằng E, Enter, Esc hoặc nút "Cất thư".
    /// </summary>
    public class IslandLetter : MonoBehaviour
    {
        public static IslandLetter Main;
        public static bool Open;
        GameObject root; Text title, body;

        public static readonly System.Collections.Generic.Dictionary<string, string[]> Letters = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "P01", new[] { "Chìa khóa đồng",
                "Trong hộp gỗ dưới chân cần cẩu là một chiếc chìa khóa đồng, cán khắc hình bánh lái.\n\n" +
                "Mảnh giấy kẹp theo viết: \"Chìa này không mở cửa kho. Nó xoay bánh lái của con thuyền đá trên cổng pháo đài.\"\n\n" +
                "Cổng pháo đài có bốn ổ. Có lẽ những vật còn lại nằm rải rác quanh đảo." } },
            { "P02", new[] { "Mỏ neo bạc",
                "Ngọn lửa cuối vừa bùng lên, hộc đá dưới chân tháp trượt mở. Bên trong là một chiếc mỏ neo bạc nhỏ.\n\n" +
                "Nhật ký người gác đèn ghi thêm: \"Neo chỉ thả khi thuyền đã tới nơi. Đừng thả neo trước khi giương buồm.\"" } },
            { "P03", new[] { "La bàn đá",
                "Ba tia sáng cùng chuyển vàng, tảng đá giữa vòng tách đôi. Bên trong là một chiếc la bàn tạc bằng đá.\n\n" +
                "Mặt sau khắc: \"Mũi thuyền phải quay về phương Bắc.\"\n\n" +
                "Nhớ dùng la bàn của bạn (K) khi tới cổng pháo đài." } },
            { "P04", new[] { "Cờ đen",
                "Phao vỡ, rương dưới bãi đá ngầm nổi lên. Trong rương là lá cờ đen của thuyền trưởng.\n\n" +
                "\"Cờ đen kéo lên là lúc chuyến hải hành bắt đầu.\"\n\n" +
                "Khi có đủ bốn vật phẩm, hãy lên cổng vòm pháo đài, nhấn E giữa cửa đá để xem phù điêu." } },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { Attach(); SceneManager.sceneLoaded += (a, b) => Attach(); }
        static void Attach()
        {
            var s = IslandSession.Main;
            if (s != null && s.GetComponent<IslandLetter>() == null) s.gameObject.AddComponent<IslandLetter>();
        }

        void Awake() { Main = this; Open = false; }

        /// <summary>Mở bảng chữ bất kỳ ngay lập tức (ví dụ phù điêu trên cửa đá).</summary>
        public static void Show(string title, string body)
        {
            if (Main == null) return; Main.StartCoroutine(Main.ShowLater(title, body, 0));
        }

        /// <summary>Mở thư của câu đố sau một khoảng chờ (để người chơi kịp thấy cơ chế mở).</summary>
        public static void ShowFor(string puzzleId, float delay)
        {
            if (Main == null) return;
            foreach (var kv in Letters) if (puzzleId.StartsWith(kv.Key)) { Main.StartCoroutine(Main.ShowLater(kv.Value[0], kv.Value[1], delay)); return; }
        }

        IEnumerator ShowLater(string t, string b, float delay)
        {
            yield return new WaitForSeconds(delay);
            while (IslandWow.CinematicPlaying || IslandPuzzle.Busy != null) yield return null;
            Build(); title.text = t; body.text = b; root.SetActive(true); Open = true; IslandAudio.Ui("open");
        }

        void Build()
        {
            if (root != null) return;
            root = new GameObject("Thu_Canvas", typeof(RectTransform)); root.transform.SetParent(transform, false);
            var c = root.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 60;
            var sc = root.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
            root.AddComponent<GraphicRaycaster>();
            var dim = Rect(root.transform, "Nen_Toi", Vector2.zero, Vector2.zero, true); dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .55f);
            var paper = Rect(root.transform, "Giay_Thu", Vector2.zero, new Vector2(760, 530), false);
            var pi = paper.gameObject.AddComponent<Image>(); ToonUI.Shape(pi, new Color(.93f, .85f, .66f), new Color(.45f, .3f, .15f), 16, 4);
            title = Label(paper, new Vector2(0, -36), new Vector2(680, 50), 32, new Color(.4f, .2f, .08f), TextAnchor.MiddleCenter);
            body = Label(paper, new Vector2(0, -100), new Vector2(660, 360), 22, new Color(.22f, .14f, .08f), TextAnchor.UpperLeft); body.fontStyle = FontStyle.Normal; body.lineSpacing = 1.1f;
            var foot = Label(paper, new Vector2(0, -400), new Vector2(680, 30), 18, new Color(.45f, .3f, .15f), TextAnchor.MiddleCenter); foot.text = "— Nhấn E hoặc Esc để cất thư —"; foot.fontStyle = FontStyle.Italic;
            var btn = Rect(paper, "Cat_Thu", new Vector2(0, -478), new Vector2(200, 48), false); btn.anchorMin = btn.anchorMax = new Vector2(.5f, 1);
            var bi = btn.gameObject.AddComponent<Image>(); ToonUI.Shape(bi, ToonUI.BrownSoft, ToonUI.Gold, 14, 3);
            btn.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            var bt = Label(btn, new Vector2(0, 0), new Vector2(200, 48), 22, ToonUI.Cream, TextAnchor.MiddleCenter); bt.rectTransform.anchorMin = bt.rectTransform.anchorMax = new Vector2(.5f, .5f); bt.rectTransform.pivot = new Vector2(.5f, .5f); bt.text = "Cất thư";
            paper.anchoredPosition = new Vector2(0, 30);
        }

        RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size, bool stretch)
        {
            var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(parent, false); var r = (RectTransform)g.transform;
            if (stretch) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
            else { r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = pos; r.sizeDelta = size; }
            return r;
        }
        Text Label(RectTransform parent, Vector2 pos, Vector2 size, int fs, Color col, TextAnchor a)
        {
            var g = new GameObject("Chu", typeof(RectTransform)); g.transform.SetParent(parent, false); var r = (RectTransform)g.transform;
            r.anchorMin = r.anchorMax = new Vector2(.5f, 1); r.pivot = new Vector2(.5f, 1); r.anchoredPosition = pos; r.sizeDelta = size;
            var t = g.AddComponent<Text>(); t.font = ToonUI.Font; t.fontSize = fs; t.color = col; t.alignment = a; t.fontStyle = FontStyle.Bold; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }

        void Update()
        {
            if (!Open) return;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return)) Close();
        }

        public void Close()
        {
            if (!Open) return; Open = false; root.SetActive(false); IslandPuzzle.InputLockFrame = Time.frameCount;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
    }
}
