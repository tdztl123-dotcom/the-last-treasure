using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Bo dieu khien DUY NHAT cho chuoi nhiem vu cac hon da.
///
/// Luong choi:
///   1. MagicStone_Nhi  : nhan E de bat dau  -> hien da Tim
///   2. Da Tim          : nhan E             -> hien da Vang (cham vao de hoi day mau)
///   3. Thu thap 3 ruong (Nhi_PlayerInteraction) -> tu dong hien da Xanh
///   4. Da Xanh         : nhan E mo cau do (Nhi_PurpleStoneQuiz), dap an B
///   5. Giai dung       -> hien da Do
///   6. Cham da Do      -> hien chia khoa (Key_Nhi) + cua go dang dong + tia do dan toi cua
///   7. Nhat chia khoa (E, animation "Picking Up")
///   8. Toi gan cua, nhan E -> cua mo ra -> hoan thanh man (Nhi_WoodenDoor goi CompleteDoor)
///
/// Chi component nam tren object "MagicStone_Nhi" duoc chay. Cac hon da khac
/// cung dung chung prefab nen co the con ban sao cua script nay: chung tu tat.
/// </summary>
public class Nhi_MagicStoneMission : MonoBehaviour
{
    private const string ControllerObjectName = "MagicStone_Nhi";

    // Red: da do da hien, cho nguoi choi cham vao.
    // Key: chia khoa da hien, cho nhat. Door: da co chia khoa, cho mo cua.
    private enum Stage { Start, Heart, Chests, Quiz, Red, Key, Door, Done }

    private static readonly int PickKeyHash = Animator.StringToHash("PickKey");
    private static readonly int PickHash = Animator.StringToHash("Pick");

    public static Nhi_MagicStoneMission Instance { get; private set; }

    /// <summary>Phat ra khi nguoi choi di qua cua go (dieu kien thang).</summary>
    public event System.Action Completed;

    [Header("Nguoi choi")]
    public Transform player;
    public float interactDistance = 5f;

    [Header("Giao dien nhiem vu")]
    public GameObject missionPanel;
    public TMP_Text missionText;

    [Header("Cac hon da (tu tim theo ten neu de trong)")]
    [SerializeField] private GameObject heartStone;   // MagicStone_Tim
    [SerializeField] private GameObject yellowStone;  // Nhi_yellow
    [SerializeField] private GameObject blueStone;    // MagicStone_Xanh
    [SerializeField] private GameObject redStone;     // Red
    [SerializeField] private GameObject doorAfterRed; // Wooden Door (Animated)
    [SerializeField] private GameObject keyItem;      // Key_Nhi

    [Header("Da vang: cham vao de hoi day mau")]
    [Tooltip("Khoang cach tu than Player toi be mat da vang thi tinh la cham (met).")]
    [Min(0.1f)] public float yellowTouchDistance = 0.8f;

    [Header("Chia khoa")]
    [Min(0.5f)] public float keyPickDistance = 2.5f;
    [Tooltip("Thoi gian Player dung yen cui nhat chia khoa (do dai animation Picking Up).")]
    [Min(0f)] public float keyPickDuration = 1.6f;
    [Tooltip("Chia khoa bien mat sau bao nhieu giay (luc tay cham toi chia khoa).")]
    [Min(0f)] public float keyHideDelay = 0.7f;

