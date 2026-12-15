using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao dien chinh cua man choi (Canvas "Nhi_GameUI" trong scene):
/// HUD (thanh mau, bo dem ruong / nhiem vu, nhan [E]), man Chien thang, man That bai.
/// Script nay chi giu tham chieu toi cac object trong Canvas va hien du lieu;
/// logic thang / thua nam o Nhi_GameManager.
/// Tao / dung lai Canvas bang menu "Window > Nhi Tools > Tao UI Canvas".
/// </summary>
public sealed class Nhi_GameUI : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private Nhi_HudHealthBar healthBar;
    [SerializeField] private TMP_Text chestText;
    [SerializeField] private TMP_Text missionStepText;
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;

    [Header("Chien thang")]
    [SerializeField] private GameObject winScreen;
    // Phan thuong: manh ban do, chia khoa, ruong kho bau (nhan "x1" goc o).
    [SerializeField] private TMP_Text winMaps;
    [SerializeField] private TMP_Text winKeys;
    [SerializeField] private TMP_Text winChests;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button continueButton;

    [Header("That bai")]
    [SerializeField] private GameObject loseScreen;
    [SerializeField] private TMP_Text loseMessage;
    [SerializeField] private TMP_Text loseStats;
    [SerializeField] private Button retryButton;

    /// <summary>Nut CHOI LAI (man thang) hoac THU LAI (man thua).</summary>
    public event Action RestartClicked;

    /// <summary>Nut TIEP TUC o man thang.</summary>
    public event Action ContinueClicked;

    public Nhi_HudHealthBar HealthBar => healthBar;

    private void Awake()
    {
        if (replayButton)
            replayButton.onClick.AddListener(() => RestartClicked?.Invoke());
        if (retryButton)
            retryButton.onClick.AddListener(() => RestartClicked?.Invoke());
        if (continueButton)
            continueButton.onClick.AddListener(() => ContinueClicked?.Invoke());

        SetActive(hudRoot, true);
        SetActive(winScreen, false);
        SetActive(loseScreen, false);
        SetPrompt(null);
    }

    // ------------------------------------------------------------------- HUD

    public void ShowHud(bool visible) => SetActive(hudRoot, visible);

    public void SetChests(int collected, int required)
    {
        if (chestText)
            chestText.text = $"Rương {collected}/{required}";
    }

    private bool chestCounterInit;
    private bool chestCounterVisible = true;
    private RectTransform chestPill, stepPill;
    private Vector2 stepPillPosition;

    /// <summary>
    /// An/hien o "Ruong x/3" (chi hien sau khi kich hoat da tim).
    /// Khi an, o "Nhiem vu" doi sang trai vao cho cua o ruong.
    /// </summary>
    public void ShowChestCounter(bool visible)
    {
        if (!chestCounterInit)
        {
            chestCounterInit = true;
            chestPill = chestText ? chestText.transform.parent as RectTransform : null;
            stepPill = missionStepText ? missionStepText.transform.parent as RectTransform : null;
            if (stepPill)
                stepPillPosition = stepPill.anchoredPosition;
            chestCounterVisible = !visible; // ep cap nhat lan dau
        }

        if (visible == chestCounterVisible)
            return;
        chestCounterVisible = visible;

        if (chestPill)
            chestPill.gameObject.SetActive(visible);
        if (stepPill)
            stepPill.anchoredPosition = visible || !chestPill
                ? stepPillPosition
                : new Vector2(chestPill.anchoredPosition.x, stepPillPosition.y);
    }

    public void SetMissionSteps(int done, int total)
    {
        if (missionStepText)
            missionStepText.text = $"Nhiệm vụ {done}/{total}";
    }

    /// <summary>Hien nhan "[E] label"; null de an.</summary>
    public void SetPrompt(string label)
    {
        SetActive(promptRoot, label != null);
        if (label != null && promptText)
        {
            promptText.text = $"<color=#FFC83D>[E]</color>  {label}";
            FitPromptWidth();
        }
    }

    private float promptPadding = -1f;
    private float promptMinWidth;

    /// <summary>Gian khung prompt theo do dai chu (vd "Nhặt chìa khóa") de khong xuong dong.</summary>
    private void FitPromptWidth()
    {
        if (!promptRoot || promptRoot.transform is not RectTransform root)
            return;

        if (promptPadding < 0f)
        {
            promptMinWidth = root.rect.width;
            promptPadding = Mathf.Max(0f, root.rect.width - promptText.rectTransform.rect.width);
        }

        float needed = promptText.GetPreferredValues(promptText.text, float.PositiveInfinity, 0f).x + promptPadding;
        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(promptMinWidth, needed));
    }

    // ------------------------------------------------------------- ket qua

    /// <summary>Man chien thang: so manh ban do, chia khoa va ruong kho bau nhan duoc.</summary>
    public void ShowWin(int maps, int keys, int chests)
    {
        SetText(winMaps, $"x{maps}");
        SetText(winKeys, $"x{keys}");
        SetText(winChests, $"x{chests}");
        SetActive(winScreen, true);
    }

    public void HideWin() => SetActive(winScreen, false);

    public void ShowLose(string reason, string stats)
    {
        SetText(loseMessage, $"{reason}\nVật phẩm và nhiệm vụ đã hoàn thành vẫn được giữ nguyên.");
        SetText(loseStats, stats);
        SetActive(loseScreen, true);
    }

    public void HideLose() => SetActive(loseScreen, false);

    private TMP_Text winHint, loseHint;

    /// <summary>Dong chu dem nguoc duoi cac nut cua bang thang / thua dang hien.</summary>
    public void SetEndCountdown(string text)
    {
        if (!winHint && winScreen)
            winHint = FindText(winScreen.transform, "Hint");
        if (!loseHint && loseScreen)
            loseHint = FindText(loseScreen.transform, "Hint");

        if (winScreen && winScreen.activeSelf)
            SetText(winHint, text);
        if (loseScreen && loseScreen.activeSelf)
            SetText(loseHint, text);
    }

    private static TMP_Text FindText(Transform root, string name)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == name)
                return text;
        }
        return null;
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text)
            text.text = value;
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target && target.activeSelf != active)
            target.SetActive(active);
    }
}
