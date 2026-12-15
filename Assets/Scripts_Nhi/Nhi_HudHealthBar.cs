using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Thanh mau HUD theo component "HUD Health Bar" trong Figma (Toon UI Kit).
/// Gan tren object "HUD Health Bar" trong Canvas Nhi_GameUI; cac tham chieu ben
/// duoi duoc keo san trong Inspector (cong cu "Window > Nhi Tools > Tao UI Canvas" gan tu dong).
///   - Level Low (&lt;= 25%): vien tam nen + vien mini face chuyen do, mat phu do.
///   - Bi trung don: mat nhay do trong chot lat (trang thai "Hurt").
/// </summary>
public sealed class Nhi_HudHealthBar : MonoBehaviour
{
    [Header("Thanh mau")]
    [Tooltip("RectTransform phan ruot do, neo trai; chieu rong = fillMaxWidth x ti le mau")]
    [SerializeField] private RectTransform fill;
    [SerializeField, Min(1f)] private float fillMaxWidth = 194f;
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private TMP_Text valueShadow;

    [Header("Vien (doi mau khi mau thap)")]
    [SerializeField] private Image plateBorder;
    [SerializeField] private RectTransform plateInner;
    [SerializeField] private Image faceRing;
    [SerializeField] private Image hurtOverlay;

    [Header("Mau sac")]
    [SerializeField] private Color normalBorder = new(1f, 0.965f, 0.867f);   // #FFF6DD
    [SerializeField] private Color normalRing = new(1f, 0.773f, 0.192f);     // #FFC531
    [SerializeField] private Color lowColor = new(0.898f, 0.22f, 0.231f);    // #E5383B
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.25f;
    [SerializeField, Min(0f)] private float hurtFlashSeconds = 0.3f;

    private Nhi_Health health;
    private bool low;
    private int lastHealth;
    private float hurtUntil;

    private void Start()
    {
        if (!health)
        {
            Nhi_PlayerController controller = FindFirstObjectByType<Nhi_PlayerController>();
            if (controller)
                Bind(controller.GetComponent<Nhi_Health>());
        }
    }

    /// <summary>Theo doi mau cua mot nhan vat (mac dinh: Player).</summary>
    public void Bind(Nhi_Health target)
    {
        if (health)
            health.HealthChanged -= OnHealthChanged;

        health = target;
        if (!health)
            return;

        lastHealth = health.CurrentHealth;
        health.HealthChanged += OnHealthChanged;
        Refresh(health.CurrentHealth, health.maxHealth);
    }

    private void OnDestroy()
    {
        if (health)
            health.HealthChanged -= OnHealthChanged;
    }

    private void Update()
    {
        if (hurtOverlay)
            hurtOverlay.enabled = low || Time.unscaledTime < hurtUntil;
    }

    private void OnHealthChanged(int current, int max)
    {
        if (current < lastHealth)
            hurtUntil = Time.unscaledTime + hurtFlashSeconds;
        lastHealth = current;
        Refresh(current, max);
    }

    private void Refresh(int current, int max)
    {
        float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        if (fill)
        {
            fill.sizeDelta = new Vector2(fillMaxWidth * ratio, fill.sizeDelta.y);
            fill.gameObject.SetActive(ratio > 0f);
        }

        string value = $"{current}/{max}";
        if (valueText)
            valueText.text = value;
        if (valueShadow)
            valueShadow.text = value;

        low = ratio <= lowThreshold;
        if (plateBorder)
            plateBorder.color = low ? lowColor : normalBorder;
        if (plateInner)
        {
            // Low: vien 3px, binh thuong: vien 2px
            float border = low ? 3f : 2f;
            plateInner.offsetMin = new Vector2(border, border);
            plateInner.offsetMax = new Vector2(-border, -border);
        }
        if (faceRing)
            faceRing.color = low ? lowColor : normalRing;
    }
}
