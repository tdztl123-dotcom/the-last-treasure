using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// Map 5 (Đảo Kho Báu): icon HUD/tủ đồ, túi đạn, quái rơi đạn, cột sáng chỉ đường.
/// Bản lưu của người chơi được cất sang bên trước khi chạy và trả lại nguyên vẹn sau đó.
/// </summary>
public class TLT_Map5Tests
{
    const string ScenePath = "Assets/PirateSurvival/Scenes/PirateSurvival.unity";
    static readonly string[] SaveFiles = { "pirate_survival_v2.json", "pirate_survival_v2.json.bak", "pirate_survival_v2.json.tmp" };
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static Type T(string name) => Type.GetType("PirateSurvival." + name + ", Assembly-CSharp", true);
    static object Get(object o, string member)
    {
        var t = o as Type ?? o.GetType(); var target = o is Type ? null : o;
        var f = t.GetField(member, All); if (f != null) return f.GetValue(target);
        return t.GetProperty(member, All).GetValue(target);
    }

    readonly List<string> problems = new List<string>();
    void OnLog(string m, string st, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error) problems.Add(type + ": " + m);
    }

    [UnityTest]
    public IEnumerator Map5HudAmmoDropsAndGuide()
    {
        LogAssert.ignoreFailingMessages = true;
        string dir = Application.persistentDataPath, stash = Path.Combine(dir, "tlt_test_stash");
        Directory.CreateDirectory(stash);
        foreach (var f in SaveFiles) if (File.Exists(Path.Combine(dir, f))) File.Move(Path.Combine(dir, f), Path.Combine(stash, f));
        Application.logMessageReceived += OnLog;
        try
        {
            SceneManager.LoadScene(ScenePath);
            yield return new WaitForSecondsRealtime(4f);
            var session = Get(T("IslandSession"), "Main");
            Assert.NotNull(session, "Không có IslandSession");
            T("IslandSession").GetField("persistenceEnabled").SetValue(session, false);

            // 1) Ảnh UI: thanh máu (art) + icon tủ đồ (itemIcons).
            var hud = Get(session, "hud");
            var icons = (Sprite[])Get(hud, "itemIcons");
            int nullIcons = 0; foreach (var s in icons) if (s == null) nullIcons++;
            Debug.Log($"[TLT-TEST] HUD icons: {icons.Length}, thiếu: {nullIcons}, art: {(Get(hud, "art") != null ? "OK" : "NULL")}");
            Assert.AreEqual(0, nullIcons, "Còn icon tủ đồ bị thiếu");
            Assert.NotNull(Get(hud, "art"), "Ảnh khung thanh máu bị thiếu");
            Assert.NotNull(Resources.Load<Sprite>("UI/Figma/icon_heart"), "Thiếu icon Figma");

            // 2) Đạn: prefab, túi đạn trên đường, lượng đạn đầu game.
            Assert.NotNull(Resources.Load<GameObject>("ItemPickups/ammo"), "Thiếu prefab ItemPickups/ammo");
            var interactionType = T("IslandInteraction");
            yield return new WaitForSecondsRealtime(1f);
            int bags = 0;
            foreach (var i in Object.FindObjectsByType(interactionType, FindObjectsSortMode.None))
                if ((string)Get(i, "item") == "ammo" && ((Component)i).gameObject.activeInHierarchy) bags++;
            var inventory = Get(session, "inventory");
            int reserve = (int)inventory.GetType().GetMethod("Count").Invoke(inventory, new object[] { "ammo" });
            Debug.Log($"[TLT-TEST] Túi/rương đạn trong map: {bags}, đạn dự trữ đầu game: {reserve}");
            Assert.Greater(bags, 0, "Không có túi đạn nào trên map");

            // 3) Hạ một quái -> rơi túi đạn.
            var enemies = (IList)Get(session, "enemies");
            Assert.Greater(enemies.Count, 0, "Không có quái");
            object victim = null; foreach (var e in enemies) if (e != null && !(bool)Get(e, "Dead")) { victim = e; break; }
            Assert.NotNull(victim);
            string id = (string)Get(victim, "id");
            ((Component)victim).gameObject.SetActive(true);
            victim.GetType().GetMethod("Damage").Invoke(victim, new object[] { 100000f, ((Component)victim).transform.position + Vector3.forward * 3f });
            yield return new WaitForSecondsRealtime(1f);
            bool dropped = false;
            foreach (var i in Object.FindObjectsByType(interactionType, FindObjectsSortMode.None))
                if ((string)Get(i, "id") == "drop_ammo_" + id) dropped = true;
            Debug.Log($"[TLT-TEST] Quái {id} rơi đạn: {dropped}");
            Assert.IsTrue(dropped, "Hạ quái nhưng không rơi túi đạn");

            // 4) Cột sáng: bật H, mục tiêu phải là câu đố đầu tiên chưa giải theo thứ tự nhiệm vụ.
            var guideType = T("IslandGuide");
            var guide = ((Component)session).GetComponent(guideType);
            Assert.NotNull(guide, "Không có IslandGuide");
            guideType.GetField("detailedHints").SetValue(guide, true);
            guideType.GetField("thinkAt", All).SetValue(guide, 0f);
            yield return new WaitForSecondsRealtime(.6f);
            var target = (Vector3?)Get(guide, "CurrentTarget");
            Assert.IsTrue(target.HasValue, "Bật H nhưng cột sáng không có mục tiêu");

            string[] order = (string[])Get(T("IslandSession"), "ActiveOrder");
            string first = null;
            foreach (var p in order) if (!(bool)session.GetType().GetMethod("HasPrefix").Invoke(session, new object[] { p })) { first = p; break; }
            object puzzle = null;
            foreach (var p in Object.FindObjectsByType(T("IslandPuzzle"), FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (((string)Get(p, "id")).StartsWith(first)) puzzle = p;
            Vector3 sum = Vector3.zero; int n = 0;
            foreach (var i in Object.FindObjectsByType(interactionType, FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (ReferenceEquals(Get(i, "puzzle"), puzzle)) { sum += ((Component)i).transform.position; n++; }
            Vector3 site = n > 0 ? sum / n : ((Component)puzzle).transform.position;
            float flat = Vector2.Distance(new Vector2(target.Value.x, target.Value.z), new Vector2(site.x, site.z));
            Debug.Log($"[TLT-TEST] Nhiệm vụ đang làm: {first}; cột sáng tại {target.Value}; khu câu đố {site}; lệch {flat:0.0} m");
            // Thiết kế gốc: chưa nhặt manh mối thì cột sáng chỉ vào manh mối của chính câu đó.
            bool atClue = false;
            foreach (var i in Object.FindObjectsByType(interactionType, FindObjectsSortMode.None))
                if ((string)Get(i, "id") == "Clue_" + (string)Get(puzzle, "id") && Vector3.Distance(((Component)i).transform.position, target.Value) < 6f) atClue = true;
            Debug.Log("[TLT-TEST] Cột sáng chỉ vào manh mối của câu: " + atClue);
            Assert.IsTrue(flat < 25f || atClue, "Cột sáng không chỉ về khu câu đố/manh mối của nhiệm vụ hiện tại");

            // 5) Phao bắn pháo phải nằm xa ngoài vịnh.
            foreach (var p in Object.FindObjectsByType(T("IslandPuzzle"), FindObjectsSortMode.None))
            {
                if (!((string)Get(p, "id")).StartsWith("P04")) continue;
                var mech = (Transform[])Get(p, "mechanisms"); var tg = (Transform[])Get(p, "targets");
                for (int k = 0; k < 2; k++)
                {
                    var d = tg[k].position - mech[k].position; d.y = 0;
                    Debug.Log($"[TLT-TEST] Phao {k + 1}: cách pháo {d.magnitude:0} m tại {tg[k].position}");
                    Assert.Greater(d.magnitude, 40f, "Phao vẫn quá gần pháo");
                }
            }
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
            foreach (var p in problems) Debug.Log("[TLT-TEST] LOG " + p);
            Debug.Log("[TLT-TEST] Lỗi/exception khi chạy map 5: " + problems.Count);
            foreach (var f in SaveFiles)
            {
                var live = Path.Combine(dir, f); var kept = Path.Combine(stash, f);
                if (File.Exists(live)) File.Delete(live);
                if (File.Exists(kept)) File.Move(kept, live);
            }
        }
    }
}
