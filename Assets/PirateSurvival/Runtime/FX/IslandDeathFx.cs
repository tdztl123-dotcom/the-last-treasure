using System.Collections;
using UnityEngine;

namespace PirateSurvival
{
    /// <summary>
    /// Khi chết: nhân vật ngã ngửa xuống đất, nằm một nhịp rồi tan biến thành khói và hạt sáng.
    /// Người chơi được dựng lại nguyên trạng khi hồi sinh (Restore).
    /// </summary>
    public class IslandDeathFx : MonoBehaviour
    {
        Quaternion startRot; Vector3 startScale; Animator animator; Renderer[] renderers; bool running;

        public static IslandDeathFx Play(GameObject who, float lie = 1.2f, bool destroy = true)
        {
            var fx = who.GetComponent<IslandDeathFx>(); if (fx == null) fx = who.AddComponent<IslandDeathFx>();
            if (!fx.running) fx.StartCoroutine(fx.Run(lie, destroy));
            return fx;
        }
        public static void Restore(GameObject who)
        {
            var fx = who.GetComponent<IslandDeathFx>(); if (fx == null) return;
            fx.StopAllCoroutines(); fx.running = false;
            who.transform.rotation = Quaternion.Euler(0, fx.startRot.eulerAngles.y, 0); who.transform.localScale = fx.startScale;
            if (fx.animator != null) fx.animator.enabled = true;
            if (fx.renderers != null) foreach (var r in fx.renderers) if (r != null) r.enabled = true;
        }

        IEnumerator Run(float lie, bool destroy)
        {
            running = true; startRot = transform.rotation; startScale = transform.localScale;
            animator = GetComponentInChildren<Animator>(); renderers = GetComponentsInChildren<Renderer>();
            var s = IslandSession.Main;
            yield return new WaitForSeconds(.25f);
            if (animator != null) animator.enabled = false; // giữ nguyên tư thế lúc trúng đòn
            // Ngã ngửa ra sau quanh gót chân.
            var pivot = transform.position; var axis = transform.right; float fell = 0, t = 0;
            while (t < .55f)
            {
                t += Time.deltaTime; float k = Mathf.Clamp01(t / .55f); float target = -88f * k * k;
                transform.RotateAround(pivot, axis, target - fell); fell = target; yield return null;
            }
            if (s != null) { IslandAudio.Sfx("land", transform.position, .8f); s.effects.Emit(transform.position, IslandEffect.Landing); }
            yield return new WaitForSeconds(lie);
            // Tan biến: chìm xuống, thu nhỏ, khói và hạt sáng bay lên.
            t = 0; var basePos = transform.position;
            while (t < 1.1f)
            {
                t += Time.deltaTime; float k = Mathf.Clamp01(t / 1.1f);
                transform.position = basePos + Vector3.down * .35f * k;
                transform.localScale = startScale * Mathf.Lerp(1, .05f, k * k);
                if (s != null && Random.value < .35f) s.effects.Emit(basePos + Vector3.up * .3f + Random.insideUnitSphere * .6f, Random.value < .5f ? IslandEffect.Smoke : IslandEffect.Heal);
                yield return null;
            }
            foreach (var r in renderers) if (r != null) r.enabled = false;
            running = false;
            if (destroy) Destroy(gameObject, .1f);
        }
    }

