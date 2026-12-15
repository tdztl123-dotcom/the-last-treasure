using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(1000)]
public sealed partial class HAAdventureUI
{
    private const float EnemyHudDistance = 28f;
    private static readonly Color EnemyNamePurple = new Color32(76, 29, 149, 255);
    private static readonly Color EnemyTrackPurple = new Color32(42, 27, 61, 255);
    private readonly Dictionary<EnemyHealth, EnemyBar> enemyBars = new();
    private RectTransform enemyHud;
    private Camera gameplayCamera;
    private EnemyBar visibleBoss;

    private sealed class EnemyBar
    {
        public RectTransform Root;
        public RectTransform Fill;
        public float FillWidth;
        public Collider Body;
        public Text Value;
        public int Current = -1;
        public int Max = -1;

        public void SetHealth(int current, int max)
        {
            if (current == Current && max == Max) return;
            Current = current;
            Max = max;
            var fraction = Mathf.Clamp01((float)current / Mathf.Max(1, max));
            Fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, FillWidth * fraction);
            if (Value != null) Value.text = $"{current} / {max}";
        }
    }

    private void InitializeEnemyHealthBars()
    {
        enemyHud = Stretch("Enemy Health Bars", P(HAAdventureFlow.Page.Playing));
        enemyHud.SetAsFirstSibling();
        EnemyHealth.Enabled += AddEnemyHealthBar;
        EnemyHealth.Disabled += RemoveEnemyHealthBar;

        foreach (var enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            if (enemy.isActiveAndEnabled) AddEnemyHealthBar(enemy);
    }

    private void UnsubscribeEnemyHealthBars()
    {
        EnemyHealth.Enabled -= AddEnemyHealthBar;
        EnemyHealth.Disabled -= RemoveEnemyHealthBar;
    }

    private void AddEnemyHealthBar(EnemyHealth enemy)
    {
        if (enemy.gameObject.scene != gameObject.scene || enemyBars.ContainsKey(enemy)) return;

        bool boss = enemy.ShowBossHealthBar;
        float width = boss ? 548 : 210;
        float nameWidth = boss ? 322 : 204;
        float nameHeight = boss ? 38 : 30;
        float barHeight = boss ? 22 : 17;
        float barTop = nameHeight + 4;
        float height = barTop + barHeight + (boss ? 26 : 0);
        var root = Rect(boss ? "Boss Health Bar" : "Enemy Health Bar", enemyHud, 0, 0, width, height);
        root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
        root.pivot = new Vector2(.5f, 0);
        var name = Panel("Nameplate", root, (width - nameWidth) / 2, 0, nameWidth, nameHeight, EnemyNamePurple);
        name.pixelsPerUnitMultiplier = 3;
        Art("EnemyHealthSkull", name.transform, 6, (nameHeight - 22) / 2, 22, 22);
        var label = Label("Enemy Name", name.transform, enemy.HudName, 32, 0, nameWidth - 38, nameHeight,
            boss ? 19 : 16, Color.white, TextAnchor.MiddleLeft);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = boss ? 19 : 16;

        var outline = Panel("Outline", root, 0, barTop, width, barHeight, boss ? Ink : HealthCream);
        outline.pixelsPerUnitMultiplier = 3;
        var track = Panel("Track", outline.transform, 2, 2, width - 4, barHeight - 4, EnemyTrackPurple);
        track.pixelsPerUnitMultiplier = 5;

        float innerWidth = width - 8;
        float innerHeight = barHeight - 6;
        var fill = Art("EnemyHealthFill", track.transform, 2, 1, innerWidth, innerHeight);
        int segments = boss ? 10 : 5;
        for (int i = 1; i < segments; i++)
        {
            var tick = Rect("Division", track.transform, 2 + innerWidth * i / segments - 1, 1, 2, innerHeight)
                .gameObject.AddComponent<Image>();
            tick.color = Ink;
            tick.raycastTarget = false;
        }

        enemyBars.Add(enemy, new EnemyBar
        {
            Root = root,
            Body = enemy.GetComponent<Collider>(),
            Fill = fill.rectTransform,
            FillWidth = innerWidth,
            Value = boss ? Label("Boss HP", root, "", 0, barTop + barHeight, width, 26, 17, Color.white) : null
        });
        root.gameObject.SetActive(false);
    }

    private void RemoveEnemyHealthBar(EnemyHealth enemy)
    {
        if (!enemyBars.TryGetValue(enemy, out var bar)) return;
        enemyBars.Remove(enemy);
        bar.Root.gameObject.SetActive(false);
        Destroy(bar.Root.gameObject);
    }

    private void UpdateEnemyHealthBars()
    {
        if (enemyHud == null || !enemyHud.gameObject.activeInHierarchy || enemyBars.Count == 0) return;
        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled)
        {
            foreach (var camera in Camera.allCameras)
            {
                if (camera.gameObject.scene != gameObject.scene) continue;
                gameplayCamera = camera;
                break;
            }
        }
        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled) return;

        var size = enemyHud.rect.size;
        if (size.x <= 0 || size.y <= 0) return;
        EnemyBar closestBoss = null;
        float bossDepth = EnemyHudDistance;
        foreach (var entry in enemyBars)
        {
            EnemyHealth enemy = entry.Key;
            EnemyBar bar = entry.Value;
            Vector3 head = enemy.transform.position + Vector3.up * 2.25f;
            if (bar.Body != null && bar.Body.enabled) head.y = bar.Body.bounds.max.y + .24f;
            var point = gameplayCamera.WorldToViewportPoint(head);
            bool visible = enemy.currentHealth > 0 && point.z > 0 && point.z <= EnemyHudDistance &&
                point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;
            if (enemy.ShowBossHealthBar)
            {
                if (visible && point.z <= bossDepth)
                {
                    bossDepth = point.z;
                    closestBoss = bar;
                    bar.SetHealth(enemy.currentHealth, enemy.maxHealth);
                }
                continue;
            }

            bar.Root.gameObject.SetActive(visible);
            if (!visible) continue;

            float xLimit = Mathf.Max(0, (size.x - bar.Root.rect.width) * .5f);
            float x = Mathf.Clamp((point.x - .5f) * size.x, -xLimit, xLimit);
            float y = Mathf.Min((point.y - .5f) * size.y, size.y * .5f - bar.Root.rect.height);
            bar.Root.anchoredPosition = new Vector2(x, y);
            bar.SetHealth(enemy.currentHealth, enemy.maxHealth);
        }

        if (visibleBoss != closestBoss)
        {
            if (visibleBoss != null && visibleBoss.Root != null) visibleBoss.Root.gameObject.SetActive(false);
            visibleBoss = closestBoss;
        }
        if (closestBoss != null)
        {
            float left = (size.x - closestBoss.Root.rect.width) * .5f;
            float top = left >= 534 ? 24 : left >= 524 ? 153 : 223;
            closestBoss.Root.anchoredPosition = new Vector2(0,
                enemyHud.rect.height * .5f - closestBoss.Root.rect.height - top);
            closestBoss.Root.gameObject.SetActive(true);
        }
    }
}
