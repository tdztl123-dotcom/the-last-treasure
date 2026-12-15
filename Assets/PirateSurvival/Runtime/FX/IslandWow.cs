using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PirateSurvival
{
    /// <summary>
    /// Các khoảnh khắc cao trào: cột nước khi pháo trúng phao, thanh máu trùm
    /// "Thuyền trưởng bị nguyền" và đoạn phim mở kho báu (rung hang, ánh vàng,
    /// camera quay quanh rương, mưa xu) trước màn CHIẾN THẮNG.
    /// </summary>
    public class IslandWow : MonoBehaviour
    {
        public const string BossId = "guard_8";
        public static readonly Vector3 BossArena = new Vector3(0, 30.05f, 26.5f);
        /// <summary>Câu đố cuối đặt trên mái pháo đài, đỉnh cao nhất của đảo.</summary>
        public static Transform TreasureChest;
        public static readonly Vector3 FortTop = new Vector3(0, 30.03f, 31.5f);
        public static bool CinematicPlaying;
        public static IslandWow Main;

        IslandSession s; IslandEnemy boss;
        GameObject bossBar; Image bossFill; Text bossName; float shownBoss = 1;
        ParticleSystem coins, water;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { Attach(); SceneManager.sceneLoaded += (a, b) => Attach(); }
        static void Attach()
        {
            var session = IslandSession.Main;
            if (session != null && session.GetComponent<IslandWow>() == null) session.gameObject.AddComponent<IslandWow>();
        }

        // Dời câu đố 5 (ba bệ ấn, ghi chú, trạm) từ hang lên mái pháo đài và dựng bệ đá cho ba ấn.
        public const string ChestName = "Ruong_Kho_Bau_Mai";
        public static void MoveFinalToFort()
        {
            IslandPuzzle p5 = null;
            foreach (var q in FindObjectsByType<IslandPuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (q.id.StartsWith("P05")) p5 = q;
            if (p5 == null || p5.site == null) return;
            var delta = FortTop - p5.site.transform.position; if (delta.sqrMagnitude < .01f) return;
            var set = new System.Collections.Generic.List<Transform> { p5.site.transform, p5.transform };
            if (p5.mechanisms != null) foreach (var m in p5.mechanisms) if (m != null) set.Add(m);
            foreach (var x in FindObjectsByType<IslandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (x.puzzle == p5 || (x.id != null && x.id.StartsWith("Clue_P05"))) set.Add(x.transform);
            foreach (var t in set)
            {
                bool hasAncestor = false; foreach (var o in set) if (o != t && t.IsChildOf(o)) hasAncestor = true;
                if (!hasAncestor) t.position += delta;
            }
            // Rương kho báu to nhất đảo (trước nằm trong hang) đưa lên mái, đặt sau ba bệ, phóng to cho xứng tầm.
            Transform best = null; float bestSize = 0;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("SM_Prop_Chest_Lid") || t.parent == null) continue;
                float sz = t.parent.lossyScale.x; if (sz > bestSize) { bestSize = sz; best = t.parent; }
            }
            if (best != null)
            {
                best.position = FortTop + new Vector3(0, 0, 1.4f); best.rotation = Quaternion.LookRotation(Vector3.back);
                best.localScale = best.localScale * (2.1f / Mathf.Max(.01f, best.lossyScale.x));
                best.name = ChestName; p5.site.rewardAnchor = best; TreasureChest = best;
            }
        }

        public static bool BossDefeated { get { var m = IslandSession.Main; return m != null && m.defeated.Contains(BossId); } }

        void Awake()
        {
            Main = this; CinematicPlaying = false;
            var chest = GameObject.Find(ChestName); if (chest != null) { TreasureChest = chest.transform; foreach (var r in chest.GetComponentsInChildren<Renderer>()) SurvivalPerformance.Exempt.Add(r); }
            // Luồng mới: bốn câu đầu giải theo thứ tự tùy ý, mỗi câu cho một vật phẩm mở cửa pháo đài.
            foreach (var p in FindObjectsByType<IslandPuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (p.site != null) p.site.prerequisiteIds = new string[0];
                if (p.id.StartsWith("P01")) p.reward = "key_bronze";
                else if (p.id.StartsWith("P02")) p.reward = "anchor_silver";
                else if (p.id.StartsWith("P03")) p.reward = "stone_compass";
                else if (p.id.StartsWith("P04")) p.reward = "black_flag";
            }
            foreach (var x in FindObjectsByType<IslandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (x.kind == InteractionKind.Clue && x.id != null && x.id.StartsWith("Clue_P05")) x.gameObject.SetActive(false);
            // Bóng mịn: 4 tầng cascade, độ phân giải cao, tầm bóng vừa phải, bias chống răng cưa/sọc.
            QualitySettings.shadowCascades = 4; QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 42; QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.shadowCascade4Split = new Vector3(.06f, .16f, .4f);
            var sun = RenderSettings.sun; if (sun != null) { sun.shadows = LightShadows.Soft; sun.shadowBias = .08f; sun.shadowNormalBias = .6f; sun.shadowResolution = UnityEngine.Rendering.LightShadowResolution.VeryHigh; }
            // Luồng 5 câu đố: ẩn hẳn các trạm, ghi chú và cơ cấu của câu đố đã bỏ.
            foreach (var x in FindObjectsByType<IslandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool dropped = (x.puzzle != null && !IslandSession.IsActivePuzzle(x.puzzle.id)) ||
                               (x.kind == InteractionKind.Clue && x.id.StartsWith("Clue_P") && !IslandSession.IsActivePuzzle(x.id.Substring(5)));
                if (dropped) x.gameObject.SetActive(false);
            }
            foreach (var p in FindObjectsByType<IslandPuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!IslandSession.IsActivePuzzle(p.id) && p.site != null) p.site.gameObject.SetActive(false);
            // Ghi chú mới: gợi mở, không nói thẳng đáp án.
            foreach (var x in FindObjectsByType<IslandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (x.kind == InteractionKind.Clue) foreach (var kv in Clues) if (x.id.StartsWith("Clue_" + kv.Key)) x.clue = kv.Value;
            foreach (var p in FindObjectsByType<IslandPuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var kv in Clues) if (p.id.StartsWith(kv.Key)) p.clue = kv.Value;
        }

        public static readonly System.Collections.Generic.Dictionary<string, string> Clues = new System.Collections.Generic.Dictionary<string, string>
        {
            { "P01", "Lời dặn ghim trước kho: \"Thuyền ra khơi mà mạn nặng mạn nhẹ thì lật giữa sóng. Ta chỉ giao chìa khi cả năm kiện đã lên đòn, và đòn nằm ngang như mặt biển lặng.\"" },
            { "P02", "Nhật ký người gác đèn: \"Lửa đầu thắp nơi mặt trời mọc, dưới bóng rặng dừa. Lửa thứ hai bên kia đảo, nơi mặt trời lặn sau ngọn hải đăng. Lửa cuối cháy ngay chân ta, giữ cửa biển phía Nam.\"  (K: bật la bàn)" },
            { "P03", "Khắc trên phiến đá cổ: \"Ba con mắt của đền. Mắt I và mắt III cùng dõi theo mặt trời lặn; mắt II lệch nửa bước về phía biển Nam.\"  (K: bật la bàn)" },
            { "P04", "Lệnh pháo đài: \"Hai phao cờ đỏ canh bãi đá ngầm. Bắn vỡ cả hai, rương giấu dưới đá ngầm sẽ nổi lên.\"" },
            { "P05", "" },
        };
        public static readonly System.Collections.Generic.Dictionary<string, string> Story = new System.Collections.Generic.Dictionary<string, string>
        {
            { "P01", "Hai đĩa cân ngang nhau — hộp gỗ dưới chân cần cẩu bật nắp!" },
            { "P02", "Ba ngọn lửa cùng cháy — trong hộc tháp cuối là chiếc Mỏ neo bạc." },
            { "P03", "Ba tia sáng chuyển vàng — tảng đá tâm vòng tách đôi, lộ ra La bàn đá." },
            { "P04", "Phao vỡ, rương dưới đá ngầm nổi lên — Cờ đen của thuyền trưởng!" },
            { "P05", "Rương kho báu bật mở — kho báu của thuyền trưởng là của bạn!" },
        };
        void Unused()
        {
        }
        void Start()
        {
            s = IslandSession.Main;
            foreach (var e in FindObjectsByType<IslandEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (e.id == BossId) boss = e;
            if (boss != null && !BossDefeated)
            {
                // Trùm canh cửa hang kho báu: đặt ở bãi trước hang, máu nhiều hơn một chút.
                UnityEngine.AI.NavMeshHit hit;
                var agent = boss.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (UnityEngine.AI.NavMesh.SamplePosition(BossArena, out hit, 6, UnityEngine.AI.NavMesh.AllAreas))
                { if (agent != null && agent.enabled) agent.Warp(hit.position); else boss.transform.position = hit.position; }
                boss.patrol = new Vector3[0];
                boss.maxHealth = boss.health = 380; if (boss.GetComponent<BossBrain>() == null) boss.gameObject.AddComponent<BossBrain>();
                boss.displayName = "Thuyền trưởng bị nguyền";
                // home được ghi ở Start của kẻ địch; cập nhật lại bằng reflection-free cách: gọi lại qua SendMessage không cần.
                boss.SendMessage("ResetHome", SendMessageOptions.DontRequireReceiver);
                // Trùm chỉ xuất hiện khi đã xong câu 4 và người chơi leo lên tới mái pháo đài.
                boss.gameObject.SetActive(false); bossWaiting = true;
            }
            BuildBossBar();
            gameObject.AddComponent<IslandChests>().Setup();
            water = MakeParticles("Wow_Water", new Color(.75f, .93f, 1f, .9f), 220, false);
            coins = MakeParticles("Wow_Coins", new Color(1f, .82f, .25f), 400, true);
        }

        // ---------------- Thanh máu trùm ----------------
        void BuildBossBar()
        {
            var cg = new GameObject("Boss_Canvas", typeof(RectTransform));
            cg.transform.SetParent(transform, false);
            var canvas = cg.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var sc = cg.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
            bossBar = new GameObject("Boss_Bar", typeof(RectTransform));
            bossBar.transform.SetParent(cg.transform, false);
            var rt = (RectTransform)bossBar.transform; rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1); rt.pivot = new Vector2(.5f, 1);
            rt.anchoredPosition = new Vector2(0, -112); rt.sizeDelta = new Vector2(620, 70);
            var bg = bossBar.AddComponent<Image>(); ToonUI.Shape(bg, ToonUI.BrownSoft, ToonUI.Gold, 20, 4);
            var skull = NewImg("Icon", rt, new Vector2(0, .5f), new Vector2(14, 0), new Vector2(52, 52)); skull.sprite = IslandMinimap.Load("icon_skull"); skull.preserveAspect = true;
            bossName = new GameObject("Name", typeof(RectTransform)).AddComponent<Text>();
            bossName.transform.SetParent(rt, false); var nr = bossName.rectTransform; nr.anchorMin = nr.anchorMax = new Vector2(0, 1); nr.pivot = new Vector2(0, 1); nr.anchoredPosition = new Vector2(76, -6); nr.sizeDelta = new Vector2(520, 26);
            bossName.font = ToonUI.Font; bossName.fontSize = 20; bossName.verticalOverflow = VerticalWrapMode.Overflow; bossName.alignment = TextAnchor.MiddleLeft; bossName.color = ToonUI.Gold; bossName.fontStyle = FontStyle.Bold; bossName.raycastTarget = false;
            var track = NewImg("Track", rt, new Vector2(0, 0), new Vector2(76, 12), new Vector2(520, 20)); track.rectTransform.pivot = new Vector2(0, 0); ToonUI.Shape(track, ToonUI.Track, ToonUI.Cream, 10, 2, false);
            bossFill = NewImg("Fill", track.rectTransform, new Vector2(0, .5f), new Vector2(2, 0), new Vector2(516, 16)); ToonUI.Shape(bossFill, ToonUI.Red, new Color(0, 0, 0, 0), 8, 0, false);
            bossBar.SetActive(false);
        }
        static Image NewImg(string name, RectTransform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(parent, false);
            var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(anchor.x, .5f); r.anchoredPosition = pos; r.sizeDelta = size;
            var i = g.AddComponent<Image>(); i.raycastTarget = false; return i;
        }

        bool bossWaiting;
        readonly System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<IslandInteraction, LineRenderer>> clueBeams = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<IslandInteraction, LineRenderer>>();
        void UpdateClueBeams()
        {
            foreach (var kv in clueBeams)
            {
                if (kv.Value == null || kv.Key == null) continue;
                // Ghi chú luôn có cột sáng (đọc lại được bất cứ lúc nào); chưa đọc thì sáng to và nhấp nháy hơn.
                bool read = s.collected.Contains(kv.Key.id); bool on = kv.Key.gameObject.activeInHierarchy;
                if (kv.Value.enabled != on) kv.Value.enabled = on;
                if (on) kv.Value.widthMultiplier = read ? .16f : .3f + Mathf.Sin(Time.time * 3) * .08f;
            }
        }
        void Update()
        {
            if (s == null || bossBar == null) return;
            if (bossWaiting && boss != null && s.player != null)
            {
                bool p4 = false; foreach (var id in s.solved) if (id.StartsWith("P04")) p4 = true;
                var d = s.player.transform.position - BossArena; float flat = new Vector2(d.x, d.z).magnitude;
                if (p4 && flat < 13 && s.player.transform.position.y > BossArena.y - 2.5f)
                {
                    bossWaiting = false; boss.gameObject.SetActive(true);
                    s.effects.Emit(boss.transform.position, IslandEffect.Smoke); s.effects.Emit(boss.transform.position + Vector3.up, IslandEffect.Warning);
                    s.player.cameraRig.Shake(.35f); IslandAudio.Sfx("stone", boss.transform.position, 1f);
                    s.Notify("Thuyền trưởng bị nguyền trỗi dậy từ mái pháo đài!", 4);
                }
            }
            bool show = boss != null && !boss.Dead && boss.gameObject.activeInHierarchy && !s.UIBlocked &&
                        (boss.transform.position - s.player.transform.position).sqrMagnitude < 26 * 26;
            if (bossBar.activeSelf != show) bossBar.SetActive(show);
            if (!show) return;
            float k = Mathf.Clamp01(boss.health / boss.maxHealth);
            shownBoss = Mathf.MoveTowards(shownBoss, k, Time.deltaTime * 1.5f);
            bossFill.rectTransform.sizeDelta = new Vector2(516 * shownBoss, 16);
            bossName.text = boss.displayName.ToUpper() + "   " + Mathf.CeilToInt(boss.health) + " / " + Mathf.RoundToInt(boss.maxHealth);
        }

        // ---------------- Hạt ----------------
        ParticleSystem MakeParticles(string name, Color color, int max, bool coin)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false);
            var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main; m.loop = false; m.playOnAwake = false; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = coin ? new ParticleSystem.MinMaxCurve(2.2f, 3.2f) : new ParticleSystem.MinMaxCurve(1.2f, 1.9f);
            m.startSpeed = coin ? new ParticleSystem.MinMaxCurve(4, 9) : new ParticleSystem.MinMaxCurve(9, 17);
            m.startSize = coin ? new ParticleSystem.MinMaxCurve(.14f, .26f) : new ParticleSystem.MinMaxCurve(.35f, .9f);
            m.gravityModifier = coin ? 1.1f : 1.6f;
            m.startColor = coin ? new ParticleSystem.MinMaxGradient(color, new Color(1, .96f, .6f)) : new ParticleSystem.MinMaxGradient(color, Color.white);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var em = p.emission; em.enabled = true; em.rateOverTime = 0;
            var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = coin ? 35 : 14; sh.radius = coin ? .4f : 1.1f; sh.rotation = new Vector3(-90, 0, 0);
            var col = p.colorOverLifetime; col.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .7f), new GradientAlphaKey(0, 1) }); col.color = gr;
            if (coin) { var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-8, 8); }
            var pr = g.GetComponent<ParticleSystemRenderer>(); pr.material = new Material(Shader.Find("Sprites/Default"));
            pr.material.mainTexture = ToonUI.Circle.texture; // hạt tròn, không có nền vuông
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }

        /// <summary>Cột nước nổ tung khi đạn pháo trúng phao.</summary>
        public void WaterBurst(Vector3 at)
        {
            if (water == null) return;
            water.transform.position = at; water.Emit(140);
            for (int i = 0; i < 4; i++) s.effects.Emit(at + Random.insideUnitSphere * 1.2f, IslandEffect.Splash);
            s.player.cameraRig.Shake(.28f);
            IslandAudio.Sfx("splash", at, 1f);
        }

        // ---------------- Đoạn phim mở kho báu ----------------
        public void PlayTreasure(IslandPuzzle puzzle) { if (!CinematicPlaying) StartCoroutine(Treasure(puzzle)); }
        IEnumerator Treasure(IslandPuzzle puzzle)
        {
            CinematicPlaying = true;
            var cam = s.player.cameraRig; var orbit = cam.GetComponent<OrbitCamera>();
            Transform chest = puzzle.site.rewardAnchor != null ? puzzle.site.rewardAnchor : puzzle.transform;
            Vector3 focus = chest.position + Vector3.up * .6f;
            s.player.combat.SetExternalBusy(7.5f); s.player.InvulnerableUntil = Time.time + 9; s.player.health = Mathf.Max(s.player.health, 1);
            if (orbit != null) orbit.enabled = false;
            var light = new GameObject("Wow_Gold_Light").AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, .78f, .3f); light.range = 7; light.intensity = 0; light.shadows = LightShadows.None;
            light.transform.position = focus + Vector3.up * 1.2f;
            IslandAudio.Ui("win", .8f);
            Vector3 startPos = cam.transform.position; Quaternion startRot = cam.transform.rotation;
            float angle0 = Mathf.Atan2(startPos.x - focus.x, startPos.z - focus.z) * Mathf.Rad2Deg;
            float t = 0, duration = 6.5f; bool coinsOut = false;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = t / duration;
                // 0–1.6s: hang rung, đá rơi. 1.6s: rương bật sáng, mưa xu. Camera quay chậm quanh rương.
                float shake = t < 1.6f ? .12f * (1 - t / 1.6f) + .05f : 0;
                if (t < 1.6f && Random.value < .12f) s.effects.Emit(focus + new Vector3(Random.Range(-4f, 4f), 4, Random.Range(-4f, 4f)), IslandEffect.Landing);
                if (!coinsOut && t > 1.6f) { coinsOut = true; if (TreasureChest != null) foreach (Transform c in TreasureChest) if (c.name.StartsWith("SM_Prop_Chest_Lid")) IslandChests.OpenLid(c, false); coins.transform.position = focus; coins.Emit(260); s.effects.Emit(focus, IslandEffect.Reward); IslandAudio.Sfx("pickup", focus, 1f); }
                if (coinsOut && Random.value < .3f) { coins.transform.position = focus; coins.Emit(6); }
                light.intensity = Mathf.Lerp(0, 1.4f, Mathf.InverseLerp(1.3f, 2.4f, t)) * (1 + .15f * Mathf.Sin(t * 9));
                float ang = (angle0 + k * 140) * Mathf.Deg2Rad; float dist = Mathf.Lerp(6.5f, 3.6f, Mathf.SmoothStep(0, 1, k));
                var pos = focus + new Vector3(Mathf.Sin(ang) * dist, Mathf.Lerp(3.2f, 1.6f, k), Mathf.Cos(ang) * dist) + Random.insideUnitSphere * shake;
                float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .8f));
                cam.transform.position = Vector3.Lerp(startPos, pos, blend);
                cam.transform.rotation = Quaternion.Slerp(startRot, Quaternion.LookRotation(focus - pos), blend);
                yield return null;
            }
            if (orbit != null) orbit.enabled = true;
            Destroy(light.gameObject, 4);
            CinematicPlaying = false;
        }
    }
}
