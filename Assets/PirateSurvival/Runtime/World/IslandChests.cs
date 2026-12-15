using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PirateSurvival
{
    /// <summary>
    /// Rương trên đảo.
    /// • Rương cạnh câu đố: bật nắp khi giải xong câu đố.
    /// • Rương tiếp tế: kẻ địch không còn rơi đạn; đạn và băng nằm trong các rương rải quanh đảo,
    ///   mỗi rương có 1–2 lính xương đứng canh. Nhấn E để mở: +8 đạn, +1 băng.
    /// </summary>
    public class IslandChests : MonoBehaviour
    {
        class Supply { public Transform lid; public IslandInteraction pick; public bool opened; }
        readonly List<Supply> supplies = new List<Supply>();
        static readonly HashSet<Transform> openLids = new HashSet<Transform>();
        public const int AmmoPerChest = 8;

        /// <summary>Gọi từ IslandWow.Start (sau khi đã dời câu đố 5) để dựng rương tiếp tế.</summary>
        public void Setup()
        {
            var s = IslandSession.Main; openLids.Clear(); int k = 0;
            var lids = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            System.Array.Sort(lids, (a, b) => a.position.x != b.position.x ? a.position.x.CompareTo(b.position.x) : a.position.z.CompareTo(b.position.z));
            foreach (var lid in lids)
            {
                if (!lid.name.StartsWith("SM_Prop_Chest_Lid") || !lid.gameObject.activeInHierarchy) continue;
                if (NearPuzzle(lid.position)) continue;
                k++; var root = lid.parent != null ? lid.parent : lid;
                var g = new GameObject("Ruong_Tiep_Te_" + k); g.transform.position = root.position + Vector3.up * .5f;
                var col = g.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 1.2f; g.layer = 28;
                var x = g.AddComponent<IslandInteraction>(); x.kind = InteractionKind.Loot; x.item = "ammo"; x.amount = AmmoPerChest; x.radius = 2.6f;
                x.id = "chest_" + Mathf.RoundToInt(root.position.x) + "_" + Mathf.RoundToInt(root.position.z); x.label = "Mở rương: Đạn súng (+1 băng)";
                var sup = new Supply { lid = lid, pick = x };
                if (s.collected.Contains(x.id)) { sup.opened = true; OpenLid(lid, true); }
                supplies.Add(sup);
                // Lính canh: rương lẻ 1 con, rương chẵn 2 con. Đã hạ thì không xuất hiện lại.
                SpawnGuards(root.position, k % 2 == 0 ? 2 : 1, x.id);
            }
        }

        static bool NearPuzzle(Vector3 p)
        {
            var s = IslandSession.Main;
            foreach (var q in s.puzzles)
            {
                if (q == null || !IslandSession.IsActivePuzzle(q.id)) continue;
                if (Flat(q.site.transform.position, p) < 12) return true;
                if (q.mechanisms != null) foreach (var m in q.mechanisms) if (m != null && Flat(m.position, p) < 12 && Mathf.Abs(m.position.y - p.y) < 9) return true;
            }
            return false;
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

        void SpawnGuards(Vector3 at, int count, string chestId)
        {
            var s = IslandSession.Main; IslandEnemy template = null;
            foreach (var e in FindObjectsByType<IslandEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!e.boss && !e.ranged && !e.id.StartsWith("minion")) { template = e; break; }
            if (template == null) return;
            for (int i = 0; i < count; i++)
            {
                string gid = "guard_" + chestId + "_" + i; if (s.defeated.Contains(gid)) continue;
                var pos = at + Quaternion.Euler(0, i * 140 + 30, 0) * Vector3.forward * 3.2f;
                UnityEngine.AI.NavMeshHit h; if (!UnityEngine.AI.NavMesh.SamplePosition(pos, out h, 4, UnityEngine.AI.NavMesh.AllAreas)) continue;
                bool was = template.gameObject.activeSelf; template.gameObject.SetActive(false);
                var clone = Instantiate(template.gameObject, h.position, Quaternion.LookRotation((at - h.position).sqrMagnitude > .01f ? -(at - h.position) : Vector3.forward), template.transform.parent);
                template.gameObject.SetActive(was);
                var e = clone.GetComponent<IslandEnemy>(); e.id = gid; e.displayName = "Lính canh rương"; e.patrol = new Vector3[0]; clone.name = gid;
                clone.SetActive(true);
            }
        }

        void Update()
        {
            var s = IslandSession.Main; if (s == null) return;
            foreach (var sup in supplies)
            {
                if (sup.opened || sup.pick == null || sup.pick.gameObject.activeSelf) continue;
                sup.opened = true; OpenLid(sup.lid, false);
                s.Give("bandage", 1); s.Notify("Mở rương: +" + AmmoPerChest + " đạn, +1 băng cứu thương", 4);
            }
        }

        /// <summary>Mở các rương nằm cạnh câu đố vừa giải.</summary>
        public static void OpenNear(IslandPuzzle p, bool instant)
        {
            if (p == null) return;
            var pts = new List<Vector3>();
            if (p.mechanisms != null) foreach (var m in p.mechanisms) if (m != null) pts.Add(m.position);
            foreach (var lid in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!lid.name.StartsWith("SM_Prop_Chest_Lid")) continue;
                foreach (var pt in pts) if (Flat(pt, lid.position) < 9 && Mathf.Abs(pt.y - lid.position.y) < 8) { OpenLid(lid, instant); break; }
            }
        }

        public static void OpenLid(Transform lid, bool instant)
        {
            if (lid == null || openLids.Contains(lid)) return; openLids.Add(lid);
            if (instant || IslandSession.Main == null) { lid.localRotation = Quaternion.Euler(-105, 0, 0) * lid.localRotation; return; }
            IslandSession.Main.StartCoroutine(Swing(lid));
        }
        static IEnumerator Swing(Transform lid)
        {
            var a = lid.localRotation; var b = Quaternion.Euler(-105, 0, 0) * a;
            IslandAudio.Sfx("stone", lid.position, .6f); IslandSession.Main.effects.Emit(lid.position + Vector3.up * .3f, IslandEffect.Reward);
            for (float t = 0; t < 1; t += Time.deltaTime / .6f) { float e = 1 - (1 - t) * (1 - t); lid.localRotation = Quaternion.Slerp(a, b, e); yield return null; }
            lid.localRotation = b;
        }
    }
}
