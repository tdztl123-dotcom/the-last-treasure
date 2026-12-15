using System.Collections;
using UnityEngine;

namespace PirateSurvival
{
    /// <summary>
    /// Cửa đá "Chuyến hải hành" ở cổng vòm pháo đài. Bốn ổ quanh con thuyền khắc chìm:
    /// 1. Cột buồm: cắm Cờ đen → buồm bung.  2. Bánh lái: tra Chìa khóa đồng rồi xoay đủ một vòng (4 lần).
    /// 3. Mũi thuyền: đặt La bàn đá rồi xoay kim về hướng Bắc.  4. Đáy thuyền: thả Mỏ neo bạc → cửa mở.
    /// Sai thứ tự / xoay chưa đủ / kim sai hướng → cơ cấu kẹt, mọi vật bật ra, làm lại từ đầu.
    /// Mở xong: cửa chìm xuống, song sắt chặn hai cầu thang lên mái được kéo lên.
    /// </summary>
    public class IslandFortDoor : MonoBehaviour
    {
        public const string SaveKey = "FortDoor";
        public static IslandFortDoor Main;
        public static bool IsOpen { get { var s = IslandSession.Main; return s != null && s.collected.Contains(SaveKey); } }
        public static readonly string[] Items = { "black_flag", "key_bronze", "stone_compass", "anchor_silver" };
        public static readonly string[] SocketNames = { "Ổ cột buồm", "Ổ bánh lái", "Ổ mũi thuyền", "Ổ đáy thuyền" };
        public static readonly string[] SocketIcons = { "flag", "key", "compass", "anchor" };
        static readonly string[] Dirs = { "Bắc", "Đông Bắc", "Đông", "Đông Nam", "Nam", "Tây Nam", "Tây", "Tây Bắc" };

        public int stage; // số bước đã làm đúng (0..4)
        [System.NonSerialized] public bool keyIn, compassIn; [System.NonSerialized] public int keyTurns, needle = 5; // kim bắt đầu chỉ Tây Nam

        [Header("Model đặt sẵn trong scene — kéo/xoay tự do, game đọc vị trí lúc chạy")]
        [Tooltip("Cánh cửa (chìm xuống khi mở). Mọi thứ gắn trên cửa nên là con của nó.")] public Transform door;
        [Tooltip("4 ổ: cột buồm, bánh lái, mũi thuyền, đáy thuyền (vị trí để nhấn E).")] public Transform[] sockets = new Transform[4];
        [Tooltip("Bánh lái quay khi xoay chìa.")] public Transform wheel;
        [Tooltip("Chìa khóa đồng hiện ra khi tra chìa (để ẩn sẵn); quay cùng bánh lái.")] public GameObject keyModel;
        [Tooltip("Kim la bàn (con của la bàn), quay khi xoay kim. Trống thì quay cả la bàn.")] public Transform needleModel;
        [Tooltip("Điểm nhấn E ở giữa cửa để xem phù điêu / gợi ý.")] public IslandInteraction readSpot;
        [Tooltip("Cờ đen hiện ra khi cắm cờ (để ẩn sẵn).")] public GameObject flagModel;
        [Tooltip("La bàn hiện ra khi đặt la bàn (để ẩn sẵn); quay quanh trục Y làm kim.")] public Transform compassModel;
        [Tooltip("Mỏ neo hiện ra khi thả neo (để ẩn sẵn).")] public GameObject anchorModel;
        [Tooltip("Song sắt chặn cầu thang lên mái, được kéo lên khi cửa mở.")] public Transform[] grates;
        public float doorSink = 6.4f, grateLift = 3.8f;

        Vector3 doorHome; Vector3[] grateHome; Quaternion wheelHome, compassHome, flagHome, keyHome, needleHome; Vector3 flagScale; bool opening;
        public const string Poem = "Cờ đen kéo lên, gió căng cánh buồm.\nChìa đồng tra vào, bánh lái xoay vòng.\nĐá chỉ phương Bắc, mũi thuyền quay hướng.\nNeo bạc thả xuống, bến vàng hiện ra.";
        Vector3 SocketPos(int k) { return sockets != null && k < sockets.Length && sockets[k] != null ? sockets[k].position : transform.position; }
        public Vector3 Front { get { return door != null ? door.position + Vector3.up * 1.2f - door.forward * 1.2f : transform.position; } }

