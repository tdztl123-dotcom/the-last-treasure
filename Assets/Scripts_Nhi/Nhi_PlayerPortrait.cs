using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Mini face" tren HUD: anh chan dung cua Player o goc tren trai
/// (anh lay tu thiet ke Figma, dat tai Assets/Resources/Nhi_UI/MiniFace.png).
/// Anh nhay do khi Player bi trung don.
/// </summary>
public sealed class Nhi_PlayerPortrait : MonoBehaviour
{
    private const string ImagePath = "Nhi_UI/MiniFace";

    private Nhi_Health health;
    private RawImage face;
    private int lastHealth;
    private float flashUntil;

    /// <summary>Tao avatar trong HUD.</summary>
    public static Nhi_PlayerPortrait Create(RectTransform hud, Transform player, Vector2 position, float size)
    {
        RectTransform rect = Nhi_UITheme.Rect(hud, "MiniFace");
        Nhi_UITheme.Place(rect, new Vector2(0f, 1f), position, new Vector2(size, size));

        Nhi_PlayerPortrait portrait = rect.gameObject.AddComponent<Nhi_PlayerPortrait>();
        portrait.face = rect.gameObject.AddComponent<RawImage>();
        portrait.face.raycastTarget = false;

        Texture2D image = Resources.Load<Texture2D>(ImagePath);
        if (image)
        {
            portrait.face.texture = image;
            // Giu dung ti le anh goc
            rect.sizeDelta = new Vector2(size * image.width / image.height, size);
        }
        else
        {
            Debug.LogWarning($"Nhi_PlayerPortrait: khong tim thay Resources/{ImagePath}.png");
            portrait.face.color = Nhi_UITheme.Yellow;
        }

        portrait.health = player ? player.GetComponent<Nhi_Health>() : null;
        if (portrait.health)
        {
            portrait.lastHealth = portrait.health.CurrentHealth;
            portrait.health.HealthChanged += portrait.OnHealthChanged;
        }

        return portrait;
    }

    private void Update()
    {
        if (face && face.texture)
            face.color = Time.unscaledTime < flashUntil ? new Color(1f, 0.5f, 0.5f) : Color.white;
    }

    private void OnHealthChanged(int current, int max)
    {
        if (current < lastHealth)
            flashUntil = Time.unscaledTime + 0.25f;
        lastHealth = current;
    }

    private void OnDestroy()
    {
        if (health)
            health.HealthChanged -= OnHealthChanged;
    }
}
