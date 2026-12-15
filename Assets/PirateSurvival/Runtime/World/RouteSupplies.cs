using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateSurvival
{
    /// <summary>
    /// Đặt túi đạn và băng cứu thương dọc đường đi giữa các câu đố
    /// (bến cảng → bãi trung tâm → hang kho báu). Túi đạn mọc lại sau một lúc
    /// để người chơi không bao giờ bị kẹt vì hết đạn.
    /// </summary>
    public class RouteSupplies : MonoBehaviour
    {
        static readonly Vector2[] AmmoSpots =
        {
            new Vector2(-35, -45), new Vector2(-27, -36), new Vector2(-14, -35), new Vector2(-3, -33),
            new Vector2(10, -30), new Vector2(19, -28), new Vector2(21, -31)
        };
        static readonly Vector2[] BandageSpots = { new Vector2(-20, -31), new Vector2(8, -36), new Vector2(27, -36) };
        public const string MarkerGroup = "PS_Diem_Tiep_Te";
        public int ammoPerBag = 5;
        public float ammoRespawnSeconds = 75, bandageRespawnSeconds = 150;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { Attach(); SceneManager.sceneLoaded += (s, m) => Attach(); }
        static void Attach()
        {
            var session = IslandSession.Main;
            if (session != null && session.GetComponent<RouteSupplies>() == null) session.gameObject.AddComponent<RouteSupplies>();
        }

        void Start()
        {
            // Mỗi khu câu đố có 1 túi đạn; các khu xen kẽ có thêm 1 băng.
            var session = IslandSession.Main; if (session == null || session.puzzles == null) return;
            // Điểm tiếp tế đặt sẵn trong scene (nhóm PS_Diem_Tiep_Te): kéo điểm nào đi đâu thì túi xuất hiện ở đó.
            var group = GameObject.Find(MarkerGroup);
            if (group != null)
            {
                var spots = new System.Collections.Generic.List<Transform>(); foreach (Transform c in group.transform) spots.Add(c);
                foreach (var c in spots)
                {
                    bool bandage = c.name.Contains("bandage");
                    Spawn(c.name, c.position, bandage ? "bandage" : "ammo", bandage ? 1 : ammoPerBag, bandage ? bandageRespawnSeconds : ammoRespawnSeconds);
                }
                group.SetActive(false); // ẩn mô hình xem trước
                return;
            }
            int n = 0;
            Spawn("route_ammo_start", new Vector3(-35, 1.4f, -45), "ammo", ammoPerBag, ammoRespawnSeconds);
            foreach (var puzzle in session.puzzles)
            {
                if (puzzle == null || puzzle.site == null || !IslandSession.IsActivePuzzle(puzzle.id)) continue;
                var c = puzzle.site.transform.position;
                Spawn("route_ammo_" + n, Near(c, 5, n * 1.3f), "ammo", ammoPerBag, ammoRespawnSeconds);
                Spawn("route_bandage_" + n, Near(c, 6, n * 1.3f + 2.5f), "bandage", 1, bandageRespawnSeconds);
                n++;
            }
        }

        public static Vector3 Near(Vector3 c, float radius, float angle)
        {
            for (int k = 0; k < 12; k++)
            {
                float a = angle + k * .5236f;
                var probe = c + new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
                UnityEngine.AI.NavMeshHit hit;
                if (UnityEngine.AI.NavMesh.SamplePosition(probe, out hit, 1.2f, UnityEngine.AI.NavMesh.AllAreas)) return hit.position;
            }
            return c + new Vector3(2, 0, 2);
        }

        void Spawn(string uid, Vector3 spot, string item, int amount, float respawn)
        {
            var session = IslandSession.Main; if (session == null) return;
            var model = PickupVisual.FindModel(item); var info = IslandItems.Get(item);
            if (model == null || info == null) return;
            const int mask = ~((1 << 28) | (1 << 29));
            var position = spot;
            RaycastHit hit; // bám xuống mặt đất ngay dưới điểm NavMesh
            if (Physics.Raycast(spot + Vector3.up * 1.5f, Vector3.down, out hit, 4, mask, QueryTriggerInteraction.Ignore)) position = hit.point + Vector3.up * .15f;
            var g = new GameObject("Supply_" + uid);
            g.transform.SetParent(transform, true);
            g.transform.position = position;
            g.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            var interaction = g.AddComponent<IslandInteraction>();
            interaction.kind = InteractionKind.Loot; interaction.item = item; interaction.amount = amount; interaction.id = uid;
            interaction.label = item == "ammo" ? "Túi đạn" : info.name;
            interaction.respawnSeconds = respawn;
            if (PickupVisual.Attach(interaction, model, false) == null) Destroy(g);
        }
    }
}