        void Awake()
        {
            Main = this;
            doorHome = door != null ? door.position : transform.position;
            grateHome = new Vector3[grates != null ? grates.Length : 0]; for (int k = 0; k < grateHome.Length; k++) if (grates[k] != null) grateHome[k] = grates[k].position;
            if (wheel != null) wheelHome = wheel.localRotation;
            if (compassModel != null) { compassHome = compassModel.localRotation; compassModel.gameObject.SetActive(false); }
            if (flagModel != null) { flagHome = flagModel.transform.localRotation; flagScale = flagModel.transform.localScale; flagModel.SetActive(false); }
            if (anchorModel != null) anchorModel.SetActive(false);
            if (keyModel != null) { keyHome = keyModel.transform.localRotation; keyModel.SetActive(false); }
            if (needleModel != null) needleHome = needleModel.localRotation;
            if (readSpot != null) { readSpot.customPrompt = () => IsOpen || opening ? "" : "Xem phù điêu trên cửa đá"; readSpot.customUse = ShowRelief; }
            // Gắn hành động E cho bốn ổ (delegate không lưu được trong scene).
            for (int k = 0; k < 4 && sockets != null && k < sockets.Length; k++)
            {
                if (sockets[k] == null) continue; int idx = k;
                var x = sockets[k].GetComponent<IslandInteraction>(); if (x == null) continue;
                x.customPrompt = () => Prompt(idx); x.customUse = () => Use(idx);
            }
        }
        void Start() { if (IsOpen) SnapOpen(); }

        bool Has(int k) { return IslandSession.Main.inventory.Count(Items[k]) > 0; }

        string Prompt(int k)
        {
            if (IsOpen || opening) return "";
            switch (k)
            {
                case 0: return stage > 0 ? "" : Has(0) ? "Cắm Cờ đen vào ổ cột buồm" : SocketNames[0] + " (khắc hình lá cờ)";
                case 1: return stage > 1 ? "" : keyIn ? "Xoay chìa" : Has(1) ? "Tra Chìa khóa đồng vào ổ bánh lái" : SocketNames[1] + " (khắc hình chìa khóa)";
                case 2: return stage > 2 ? "" : compassIn ? "Xoay kim la bàn" : Has(2) ? "Đặt La bàn đá vào mũi thuyền" : SocketNames[2] + " (khắc hình la bàn)";
                default: return Has(3) ? "Thả Mỏ neo bạc vào ổ đáy thuyền" : SocketNames[3] + " (khắc hình mỏ neo)";
            }
        }

        void Use(int k)
        {
            var s = IslandSession.Main; if (IsOpen || opening || string.IsNullOrEmpty(Prompt(k))) return;
            // Đang thao tác dở chìa / la bàn: chỉ được xoay tiếp hoặc chuyển sang bước kế khi đã đúng.
            if (k == 1 && keyIn && stage == 1) { TurnKey(); return; }
            if (k == 2 && compassIn && stage == 2) { TurnNeedle(); return; }
            if (!Has(k)) { IslandAudio.Ui("error"); s.Notify(SocketNames[k] + " khắc hình " + IslandItems.Get(Items[k]).name.ToLower() + ". Bạn chưa có vật này — hãy giải các câu đố trên đảo.", 4); return; }
            // Kết thúc bước dở dang trước đó.
            if (stage == 1 && keyIn) { if (keyTurns < 4) { Jam("Bánh lái chưa xoay đủ một vòng"); return; } stage = 2; }
            if (stage == 2 && compassIn) { if (needle != 0) { Jam("Mũi thuyền quay sai hướng"); return; } stage = 3; }
            if (k != stage) { Jam("Sai thứ tự hải hành"); return; }
            IslandAudio.Sfx("stone", SocketPos(k), .8f); s.effects.Emit(SocketPos(k) - door.forward * .3f, IslandEffect.Landing);
            switch (k)
            {
                case 0: stage = 1; StartCoroutine(Sail()); s.Notify("Cờ đen tung bay — cánh buồm đá bung ra, gió rít qua khe cửa…", 4); break;
                case 1: keyIn = true; keyTurns = 0; MountKey(); s.Notify("Chìa đồng đã tra vào bánh lái", 3); break;
                case 2: compassIn = true; MountCompass(); s.Notify("La bàn đá nằm trên mũi thuyền. Kim đang chỉ một hướng nào đó…", 4); break;
                case 3: MountAnchor(); StartCoroutine(Open()); break;
            }
        }

