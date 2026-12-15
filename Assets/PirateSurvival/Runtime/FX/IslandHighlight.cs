using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateSurvival
{
    /// <summary>
    /// Vật tương tác (đồ nhặt, ghi chú, trạm và cơ cấu câu đố) phát sáng vàng ấm khi
    /// người chơi lại gần ~5 m, thở chậm; vật đang được chọn để nhấn E sáng rõ hơn.
    /// Dùng MaterialPropertyBlock nên không tạo material mới.
    /// </summary>
    public class IslandHighlight : MonoBehaviour
    {
        public float range = 5f;
        public Color glow = new Color(1f, .72f, .28f);
        class Entry { public IslandInteraction x; public Renderer[] renderers; public float level; }
        readonly Dictionary<IslandInteraction, Entry> entries = new Dictionary<IslandInteraction, Entry>();
        readonly List<Entry> lit = new List<Entry>();
        readonly Collider[] buffer = new Collider[48];
        MaterialPropertyBlock block; IslandSession s; SurvivorInteractor interactor; ParticleSystem sparkle; float queryAt;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly HashSet<Material> prepared = new HashSet<Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { Attach(); SceneManager.sceneLoaded += (a, b) => Attach(); }
        static void Attach()
        {
            var session = IslandSession.Main;
            if (session != null && session.GetComponent<IslandHighlight>() == null) session.gameObject.AddComponent<IslandHighlight>();
        }

        void Start()
        {
            s = IslandSession.Main; block = new MaterialPropertyBlock();
            interactor = s.player.GetComponent<SurvivorInteractor>();
            var g = new GameObject("Highlight_Sparkle"); g.transform.SetParent(transform, false);
            sparkle = g.AddComponent<ParticleSystem>(); sparkle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = sparkle.main; m.loop = false; m.playOnAwake = false; m.startLifetime = 1.1f; m.startSpeed = .4f; m.maxParticles = 80;
            m.startSize = new ParticleSystem.MinMaxCurve(.05f, .12f); m.startColor = new ParticleSystem.MinMaxGradient(Color.white, glow); m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = -.15f;
            var em = sparkle.emission; em.rateOverTime = 0;
            var sh = sparkle.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .45f;
            var col = sparkle.colorOverLifetime; col.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(glow, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(0, 1) }); col.color = gr;
            var pr = g.GetComponent<ParticleSystemRenderer>(); pr.material = new Material(Shader.Find("Sprites/Default")); pr.material.mainTexture = ToonUI.Circle.texture; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        bool Wanted(IslandInteraction x)
        {
            if (x == null || !x.enabled || !x.gameObject.activeInHierarchy) return false;
            if (x.kind == InteractionKind.Puzzle && x.puzzle != null) return !x.puzzle.Solved && x.puzzle.Unlocked;
            if (x.kind == InteractionKind.Clue) return !s.collected.Contains(x.id);
            return x.kind == InteractionKind.Loot || x.kind == InteractionKind.Camp;
        }

        Entry Get(IslandInteraction x)
        {
            Entry e; if (entries.TryGetValue(x, out e)) return e;
            // Vật có mô hình riêng thì dùng mô hình đó; trigger rỗng thì lấy mô hình nhỏ quanh nó ở cấp cha.
            var own = x.GetComponentsInChildren<Renderer>();
            var list = new List<Renderer>();
            if (own.Length > 0) list.AddRange(own);
            else if (x.transform.parent != null)
                foreach (var r in x.transform.parent.GetComponentsInChildren<Renderer>())
                    if (r.bounds.size.magnitude < 6 && (r.bounds.center - x.transform.position).sqrMagnitude < 3.5f * 3.5f) list.Add(r);
            list.RemoveAll(r => r == null || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || r.transform.IsChildOf(s.player.transform) || r.GetComponentInParent<IslandEnemy>() != null);
            foreach (var r in list)
                foreach (var mat in r.sharedMaterials)
                    if (mat != null && !prepared.Contains(mat) && mat.HasProperty(Emission))
                    {
                        prepared.Add(mat);
                        // Chỉ bật keyword cho vật liệu chưa phát sáng (màu emission đen) để không đổi diện mạo gốc.
                        if (mat.GetColor(Emission).maxColorComponent < .01f) mat.EnableKeyword("_EMISSION");
                    }
            e = new Entry { x = x, renderers = list.ToArray() }; entries[x] = e; return e;
        }

        void Update()
        {
            if (s == null || s.player == null) return;
            var me = s.player.transform.position + Vector3.up;
            if (Time.time > queryAt)
            {
                queryAt = Time.time + .2f;
                int n = Physics.OverlapSphereNonAlloc(me, range, buffer, 1 << 28, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++)
                {
                    var x = buffer[i].GetComponentInParent<IslandInteraction>();
                    if (!Wanted(x)) continue; var e = Get(x); if (!lit.Contains(e)) lit.Add(e);
                }
            }
            var nearest = interactor != null ? interactor.nearest : null;
            float breathe = .55f + .45f * Mathf.Sin(Time.time * 3.2f);
            for (int i = lit.Count - 1; i >= 0; i--)
            {
                var e = lit[i];
                bool alive = e.x != null && Wanted(e.x);
                float d = alive ? Vector3.Distance(me, e.x.transform.position) : 99;
                float goal = !alive || d > range ? 0 : (e.x == nearest ? 1f : .45f * Mathf.InverseLerp(range, range * .5f, d) + .25f);
                e.level = Mathf.MoveTowards(e.level, goal, Time.deltaTime * 2.5f);
                var c = glow * (e.level * (e.x == nearest ? .55f + .45f * breathe : .7f + .3f * breathe) * 1.25f);
                foreach (var r in e.renderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(block); block.SetColor(Emission, c); r.SetPropertyBlock(block);
                }
                if (e.level <= 0 && goal <= 0) { foreach (var r in e.renderers) if (r != null) { r.SetPropertyBlock(null); } lit.RemoveAt(i); }
            }
            // Vài hạt lấp lánh quanh món đồ nhặt được đang chọn.
            if (nearest != null && nearest.kind == InteractionKind.Loot && Random.value < Time.deltaTime * 14)
            { sparkle.transform.position = nearest.transform.position + Vector3.up * .3f; sparkle.Emit(1); }
        }
    }
}
