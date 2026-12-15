using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mot thanh mau quai theo component "Enemy Health Bar" (Figma): bang ten tim
/// + thanh chia o mau tim "nguyen rua". Dat tren object mau "EnemyBarTemplate"
/// trong Canvas; Nhi_EnemyHealthBars nhan ban cho moi con cao.
/// So o sang = lam tron len (mau hien tai / mau toi da x so o):
/// 4 o, cao 100 mau, moi don 25 -> moi lan trung don tat 1 o.
/// </summary>
public sealed class Nhi_EnemyBarView : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [Tooltip("Cac o mau, tu trai sang phai")]
    [SerializeField] private Image[] segments;
    [SerializeField] private Color filledColor = new(0.545f, 0.361f, 0.965f);  // #8B5CF6
    [SerializeField] private Color emptyColor = new(0.165f, 0.106f, 0.239f);   // #2A1B3D

    private int shown = -1;

    public RectTransform Rect => (RectTransform)transform;

    public void SetName(string enemyName)
    {
        if (nameText)
            nameText.text = enemyName;
    }

    public void SetHealth(int current, int max)
    {
        if (segments == null || segments.Length == 0)
            return;

        float ratio = Mathf.Clamp01((float)current / Mathf.Max(1, max));
        int filled = Mathf.Clamp(Mathf.CeilToInt(ratio * segments.Length - 0.0001f), 0, segments.Length);
        if (filled == shown)
            return;

        shown = filled;
        for (int i = 0; i < segments.Length; i++)
        {
            if (segments[i])
                segments[i].color = i < filled ? filledColor : emptyColor;
        }
    }
}