        void TurnKey()
        {
            keyTurns++; IslandAudio.Sfx("stone", SocketPos(1), .6f); IslandSession.Main.player.cameraRig.Shake(.04f);
            var ax = door != null ? door.forward : Vector3.forward; StartCoroutine(Spin(wheel, ax, 90)); if (keyModel != null) StartCoroutine(Spin(keyModel.transform, ax, 90));
            IslandSession.Main.Notify(keyTurns >= 4 ? "Bánh lái đã xoay tròn một vòng — có tiếng chốt khớp lại" : "Cạch… bánh lái xoay một góc", 2.5f);
        }
        void TurnNeedle()
        {
            needle = (needle + 1) % 8; IslandAudio.Sfx("stone", SocketPos(2), .4f);
            StartCoroutine(Spin(needleModel != null ? needleModel : compassModel, Vector3.up, 45));
            IslandSession.Main.Notify("Kim la bàn xoay… (K: bật la bàn để biết đâu là phương Bắc)", 2.5f);
        }
        IEnumerator Spin(Transform t, Vector3 axis, float deg)
        {
            if (t == null) yield break; float done = 0;
            while (done < Mathf.Abs(deg)) { float d = Mathf.Min(Mathf.Abs(deg) - done, Time.deltaTime * 240); done += d; t.Rotate(axis, d * Mathf.Sign(deg), Space.World); yield return null; }
        }

        void Jam(string why)
        {
            var s = IslandSession.Main; IslandAudio.Ui("error"); s.player.cameraRig.Shake(.2f);
            for (int k = 0; k < 4; k++) s.effects.Emit(SocketPos(k) - door.forward * .3f, IslandEffect.Smoke);
            s.Notify(why + " — cơ cấu kẹt cứng, mọi vật bật ra! Nhấn E giữa cửa để xem lại phù điêu, rồi làm lại từ đầu.", 5);
            stage = 0; keyIn = compassIn = false; keyTurns = 0; needle = 5;
            if (flagModel != null) flagModel.SetActive(false); if (anchorModel != null) anchorModel.SetActive(false);
            if (compassModel != null) { compassModel.localRotation = compassHome; compassModel.gameObject.SetActive(false); }
            if (wheel != null) wheel.localRotation = wheelHome;
            if (keyModel != null) { keyModel.transform.localRotation = keyHome; keyModel.SetActive(false); }
            if (needleModel != null) needleModel.localRotation = needleHome;
        }

        // ---------------- vật hiện lên trên cửa ----------------
        IEnumerator Sail()
        {
            if (flagModel == null) yield break;
            var t = flagModel.transform; t.localRotation = flagHome; flagModel.SetActive(true);
            for (float a = 0; a < 1; a += Time.deltaTime / 1.2f) { if (!flagModel.activeSelf) yield break; float e = a * a * (3 - 2 * a); t.localScale = new Vector3(flagScale.x, flagScale.y * Mathf.Lerp(.05f, 1, e), flagScale.z); yield return null; }
            t.localScale = flagScale; IslandAudio.Sfx("splash", SocketPos(0), .3f);
        }
        void MountKey() { if (keyModel != null) { keyModel.transform.localRotation = keyHome; keyModel.SetActive(true); } }
        void MountCompass()
        {
            if (compassModel == null) return; compassModel.localRotation = compassHome; compassModel.gameObject.SetActive(true);
            if (needleModel != null) { needleModel.localRotation = needleHome; needleModel.Rotate(Vector3.up, needle * 45, Space.World); }
            else compassModel.Rotate(Vector3.up, needle * 45, Space.World);
        }
        void MountAnchor() { if (anchorModel != null) anchorModel.SetActive(true); }