    private const string StartText = "Hãy tìm và chạm vào đá tím.";
    private const string HeartText = "Hãy tìm đủ 3 rương báu ở hai bờ suối.";
    private const string BlueText = "Nhấn E để giải câu đố.";
    private const string QuizDoneText = "Đáp án B chính xác! Đá đỏ đã xuất hiện.\nHãy tìm và chạm vào đá đỏ.";
    private const string RedHintText = "Hãy tìm và chạm vào đá đỏ.";
    private const string RedText = "Đá đỏ phát sáng! Chìa khóa đã xuất hiện.\nNhặt chìa khóa rồi theo tia đỏ tới cửa gỗ.";
    private const string KeyText = "Hãy nhặt chìa khóa (nhấn E), rồi đi theo tia đỏ tới cửa gỗ.";
    private const string DoorLockedText = "Cửa gỗ đang khóa. Hãy nhặt chìa khóa trước.";
    private const string KeyPickedText = "Đã nhặt được chìa khóa!\nHãy đi theo tia đỏ tới cửa gỗ và nhấn E để mở cửa.";
    private const string DoorText = "Bạn đã có chìa khóa. Đến gần cửa gỗ và nhấn E để mở cửa.";
    private const string DoneText = "Hoàn thành màn chơi! Bạn đã mở được cánh cửa.";
    private const string YellowText = "Đá vàng hồi máu: chạm vào đá để hồi đầy máu.";
    private const string YellowHealedText = "Đá vàng đã hồi đầy máu cho bạn!";

    private Stage stage = Stage.Start;
    private bool panelOpen;
    private int panelOpenedFrame = -1;
    private int handledFrame = -1;
    private Nhi_InventoryManager inventory;
    private Nhi_PurpleStoneQuiz quiz;
    private Nhi_PlayerInteraction pickup;
    private LineRenderer redGuideBeam;
    private bool pickingKey;
    private Nhi_Health playerHealth;
    private Collider[] yellowColliders;
    private bool touchingYellow;
    private bool yellowTouched; // da cham da vang it nhat 1 lan (nhiem vu da vang)
    private Coroutine autoCloseRoutine;

    private int Collected => inventory ? inventory.totalItems : 0;
    private int Required => inventory ? Mathf.Max(1, inventory.requiredItems) : 3;

    // ------------------------------------------------------------------ setup

    private void Awake()
    {
        // Chi giu lai mot bo dieu khien.
        if (gameObject.name != ControllerObjectName || (Instance && Instance != this))
        {
            enabled = false;
            return;
        }

        Instance = this;
        ResolveReferences();
    }

    private void Start()
    {
        SetActive(heartStone, false);
        SetActive(yellowStone, false);
        SetActive(blueStone, false);
        SetActive(redStone, false);
        SetActive(doorAfterRed, false);
        SetActive(keyItem, false);
        ClosePanel();

        inventory = Nhi_InventoryManager.Instance;
        if (inventory)
            inventory.ItemsChanged += OnItemsChanged;

        quiz = FindFirstObjectByType<Nhi_PurpleStoneQuiz>(FindObjectsInactive.Include);
        pickup = player ? player.GetComponentInChildren<Nhi_PlayerInteraction>() : null;
        if (!pickup)
            pickup = FindFirstObjectByType<Nhi_PlayerInteraction>();
        if (!keyItem)
            Debug.LogWarning("Nhiem vu: khong tim thay chia khoa 'Key_Nhi' trong scene. Chay menu Window > Nhi Tools > Them chia khoa.");
        Debug.Log("Nhiem vu da: MagicStone_Nhi -> Tim -> 3 Ruong -> Xanh (cau do) -> Do -> Chia khoa -> Cua");
    }

    private void OnDestroy()
    {
        if (inventory)
            inventory.ItemsChanged -= OnItemsChanged;
        if (Instance == this)
            Instance = null;
    }

    // ------------------------------------------------------------- tuong tac

    private void Update()
    {
        CheckYellowStoneTouch();
        if (stage == Stage.Red && !panelOpen && Time.timeScale > 0f && IsTouching(redStone, 1.0f))
            RevealKeyAndDoor();

        if (Time.timeScale == 0f || Keyboard.current?.eKey.wasPressedThisFrame != true)
            return;

        // Phim E nay da duoc dung de nhat ruong, hoac bang thong bao vua mo
        // trong chinh khung hinh nay (vd nhat du 3 ruong): khong xu ly them,
        // tranh viec mot lan bam E vua nhat ruong vua dong/mo bang.
        if (Nhi_PlayerInteraction.LastCollectFrame == Time.frameCount ||
            (panelOpen && panelOpenedFrame == Time.frameCount))
            return;

        // Dung canh ruong: de Nhi_PlayerInteraction nhat ruong truoc.
        if (!panelOpen && pickup && pickup.HasItemInReach)
            return;

        Interact();
    }