    /// <summary>
    /// Chiêu của Thuyền trưởng bị nguyền: đập đất (vòng cảnh báo), lao tới chém,
    /// gọi lính xương khi còn nửa máu và nổi giận (nhanh hơn).
    /// </summary>
    public class BossBrain : MonoBehaviour
    {
        IslandEnemy enemy; UnityEngine.AI.NavMeshAgent agent; float nextMove; bool summoned, enraged, busy; LineRenderer ring; float baseSpeed;
        void Start()
        {
            enemy = GetComponent<IslandEnemy>(); agent = GetComponent<UnityEngine.AI.NavMeshAgent>(); baseSpeed = agent != null ? agent.speed : 3.5f;
            nextMove = Time.time + 4;
            var g = new GameObject("Boss_Ring"); ring = g.AddComponent<LineRenderer>(); ring.loop = true; ring.positionCount = 40; ring.useWorldSpace = true;
            ring.material = new Material(Shader.Find("Sprites/Default")); ring.startColor = ring.endColor = new Color(1, .2f, .15f, .85f); ring.widthMultiplier = .12f; ring.enabled = false;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void OnDestroy() { if (ring != null) Destroy(ring.gameObject); }
        void Update()
        {
            var s = IslandSession.Main; if (s == null || enemy == null || enemy.Dead || busy) { if (ring != null && enemy != null && enemy.Dead) ring.enabled = false; return; }
            var p = s.player; float d = Vector3.Distance(p.transform.position, transform.position);
            if (d > 18 || p.Dead) return;
            if (!enraged && enemy.health < enemy.maxHealth * .5f)
            {
                enraged = true; if (agent != null) agent.speed = baseSpeed * 1.35f;
                s.Notify("Thuyền trưởng nổi giận! Hắn gọi lính xương trỗi dậy!", 4); s.player.cameraRig.Shake(.25f);
                if (!summoned) { summoned = true; Summon(); }
            }
            if (Time.time < nextMove) return;
            nextMove = Time.time + (enraged ? Random.Range(3f, 4.5f) : Random.Range(4.5f, 6.5f));
            if (d < 5.5f) StartCoroutine(Slam());
            else if (d < 14) StartCoroutine(Charge());
        }
        void Lock(bool on) { busy = on; enemy.enabled = !on; if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = on; }

        IEnumerator Slam()
        {
            var s = IslandSession.Main; Lock(true); float radius = enraged ? 4.5f : 3.6f;
            enemy.animationRig.Action("Slash1", 1.2f);
            ring.enabled = true; float t = 0;
            while (t < .9f) { t += Time.deltaTime; DrawRing(transform.position, radius * Mathf.Clamp01(t / .9f)); transform.position += Vector3.up * Mathf.Sin(t / .9f * Mathf.PI) * Time.deltaTime * 1.2f; yield return null; }
            ring.enabled = false;
            for (int i = 0; i < 8; i++) s.effects.Emit(transform.position + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * radius * .7f, IslandEffect.Landing);
            s.player.cameraRig.Shake(.35f); IslandAudio.Sfx("land", transform.position, 1);
            if (Vector3.Distance(s.player.transform.position, transform.position) < radius) s.player.Damage(enraged ? 30 : 24, transform.position);
            yield return new WaitForSeconds(.6f); Lock(false);
        }
        IEnumerator Charge()
        {
            var s = IslandSession.Main; Lock(true);
            var dir = s.player.transform.position - transform.position; dir.y = 0; dir.Normalize(); transform.rotation = Quaternion.LookRotation(dir);
            s.effects.Emit(transform.position + Vector3.up * 1.2f, IslandEffect.Warning); enemy.animationRig.Action("Aim", .7f);
            yield return new WaitForSeconds(.65f);
            enemy.animationRig.Action("Slash2", .6f); float t = 0; bool hit = false; float speed = enraged ? 20 : 16;
            while (t < .5f)
            {
                t += Time.deltaTime; var step = dir * speed * Time.deltaTime;
                if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(step); else transform.position += step;
                if (!hit && Vector3.Distance(s.player.transform.position, transform.position) < 1.8f) { hit = true; s.player.Damage(enraged ? 26 : 20, transform.position); s.player.cameraRig.Shake(.2f); }
                if (Random.value < .5f) s.effects.Emit(transform.position, IslandEffect.Footstep);
                yield return null;
            }
            yield return new WaitForSeconds(.5f); Lock(false);
        }
        void Summon()
        {
            IslandEnemy template = null;
            foreach (var e in FindObjectsByType<IslandEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!e.boss && !e.ranged && e != enemy) { template = e; break; }
            if (template == null) return;
            for (int i = 0; i < 2; i++)
            {
                var pos = transform.position + Quaternion.Euler(0, 90 + i * 180, 0) * transform.forward * 3;
                UnityEngine.AI.NavMeshHit h; if (UnityEngine.AI.NavMesh.SamplePosition(pos, out h, 4, UnityEngine.AI.NavMesh.AllAreas)) pos = h.position;
                var clone = Instantiate(template.gameObject, pos, transform.rotation, template.transform.parent);
                var e = clone.GetComponent<IslandEnemy>(); e.id = "minion_" + i + "_" + Time.frameCount; e.maxHealth = e.health = 60; e.displayName = "Lính xương triệu hồi"; e.patrol = new Vector3[0];
                clone.SetActive(true); IslandSession.Main.effects.Emit(pos, IslandEffect.Smoke); IslandSession.Main.effects.Emit(pos + Vector3.up, IslandEffect.Warning);
            }
        }
        void DrawRing(Vector3 c, float r) { for (int i = 0; i < 40; i++) { float a = i / 40f * Mathf.PI * 2; ring.SetPosition(i, c + new Vector3(Mathf.Cos(a) * r, .15f, Mathf.Sin(a) * r)); } }
    }
}
