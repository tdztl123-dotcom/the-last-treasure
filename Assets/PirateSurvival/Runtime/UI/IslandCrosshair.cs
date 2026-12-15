using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PirateSurvival
{
    /// <summary>
    /// Tâm ngắm giữa màn hình khi cầm súng: thu nhỏ khi giữ chuột phải, chuyển đỏ khi
    /// chĩa vào kẻ địch hoặc phao trong tầm, chớp dấu X khi bắn trúng, kèm số đạn x/5.
    /// Vẽ bằng Image (không dùng chữ "+").
    /// </summary>
    public class IslandCrosshair : MonoBehaviour
    {
        IslandSession s; RectTransform root; RectTransform[] bars = new RectTransform[4]; Image[] barImgs = new Image[4];
        Image dot; Image[] marks = new Image[4]; Text ammo; float hitUntil, gap = 14; bool lastKill;
        readonly RaycastHit[] hits = new RaycastHit[16];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { Attach(); SceneManager.sceneLoaded += (a, b) => Attach(); }
        static void Attach()
        {
            var session = IslandSession.Main;
            if (session != null && session.GetComponent<IslandCrosshair>() == null) session.gameObject.AddComponent<IslandCrosshair>();
        }

        void Start()
        {
            s = IslandSession.Main;
            var cg = new GameObject("Crosshair_Canvas", typeof(RectTransform)); cg.transform.SetParent(transform, false);
            var c = cg.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 42;
            var sc = cg.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
            root = new GameObject("Crosshair", typeof(RectTransform)).GetComponent<RectTransform>(); root.SetParent(cg.transform, false);
            root.anchorMin = root.anchorMax = new Vector2(.5f, .5f); root.sizeDelta = Vector2.zero;
            for (int i = 0; i < 4; i++)
            {
                barImgs[i] = Bar("Thanh" + i, i % 2 == 0 ? new Vector2(4, 14) : new Vector2(14, 4)); bars[i] = barImgs[i].rectTransform;
                marks[i] = Bar("Trung" + i, new Vector2(4, 14)); marks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45 + 90 * i);
                var dir = Quaternion.Euler(0, 0, 45 + 90 * i) * Vector3.up; marks[i].rectTransform.anchoredPosition = dir * 15;
            }
            dot = Bar("Chấm", new Vector2(5, 5));
            ammo = new GameObject("Đạn", typeof(RectTransform)).AddComponent<Text>(); ammo.transform.SetParent(root, false);
            ammo.rectTransform.anchoredPosition = new Vector2(70, -26); ammo.rectTransform.sizeDelta = new Vector2(90, 30);
            ammo.font = ToonUI.Font; ammo.fontSize = 20; ammo.fontStyle = FontStyle.Bold; ammo.alignment = TextAnchor.MiddleLeft; ammo.raycastTarget = false;
            ToonUI.Outline(ammo);
            IslandEnemy.ShotHit += OnHit;
            root.gameObject.SetActive(false);
        }
        void OnDestroy() { IslandEnemy.ShotHit -= OnHit; }
        void OnHit(bool kill) { hitUntil = Time.unscaledTime + (kill ? .35f : .2f); lastKill = kill; IslandAudio.Ui("click", .35f); }

        Image Bar(string name, Vector2 size)
        {
            var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(root, false);
            var i = g.AddComponent<Image>(); i.raycastTarget = false; i.rectTransform.sizeDelta = size;
            var o = g.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .7f); o.effectDistance = new Vector2(1.5f, -1.5f);
            return i;
        }

        void LateUpdate()
        {
            if (s == null || root == null) return;
            var combat = s.player.combat;
            bool show = combat.weapon == 1 && !s.UIBlocked && !s.player.Dead && !s.player.Swimming && !IslandWow.CinematicPlaying;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;

            bool onTarget = combat.AssistTarget() != null || LookingAtTarget();
            Color col = onTarget ? new Color(1f, .3f, .25f) : Color.white;
            gap = Mathf.Lerp(gap, combat.Aiming ? 7 : 16, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 12));
            for (int i = 0; i < 4; i++)
            {
                var dir = new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left }[i];
                bars[i].anchoredPosition = dir * (gap + 7); barImgs[i].color = col;
                bool hit = Time.unscaledTime < hitUntil; marks[i].enabled = hit; marks[i].color = lastKill ? new Color(1f, .3f, .25f) : Color.white;
            }
            dot.color = col;
            int mag = combat.magazine;
            ammo.text = mag + " / " + SurvivorCombat.MagazineSize;
            ammo.color = mag == 0 ? new Color(1f, .35f, .3f) : mag <= 1 ? ToonUI.Gold : Color.white;
        }

        // Chĩa vào phao của câu đố pháo, hoặc trúng collider kẻ địch theo tia giữa màn hình.
        bool LookingAtTarget()
        {
            var cam = s.player.cameraRig.transform;
            int n = Physics.RaycastNonAlloc(new Ray(cam.position, cam.forward), hits, 60, 1 << 29, QueryTriggerInteraction.Ignore);
            if (n > 0) return true;
            if (s.puzzles == null) return false;
            foreach (var p in s.puzzles)
            {
                if (p == null || p.targets == null || !p.id.StartsWith("P04") || p.Solved) continue;
                foreach (var t in p.targets)
                    if (t != null && (t.position - cam.position).sqrMagnitude < 90 * 90 && Vector3.Angle(cam.forward, t.position - cam.position) < 3f) return true;
            }
            return false;
        }
    }
}
