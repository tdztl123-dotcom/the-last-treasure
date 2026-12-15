using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Chi lo giao dien cau do cua da Xanh. Viec khi nao duoc mo cau do do
/// Nhi_MagicStoneMission quyet dinh (goi Open()).
/// Tra loi bang nut bam hoac phim A/B/C/D, Esc de dong. Dap an dung: B.
/// </summary>
public sealed class Nhi_PurpleStoneQuiz : MonoBehaviour
{
    private const int CorrectAnswer = 1; // B
    private const string WrongAnswer = "Ối! Sai mất rồi. Thử lại lần nữa xem nào!";

    [SerializeField] private GameObject quizPanel;
    [SerializeField] private Text feedback;
    [SerializeField] private Button[] answers;

    private bool open;
    private bool solved;
    private float previousTimeScale = 1f;

    private void Awake()
    {
        // Giao dien bang da duoc ap san trong Canvas (menu "Window > Nhi Tools > Tao UI Canvas").
        if (quizPanel)
            quizPanel.SetActive(false);
    }

    private void Start()
    {
        if (answers == null)
            return;

        for (int i = 0; i < answers.Length; i++)
        {
            int answer = i;
            if (answers[i])
                answers[i].onClick.AddListener(() => Answer(answer));
        }
    }

    /// <summary>Mo cau do. Tra ve false neu da giai xong hoac dang mo.</summary>
    public bool Open()
    {
        if (open || solved || !quizPanel)
            return false;

        open = true;
        if (feedback)
            feedback.text = string.Empty;
        quizPanel.SetActive(true);
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        return true;
    }

    private void Update()
    {
        Keyboard keys = Keyboard.current;
        if (!open || keys == null)
            return;

        if (keys.aKey.wasPressedThisFrame) Answer(0);
        else if (keys.bKey.wasPressedThisFrame) Answer(1);
        else if (keys.cKey.wasPressedThisFrame) Answer(2);
        else if (keys.dKey.wasPressedThisFrame) Answer(3);
        else if (keys.escapeKey.wasPressedThisFrame) Close();
    }

    public bool IsOpen => open;

    /// <summary>Chon dap an 0=A,1=B,2=C,3=D (dung cho che do demo).</summary>
    public void SelectAnswer(int answer) => Answer(answer);

    private void Answer(int answer)
    {
        if (!open || solved)
            return;

        if (answer != CorrectAnswer)
        {
            if (feedback)
                feedback.text = WrongAnswer;
            return;
        }

        solved = true;
        Close();
        Nhi_MagicStoneMission.Instance?.CompleteQuiz();
    }

    private void Close()
    {
        open = false;
        if (quizPanel)
            quizPanel.SetActive(false);
        Time.timeScale = previousTimeScale;
    }

    private void OnDisable()
    {
        if (open)
            Close();
    }
}
