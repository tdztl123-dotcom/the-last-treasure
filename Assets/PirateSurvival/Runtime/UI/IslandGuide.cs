using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PirateSurvival
{
    /// <summary>
    /// Hệ thống dẫn đường: luôn chọn bước tiếp theo trên con đường đến chiến thắng,
    /// hiển thị mũi tên, khoảng cách, điểm đánh dấu trên màn hình và cột sáng trong thế giới.
    /// Phím H bật/tắt gợi ý chi tiết (lời giải từng câu đố). Phím G ẩn/hiện dẫn đường.
    /// Tự gắn vào IslandSession khi scene tải, không cần sửa scene.
    /// </summary>
    public class IslandGuide : MonoBehaviour
    {
        // Thứ tự giống IslandSession.Objective.
        static readonly string[] Order = IslandSession.ActiveOrder;
        static readonly string[] Dirs = { "Bắc", "Đông Bắc", "Đông", "Đông Nam", "Nam", "Tây Nam", "Tây", "Tây Bắc" };

        public bool guideVisible = true, detailedHints;
        public static readonly string[] TaskNames = { "Cân hàng trong kho ở cảng", "Thắp ba ngọn lửa hiệu", "Xoay ba trụ đá đúng hướng", "Bắn pháo trúng hai phao", "Mở cửa pháo đài & tìm kho báu" };
        public Color beaconColor = new Color(1f, .773f, .192f, .95f);

        IslandSession s;
        IslandPuzzle[] puzzles;
        IslandInteraction[] interactions;
        float rescanAt, thinkAt;

        // Bước hiện tại
        string stepTitle = "", stepBody = "", stepHint = "";
        Vector3? target;
        bool won, winShown;

        // UI
        Font font;
        RectTransform canvasRect, marker, arrow, edgeArrow;
        Text title, body, distance, turn, markerText, winText;
        Sprite arrowSprite;
        GameObject panel, winPanel;
        LineRenderer beacon;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Attach(); }
        static void Attach()
        {
            var session = FindAnyObjectByType<IslandSession>();
            if (session != null && session.GetComponent<IslandGuide>() == null) session.gameObject.AddComponent<IslandGuide>();
        }

        void Start()
        {
            s = GetComponent<IslandSession>();
            font = ToonUI.Font;
            BuildUI();
            BuildBeacon();
            Rescan();
            won = AllSolved();
            winShown = won; // Đã thắng từ bản lưu cũ thì không bật lại bảng chiến thắng.
        }

        void Rescan()
        {
            // Không sắp xếp + quét thưa để tránh khựng hình định kỳ.
            puzzles = FindObjectsByType<IslandPuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            interactions = FindObjectsByType<IslandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            rescanAt = Time.time + 6f;
        }

        void Update()
        {
            if (s == null || s.player == null) return;
            if (Input.GetKeyDown(KeyCode.H) && (!s.UIBlocked || s.openPuzzle != null)) { detailedHints = !detailedHints; s.Notify(detailedHints ? "Bật gợi ý & chỉ đường (H)" : "Tắt gợi ý & chỉ đường (H)"); thinkAt = 0; }

            if (Time.time > rescanAt) Rescan();
            if (Time.time > thinkAt) { thinkAt = Time.time + .25f; Decide(); }

            if (!won && AllSolved()) won = true;
            if (won && !winShown && !IslandWow.CinematicPlaying) ShowWin();
            if (winPanel.activeSelf && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))) winPanel.SetActive(false);

            Present();
        }

        // ---------------- Logic chọn bước tiếp theo ----------------

        void Decide()
        {
            target = null; stepHint = "";
            Vector3 me = s.player.transform.position;
            int done = SolvedCount();
            if (won)
            {
                stepTitle = "NHIỆM VỤ 5/5 • HOÀN THÀNH";
                stepBody = "Bạn đã tìm thấy kho báu. Tự do khám phá và săn đội gác còn lại.";
                return;
            }
            // Đứng trong khu của câu đố nào (chưa giải) thì bảng nhiệm vụ, gợi ý và cột sáng theo câu đó.
            // Ở ngoài mọi khu thì theo thứ tự P01..P04; đủ bốn câu thì tới cửa pháo đài.
            IslandPuzzle p = NearbyPuzzle(me);
            if (p == null)
                foreach (var prefix in Order)
                {
                    if (prefix == "P05" || s.HasPrefix(prefix)) continue;
                    foreach (var q in puzzles) if (q != null && q.id.StartsWith(prefix)) { p = q; break; }
                    if (p != null) break;
                }
            focus = p;
            bool compassUseful = false;
            if (p == null)
            {
                foreach (var q in puzzles) if (q != null && q.id.StartsWith("P05")) p = q;
                stepTitle = "NHIỆM VỤ " + done + "/5 • " + TaskNames[4].ToUpper();
                var door = IslandFortDoor.Main;
                if (!IslandFortDoor.IsOpen)
                {
                    target = door != null ? door.Front : Vector3.zero;
                    stepBody = "Lên cổng vòm pháo đài, nhấn E giữa cửa đá xem phù điêu rồi gắn bốn vật phẩm.";
                    if (detailedHints && door != null) stepHint = door.Hint();
                    compassUseful = door != null && door.stage >= 2;
                }
                else if (!IslandWow.BossDefeated)
                {
                    IslandEnemy boss = null;
                    foreach (var e in s.enemies) if (e != null && e.id == IslandWow.BossId && !e.Dead) boss = e;
                    target = boss != null ? boss.transform.position : IslandWow.BossArena;
                    stepBody = "Lên mái pháo đài, hạ Thuyền trưởng bị nguyền đang canh rương.";
                    if (detailedHints) stepHint = "Giữ chuột phải ngắm và bắn, F để né, Q băng bó khi máu thấp.";
                }
                else
                {
                    target = IslandWow.TreasureChest != null ? IslandWow.TreasureChest.position : IslandWow.FortTop;
                    stepBody = "Mở rương kho báu trên mái pháo đài.";
                }
            }
            else
            {
                int n = System.Array.IndexOf(Order, p.id.Substring(0, 3));
                stepTitle = "NHIỆM VỤ " + done + "/5 • " + TaskNames[Mathf.Clamp(n, 0, 4)].ToUpper();
                stepBody = p.Description;
                if (!s.inventory.CanAdd(p.reward, 1)) stepBody = "Túi đầy. Dùng bớt đồ để chừa chỗ cho phần thưởng.";
                else if (p.id.StartsWith("P04") && s.inventory.Count("ammo") < 2) stepBody = "Pháo cần đạn. Nhặt túi đạn hoặc hạ lính gác xương.";
                if (detailedHints)
                {
                    stepHint = Nudge(p);
                    var clue = Find(i => i.kind == InteractionKind.Clue && i.id == "Clue_" + p.id);
                    if (clue != null && clue.gameObject.activeInHierarchy && !s.collected.Contains(clue.id)) target = clue.transform.position;
                    else
                    {
                        // Chỉ tới điểm tương tác gần nhất của câu đố (cột lửa gần nhất chưa thắp với P02), không chỉ thẳng vật đúng.
                        target = NearestSitePoint(p, me);
                        // Câu 4: chỉ thẳng tới khẩu pháo gần nhất chưa bắn trúng (pháo nằm ở sân phía Nam, xa điểm gốc câu đố).
                        if (p.id.StartsWith("P04") && p.mechanisms != null)
                        {
                            float bd = float.MaxValue;
                            for (int k = 0; k < p.mechanisms.Length && k < 2; k++)
                            {
                                if (p.mechanisms[k] == null || (k == 0 ? p.firedA : p.firedB)) continue;
                                float d = (p.mechanisms[k].position - me).sqrMagnitude; if (d < bd) { bd = d; target = p.mechanisms[k].position; }
                            }
                        }
                        if (p.IsSequence)
                        {
                            IslandInteraction near = null; float bd = float.MaxValue;
                            foreach (var x in interactions) if (x != null && x.puzzle == p && x.puzzleInput >= 0 && !p.IsLit(x.puzzleInput))
                            { float d = (x.transform.position - me).sqrMagnitude; if (d < bd) { bd = d; near = x; } }
                            if (near != null) target = near.transform.position;
                        }
                    }
                }
                compassUseful = p.id.StartsWith("P02") || p.id.StartsWith("P03");
            }
            var compass = GetComponent<IslandCompass>();
            if (compassUseful && (compass == null || !compass.Visible)) stepHint = (stepHint != "" ? stepHint + "\n" : "") + "Nhấn K để bật la bàn — câu này liên quan đến phương hướng.";
            if (!detailedHints) stepHint = (stepHint != "" ? stepHint + "\n" : "") + "H: gợi ý & chỉ đường";
        }

        // Gợi ý tầng 2 (H): gợi mở cách nghĩ, không nói thẳng đáp án.
        string Nudge(IslandPuzzle p)
        {
            if (p.id.StartsWith("P01")) return "Gợi ý: năm kiện nặng tổng 460 kg, mỗi đĩa phải đúng 230 kg. Một đĩa 3 kiện, đĩa kia 2 kiện.";
            if (p.id.StartsWith("P02")) return "Gợi ý: mặt trời mọc ở Đông, lặn ở Tây. Thứ tự là Đông → Tây → Nam; xem minimap và la bàn (K).";
            if (p.id.StartsWith("P03")) return "Gợi ý: mặt trời lặn ở phía Tây. \"Nửa bước\" là một lần xoay 45°; biển Nam nằm về phía Nam. Bật la bàn (K) để đọc hướng tia sáng.";
            if (p.id.StartsWith("P04")) return "Gợi ý: giữ Ctrl để ngắm qua vai; phao thứ hai sẽ trôi — bắn đón đầu.";
            return "";
        }

        static bool InputCorrect(IslandPuzzle p, int i)
        {
            if (p.id.StartsWith("P01")) return p.values[i] != 0 && p.values[0] != 0 && (p.values[i] == p.values[0]) == (i < 3);
            if (p.id.StartsWith("P05")) return p.values[i] == i;
            return p.values[i] == p.solution[i];
        }

        static int DirIndex(Vector3 from, Vector3 to)
        {
            var d = to - from;
            return (Mathf.RoundToInt(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg / 45f) + 8) % 8;
        }

        IslandPuzzle NextPuzzle()
        {
            foreach (var prefix in Order)
            {
                if (s.HasPrefix(prefix)) continue;
                foreach (var p in puzzles) if (p != null && p.id.StartsWith(prefix) && (p.Unlocked || (prefix == "P05" && s.Prerequisites(p.site.prerequisiteIds)))) return p;
            }
            // Dự phòng: bất kỳ câu đố nào chưa giải nhưng đã mở.
            foreach (var p in puzzles) if (p != null && !p.Solved && p.Unlocked && IslandSession.IsActivePuzzle(p.id)) return p;
            return null;
        }

        bool AllSolved()
        {
            if (puzzles == null || puzzles.Length == 0) return false;
            foreach (var prefix in Order) if (!s.HasPrefix(prefix)) return false;
            return true;
        }

        int SolvedCount() { int n = 0; foreach (var prefix in Order) if (s.HasPrefix(prefix)) n++; return n; }

        Vector3? NearestLoot(string item, Vector3 from)
        {
            IslandInteraction best = null; float bestD = float.MaxValue;
            foreach (var i in interactions)
            {
                if (i == null || !i.gameObject.activeInHierarchy || i.kind != InteractionKind.Loot || i.item != item) continue;
                float d = (i.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best != null ? best.transform.position : (Vector3?)null;
        }

        // ---- Khu câu đố ----
        const float ZoneRadius = 20f, ZoneKeep = 28f;
        IslandPuzzle focus;

        // Các điểm thuộc khu câu đố: gốc câu đố, manh mối, mọi điểm tương tác và cơ chế (trụ, pháo, cột lửa...).
        void ZonePoints(IslandPuzzle p, List<Vector3> pts)
        {
            pts.Clear(); pts.Add(p.transform.position);
            if (p.mechanisms != null) foreach (var m in p.mechanisms) if (m != null) pts.Add(m.position);
            if (interactions != null)
                foreach (var x in interactions)
                    if (x != null && x.gameObject.activeInHierarchy && (x.puzzle == p || (x.kind == InteractionKind.Clue && x.id == "Clue_" + p.id))) pts.Add(x.transform.position);
        }
        readonly List<Vector3> zoneBuf = new List<Vector3>();
        float ZoneDistance(IslandPuzzle p, Vector3 me)
        {
            ZonePoints(p, zoneBuf); float best = float.MaxValue;
            foreach (var v in zoneBuf) { var d = v - me; d.y *= .5f; best = Mathf.Min(best, d.magnitude); }
            return best;
        }
        IslandPuzzle NearbyPuzzle(Vector3 me)
        {
            if (puzzles == null) return null;
            // Giữ câu đang theo dõi thêm một đoạn để bảng không nhảy qua lại ở ranh giới hai khu.
            if (focus != null && !focus.Solved && !focus.id.StartsWith("P05") && ZoneDistance(focus, me) < ZoneKeep) return focus;
            IslandPuzzle best = null; float bd = ZoneRadius;
            foreach (var q in puzzles)
            {
                if (q == null || q.id.StartsWith("P05") || !IslandSession.IsActivePuzzle(q.id) || s.HasPrefix(q.id.Substring(0, 3))) continue;
                float d = ZoneDistance(q, me); if (d < bd) { bd = d; best = q; }
            }
            return best;
        }

        // Điểm người chơi cần tới: điểm tương tác đang dùng được gần nhất của câu đố; không có thì cơ chế gần nhất; cuối cùng là gốc câu đố.
        Vector3 NearestSitePoint(IslandPuzzle p, Vector3 me)
        {
            Vector3? best = null; float bd = float.MaxValue;
            if (interactions != null)
                foreach (var x in interactions)
                    if (x != null && x.puzzle == p && x.enabled && x.gameObject.activeInHierarchy)
                    { float d = (x.transform.position - me).sqrMagnitude; if (d < bd) { bd = d; best = x.transform.position; } }
            if (best == null && p.mechanisms != null)
                foreach (var m in p.mechanisms)
                    if (m != null) { float d = (m.position - me).sqrMagnitude; if (d < bd) { bd = d; best = m.position; } }
            return best ?? p.transform.position;
        }

        // Đặt chân cột sáng xuống nền ngay dưới điểm đích. Chỉ dò từ sát điểm đích xuống để không bám lên mái nhà,
        // tán cây hay mái hiên phía trên (manh mối ghim trên vách, điểm tương tác dưới mái).
        static Vector3 Grounded(Vector3 point)
        {
            RaycastHit hit;
            if (Physics.Raycast(point + Vector3.up * .4f, Vector3.down, out hit, 8f, ~(1 << 28 | 1 << 29), QueryTriggerInteraction.Ignore)) return hit.point;
            return point;
        }

        IslandInteraction Find(System.Predicate<IslandInteraction> match)
        {
            foreach (var i in interactions) if (i != null && match(i)) return i;
            return null;
        }

        // ---------------- Hiển thị ----------------

        void Present()
        {
            bool blocked = s.UIBlocked;
            bool showPanel = guideVisible && (!blocked || s.openPuzzle != null) && !winPanel.activeSelf;
            panel.SetActive(showPanel);
            title.text = stepTitle;
            body.text = stepBody + (stepHint != "" ? "\n<color=#FFD36B>" + stepHint + "</color>" : "");

            var cam = Camera.main;
            bool hasTarget = target.HasValue && cam != null && detailedHints && !blocked; // chỉ đường chỉ hiện khi bật H
            beacon.enabled = hasTarget;
            if (sparkles != null) { var em = sparkles.emission; em.enabled = hasTarget; }
            marker.gameObject.SetActive(hasTarget);
            if (!hasTarget) return;

            Vector3 t = Grounded(target.Value);
            float meters = Vector3.Distance(s.player.transform.position, t);
            beacon.SetPosition(0, t);
            beacon.SetPosition(1, t + Vector3.up * 22f);
            float w = Mathf.Lerp(.12f, .7f, Mathf.InverseLerp(4, 120, meters)) * (1f + .25f * Mathf.Sin(Time.time * 9f));
            beacon.startWidth = w; beacon.endWidth = w * .3f;
            float tw = .65f + .35f * Mathf.PerlinNoise(Time.time * 6f, 0);
            var bc = beaconColor; bc.a = tw; var tc = Color.white; tc.a = .05f;
            beacon.startColor = bc; beacon.endColor = tc;
            if (sparkles != null) sparkles.transform.position = t;
            var fwd = cam.transform.forward; fwd.y = 0;
            var dir = t - s.player.transform.position; dir.y = 0;
            float angle = Vector3.SignedAngle(fwd, dir, Vector3.up);

            // Điểm đánh dấu trên màn hình, kẹp vào mép khi ở ngoài khung hình.
            Vector3 sp = cam.WorldToScreenPoint(t + Vector3.up * 1.5f);
            bool behind = sp.z < 0;
            if (behind) sp = -sp;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out local);
            Vector2 half = canvasRect.rect.size * .5f - new Vector2(80, 110);
            bool offscreen = behind || Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y;
            if (offscreen)
            {
                // Khi khuất: đặt ở mép theo hướng rẽ, mũi tên chĩa ra ngoài.
                if (behind || local.sqrMagnitude < 1f) local = new Vector2(Mathf.Sign(angle) * half.x, -half.y * .3f);
                float k = Mathf.Max(Mathf.Abs(local.x) / half.x, Mathf.Abs(local.y) / half.y, 1f);
                local /= k;
                edgeArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg - 90f);
                edgeArrow.anchoredPosition = local.normalized * 48f;
            }
            edgeArrow.gameObject.SetActive(offscreen);
            marker.anchoredPosition = local;
            markerText.text = offscreen ? Mathf.RoundToInt(meters) + " m" : "●\n" + Mathf.RoundToInt(meters) + " m";
            float pulse = .75f + .25f * Mathf.Sin(Time.unscaledTime * 4);
            markerText.color = new Color(beaconColor.r, beaconColor.g, beaconColor.b, pulse);
        }

        void ShowWin()
        {
            winShown = true;
            winPanel.SetActive(true);
            winText.text = "<size=64><b>CHIẾN THẮNG!</b></size>\n\nBạn đã giải mọi bí mật của quần đảo\nvà mở phong ấn kho báu.\n\n" +
                           "Thời gian: " + Mathf.FloorToInt(Time.timeSinceLevelLoad / 60) + " phút " + Mathf.FloorToInt(Time.timeSinceLevelLoad % 60) + " giây   •   Bộ xương đã hạ: " + s.kills + "\n\n<size=26><color=#FFD36B>Enter / Space để tiếp tục khám phá</color></size>";
            if (s.effects != null) { IslandAudio.Suppress = true; s.effects.Emit(s.player.transform.position + Vector3.up, IslandEffect.Reward); IslandAudio.Suppress = false; }
            IslandAudio.Ui("win", .9f);
        }

        ParticleSystem sparkles;
        public Vector3? CurrentTarget { get { return detailedHints ? target : null; } }
        void BuildBeacon()
        {
            var g = new GameObject("Guide_Beacon");
            g.transform.SetParent(transform, false);
            beacon = g.AddComponent<LineRenderer>();
            beacon.positionCount = 2;
            beacon.useWorldSpace = true;
            beacon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beacon.receiveShadows = false;
            var shader = Shader.Find("Sprites/Default");
            beacon.material = new Material(shader);
            var bottom = beaconColor; bottom.a = 1f;
            var top = beaconColor; top.a = .15f;
            beacon.startColor = bottom; beacon.endColor = top;
            beacon.alignment = LineAlignment.View; beacon.numCapVertices = 4;
            beacon.enabled = false;

            // Hạt lấp lánh bay dọc cột sáng.
            var sg = new GameObject("Guide_Sparkles");
            sg.transform.SetParent(transform, false);
            sparkles = sg.AddComponent<ParticleSystem>();
            sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparkles.main; main.loop = true; main.startLifetime = 1.8f; main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.08f, .22f); main.maxParticles = 120;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, beaconColor); main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = sparkles.emission; em.rateOverTime = 28; em.enabled = false;
            var sh = sparkles.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .45f; sh.rotation = new Vector3(-90, 0, 0);
            var vel = sparkles.velocityOverLifetime; vel.enabled = true; vel.y = new ParticleSystem.MinMaxCurve(2.5f, 6f); vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = sparkles.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(beaconColor, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var sz = sparkles.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var pr = sg.GetComponent<ParticleSystemRenderer>(); pr.material = new Material(Shader.Find("Sprites/Default")); pr.material.mainTexture = ToonUI.Circle.texture; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sparkles.Play();
        }

        void BuildUI()
        {
            var cg = new GameObject("Guide_Canvas", typeof(RectTransform));
            cg.transform.SetParent(transform, false);
            var canvas = cg.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45; // dưới các bảng của HUD (50)
            var scaler = cg.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvasRect = cg.GetComponent<RectTransform>();

            arrowSprite = MakeArrowSprite();

            // Bảng mục tiêu: dưới la bàn của HUD (la bàn nằm ở 1002–1042 px), giữa hai bảng Sinh tồn và Nhật ký.
            panel = Box(canvasRect, new Vector2(0, 1), new Vector2(20, -118), new Vector2(560, 112), new Color(.035f, .09f, .12f, .82f));

            ToonUI.DarkPanel(panel.GetComponent<Image>());
            title = Label(panel.transform, "", 19, TextAnchor.UpperLeft); title.fontStyle = FontStyle.Bold; title.color = beaconColor;
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(18, -10), new Vector2(530, 26));
            body = Label(panel.transform, "", 14, TextAnchor.UpperLeft); body.color = ToonUI.Cream;
            Place(body.rectTransform, new Vector2(0, 1), new Vector2(18, -38), new Vector2(530, 72));

            // Điểm đánh dấu trên màn hình + mũi tên ở mép khi mục tiêu khuất.
            var mg = new GameObject("Marker", typeof(RectTransform));
            mg.transform.SetParent(canvasRect, false);
            marker = mg.GetComponent<RectTransform>();
            marker.anchorMin = marker.anchorMax = new Vector2(.5f, .5f); marker.sizeDelta = new Vector2(120, 80);
            markerText = Label(marker, "", 24, TextAnchor.MiddleCenter);
            markerText.rectTransform.anchorMin = Vector2.zero; markerText.rectTransform.anchorMax = Vector2.one;
            markerText.rectTransform.offsetMin = markerText.rectTransform.offsetMax = Vector2.zero;
            var outline = markerText.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(.12f, .06f, .02f, .9f); outline.effectDistance = new Vector2(2, -2);
            var eg = new GameObject("EdgeArrow", typeof(RectTransform));
            eg.transform.SetParent(marker, false);
            edgeArrow = eg.GetComponent<RectTransform>(); edgeArrow.sizeDelta = new Vector2(46, 46);
            var ei = eg.AddComponent<Image>(); ei.sprite = arrowSprite; ei.color = beaconColor; ei.raycastTarget = false;
            eg.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .8f);

            // Bảng chiến thắng.
            winPanel = Box(canvasRect, new Vector2(.5f, .5f), Vector2.zero, new Vector2(900, 520), new Color(.06f, .04f, .02f, .9f));
            ToonUI.CreamCard(winPanel.GetComponent<Image>());
            winText = Label(winPanel.transform, "", 30, TextAnchor.MiddleCenter); winText.color = ToonUI.Brown;
            winText.rectTransform.anchorMin = Vector2.zero; winText.rectTransform.anchorMax = Vector2.one;
            winText.rectTransform.offsetMin = new Vector2(30, 30); winText.rectTransform.offsetMax = new Vector2(-30, -30);
            winPanel.SetActive(false);
        }

        static Sprite MakeArrowSprite()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float cx = Mathf.Abs(x + .5f - N / 2f);
                    bool head = y >= 30 && y < 62 && cx <= (62 - y) * (30f / 32f);
                    bool shaft = y >= 4 && y < 31 && cx <= 8;
                    px[y * N + x] = head || shaft ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100);
        }

        GameObject Box(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var g = new GameObject("Guide_Panel", typeof(RectTransform));
            g.transform.SetParent(parent, false);
            var r = g.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
            var img = g.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
            return g;
        }

        static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
        }

        Text Label(Transform parent, string text, int size, TextAnchor align)
        {
            var g = new GameObject("Guide_Text", typeof(RectTransform));
            g.transform.SetParent(parent, false);
            var t = g.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = align; t.text = text; t.color = Color.white;
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