        IEnumerator Open()
        {
            var s = IslandSession.Main; opening = true; stage = 4;
            s.Notify("Neo bạc chạm đáy — bến vàng hiện ra! Cửa đá đang chìm xuống…", 5); IslandAudio.Ui("win", .6f);
            // Dùng hết bốn vật phẩm: chúng đã nằm lại trên cửa.
            foreach (var it in Items) s.inventory.Remove(it, 1);
            s.collected.Add(SaveKey); s.Save(); s.hud.Refresh();
            for (float t = 0; t < 1; t += Time.deltaTime / 3.5f)
            {
                if (door != null) door.position = doorHome + Vector3.down * doorSink * (t * t * (3 - 2 * t));
                for (int k = 0; k < grateHome.Length; k++) if (grates[k] != null) grates[k].position = grateHome[k] + Vector3.up * grateLift * t;
                if (Random.value < .2f && door != null) s.effects.Emit(doorHome + door.right * Random.Range(-2.8f, 2.8f) + Vector3.up * .2f - door.forward * .4f, IslandEffect.Smoke);
                s.player.cameraRig.Shake(.03f); yield return null;
            }
            SnapOpen(); opening = false;
            s.Notify("Cửa pháo đài đã mở • song sắt cầu thang được kéo lên. Lên mái — thuyền trưởng bị nguyền đang chờ!", 7);
        }
        void SnapOpen()
        {
            if (door != null) { door.position = doorHome + Vector3.down * doorSink; foreach (var c in door.GetComponentsInChildren<Collider>()) c.enabled = false; foreach (var x in door.GetComponentsInChildren<IslandInteraction>()) x.enabled = false; }
            for (int k = 0; k < grateHome.Length; k++) { if (grates[k] == null) continue; grates[k].position = grateHome[k] + Vector3.up * grateLift; foreach (var c in grates[k].GetComponentsInChildren<Collider>()) c.enabled = false; }
        }

        /// <summary>Nhấn E giữa cửa: hiện bảng mô tả phù điêu và bài thơ (không khắc chữ lên cửa).</summary>
        void ShowRelief()
        {
            int have = 0; foreach (var it in Items) if (IslandSession.Main.inventory.Count(it) > 0) have++;
            IslandLetter.Show("Phù điêu \"Chuyến hải hành\"",
                "Cửa đá chạm nổi con thuyền giữa sóng, quanh thuyền có bốn ổ: cờ ở đỉnh cột buồm, chìa ở bánh lái, la bàn ở mũi, mỏ neo dưới đáy. Người xưa truyền lại:\n<i>" + Poem + "</i>\n" +
                (have < 4 ? "Bạn mới có " + have + "/4 vật phẩm." : "Bạn đã có đủ 4 vật phẩm. Làm đúng thứ tự, sai một bước là cơ cấu kẹt."));
        }

        /// <summary>Mô tả bước hiện tại cho bảng nhiệm vụ và gợi ý (H).</summary>
        public string Hint()
        {
            if (IsOpen) return "";
            int have = 0; foreach (var it in Items) if (IslandSession.Main.inventory.Count(it) > 0) have++;
            if (have < 4 && stage == 0) return "Cửa có 4 ổ khắc hình. Bạn mới có " + have + "/4 vật phẩm.";
            return "Nhấn E giữa cửa xem phù điêu: buồm → bánh lái (xoay đủ vòng) → la bàn chỉ Bắc → thả neo.";
        }
    }
}
