using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateSurvival
{
    /// <summary>
    /// Âm thanh cho toàn game, tổng hợp bằng code (không cần file âm thanh):
    /// tiếng sóng nền, bước chân, chém, súng, trúng đòn, đỡ đòn, nhặt đồ, giải đố, giao diện...
    /// Tự gắn vào IslandSession khi scene tải. Âm lượng chỉnh ở masterVolume.
    /// </summary>
    public class IslandAudio : MonoBehaviour
    {
        public static IslandAudio Main;
        [Range(0, 1)] public float masterVolume = 1f, ambientVolume = .6f;
        const float EffectGain = 1.7f; // các clip tổng hợp khá nhỏ, nâng lên cho rõ

        const int Rate = 22050;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        AudioSource[] pool; int nextSource;
        AudioSource ambient, wind;
        IslandSession s;
        bool wasInventory, wasJournal, wasPuzzle, wasPaused;
        static System.Random rng = new System.Random(7);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; Attach();
        }
        static void OnLoaded(Scene scene, LoadSceneMode mode) { Attach(); }
        static void Attach()
        {
            var session = FindAnyObjectByType<IslandSession>();
            if (session != null && session.GetComponent<IslandAudio>() == null) session.gameObject.AddComponent<IslandAudio>();
        }

        void Awake()
        {
            Main = this;
            s = GetComponent<IslandSession>();
            if (FindAnyObjectByType<AudioListener>() == null && Camera.main != null) Camera.main.gameObject.AddComponent<AudioListener>();
            Build();
            pool = new AudioSource[16];
            for (int i = 0; i < pool.Length; i++)
            {
                var g = new GameObject("Audio_" + i); g.transform.SetParent(transform, false);
                var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.rolloffMode = AudioRolloffMode.Linear;
                a.minDistance = 2; a.maxDistance = 45; a.dopplerLevel = 0; pool[i] = a;
            }
            ambient = Loop("Ambient_Ocean", clips["ocean"], ambientVolume);
            wind = Loop("Ambient_Wind", clips["wind"], ambientVolume * .35f);
        }

        AudioSource Loop(string name, AudioClip clip, float volume)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false);
            var a = g.AddComponent<AudioSource>(); a.clip = clip; a.loop = true; a.spatialBlend = 0; a.volume = volume * masterVolume; a.Play();
            return a;
        }

        void Update()
        {
            if (s == null) return;
            // Âm thanh mở/đóng bảng giao diện.
            if (s.InventoryOpen != wasInventory) Play2D(s.InventoryOpen ? "open" : "close", .5f);
            if (s.JournalOpen != wasJournal) Play2D(s.JournalOpen ? "page" : "close", .5f);
            if ((s.openPuzzle != null) != wasPuzzle) Play2D(s.openPuzzle != null ? "open" : "close", .5f);
            if (s.Paused != wasPaused) Play2D("click", .5f);
            wasInventory = s.InventoryOpen; wasJournal = s.JournalOpen; wasPuzzle = s.openPuzzle != null; wasPaused = s.Paused;

            // Tiếng sóng to hơn khi ở gần/dưới nước, tắt bớt khi tạm dừng.
            if (s.player != null)
            {
                float target = ambientVolume * masterVolume * (s.Paused ? .3f : s.player.Swimming ? 1.4f : 1f);
                ambient.volume = Mathf.MoveTowards(ambient.volume, target, Time.unscaledDeltaTime * .5f);
                ambient.pitch = s.player.HeadUnderwater ? .55f : 1f;
                wind.volume = Mathf.MoveTowards(wind.volume, s.player.HeadUnderwater ? 0 : ambientVolume * masterVolume * .35f, Time.unscaledDeltaTime * .5f);
            }
        }

        // ---------------- API ----------------

        /// <summary>Đặt true quanh một lệnh Emit để chỉ hiện hiệu ứng hình, không phát âm thanh mặc định.</summary>
        public static bool Suppress;
        public static void Effect(IslandEffect type, Vector3 position)
        {
            if (Main == null || Suppress) return;
            switch (type)
            {
                case IslandEffect.Hit: Main.Play("hit", position, .9f, .12f); break;
                case IslandEffect.Muzzle: Main.Play("shot", position, 1f, .08f); break;
                case IslandEffect.Splash: Main.Play("splash", position, .8f, .15f); break;
                case IslandEffect.Heal: Main.Play("heal", position, .6f, 0); break;
                case IslandEffect.Reward: Main.Play("reward", position, .7f, 0); break;
                case IslandEffect.Warning: Main.Play("warning", position, .5f, .05f); break;
                case IslandEffect.Block: Main.Play("block", position, .8f, .1f); break;
                case IslandEffect.Footstep: Main.Play("step", position, .35f, .18f, .06f); break;
                case IslandEffect.Landing: Main.Play("land", position, .6f, .1f); break;
            }
        }
        public static void Sfx(string id, Vector3 position, float volume = .7f) { if (Main != null) Main.Play(id, position, volume, .06f); }
        public static void Ui(string id, float volume = .6f) { if (Main != null) Main.Play2D(id, volume); }

        void Play(string id, Vector3 position, float volume, float pitchJitter, float minGap = .03f)
        {
            AudioClip clip; if (!clips.TryGetValue(id, out clip)) return;
            float last; if (lastPlayed.TryGetValue(id, out last) && Time.unscaledTime - last < minGap) return;
            lastPlayed[id] = Time.unscaledTime;
            var a = pool[nextSource++ % pool.Length];
            a.transform.position = position; a.spatialBlend = .85f; a.clip = clip;
            a.pitch = 1 + (float)(rng.NextDouble() * 2 - 1) * pitchJitter; a.volume = Mathf.Clamp01(volume * EffectGain) * masterVolume; a.Play();
        }
        void Play2D(string id, float volume)
        {
            AudioClip clip; if (!clips.TryGetValue(id, out clip)) return;
            var a = pool[nextSource++ % pool.Length];
            a.spatialBlend = 0; a.clip = clip; a.pitch = 1; a.volume = Mathf.Clamp01(volume * EffectGain) * masterVolume; a.Play();
        }

        // ---------------- Tổng hợp âm thanh ----------------

        void Build()
        {
            clips["hit"] = Make("hit", .22f, (t, d) => Sine(t, 95 - 40 * t / d) * Env(t, .002f, .16f) * .9f + Noise() * Env(t, .001f, .05f) * .5f);
            clips["shot"] = Make("shot", .5f, (t, d) => Lp(Noise(), .35f) * Env(t, .001f, .18f) + Sine(t, 60) * Env(t, .001f, .25f) * .8f);
            clips["splash"] = Make("splash", .6f, (t, d) => Lp(Noise(), .25f) * Env(t, .01f, .35f) * .9f);
            clips["heal"] = Make("heal", .7f, (t, d) => Arp(t, new[] { 523f, 659f, 784f }, .12f, .45f) * .5f);
            clips["reward"] = Make("reward", 1.0f, (t, d) => Arp(t, new[] { 523f, 659f, 784f, 1047f }, .09f, .6f) * .55f);
            clips["win"] = Make("win", 2.4f, (t, d) => Arp(t, new[] { 392f, 523f, 659f, 784f, 659f, 784f, 1047f }, .16f, 1.2f) * .5f);
            clips["warning"] = Make("warning", .3f, (t, d) => Square(t, t < .14f ? 220 : 180) * Env(t, .005f, .25f) * .25f);
            clips["block"] = Make("block", .45f, (t, d) => (Sine(t, 1180) + Sine(t, 1730) * .6f + Sine(t, 2650) * .4f) * Env(t, .001f, .3f) * .35f + Noise() * Env(t, .001f, .02f) * .4f);
            clips["step"] = Make("step", .09f, (t, d) => Lp(Noise(), .18f) * Env(t, .002f, .06f) * 1.1f);
            clips["land"] = Make("land", .25f, (t, d) => (Lp(Noise(), .12f) + Sine(t, 70) * .7f) * Env(t, .002f, .18f));
            clips["whoosh"] = Make("whoosh", .32f, (t, d) => Hp(Noise(), .6f) * Mathf.Sin(Mathf.PI * t / d) * .45f);
            clips["click"] = Make("click", .05f, (t, d) => Sine(t, 1400) * Env(t, .001f, .035f) * .5f);
            clips["open"] = Make("open", .16f, (t, d) => (Sine(t, 660 + 600 * t / d) * .4f + Hp(Noise(), .5f) * .15f) * Env(t, .005f, .12f));
            clips["close"] = Make("close", .14f, (t, d) => Sine(t, 900 - 450 * t / d) * Env(t, .005f, .1f) * .4f);
            clips["page"] = Make("page", .25f, (t, d) => Hp(Noise(), .45f) * Mathf.Sin(Mathf.PI * t / d) * .3f);
            clips["error"] = Make("error", .32f, (t, d) => Square(t, 150) * ((t < .12f || t > .18f) ? 1 : 0) * Env(t, .003f, .3f) * .22f);
            clips["select"] = Make("select", .14f, (t, d) => (Sine(t, 880) * .5f + Sine(t, 1320) * .25f) * Env(t, .002f, .11f) + Lp(Noise(), .2f) * Env(t, .001f, .04f) * .5f);
            clips["stone"] = Make("stone", .35f, (t, d) => Lp(Noise(), .08f) * Env(t, .01f, .3f) * 1.3f + Sine(t, 110) * Env(t, .005f, .2f) * .4f);
            clips["craft"] = Make("craft", .45f, (t, d) => { float u = t % .2f; return (Sine(u, 1500) * .4f + Noise() * .5f) * Env(u, .001f, .07f); });
            clips["pickup"] = Make("pickup", .22f, (t, d) => Sine(t, t < .08f ? 740 : 1110) * Env(t, .003f, .2f) * .45f);
            clips["ocean"] = MakeLoop("ocean", 8f, (t, d) => Lp(Noise(), .06f) * (.55f + .45f * Mathf.Sin(2 * Mathf.PI * t / 4f)) * 1.6f);
            clips["wind"] = MakeLoop("wind", 6f, (t, d) => Hp(Lp(Noise(), .3f), .5f) * (.6f + .4f * Mathf.Sin(2 * Mathf.PI * t / 3f)) * .5f);
        }

        // Bộ lọc dùng trạng thái chung — mỗi clip được tạo tuần tự nên an toàn.
        float lpState, hpState, hpPrev;
        float Lp(float x, float a) { lpState += a * (x - lpState); return lpState; }
        float Hp(float x, float a) { float y = a * (hpState + x - hpPrev); hpPrev = x; hpState = y; return y; }
        static float Noise() { return (float)(rng.NextDouble() * 2 - 1); }
        static float Sine(float t, float f) { return Mathf.Sin(2 * Mathf.PI * f * t); }
        static float Square(float t, float f) { return Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)); }
        static float Env(float t, float attack, float decay) { return t < attack ? t / attack : Mathf.Exp(-(t - attack) / Mathf.Max(.0001f, decay) * 3f); }
        static float Arp(float t, float[] notes, float step, float tail)
        {
            float v = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                float u = t - i * step; if (u < 0) continue;
                v += (Sine(u, notes[i]) + Sine(u, notes[i] * 2) * .25f) * Env(u, .004f, tail);
            }
            return v / Mathf.Sqrt(notes.Length);
        }

        AudioClip Make(string name, float seconds, System.Func<float, float, float> f)
        {
            lpState = hpState = hpPrev = 0;
            int n = Mathf.CeilToInt(seconds * Rate); var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float fade = Mathf.Clamp01((n - i) / (Rate * .01f)); // chống tiếng "tách" ở cuối
                data[i] = Mathf.Clamp(f(t, seconds) * fade, -1, 1);
            }
            var clip = AudioClip.Create("Sfx_" + name, n, 1, Rate, false); clip.SetData(data, 0); return clip;
        }
        AudioClip MakeLoop(string name, float seconds, System.Func<float, float, float> f)
        {
            // Tạo dài hơn rồi trộn chéo đoạn cuối vào đầu để vòng lặp liền mạch.
            lpState = hpState = hpPrev = 0;
            int n = Mathf.CeilToInt(seconds * Rate), x = Rate; var raw = new float[n + x];
            for (int i = 0; i < raw.Length; i++) raw[i] = f(i / (float)Rate, seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = raw[i];
            for (int i = 0; i < x; i++) { float k = i / (float)x; data[i] = raw[i] * k + raw[n + i] * (1 - k); }
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i], -1, 1);
            var clip = AudioClip.Create("Loop_" + name, n, 1, Rate, false); clip.SetData(data, 0); return clip;
        }
    }

    /// <summary>Phản hồi hình ảnh: vật nảy, khựng hình khi trúng đòn, chớp đỏ, đẩy lùi, số sát thương, viền đỏ màn hình.</summary>
    public static class IslandFeedback
    {
        static readonly Dictionary<Animator, float> frozen = new Dictionary<Animator, float>();
        /// <summary>Khựng animation của hai bên trong vài phần trăm giây để đòn đánh có "lực".</summary>
        public static void HitStop(float seconds, params Animator[] animators)
        {
            if (seconds <= 0 || IslandSession.Main == null) return;
            IslandSession.Main.StartCoroutine(HitStopRoutine(seconds, animators));
        }
        static IEnumerator HitStopRoutine(float seconds, Animator[] animators)
        {
            foreach (var a in animators) if (a != null && !frozen.ContainsKey(a)) { frozen[a] = a.speed; a.speed = .03f; }
            yield return new WaitForSecondsRealtime(seconds);
            foreach (var a in animators) { float sp; if (a != null && frozen.TryGetValue(a, out sp)) { a.speed = sp; frozen.Remove(a); } }
        }

        static MaterialPropertyBlock block;
        public static void Flash(Transform target, Color color, float seconds = .12f)
        {
            if (target == null || IslandSession.Main == null) return;
            IslandSession.Main.StartCoroutine(FlashRoutine(target.GetComponentsInChildren<Renderer>(), color, seconds));
        }
        static IEnumerator FlashRoutine(Renderer[] renderers, Color color, float seconds)
        {
            if (block == null) block = new MaterialPropertyBlock();
            float t = 0;
            while (t < seconds)
            {
                t += Time.deltaTime; float k = 1 - t / seconds;
                var c = Color.Lerp(Color.white, color, k);
                foreach (var r in renderers) { if (r == null || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue; block.Clear(); block.SetColor("_Color", c); block.SetColor("_BaseColor", c); r.SetPropertyBlock(block); }
                yield return null;
            }
            foreach (var r in renderers) if (r != null && !(r is ParticleSystemRenderer)) r.SetPropertyBlock(null);
        }

        public static void Knockback(UnityEngine.AI.NavMeshAgent agent, Vector3 away, float distance)
        {
            if (agent == null || IslandSession.Main == null) return;
            away.y = 0; if (away.sqrMagnitude < .001f) return;
            IslandSession.Main.StartCoroutine(KnockRoutine(agent, away.normalized * distance));
        }
        static IEnumerator KnockRoutine(UnityEngine.AI.NavMeshAgent agent, Vector3 offset)
        {
            float t = 0, d = .16f; Vector3 done = Vector3.zero;
            while (t < d && agent != null && agent.enabled && agent.isOnNavMesh)
            {
                t += Time.deltaTime; float k = Mathf.Sin(Mathf.Clamp01(t / d) * Mathf.PI * .5f);
                var step = offset * k - done; agent.Move(step); done += step;
                yield return null;
            }
        }

        // ---- Số sát thương & viền đỏ ----
        static Canvas canvas; static Font font; static UnityEngine.UI.Image vignette; static float vignetteAlpha;
        static void EnsureCanvas()
        {
            if (canvas != null) return;
            var g = new GameObject("Feedback_Canvas"); Object.DontDestroyOnLoad(g);
            canvas = g.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 44;
            var scaler = g.AddComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var vg = new GameObject("Hurt_Vignette", typeof(RectTransform)); vg.transform.SetParent(g.transform, false);
            var vr = vg.GetComponent<RectTransform>(); vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one; vr.offsetMin = vr.offsetMax = Vector2.zero;
            vignette = vg.AddComponent<UnityEngine.UI.Image>(); vignette.sprite = VignetteSprite(); vignette.raycastTarget = false; vignette.color = new Color(.75f, 0, 0, 0);
            g.AddComponent<FeedbackTicker>();
        }
        static Sprite VignetteSprite()
        {
            const int N = 128; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = (x + .5f) / N * 2 - 1, dy = (y + .5f) / N * 2 - 1; float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01((d - .55f) / .6f) * 255));
                }
            tex.SetPixels32(px); tex.Apply(); return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(.5f, .5f));
        }
        public static void Hurt(float strength) { EnsureCanvas(); vignetteAlpha = Mathf.Clamp01(Mathf.Max(vignetteAlpha, strength)); }
        class FeedbackTicker : MonoBehaviour
        {
            void Update()
            {
                vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, 0, Time.unscaledDeltaTime * 1.6f);
                if (vignette != null) vignette.color = new Color(.75f, 0, 0, vignetteAlpha * .8f);
            }
        }

        public static void DamageNumber(Vector3 world, float amount, bool critical)
        {
            if (IslandSession.Main == null) return; EnsureCanvas();
            var g = new GameObject("Damage", typeof(RectTransform)); g.transform.SetParent(canvas.transform, false);
            var t = g.AddComponent<UnityEngine.UI.Text>(); t.font = font; t.fontSize = critical ? 46 : 34; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            t.text = Mathf.RoundToInt(amount).ToString(); t.color = critical ? new Color(1f, .35f, .2f) : new Color(1f, .9f, .55f);
            g.AddComponent<UnityEngine.UI.Outline>().effectColor = new Color(0, 0, 0, .85f);
            IslandSession.Main.StartCoroutine(NumberRoutine(g.GetComponent<RectTransform>(), t, world + Random.insideUnitSphere * .25f));
        }
        static IEnumerator NumberRoutine(RectTransform r, UnityEngine.UI.Text t, Vector3 world)
        {
            float time = 0, life = .85f; var cam = Camera.main; var canvasRect = canvas.GetComponent<RectTransform>();
            while (time < life && r != null)
            {
                time += Time.deltaTime; float k = time / life;
                if (cam == null) cam = Camera.main;
                var sp = cam != null ? cam.WorldToScreenPoint(world + Vector3.up * k * .9f) : Vector3.zero;
                r.gameObject.SetActive(sp.z > 0);
                Vector2 local; RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out local); r.anchoredPosition = local;
                float pop = k < .15f ? Mathf.Lerp(1.6f, 1f, k / .15f) : 1f; r.localScale = Vector3.one * pop;
                var c = t.color; c.a = 1 - Mathf.Clamp01((k - .55f) / .45f); t.color = c;
                yield return null;
            }
            if (r != null) Object.Destroy(r.gameObject);
        }
        static readonly Dictionary<Transform, Vector3> baseScale = new Dictionary<Transform, Vector3>();
        public static void Punch(Transform target, float amount = .1f)
        {
            if (target == null || IslandSession.Main == null) return;
            IslandSession.Main.StartCoroutine(PunchRoutine(target, amount));
        }
        static IEnumerator PunchRoutine(Transform t, float amount)
        {
            Vector3 original;
            if (!baseScale.TryGetValue(t, out original)) { original = t.localScale; baseScale[t] = original; }
            float time = 0, duration = .22f;
            while (time < duration && t != null)
            {
                time += Time.deltaTime;
                float k = time / duration;
                float bump = Mathf.Sin(k * Mathf.PI) * (1 - k * .4f) * amount;
                t.localScale = original * (1 + bump);
                yield return null;
            }
            if (t != null) t.localScale = original;
        }
    }
}
