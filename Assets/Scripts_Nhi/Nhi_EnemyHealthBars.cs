using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Thanh mau quai: moi con cao co bang ten + thanh mau noi tren dau.
/// Gan tren object "EnemyHealthBars" (trai het HUD) trong Canvas Nhi_GameUI.
/// Moi thanh la ban sao cua <see cref="template"/> (object con dang tat),
/// nen co the chinh giao dien thanh mau quai truc tiep trong Canvas.
/// An khi cao o qua xa hoac sau camera.
/// </summary>
public sealed class Nhi_EnemyHealthBars : MonoBehaviour
{
    [SerializeField] private Nhi_EnemyBarView template;
    [SerializeField] private string enemyName = "Cáo hoang";
    [SerializeField, Min(1f)] private float maxDistance = 35f;
    [SerializeField] private Vector2 screenOffset = new(0f, 12f);

    private const float RescanInterval = 0.25f;

    private sealed class Bar
    {
        public Nhi_Health Health;
        public Renderer[] Renderers;
        public Nhi_EnemyBarView View;
    }

    private readonly Dictionary<Nhi_Health, Bar> bars = new();
    private readonly List<Nhi_Health> removed = new();
    private RectTransform container;
    private Transform player;
    private float nextScan;

    private void Awake()
    {
        container = (RectTransform)transform;
        if (template)
            template.gameObject.SetActive(false);
    }

    private void Start()
    {
        Nhi_PlayerController controller = FindFirstObjectByType<Nhi_PlayerController>();
        if (controller)
            player = controller.transform;
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + RescanInterval;
            Rescan();
        }

        Camera view = Camera.main;
        foreach (Bar bar in bars.Values)
            Position(bar, view);
    }

    private void Rescan()
    {
        if (!template)
            return;

        foreach (Nhi_EnemyCombat enemy in FindObjectsByType<Nhi_EnemyCombat>(FindObjectsSortMode.None))
        {
            if (enemy.TryGetComponent(out Nhi_Health health) && !bars.ContainsKey(health))
                bars.Add(health, CreateBar(health));
        }

        removed.Clear();
        foreach (KeyValuePair<Nhi_Health, Bar> pair in bars)
        {
            if (!pair.Key || pair.Key.IsDead)
                removed.Add(pair.Key);
        }

        foreach (Nhi_Health health in removed)
        {
            if (bars[health].View)
                Destroy(bars[health].View.gameObject);
            bars.Remove(health);
        }
    }

    private Bar CreateBar(Nhi_Health health)
    {
        Nhi_EnemyBarView view = Instantiate(template, container);
        view.name = "EnemyBar";
        view.SetName(enemyName);
        return new Bar
        {
            Health = health,
            Renderers = health.GetComponentsInChildren<Renderer>(),
            View = view
        };
    }

    private void Position(Bar bar, Camera view)
    {
        if (!bar.Health || !bar.View || !view)
            return;

        Vector3 screen = view.WorldToScreenPoint(TopOf(bar));
        bool visible = screen.z > 0f &&
            (!player || Vector3.Distance(player.position, bar.Health.transform.position) <= maxDistance);
        bar.View.gameObject.SetActive(visible);
        if (!visible)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(container, screen, null, out Vector2 local);
        RectTransform rect = bar.View.Rect;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = local + screenOffset;
        bar.View.SetHealth(bar.Health.CurrentHealth, bar.Health.maxHealth);
    }

    private static Vector3 TopOf(Bar bar)
    {
        bool found = false;
        Bounds bounds = default;
        foreach (Renderer renderer in bar.Renderers)
        {
            if (!renderer || !renderer.enabled)
                continue;
            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return found
            ? new Vector3(bounds.center.x, bounds.max.y + 0.2f, bounds.center.z)
            : bar.Health.transform.position + Vector3.up * 1.2f;
    }
}