    /// <summary>True neu phim E o khung hinh nay da duoc nhiem vu xu ly.</summary>
    public bool HandledInteractThisFrame =>
        handledFrame == Time.frameCount || panelOpenedFrame == Time.frameCount;

    /// <summary>Giong nhu nhan E (dung cho ban phim va che do demo).</summary>
    public void Interact()
    {
        // Dang cui nhat chia khoa: bo qua phim E cho toi khi animation xong.
        if (pickingKey)
        {
            handledFrame = Time.frameCount;
            return;
        }

        // Dang mo bang thong bao: E de dong.
        if (panelOpen)
        {
            ClosePanel();
            handledFrame = Time.frameCount;
            return;
        }

        if (TryAdvance() || ShowNearbyInfo())
            handledFrame = Time.frameCount;
    }

    /// <summary>Thuc hien buoc tiep theo neu nguoi choi dang dung dung cho.</summary>
    private bool TryAdvance()
    {
        switch (stage)
        {
            case Stage.Start when IsNear(gameObject):
                stage = Stage.Heart;
                SetActive(heartStone, true);
                ShowPanel(StartText);
                return true;

            case Stage.Heart when IsNear(heartStone):
                stage = Stage.Chests;
                SetActive(yellowStone, true);
                if (Collected >= Required)
                    UnlockBlueStone();
                else
                    ShowPanel(HeartText);
                return true;

            case Stage.Quiz when IsNear(blueStone):
                if (!quiz || !quiz.Open())
                    ShowPanel(BlueText);
                return true;

            case Stage.Red when IsNear(redStone):
                RevealKeyAndDoor();
                return true;

            case Stage.Key when IsKeyInReach:
                StartCoroutine(PickUpKey());
                return true;

            case Stage.Door when IsAtDoor:
                OpenDoor();
                return true;
        }

        return false;
    }

    private Nhi_WoodenDoor DoorComponent =>
        doorAfterRed ? doorAfterRed.GetComponentInChildren<Nhi_WoodenDoor>(true) : null;

    private bool IsAtDoor
    {
        get
        {
            if (!doorAfterRed || !doorAfterRed.activeInHierarchy || !player)
                return false;
            Nhi_WoodenDoor door = DoorComponent;
            return door ? door.IsPlayerNear(player) : IsNear(doorAfterRed);
        }
    }

    /// <summary>Player cham (sat) vao collider cua vat the.</summary>
    private bool IsTouching(GameObject target, float distance)
    {
        if (!target || !target.activeInHierarchy || !player)
            return false;
        Vector3 body = player.position + Vector3.up * 0.9f;
        bool hasCollider = false;
        foreach (Collider part in target.GetComponentsInChildren<Collider>())
        {
            if (!part.enabled || part.isTrigger)
                continue;
            hasCollider = true;
            if (Vector3.Distance(part.ClosestPoint(body), body) <= distance)
                return true;
        }
        return !hasCollider && Vector3.Distance(player.position, target.transform.position) <= 1.5f;
    }

    private bool IsKeyInReach =>
        keyItem && keyItem.activeInHierarchy && player &&
        Vector3.Distance(player.position, keyItem.transform.position) <= keyPickDistance;

    /// <summary>Nhan E gan mot hon da (khong phai buoc tiep theo) thi hien goi y.</summary>
    private bool ShowNearbyInfo()
    {
        if (IsNear(gameObject)) ShowPanel(stage == Stage.Start ? StartText : CurrentHint());
        else if (IsNear(heartStone)) ShowPanel(HeartText);
        else if (IsNear(yellowStone)) ShowPanel(YellowText);
        else if (IsNear(blueStone)) ShowPanel(BlueText);
        else if (IsNear(redStone)) ShowPanel(CurrentHint());
        else if (IsNear(doorAfterRed))
            ShowPanel(stage == Stage.Done ? DoneText : stage < Stage.Door ? DoorLockedText : DoorText);
        else return false;

        return true;
    }

    private string CurrentHint() => stage switch
    {
        Stage.Heart => StartText,
        Stage.Chests => ChestProgressText(),
        Stage.Quiz => BlueText,
        Stage.Red => RedHintText,
        Stage.Key => KeyText,
        Stage.Door => DoorText,
        Stage.Done => DoneText,
        _ => StartText
    };

    private string ChestProgressText() =>
        $"Tìm đủ 3 rương báu ở hai bờ suối.\nTiến độ: {Collected}/{Required}";

    // ------------------------------------------------------- cac buoc tiep theo

    private void OnItemsChanged(int total)
    {
        if (stage == Stage.Chests && total >= Required)
            UnlockBlueStone();
    }

    private void UnlockBlueStone()
    {
        stage = Stage.Quiz;
        SetActive(blueStone, true);
        ShowPanel("Đã nhặt đủ 3 rương! Đá xanh đã mở khóa.");
    }

    /// <summary>Goi boi Nhi_PurpleStoneQuiz khi tra loi dung.</summary>
    public void CompleteQuiz()
    {
        if (stage != Stage.Quiz)
            return;

        // Chi hien da do. Chia khoa + cua + tia dan duong hien khi cham vao da do.
        stage = Stage.Red;
        SetActive(blueStone, false);
        SetActive(redStone, true);
        ShowPanel(QuizDoneText);
    }

    /// <summary>Cham da do: hien chia khoa, cua dang dong va tia do dan toi cua.</summary>
    private void RevealKeyAndDoor()
    {
        if (stage != Stage.Red)
            return;

        SetActive(doorAfterRed, true); // cua hien ra, dang dong
        ActivateRedGuide(doorAfterRed);

        if (!keyItem)
        {
            // Scene chua co chia khoa: coi nhu da co chia khoa de khong ket man.
            stage = Stage.Door;
            ShowPanel(DoorText);
            return;
        }

        stage = Stage.Key;
        SetActive(keyItem, true);
        ShowPanel(RedText);
    }

    /// <summary>Nhat chia khoa ngay (dung cho che do demo). True neu nhat duoc.</summary>
    public bool TryPickUpKey()
    {
        if (stage != Stage.Key || pickingKey || !keyItem)
            return false;

        ClosePanel();
        StartCoroutine(PickUpKey());
        return true;
    }

    private System.Collections.IEnumerator PickUpKey()
    {
        pickingKey = true;
        ClosePanel();

        // Dung yen, quay mat ve chia khoa roi cui xuong nhat.
        Nhi_PlayerController controller = player ? player.GetComponent<Nhi_PlayerController>() : null;
        if (controller)
            controller.LockMovement(keyPickDuration);

        if (player)
        {
            Vector3 toKey = Vector3.ProjectOnPlane(keyItem.transform.position - player.position, Vector3.up);
            if (toKey.sqrMagnitude > 0.01f)
            {
                Quaternion facing = Quaternion.LookRotation(toKey.normalized, Vector3.up);
                if (player.TryGetComponent(out Rigidbody body))
                    body.rotation = facing;
                else
                    player.rotation = facing;
            }
        }

        PlayPickAnimation();

        yield return new WaitForSeconds(keyHideDelay);
        SetActive(keyItem, false);
        Nhi_Sfx.Play(Nhi_Sfx.Sound.Collect);
        yield return new WaitForSeconds(Mathf.Max(0f, keyPickDuration - keyHideDelay));

        pickingKey = false;
        stage = Stage.Door; // da co chia khoa, cua van dong
        SetGuideTarget(doorAfterRed);
        ShowPanel(KeyPickedText);
        Debug.Log("Da nhat chia khoa: toi cua go nhan E de mo.");
    }

    /// <summary>Mo cua bang chia khoa (nhan E gan cua). Dung cho ca che do demo.</summary>
    public bool TryOpenDoor()
    {
        if (stage != Stage.Door || !IsAtDoor)
            return false;
        OpenDoor();
        return true;
    }

    private void OpenDoor()
    {
        ClosePanel();
        Nhi_WoodenDoor door = DoorComponent;
        if (door)
        {
            if (!door.IsOpen)
                door.OpenWithKey(); // mo cua xong se goi CompleteDoor
        }
        else
            CompleteDoor();
        Debug.Log("Da mo cua go bang chia khoa.");
    }

    private void PlayPickAnimation()
    {
        Animator animator = player ? player.GetComponentInChildren<Animator>() : null;
        if (!animator || !animator.runtimeAnimatorController)
            return;

        bool hasPickKey = false, hasPick = false;
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Trigger)
                continue;
            hasPickKey |= parameter.nameHash == PickKeyHash;
            hasPick |= parameter.nameHash == PickHash;
        }

        // "PickKey" = animation Picking Up (menu Window > Nhi Tools > Them chia khoa tao san).
        if (hasPickKey)
            animator.SetTrigger(PickKeyHash);
        else if (hasPick)
            animator.SetTrigger(PickHash);
    }

    /// <summary>Goi boi Nhi_WoodenDoor khi cua da mo xong.</summary>
    public void CompleteDoor()
    {
        if (stage != Stage.Door)
            return;

        stage = Stage.Done;
        if (redGuideBeam)
            redGuideBeam.enabled = false;
        Debug.Log("Da hoan thanh man choi qua cua go.");
        // Man hinh chien thang do Nhi_GameManager hien thi.
        if (Completed != null)
            Completed.Invoke();
        else
            ShowPanel(DoneText);
    }

    /// <summary>Doi diem cuoi cua tia do (chia khoa -> cua).</summary>
    private void SetGuideTarget(GameObject target)
    {
        if (!redGuideBeam || !target)
            return;
        redGuideBeam.enabled = true;
        redGuideBeam.SetPosition(1, target.transform.position + Vector3.up * 1.2f);
    }

    public const string RedBeamName = "RedStone_To_Door_Beam";
    public const string RedGlowName = "RedStoneGlow";

    private void ActivateRedGuide(GameObject target)
    {
        if (!redStone || !target)
            return;

        Light glow = redStone.GetComponentInChildren<Light>(true);
        if (!glow)
        {
            glow = new GameObject(RedGlowName).AddComponent<Light>();
            glow.transform.SetParent(redStone.transform, false);
            glow.type = LightType.Point;
        }
        glow.color = Color.red;
        glow.intensity = Mathf.Max(glow.intensity, 5f);
        glow.range = Mathf.Max(glow.range, 6f);
        glow.enabled = true;

        // Tia do dat san trong scene (menu "Window > Nhi Tools > Dat san vao scene"), khong co thi tu tao.
        foreach (LineRenderer line in FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (line.name == RedBeamName)
                redGuideBeam = line;
        if (!redGuideBeam)
            redGuideBeam = new GameObject(RedBeamName).AddComponent<LineRenderer>();
        redGuideBeam.gameObject.SetActive(true);
        redGuideBeam.positionCount = 2;
        redGuideBeam.widthMultiplier = 0.08f;
        redGuideBeam.numCapVertices = 4;
        if (!redGuideBeam.sharedMaterial)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader)
                redGuideBeam.material = new Material(shader);
        }
        redGuideBeam.startColor = Color.red;
        redGuideBeam.endColor = new Color(1f, 0.35f, 0.05f, 0.9f);
        redGuideBeam.SetPosition(0, redStone.transform.position + Vector3.up * 1.2f);
        SetGuideTarget(target);
    }

    // ------------------------------------------------------- cho giao dien

    /// <summary>
    /// So nhiem vu da xong (0..TotalSteps) de hien tren HUD: moi hon da la 1 nhiem vu.
    ///   1. Da dau (MagicStone_Nhi) da kich hoat   2. Da tim da cham
    ///   3. Da vang da cham (hoi mau)              4. Da xanh: giai dung cau do
    ///   5. Da do da cham
    /// Nhat chia khoa va mo cua khong tinh vao bo dem.
    /// </summary>
    public int CompletedSteps =>
        (stage > Stage.Start ? 1 : 0) +
        (stage > Stage.Heart ? 1 : 0) +
        (yellowTouched ? 1 : 0) +
        (stage > Stage.Quiz ? 1 : 0) +
        (stage > Stage.Red ? 1 : 0);
    public const int TotalSteps = 5;

    public bool IsPanelOpen => panelOpen;

    // ---- cho minimap
    /// <summary>Cac hon da cua nhiem vu (co the dang an).</summary>
    public GameObject[] Stones => new[] { gameObject, heartStone, yellowStone, blueStone, redStone };
    public GameObject KeyItem => keyItem;
    public GameObject Door => doorAfterRed;
    public bool IsDoorUnlocked => stage >= Stage.Door;
    /// <summary>Da nhat chia khoa (hoac scene khong co chia khoa va da qua buoc do).</summary>
    public bool HasKey => stage >= Stage.Door;

    /// <summary>Muc tieu hien tai (nhap nhay tren minimap). Null khi dang tim ruong.</summary>
    public GameObject CurrentObjective => stage switch
    {
        Stage.Start => gameObject,
        Stage.Heart => heartStone,
        Stage.Quiz => blueStone,
        Stage.Red => redStone,
        Stage.Key => keyItem,
        Stage.Door => doorAfterRed,
        _ => null
    };

    /// <summary>Dang o buoc tim ruong (moi ruong deu la muc tieu).</summary>
    public bool IsSearchingChests => stage == Stage.Chests;

    /// <summary>Da kich hoat da tim: tu day HUD moi hien so ruong can thu.</summary>
    public bool ChestsRevealed => stage >= Stage.Chests;

    /// <summary>An bang thong bao (vd khi hien man hinh thang/thua).</summary>
    public void HidePanel() => ClosePanel();

    /// <summary>
    /// Nhan tuong tac khi nguoi choi dung gan mot hon da (vd "Kích hoạt").
    /// Tra ve null neu khong co gi de tuong tac.
    /// </summary>
    public string GetInteractPrompt()
    {
        if (panelOpen || pickingKey)
            return null;

        switch (stage)
        {
            case Stage.Start when IsNear(gameObject):
            case Stage.Heart when IsNear(heartStone):
                return "Kích hoạt";
            case Stage.Quiz when IsNear(blueStone):
                return "Giải câu đố";
            case Stage.Red when IsNear(redStone):
                return "Chạm đá đỏ";
            case Stage.Key when IsKeyInReach:
                return "Nhặt chìa khóa";
            case Stage.Door when IsAtDoor && (!DoorComponent || !DoorComponent.IsOpen):
                return "Mở cửa";
        }

        if (stage == Stage.Key && IsAtDoor)
            return "Cửa đang khóa";

        if (IsNear(gameObject) || IsNear(heartStone) || IsNear(yellowStone) ||
            IsNear(blueStone) || IsNear(redStone))
            return "Xem gợi ý";

        return null;
    }

    // -------------------------------------------------------------- tien ich

    /// <summary>
    /// Da vang: moi lan Player cham vao (di sat vao da) thi mau hoi len toi da.
    /// Phai roi ra xa roi cham lai moi hoi lan nua.
    /// </summary>
    private void CheckYellowStoneTouch()
    {
        if (!yellowStone || !yellowStone.activeInHierarchy || !player)
        {
            touchingYellow = false;
            return;
        }

        if (!playerHealth)
            playerHealth = player.GetComponent<Nhi_Health>();
        if (yellowColliders == null || yellowColliders.Length == 0)
            yellowColliders = yellowStone.GetComponentsInChildren<Collider>(true);

        Vector3 body = player.position + Vector3.up * 0.9f;
        bool touching = false;
        foreach (Collider part in yellowColliders)
        {
            if (!part || !part.enabled || part.isTrigger)
                continue;
            if (Vector3.Distance(part.ClosestPoint(body), body) <= yellowTouchDistance)
            {
                touching = true;
                break;
            }
        }

        // Da khong co collider: tinh theo khoang cach toi tam da.
        if (yellowColliders.Length == 0)
            touching = Vector3.Distance(player.position, yellowStone.transform.position) <= 1.5f;

        if (touching)
            yellowTouched = true;

        if (touching && !touchingYellow && playerHealth && !playerHealth.IsDead)
        {
            playerHealth.Heal(playerHealth.maxHealth);
            if (!panelOpen)
                ShowPanelBriefly($"{YellowHealedText}\nMáu: {playerHealth.CurrentHealth}/{playerHealth.maxHealth}", 2.5f);
        }
        touchingYellow = touching;
    }

    /// <summary>Hien thong bao roi tu dong dong sau vai giay.</summary>
    private void ShowPanelBriefly(string message, float seconds)
    {
        ShowPanel(message);
        if (autoCloseRoutine != null)
            StopCoroutine(autoCloseRoutine);
        autoCloseRoutine = StartCoroutine(AutoClosePanel(panelOpenedFrame, seconds));
    }

    private System.Collections.IEnumerator AutoClosePanel(int openedFrame, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        // Chi dong neu chua co thong bao khac mo de len.
        if (panelOpen && panelOpenedFrame == openedFrame)
            ClosePanel();
        autoCloseRoutine = null;
    }

    private void ShowPanel(string message)
    {
        panelOpen = true;
        panelOpenedFrame = Time.frameCount;
        if (missionPanel)
            missionPanel.SetActive(true);
        if (missionText)
            missionText.text = message + "\n\nNhấn E để đóng";
    }

    private void ClosePanel()
    {
        panelOpen = false;
        if (missionPanel)
            missionPanel.SetActive(false);
    }

    private bool IsNear(GameObject target) =>
        target && target.activeInHierarchy && player &&
        Vector3.Distance(player.position, target.transform.position) <= interactDistance;

    private static void SetActive(GameObject target, bool active)
    {
        if (target && target.activeSelf != active)
            target.SetActive(active);
    }

    private void ResolveReferences()
    {
        heartStone = FindSceneObject("MagicStone_Tim") ?? heartStone;
        yellowStone = FindSceneObject("Nhi_yellow") ?? yellowStone;
        blueStone = FindSceneObject("MagicStone_Xanh") ?? blueStone;
        redStone = FindSceneObject("Red") ?? redStone;
        doorAfterRed = FindSceneObject("Wooden Door (Animated)") ?? doorAfterRed;
        keyItem = FindSceneObject("Key_Nhi") ?? keyItem;
        missionPanel = FindSceneObject("MissionPanel_Nhi") ?? missionPanel;
        // Giao dien bang da duoc ap san trong Canvas (menu "Window > Nhi Tools > Tao UI Canvas").

        GameObject textObject = FindSceneObject("MissionText");
        if (textObject && textObject.TryGetComponent(out TMP_Text text))
            missionText = text;

        if (!player)
            player = FindFirstObjectByType<Nhi_PlayerController>()?.transform;
    }

    /// <summary>Tim ca object dang bi tat trong scene theo ten.</summary>
    private static GameObject FindSceneObject(string objectName)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.scene.IsValid() && candidate.scene.isLoaded &&
                string.Equals(candidate.name, objectName, System.StringComparison.OrdinalIgnoreCase))
                return candidate;
        }

        return null;
    }
}
