using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Phanh_nhanvat : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float mouseSensitivity = 3f;

    [Header("Jump")]
    public float jumpForce = 6f;
    public float groundCheckDistance = 0.1f;
    public LayerMask groundLayer = ~0;

    [Range(0.1f, 1f)]
    public float airGravityMultiplier = 0.65f;

    [Header("Camera")]
    public Phanh_ThirdPersonCamera thirdPersonCamera;

    [Header("Animation")]
    public Animator animator;
    public float animationSmoothTime = 0.1f;

    [Header("Interaction Animation")]
    public string interactionAnimationState = "Interact";

    [Header("Machine Animation")]
    public string machineAnimationTrigger = "InteractAnimation";

    [Header("Health")]
    [InspectorName("Máu tối đa")] public float maxHealth = 100f;
    [InspectorName("Máu hiện tại")] public float currentHealth;
    [InspectorName("Số đòn từ hệ thống cũ")] public int hitsToDie = 3;
    [InspectorName("Sát thương mỗi đòn cũ")] public float damagePerHit;

    private int hitCount = 0;

    [Header("Blood Effect")]
    [InspectorName("Hiệu ứng máu")] public ParticleSystem bloodEffect;

    [Header("Knockback")]
    [InspectorName("Lực đẩy lùi")] public float knockbackForce = 5f;
    [InspectorName("Hệ số giảm đẩy lùi")] public float knockbackDamping = 5f;
    [InspectorName("Thời gian đẩy lùi")] public float knockbackDuration = 0.3f;

    private Vector3 knockbackVelocity;
    private float knockbackTimer;

    [Header("Game Over")]
    public GameObject gameOverPanel;

    [Header("Machine Detection")]
    public Camera machineCamera;
    public GameObject machineUI;
    public float machineDetectDistance = 4f;
    public Transform currentMachine;

    [Header("Interaction Input")]
    public InputActionReference interactAction;

    [Header("Moving Platform")]
    private Transform currentPlatform;
    private Vector3 lastPlatformPosition;
    private bool hasPlatformPosition;
    private bool ignorePlatformUntilLanding;

    private Rigidbody rb;
    private Collider playerCollider;

    private float moveX;
    private float moveZ;

    private bool jumpRequested;
    private bool isGrounded;
    private bool isDead;
    private bool isInteracting;
    private bool hasJumped;

    [Header("Chiến đấu cảng")]
    [InspectorName("Sát thương mỗi đòn")] public float satThuongPhanh = 10;
    [InspectorName("Tầm đánh")] public float tamDanhPhanh = .32f;
    [InspectorName("Hồi đòn")] public float hoiDonPhanh = .55f;
    [InspectorName("Thời gian ra đòn")] public float raDonPhanh = .16f;
    public Phanh_MayGat[] mayCang;
    // [Claude] Che do gameplay hien tai (danh bang chuot/F, tuong tac may Phanh_MayGat, bam buc di dong theo van toc).
    // Truoc day suy ra tu "mayCang co phan tu" nen Scene chi co Map Tuan (khong co may nao) bi mat tan cong.
    // Mang serialize khong bao gio null -> moi Scene deu dung che do hien tai; Scene cu (co 4 may) khong doi hanh vi.
    bool CheDoHienTai => mayCang != null;
    public TMPro.TMP_Text chuTuongTac;
    [InspectorName("Miễn nhiễm sau đòn")] public float mienNhiem = .5f;
    private float baoVeDen;
    private Vector3 choHoiSinh;
    private Quaternion huongHoiSinh;
    private Phanh_MayGat mayGan;
    private float haDon = -1, donTiep;
    [InspectorName("Phím tấn công")] public KeyCode phimTanCong = KeyCode.F;
    private float lucNhanChuot;
    private float doKeoChuot;
    private bool nhanChuotKhiKhoa;
    private readonly Collider[] trongTamDanh = new Collider[32];

    public void BatDauDon()
    {
        if (isDead || isInteracting || Time.time < donTiep) return;
        // [Claude] Khong tan cong khi dang bi khoa (chet, hoi sinh, chuyen canh, giai do) hoac dang o tren khong
        // de animation Attack khong chen ngang animation Jump.
        if (DangKhoaDieuKhien || !isGrounded || hasJumped) return;
        if(clipDanh && animator){
            animator.CrossFadeInFixedTime("Attack",.055f,0,0);
            haDon=Time.time+clipDanh.length*tiLeTrungDon;
            donTiep=Time.time+Mathf.Max(hoiDonPhanh,clipDanh.length);
            batDauDon=Time.time;
            return;
        }
        haDon = Time.time + raDonPhanh;
        donTiep = Time.time + Mathf.Max(raDonPhanh + .01f, hoiDonPhanh);
    }

    void DanhCang()
    {
        if (Input.GetMouseButtonDown(0))
        {
            nhanChuotKhiKhoa = Cursor.lockState == CursorLockMode.Locked;
            lucNhanChuot = Time.unscaledTime;
            doKeoChuot = 0;
        }
        if (Input.GetMouseButton(0))
            doKeoChuot += Mathf.Abs(Input.GetAxisRaw("Mouse X")) + Mathf.Abs(Input.GetAxisRaw("Mouse Y"));
        bool nhapChuot = Input.GetMouseButtonUp(0) && nhanChuotKhiKhoa
            && Time.unscaledTime-lucNhanChuot <= .23f && doKeoChuot <= .5f;
        if ((Cursor.lockState == CursorLockMode.Locked && (nhapChuot || Input.GetKeyDown(phimTanCong))) || NhapChuotGiaLap())
            BatDauDon();
        if (haDon < 0) return;
        if (clipDanh && animator){
            var state=animator.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName("Attack")){
                if(Time.time>=haDon && !animator.IsInTransition(0))haDon=-1;
                return;
            }
            if(state.normalizedTime<tiLeTrungDon)return;
        }else if(Time.time<haDon)return;
        haDon = -1;
        Vector3 tu = playerCollider.bounds.center;
        int n = Physics.OverlapSphereNonAlloc(tu, tamDanhPhanh, trongTamDanh, ~0, QueryTriggerInteraction.Ignore);
        float ganNhat = float.PositiveInfinity;
        Phanh_DichCang muc = null;
        Vector3 diemTrung = tu;
        for (int i = 0; i < n; i++)
        {
            var col = trongTamDanh[i];
            var dich = col.GetComponentInParent<Phanh_DichCang>();
            if (!dich || dich.MauHienTai <= 0) continue;
            Vector3 huong = Vector3.ProjectOnPlane(dich.Tam - tu, Vector3.up);
            if (Vector3.Dot(transform.forward, huong.normalized) < .72f) continue;
            Vector3 diem = col.ClosestPoint(tu);
            float kc = (diem-tu).sqrMagnitude;
            if (kc >= ganNhat) continue;
            if (Physics.Linecast(tu, dich.Tam, out var hit, ~0, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(dich.transform)) continue;
            ganNhat = kc; muc = dich; diemTrung = diem;
        }
        if (muc) muc.BiDanh(satThuongPhanh, diemTrung);
    }
    public Phanh_HanhTrinhCang hanhTrinh;
    // [Claude] Luong man 1 (Phanh_HanhTrinhCang) nam trong Map1_PHANH. Khi Map Phanh dang tat (vd chi choi Map Tuan),
    // component do khong hoat dong (Awake chua chay) nen Player KHONG duoc goi vao no. Moi cho dung luong man 1
    // deu di qua thuoc tinh nay: tra ve null khi Phanh_HanhTrinhCang dang tat, Player van di chuyen/nhay/danh binh thuong.
    Phanh_HanhTrinhCang HanhTrinh => hanhTrinh && hanhTrinh.isActiveAndEnabled ? hanhTrinh : null;
    public AnimationClip clipDanh, clipChet;
    [Range(.05f,.95f)] public float tiLeTrungDon=.44f;

    [Header("Roi khoi ban do (du phong)")]
    [Tooltip("Player roi thap hon vi tri an toan gan nhat qua so met nay ma chua cham dat thi xu ly nhu roi xuong nuoc. Muc nay tinh theo tung khu vuc (theo vi tri an toan), khong dung mot do cao chung cho ca Scene.")]
    [Min(2f)] public float doCaoRoiToiDa = 15f;
    [Tooltip("Khi hoi sinh, uu tien vi tri an toan cach moi Enemy con song it nhat khoang nay (met). Vi tri an toan cung khong duoc ghi nhan khi Player dang dung sat Enemy.")]
    [Min(0f)] public float khoangCachTranhEnemy = 1.2f;

    // =========================
    // [Claude] TAN CONG, GAME OVER, HOI SINH, ROI XUONG BIEN
    // =========================

    [Header("Tan cong - khoa di chuyen")]
    [Tooltip("Ti le thoi luong animation Attack ma Player phai dung yen (khoa di chuyen, nhay, tuong tac). Sau moc nay, bam di chuyen hoac nhay se ket thuc som phan thu don va tro ve Idle/Run.")]
    [Range(.1f, 1f)] public float tiLeKhoaDiChuyenKhiDanh = .65f;

    [Header("Game Over va hoi sinh")]
    [Tooltip("Thoi gian man hinh toi dan sau khi animation chet ket thuc (giay)")]
    [Min(0)] public float thoiGianFadeToi = .6f;
    [Tooltip("Thoi gian giu man hinh den sau khi dich chuyen Player (giay)")]
    [Min(0)] public float thoiGianManHinhDen = .2f;
    [Tooltip("Thoi gian man hinh sang dan truoc khi tra lai dieu khien (giay)")]
    [Min(0)] public float thoiGianFadeSang = .6f;
    [Tooltip("Thoi gian bao ve sau hoi sinh, tinh tu luc Player duoc dieu khien tro lai: khong mat mau, khong bi day lui, khong toe mau (giay)")]
    [Min(0)] public float thoiGianBaoVeSauHoiSinh = 2f;

    [Header("Roi xuong bien")]
    [Tooltip("Thoi gian cho sau khi cham vung nuoc truoc khi Fade, de nguoi choi kip thay nhan vat roi (giay)")]
    [Range(0f, 2f)] public float thoiGianChoKhiRoiBien = .45f;
    [Tooltip("Bat de tru mau moi lan roi xuong bien. Mac dinh tat: chi quay ve vi tri an toan")]
    public bool truMauKhiRoiXuongBien = false;
    [Tooltip("Luong mau bi tru khi roi xuong bien (chi dung khi bat truMauKhiRoiXuongBien)")]
    [Min(0)] public float satThuongKhiRoiXuongBien = 10f;

    [Header("Vi tri an toan")]
    [Tooltip("Thoi gian Player phai dung on dinh tren mat san truoc khi ghi nhan vi tri an toan (giay)")]
    [Range(.05f, 1f)] public float thoiGianXacNhanViTriAnToan = .3f;
    [Tooltip("Khoang cach toi thieu tu tam Player den mep san de vi tri duoc coi la an toan (met)")]
    [Min(0)] public float khoangCachAnToanMepSan = .1f;
    [Tooltip("So vi tri an toan gan day duoc giu lai lam phuong an du phong")]
    [Range(1, 32)] public int soViTriAnToanLuuTru = 8;
    [Tooltip("Vi tri an toan gan nhat da ghi nhan (chi de theo doi, tu cap nhat khi choi)")]
    public Vector3 viTriAnToanGanNhat;

    enum LyDoHoiSinh { Chet, RoiBien }
    struct DiemAnToan { public Vector3 viTri; public Quaternion huong; public Transform nen; public Vector3 cucBo; }
    readonly System.Collections.Generic.List<DiemAnToan> cacViTriAnToan = new System.Collections.Generic.List<DiemAnToan>();
    const string TEN_STATE_DUNG_YEN = "Idel";
    private bool dangHoiSinh;
    private Coroutine quaTrinhHoiSinh;
    private float baoVeHoiSinhDen = -1;
    private float batDauDon = -1;
    private float demOnDinh, lanGhiTiep;
    private DiemAnToan diemChet;
    private Transform nenKhiChet;
    private Vector3 viTriNenKhiChet;
    private readonly RaycastHit[] ketQuaTia = new RaycastHit[16];
    private readonly Collider[] vaChamKiemTra = new Collider[16];

    public bool IsDead => isDead;
    public bool DangHoiSinh => dangHoiSinh;
    public bool DangDuocBaoVe => Time.time < baoVeHoiSinhDen;
    // Khoa khi dang Fade vao phong, khi Phanh_ManDenChuyenCanh khoa, hoac khi dang xem man hinh chien thang.
    bool DangChuyenCanh => (HanhTrinh && HanhTrinh.DangFade) || Phanh_ManDenChuyenCanh.DangKhoaNguoiChoi || DangXemChienThang;
    // [Claude] Man hinh chien thang (Phanh_ManHinhChienThang) dang mo: khoa dieu khien va khong nhan sat thuong nhu khi chuyen canh.
    public bool DangXemChienThang { get; private set; }
    public void KhoaXemChienThang(bool khoa)
    {
        if (DangXemChienThang == khoa) return;
        if (khoa) { KhoaChuyenPhong(); currentAnimationSpeed = 0f; if (animator) animator.SetFloat(speedHash, 0f); }
        else if (!isDead && !dangHoiSinh) rb.isKinematic = false;
        DangXemChienThang = khoa;
        Cursor.lockState = khoa ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = khoa;
    }
    bool DangGiaiDo => HanhTrinh && HanhTrinh.DangGiaiDo;
    // Tat ca ly do khoa dieu khien duoc gom tai day: chet, dang hoi sinh, chuyen canh (Fade), giai do la ban.
    // Moi ly do tu bat/tat co rieng nen ket thuc mot ly do khong mo khoa khi ly do khac van con.
    public bool DangKhoaDieuKhien => isDead || dangHoiSinh || DangChuyenCanh || DangGiaiDo;
    // Chi doc: Player dang dung tren mat dat (script khac dung, vd tat suc manh nhay cao khi da dung tren ban co).
    public bool DangChamDat => isGrounded;
    // Phan "cam ket" cua don danh: tu luc vung den sau thoi diem trung don, Player dung yen.
    bool KhoaDoDanh => batDauDon >= 0 && clipDanh &&
        Time.time < batDauDon + clipDanh.length * Mathf.Max(tiLeKhoaDiChuyenKhiDanh, tiLeTrungDon + .05f);

    public void KhoaChuyenPhong(){
        HuyDon();moveX=moveZ=0;jumpRequested=false;knockbackTimer=0;knockbackVelocity=Vector3.zero;currentPlatform=null;hasPlatformPosition=false;
        VeTrangThaiDungYenNeuDangDanh();
        rb.linearVelocity=Vector3.zero;rb.isKinematic=true;machineUI.SetActive(false);
    }
    public void DatVaoPhong(Transform moc){
        rb.position=moc.position;rb.rotation=moc.rotation;
        transform.SetPositionAndRotation(moc.position,moc.rotation);rb.isKinematic=false;
        rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;hasJumped=false;isGrounded=false;
        choHoiSinh=moc.position;huongHoiSinh=moc.rotation;Physics.SyncTransforms();demOnDinh=0;
        if(thirdPersonCamera)thirdPersonCamera.TheoNgay();
    }
    // Chuyen khu vuc: dat Player nhu DatVaoPhong, roi thay danh sach
    // vi tri an toan bang chinh diem den, de chet hoac roi dung nham sau do khong dua Player ve thi tran.
    public void DatVaoKhuVucMoi(Transform moc){
        DatVaoPhong(moc);
        cacViTriAnToan.Clear();cacViTriAnToan.Add(TaoDiem(moc.position,moc.rotation,null));viTriAnToanGanNhat=moc.position;
        currentAnimationSpeed=0f;if(animator)animator.SetFloat(speedHash,0f);
    }

    void HuyDon() { haDon = -1; batDauDon = -1; }

    void VeTrangThaiDungYenNeuDangDanh()
    {
        if (animator && animator.isActiveAndEnabled && animator.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
            animator.CrossFadeInFixedTime(TEN_STATE_DUNG_YEN, .12f, 0);
    }

    // Goi tu Phanh_HanhTrinhCang khi bat dau che do giai do la ban.
    public void VaoCheDoGiaiDo()
    {
        HuyDon();
        moveX = moveZ = 0f; jumpRequested = false;
        knockbackTimer = 0f; knockbackVelocity = Vector3.zero;
        if (!rb.isKinematic) { Vector3 v = rb.linearVelocity; v.x = 0f; v.z = 0f; rb.linearVelocity = v; }
        VeTrangThaiDungYenNeuDangDanh();
    }

    void CapNhatKhiGiaiDo()
    {
        moveX = moveZ = 0f; jumpRequested = false;
        CheckGround();
        UpdateMovementAnimation();
        currentMachine = null; mayGan = null;
        string goiY = HanhTrinh.CoTheThoatGiaiDo ? "Nhấn E để thoát chế độ xoay la bàn" : "";
        if (chuTuongTac && chuTuongTac.text != goiY) chuTuongTac.text = goiY;
        if (machineUI) machineUI.SetActive(!string.IsNullOrEmpty(goiY));
        if (NhanTuongTac()) HanhTrinh.ThoatGiaiDo();
    }

    // ---- Doc Input (giu nguyen Input that; trong Editor co them nguon gia lap cho kiem thu tu dong) ----
    bool NhanTuongTac()
    {
        bool nhan = interactAction != null && interactAction.action.WasPressedThisFrame();
#if UNITY_EDITOR
        nhan |= GiaLap.VuaNhan(KeyCode.E);
#endif
        return nhan;
    }
    static float Truc(string ten)
    {
        float v = Input.GetAxisRaw(ten);
#if UNITY_EDITOR
        if (v == 0f) v = ten == "Horizontal" ? GiaLap.trucNgang : ten == "Vertical" ? GiaLap.trucDoc : 0f;
#endif
        return v;
    }
    public static bool PhimVuaNhan(KeyCode phim)
    {
#if UNITY_EDITOR
        if (GiaLap.VuaNhan(phim)) return true;
#endif
        return Input.GetKeyDown(phim);
    }
    static bool NhapChuotGiaLap()
    {
#if UNITY_EDITOR
        return GiaLap.VuaNhan(KeyCode.Mouse0);
#else
        return false;
#endif
    }
#if UNITY_EDITOR
    // [Claude] CHI DUNG CHO KIEM THU TU DONG TRONG EDITOR. Unity Editor tren may nay chay quyen Administrator nen
    // cong cu kiem thu khong gui duoc phim/chuot that vao cua so Game. Lop nay cho phep script kiem thu "nhan phim"
    // di qua dung cac duong doc Input o tren. Khong anh huong khi choi binh thuong; ban build khong co lop nay.
    public static class GiaLap
    {
        public static float trucNgang, trucDoc;
        static readonly System.Collections.Generic.HashSet<KeyCode> choNhan = new System.Collections.Generic.HashSet<KeyCode>();
        static readonly System.Collections.Generic.HashSet<KeyCode> dangNhan = new System.Collections.Generic.HashSet<KeyCode>();
        static int khung = -1;
        // Phim duoc "nhan" o frame ke tiep (GetKeyDown), moi script doc trong frame do deu thay.
        public static void Nhan(KeyCode phim) { choNhan.Add(phim); }
        public static void DatLai() { trucNgang = trucDoc = 0f; choNhan.Clear(); dangNhan.Clear(); }
        public static bool VuaNhan(KeyCode phim)
        {
            if (khung != Time.frameCount) { khung = Time.frameCount; dangNhan.Clear(); dangNhan.UnionWith(choNhan); choNhan.Clear(); }
            return dangNhan.Contains(phim);
        }
    }
#endif

    // Ket thuc don danh: het animation thi xoa trang thai; sau phan cam ket, bam di chuyen/nhay se ket thuc som.
    void CapNhatDon(bool coNhapDiChuyen)
    {
        if (batDauDon < 0 || KhoaDoDanh) return;
        if (!clipDanh || Time.time >= batDauDon + clipDanh.length) { batDauDon = -1; return; }
        if (!coNhapDiChuyen) return;
        VeTrangThaiDungYenNeuDangDanh();
        donTiep = Mathf.Max(Time.time + .1f, batDauDon + hoiDonPhanh);
        batDauDon = -1;
    }

    void XuLyConTro()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private float currentAnimationSpeed;

    private int speedHash;
    private int jumpHash;
    private int interactionHash;
    private int groundedHash;

    // =========================
    // INPUT ACTION
    // =========================

    void OnEnable()
    {
        if (interactAction != null)
            interactAction.action.Enable();
    }

    void OnDisable()
    {
        if (interactAction != null)
            interactAction.action.Disable();
    }

    // =========================
    // AWAKE
    // =========================

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>(); choHoiSinh=rb.position; huongHoiSinh=rb.rotation;

        speedHash = Animator.StringToHash("Speed");
        jumpHash = Animator.StringToHash("Jump");
        interactionHash = Animator.StringToHash("InteractAnimation");
        groundedHash = Animator.StringToHash("IsGrounded");

        currentHealth = maxHealth;

        damagePerHit = maxHealth / Mathf.Max(1, hitsToDie);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (machineCamera == null)
            machineCamera = Camera.main;

        if (machineUI != null)
            machineUI.SetActive(false);

        if (bloodEffect != null)
        {
            bloodEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        rb.useGravity = true;

        if (animator != null)
        {
            animator.SetBool(groundedHash, true);
            animator.ResetTrigger(jumpHash);
        }

        Debug.Log("Player Health: " + currentHealth);
    }

    // =========================
    // UPDATE
    // =========================

    void Update()
    {
#if UNITY_EDITOR
        GiaLap.VuaNhan(KeyCode.None); // phim gia lap chi ton tai dung 1 frame nhu GetKeyDown
#endif
        // [Claude] Chet hoac dang hoi sinh: khoa toan bo WASD, mui ten, nhay, chuot trai, E.
        if (isDead || dangHoiSinh)
        {
            if (machineUI != null)
                machineUI.SetActive(false);
            moveX = 0f; moveZ = 0f; jumpRequested = false;
            if (!isDead && !rb.isKinematic) CheckGround();
            return;
        }

        if(DangChuyenCanh)return;
        // Du phong khi roi ra ngoai moi vung trigger: roi qua sau so voi vi tri an toan gan nhat cua khu vuc dang choi.
        if(DaRoiKhoiBanDo()){RoiXuongBien();return;}
        UpdateInteractionAnimation();

        // Dang giai do la ban: Player dung yen, chi nhan E de thoat; mui ten do Phanh_HanhTrinhCang xu ly.
        if (DangGiaiDo) { CapNhatKhiGiaiDo(); XuLyConTro(); return; }

        bool khoaDon = KhoaDoDanh;
        if (isInteracting || khoaDon)
        {
            moveX = 0f;
            moveZ = 0f;
        }
        else
        {
            moveX = Truc("Horizontal");
            moveZ = Truc("Vertical");
        }
        bool nhanNhay = PhimVuaNhan(KeyCode.Space);
        CapNhatDon(moveX != 0f || moveZ != 0f || (!khoaDon && nhanNhay));

        bool cameraFreeLook =
            thirdPersonCamera != null &&
            thirdPersonCamera.IsFreeLooking;

        if (!cameraFreeLook && !isInteracting)
        {
            float mouseX = Input.GetAxisRaw("Mouse X");

            transform.Rotate(
                0f,
                mouseX * mouseSensitivity,
                0f
            );
        }

        CheckGround();

        UpdateMovementAnimation();

        DetectMachine();
        if (CheDoHienTai && !isInteracting) DanhCang();

        if (!isInteracting &&
            !khoaDon &&
            currentMachine != null &&
            NhanTuongTac())
        {
            InteractWithMachine();
        }

        if (!isInteracting &&
            !khoaDon &&
            !DangKhoaDieuKhien &&
            nhanNhay &&
            isGrounded &&
            !hasJumped)
        {
            jumpRequested = true;
        }

        XuLyConTro();
    }

    // =========================
    // TUONG TAC MAY
    // =========================

    void InteractWithMachine()
    {
        if (currentMachine == null)
            return;

        if(HanhTrinh && HanhTrinh.Dung(currentMachine))return;
        if (mayGan) { mayGan.Gat(); return; }
        Animator machineAnimator =
            currentMachine.GetComponentInChildren<Animator>();

        if (machineAnimator == null)
        {
            Debug.LogWarning("May khong co Animator!");
            return;
        }

        machineAnimator.ResetTrigger(machineAnimationTrigger);
        machineAnimator.SetTrigger(machineAnimationTrigger);

        Debug.Log("Da kich hoat animation can gat!");
    }

    void UpdateInteractionAnimation()
    {
        if (!isInteracting || animator == null)
            return;

        AnimatorStateInfo stateInfo =
            animator.GetCurrentAnimatorStateInfo(0);

        if (stateInfo.IsName(interactionAnimationState))
        {
            if (stateInfo.normalizedTime >= 1f)
            {
                isInteracting = false;

                Debug.Log("Animation tuong tac da ket thuc!");
            }
        }
    }

    // =========================
    // PHAT HIEN MAY
    // =========================

    private readonly Collider[] nearbyObjects = new Collider[256];
    void DetectMachine()
    {
        if (machineCamera == null || machineUI == null)
            return;

        currentMachine = null;

        mayGan = null;
        if (CheDoHienTai)
        {
            float min = float.PositiveInfinity;
            foreach (var may in mayCang)
            {
                if (!may || !may.isActiveAndEnabled) continue;
                var ht = HanhTrinh;
                float kc = ht ? ht.Diem(may.ViTri,may.phamVi,may.transform) : Vector3.Distance(playerCollider.bounds.center, may.ViTri);
                if ((!ht && kc > may.phamVi) || kc >= min) continue;
                min = kc; mayGan = may;
            }
            currentMachine = mayGan ? mayGan.transform : null;
            string prompt = mayGan ? mayGan.GoiY : "";
            if(HanhTrinh)HanhTrinh.Chon(ref currentMachine,ref prompt,ref min);
            if(chuTuongTac && chuTuongTac.text!=prompt)chuTuongTac.text=prompt;
            machineUI.SetActive(currentMachine && !string.IsNullOrEmpty(prompt));
            return;
        }

        int nearbyCount = Physics.OverlapSphereNonAlloc(
            transform.position,
            machineDetectDistance, nearbyObjects
        );

        float closestDistance = Mathf.Infinity;

        for (int idx=0; idx<nearbyCount; idx++)
        {
            Transform machine = nearbyObjects[idx].transform;

            while (machine != null &&
                   !machine.CompareTag("Machine"))
            {
                machine = machine.parent;
            }

            if (machine == null || machine.TryGetComponent<Phanh_MayGat>(out _))
                continue;

            float distance = Vector3.Distance(
                transform.position,
                machine.position
            );

            if (distance > machineDetectDistance)
                continue;

            Vector3 viewportPosition =
                machineCamera.WorldToViewportPoint(machine.position);

            bool isInCameraView =
                viewportPosition.z > 0f &&
                viewportPosition.x >= 0f &&
                viewportPosition.x <= 1f &&
                viewportPosition.y >= 0f &&
                viewportPosition.y <= 1f;

            if (!isInCameraView)
                continue;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                currentMachine = machine;
            }
        }

        machineUI.SetActive(currentMachine != null);
    }

    // =========================
    // FIXED UPDATE
    // =========================

    void FixedUpdate()
    {
        if(DangChuyenCanh)return;
        if (isDead)
        {
            // [Claude] Xac nam tren buc dang di chuyen thi di theo buc, khong bi bo lai giua khong trung.
            if (rb.isKinematic && nenKhiChet)
            {
                Vector3 d = ViTriBe(nenKhiChet) - viTriNenKhiChet;
                viTriNenKhiChet = ViTriBe(nenKhiChet);
                if (d.sqrMagnitude > 0f) rb.MovePosition(rb.position + d);
            }
            else if (!rb.isKinematic) DungLaiDuoiNuoc();
            return;
        }
        // [Claude] Dang cho hoi sinh sau khi roi xuong bien: chim xuong nuoc roi dung lai, khong troi theo day bien.
        if (dangHoiSinh)
        {
            if (!rb.isKinematic) DungLaiDuoiNuoc();
            if (rb.isKinematic) return;
        }
        GhiNhanViTriAnToan();

        // KIEM TRA ROI KHOI BE DI DONG

        if (ignorePlatformUntilLanding &&
            isGrounded &&
            rb.linearVelocity.y <= 0f)
        {
            ignorePlatformUntilLanding = false;
        }

        Vector3 vanTocBuc = Vector3.zero;
        GiuBeDiDongDuoiChan();
        // Ma sat 0 chi can cho be KHONG co Rigidbody (di chuyen bang Animator/Transform, PhysX thay van toc 0).
        // Be dung Rigidbody Kinematic (san nang, buc go, da dung nham) giu ma sat thuong, khong bi truot tren mat doc.
        DatMaSatTrenBuc(currentPlatform != null && hasPlatformPosition && !ignorePlatformUntilLanding &&
            !currentPlatform.TryGetComponent<Rigidbody>(out _));
        // DI CHUYEN THEO BE DI DONG

        if (currentPlatform != null &&
            hasPlatformPosition &&
            !ignorePlatformUntilLanding)
        {
            Vector3 viTriBe = ViTriBe(currentPlatform);
            Vector3 platformDelta =
                viTriBe - lastPlatformPosition;

            lastPlatformPosition = viTriBe;

            if (CheDoHienTai)
                vanTocBuc = platformDelta / Time.fixedDeltaTime;
            else
                rb.MovePosition(rb.position + platformDelta);
        }

        // DI CHUYEN NHAN VAT

        Vector3 direction = Vector3.zero;

        if (!isInteracting)
        {
            direction =
                transform.forward * moveZ +
                transform.right * moveX;
        }

        direction = Vector3.ClampMagnitude(direction, 1f);

        Vector3 velocity = rb.linearVelocity;

        velocity.x = direction.x * moveSpeed + vanTocBuc.x;
        velocity.z = direction.z * moveSpeed + vanTocBuc.z;

        // =========================
        // KNOCKBACK
        // =========================

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;

            // Cong van toc day lui vao van toc di chuyen
            velocity.x += knockbackVelocity.x;
            velocity.z += knockbackVelocity.z;

            // Giam dan van toc day lui theo damping
            knockbackVelocity *= Mathf.Exp(
                -knockbackDamping * Time.fixedDeltaTime
            );

            if (knockbackTimer <= 0f)
            {
                knockbackTimer = 0f;
                knockbackVelocity = Vector3.zero;
            }
        }

        rb.linearVelocity = velocity;

        // =========================
        // NHAY
        // =========================

        if (jumpRequested && isGrounded && !isInteracting && !DangKhoaDieuKhien)
        {
            currentPlatform = null;
            hasPlatformPosition = false;

            ignorePlatformUntilLanding = true;

            isGrounded = false;
            hasJumped = true;

            Vector3 velocityNow = rb.linearVelocity;
            velocityNow.y = 0f;

            rb.linearVelocity = velocityNow;

            if (animator != null)
            {
                animator.SetBool(groundedHash, false);

                animator.ResetTrigger(jumpHash);
                animator.SetTrigger(jumpHash);
            }

            rb.AddForce(
                Vector3.up * jumpForce,
                ForceMode.Impulse
            );

            jumpRequested = false;
        }

        // GIAM TRONG LUC KHI BAY

        if (!isGrounded)
        {
            Vector3 gravityCompensation =
                -Physics.gravity * (1f - airGravityMultiplier);

            rb.AddForce(
                gravityCompensation,
                ForceMode.Acceleration
            );
        }
    }

    // =========================
    // KIEM TRA MAT DAT
    // =========================

    const float VAN_TOC_LEN_DOC_TOI_DA = 1.2f;

    void CheckGround()
    {
        if (playerCollider == null || rb == null)
            return;

        Vector3 origin = playerCollider.bounds.center;

        float distance =
            playerCollider.bounds.extents.y +
            groundCheckDistance;

        bool groundDetected = Physics.Raycast(
            origin,
            Vector3.down,
            distance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        bool fallingOrStanding =
            rb.linearVelocity.y <= 0.1f;

        // [Claude] Dang chay len doc da / bac thap (nen hang dong, bai cat Map Tuan) thi van toc Y duong nho du chan van
        // cham dat. Dieu kien "van toc Y <= 0.1" chi can khi VUA NHAY (tranh tinh la tiep dat ngay luc bat len);
        // khi chua nhay thi van toc len doc nho hon VAN_TOC_LEN_DOC_TOI_DA van tinh la dang dung tren mat dat.
        if (!fallingOrStanding && !hasJumped && rb.linearVelocity.y < VAN_TOC_LEN_DOC_TOI_DA)
            fallingOrStanding = true;

        bool newGrounded =
            groundDetected && fallingOrStanding;

        if (!isGrounded && newGrounded)
        {
            hasJumped = false;
            jumpRequested = false;

            if (animator != null)
                animator.ResetTrigger(jumpHash);

            Debug.Log("Player da cham dat!");
        }

        isGrounded = newGrounded;

        if (animator != null)
            animator.SetBool(groundedHash, isGrounded);
    }

    // =========================
    // BE DI CHUYEN
    // =========================

    // [Claude] Buc go do Animator dich chuyen (vd Godichuyen1) khong co van toc trong PhysX, nen ma sat mac dinh (0.6)
    // keo nguoc van toc di theo buc -> Player troi ~0.28 m / 3 s roi rot khoi buc. Khi dang dung tren buc MovingWood
    // tam dung vat lieu khong ma sat (van toc ngang da duoc dat truc tiep moi buoc vat ly), roi khoi buc thi tra lai.
    PhysicsMaterial vatLieuGoc, vatLieuTrenBuc;
    bool dangKhongMaSat;
    void DatMaSatTrenBuc(bool trenBuc)
    {
        if (trenBuc == dangKhongMaSat || !playerCollider) return;
        dangKhongMaSat = trenBuc;
        if (trenBuc)
        {
            vatLieuGoc = playerCollider.sharedMaterial;
            if (!vatLieuTrenBuc)
                vatLieuTrenBuc = new PhysicsMaterial("Player_TrenBucDiDong")
                {
                    dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum,
                    bounciness = 0f, bounceCombine = PhysicsMaterialCombine.Minimum
                };
            playerCollider.sharedMaterial = vatLieuTrenBuc;
        }
        else playerCollider.sharedMaterial = vatLieuGoc;
    }

    void OnCollisionStay(Collision collision)
    {
        if (ignorePlatformUntilLanding)
            return;

        if (!collision.gameObject.CompareTag("MovingWood"))
            return;

        for (int i=0; i<collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                if (currentPlatform != collision.transform)
                {
                    currentPlatform = collision.transform;

                    lastPlatformPosition =
                        ViTriBe(currentPlatform);

                    hasPlatformPosition = true;
                }

                return;
            }
        }
    }

    void OnCollisionExit(Collision collision)
    {
        // [Claude] Tiep xuc voi be dang nang/di chuyen co the chop tat trong 1 buoc vat ly; chi bo be khi
        // duoi chan that su khong con la be do (tranh mat mot buoc di theo -> Player troi dan khoi be).
        if (currentPlatform != null &&
            collision.transform == currentPlatform &&
            BeDuoiChan() != currentPlatform)
        {
            currentPlatform = null;
            hasPlatformPosition = false;
        }
    }

    // [Claude] Vi tri vat ly cua be (Rigidbody.position) thay vi Transform: be dung Interpolate nen Transform la vi tri
    // noi suy de hien thi, khong trung voi buoc vat ly -> lech tich luy khi tinh quang duong be di duoc moi buoc.
    static Vector3 ViTriBe(Transform be) => be.TryGetComponent<Rigidbody>(out var r) ? r.position : be.position;

    // Be di dong (tag MovingWood) ngay duoi chan Player, neu co.
    // Quet hinh cau (khong phai mot tia mong) de khe giua cac tam van khong lam mat be.
    Transform BeDuoiChan()
    {
        if (!playerCollider) return null;
        var b = playerCollider.bounds; float r = b.extents.x * .7f;
        int n = Physics.SphereCastNonAlloc(b.center, r, Vector3.down, ketQuaTia, b.extents.y - r + .06f, groundLayer, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = ketQuaTia[i];
            if (h.collider.transform.IsChildOf(transform) || h.normal.y <= .5f) continue;
            var t = h.collider.attachedRigidbody ? h.collider.attachedRigidbody.transform : h.collider.transform;
            if (t.CompareTag("MovingWood")) return t;
        }
        return null;
    }

    // Moi buoc vat ly: neu dang dung tren be di dong ma chua ghi nhan (tiep xuc chop tat) thi nhan lai ngay.
    void GiuBeDiDongDuoiChan()
    {
        if (ignorePlatformUntilLanding) return;
        var be = BeDuoiChan();
        if (be && be != currentPlatform)
        {
            currentPlatform = be;
            lastPlatformPosition = ViTriBe(be);
            hasPlatformPosition = true;
        }
    }

    // =========================
    // ANIMATION DI CHUYEN
    // =========================

    void UpdateMovementAnimation()
    {
        if (animator == null)
            return;

        float targetSpeed =
            new Vector2(moveX, moveZ).magnitude;

        targetSpeed = Mathf.Clamp01(targetSpeed);

        currentAnimationSpeed = Mathf.Lerp(
            currentAnimationSpeed,
            targetSpeed,
            Time.deltaTime /
            Mathf.Max(animationSmoothTime, 0.001f)
        );

        animator.SetFloat(speedHash, currentAnimationSpeed);
    }

    // =========================
    // NHAN SAT THUONG
    // =========================

    // Ham tuong thich voi cac script dang goi TakeDamage()
    public void TakeDamage()
    {
        TakeDamage(null);
    }

    public void NhanDonPhanh(float so, Transform attacker, Vector3 tamDich)
    {
        // [Claude] Khong nhan sat thuong khi da chet, dang hoi sinh, dang duoc bao ve sau hoi sinh hoac dang Fade.
        if (isDead || dangHoiSinh || so <= 0 || Time.time < baoVeDen || DangDuocBaoVe || DangChuyenCanh) return;
        baoVeDen=Time.time+mienNhiem;
        float mauTruoc = currentHealth;
        currentHealth = Mathf.Max(0, currentHealth-so);
        GhiLogSatThuong(mauTruoc - currentHealth);
        if (bloodEffect) bloodEffect.Play(true);
        if (currentHealth<=0) { Die(); return; }
        ApplyKnockback(attacker);
        Vector3 huong=Vector3.ProjectOnPlane(transform.position-tamDich, Vector3.up);
        if (huong.sqrMagnitude>.00001f) knockbackVelocity=huong.normalized*knockbackForce;
    }

    // Ham nhan sat thuong co truyen vi tri Enemy
    public void TakeDamage(Transform attacker)
    {
        if (isDead || dangHoiSinh || DangDuocBaoVe || DangChuyenCanh)
            return;

        float mauTruoc = currentHealth;
        hitCount++;

        if (hitCount >= hitsToDie)
        {
            currentHealth = 0f;
        }
        else
        {
            currentHealth -= damagePerHit;
            currentHealth = Mathf.Max(0f, currentHealth);
        }

        // PHAT HIEU UNG MAU

        if (bloodEffect != null)
        {
            bloodEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            bloodEffect.Play(true);
        }
        else
        {
            Debug.LogWarning("Chua gan Blood Effect vao Inspector!");
        }

        // DAY LUI PLAYER NEU VAN CON SONG

        if (currentHealth > 0f)
        {
            ApplyKnockback(attacker);
        }

        GhiLogSatThuong(mauTruoc - currentHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    void GhiLogSatThuong(float satThuongThucTe)
    {
        Debug.Log($"Player nhận sát thương: {satThuongThucTe:0.##} | Máu hiện tại: {currentHealth:0.##}/{maxHealth:0.##}");
    }

    // =========================
    // AP DUNG KNOCKBACK
    // =========================

    void ApplyKnockback(Transform attacker)
    {
        Vector3 knockbackDirection;

        if (attacker != null)
        {
            // Huong tu Enemy den Player
            knockbackDirection =
                transform.position - attacker.position;
        }
        else
        {
            // Neu khong truyen Enemy, day nguoc huong mat Player
            knockbackDirection = -transform.forward;
        }

        // Chi day theo phuong ngang
        knockbackDirection.y = 0f;

        if (knockbackDirection.sqrMagnitude < 0.001f)
        {
            knockbackDirection = -transform.forward;
            knockbackDirection.y = 0f;
        }

        knockbackDirection.Normalize();

        // Tao van toc day lui moi
        knockbackVelocity =
            knockbackDirection * knockbackForce;

        // Bat dau thoi gian knockback
        knockbackTimer = knockbackDuration;
    }

    // =========================
    // GAME OVER
    // =========================

    // [Claude] Luong: Het mau -> Khoa dieu khien -> Animation Death -> Fade den -> Hoi sinh tai vi tri vua chet
    // (neu an toan, neu khong thi vi tri an toan gan nhat) -> Fade sang -> Tiep tuc choi.
    void Die()
    {
        if (isDead)
            return;

        // 1. Ghi nhan vi tri va huong ngay tai thoi diem chet (truoc khi animation lam nhan vat nga).
        Transform nen = (currentPlatform != null && hasPlatformPosition) ? currentPlatform : NenDiDongDuoiChan();
        diemChet = TaoDiem(rb.position, rb.rotation, nen);

        // 2. Khoa dieu khien, huy don dang cho gay sat thuong, dung giai do la ban.
        isDead = true;
        HuyDon(); jumpRequested = false; moveX = moveZ = 0f;
        knockbackVelocity = Vector3.zero;
        knockbackTimer = 0f;
        if (HanhTrinh) HanhTrinh.ThoatGiaiDo(true);

        // Dang dung tren mat dat: dung yen (kinematic, di theo buc neu dang tren buc).
        // Dang o tren khong: roi tu nhien theo trong luc, khong troi ngang.
        if (isGrounded && !hasJumped)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
            nenKhiChet = nen;
            if (nenKhiChet) viTriNenKhiChet = ViTriBe(nenKhiChet);
        }
        else
        {
            rb.linearVelocity = new Vector3(0f, Mathf.Min(0f, rb.linearVelocity.y), 0f);
            nenKhiChet = null;
        }

        // 3. Animation Death: uu tien cao nhat, state Death khong co transition ra nen khong tu ve Idle.
        if (animator != null)
        {
            animator.ResetTrigger(jumpHash);
            animator.SetFloat(speedHash, 0f);
            if (clipChet) animator.CrossFadeInFixedTime("Death", .04f, 0, 0);
        }

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        if (machineUI != null)
            machineUI.SetActive(false);

        Debug.Log("GAME OVER!");
        BatDauHoiSinh(LyDoHoiSinh.Chet);
    }

    // Goi tu vung trigger Phanh_VungRoiXuongBien hoac nguong Y du phong mucRoiXuongBien.
    public void RoiXuongBien()
    {
        // Da chet hoac dang hoi sinh: chi duoc phep mot qua trinh hoi sinh.
        if (isDead || dangHoiSinh || DangChuyenCanh) return;
        if (truMauKhiRoiXuongBien && satThuongKhiRoiXuongBien > 0f && !DangDuocBaoVe)
        {
            float mauTruoc = currentHealth;
            currentHealth = Mathf.Max(0f, currentHealth - satThuongKhiRoiXuongBien);
            GhiLogSatThuong(mauTruoc - currentHealth);
            if (currentHealth <= 0f) { Die(); return; } // uu tien quy tac chet do het mau
        }
        HuyDon(); jumpRequested = false; moveX = moveZ = 0f;
        knockbackTimer = 0f; knockbackVelocity = Vector3.zero;
        if (HanhTrinh) HanhTrinh.ThoatGiaiDo(true);
        if (!rb.isKinematic) { Vector3 v = rb.linearVelocity; v.x = 0f; v.z = 0f; rb.linearVelocity = v; }
        BatDauHoiSinh(LyDoHoiSinh.RoiBien);
    }

    void BatDauHoiSinh(LyDoHoiSinh lyDo)
    {
        if (quaTrinhHoiSinh != null)
        {
            if (lyDo != LyDoHoiSinh.Chet) return;
            StopCoroutine(quaTrinhHoiSinh); // chet do het mau uu tien hon roi bien
        }
        dangHoiSinh = true;
        quaTrinhHoiSinh = StartCoroutine(QuaTrinhHoiSinh(lyDo));
    }

    System.Collections.IEnumerator QuaTrinhHoiSinh(LyDoHoiSinh lyDo)
    {
        if (lyDo == LyDoHoiSinh.Chet)
        {
            // Cho animation Death phat het, khong cat som.
            yield return null;
            float han = Time.time + (clipChet ? clipChet.length : 1f);
            while (Time.time < han) yield return null;
        }
        else if (thoiGianChoKhiRoiBien > 0f)
            yield return new WaitForSeconds(thoiGianChoKhiRoiBien);

        yield return ChuyenManDen(1f, thoiGianFadeToi);

        // Man hinh den hoan toan: chon diem hoi sinh va dat lai Player.
        ChonDiemHoiSinh(lyDo, out Vector3 viTri, out Quaternion huong, out Transform nen);
        DatLaiSauHoiSinh(viTri, huong, nen, lyDo);

        if (thoiGianManHinhDen > 0f) yield return new WaitForSecondsRealtime(thoiGianManHinhDen);
        yield return ChuyenManDen(0f, thoiGianFadeSang);

        // Tra lai dieu khien, bat dau thoi gian bao ve.
        dangHoiSinh = false;
        quaTrinhHoiSinh = null;
        baoVeHoiSinhDen = Time.time + thoiGianBaoVeSauHoiSinh;
        demOnDinh = 0f;
    }

    // Than Player (song cho hoi sinh hoac xac) da xuong duoi muc nuoc nguy hiem: dung han khi da chim sau
    // hoac da cham day/bai bien nong, de khong truot doc theo suon bai duoi nuoc trong luc cho Fade.
    // DatLaiSauHoiSinh() tra rb.isKinematic = false.
    const float DO_SAU_DUNG_DUOI_NUOC = .2f;
    void DungLaiDuoiNuoc()
    {
        // Muc nuoc/dung nham cua chinh khu vuc Player dang o (khong dung mot muc chung cho ca Scene).
        float muc = Phanh_VungRoiXuongBien.MucNguyHiemTai(rb.position), y = rb.position.y;
        if (y >= muc) return;
        if (y < muc - DO_SAU_DUNG_DUOI_NUOC || Mathf.Abs(rb.linearVelocity.y) < .1f)
        {
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }

    // Dung chung man Fade (FadePanel) cua Phanh_HanhTrinhCang, khong tao Canvas Fade moi.
    System.Collections.IEnumerator ChuyenManDen(float den, float giay)
    {
        if (HanhTrinh && HanhTrinh.manDen) yield return HanhTrinh.ChuyenManDen(den, giay);
        // Scene khong gan FadePanel rieng cho Phanh_HanhTrinhCang: dung Phanh_ManDenChuyenCanh.
        else if (Phanh_ManDenChuyenCanh.HienTai) yield return Phanh_ManDenChuyenCanh.HienTai.ChuyenManDen(den, giay);
        else if (giay > 0f) yield return new WaitForSecondsRealtime(giay);
    }

    void DatLaiSauHoiSinh(Vector3 viTri, Quaternion huong, Transform nen, LyDoHoiSinh lyDo)
    {
        // Reset Animator ve Idle va huy cac Trigger cu (Jump/Attack/Death).
        if (animator)
        {
            animator.Rebind();
            animator.Update(0f);
            animator.ResetTrigger(jumpHash);
            animator.SetFloat(speedHash, 0f);
            animator.SetBool(groundedHash, true);
        }
        currentAnimationSpeed = 0f;
        HuyDon(); moveX = moveZ = 0f; jumpRequested = false; hasJumped = false; isGrounded = false;
        knockbackVelocity = Vector3.zero; knockbackTimer = 0f;
        currentPlatform = null; hasPlatformPosition = false; ignorePlatformUntilLanding = false; nenKhiChet = null;

        // Dich chuyen va xoa van toc roi / day lui.
        rb.isKinematic = false;
        rb.position = viTri; rb.rotation = huong;
        transform.SetPositionAndRotation(viTri, huong);
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        Physics.SyncTransforms();
        if (thirdPersonCamera) thirdPersonCamera.TheoNgay();
        GoiLaiSanNangNeuCan(viTri, nen);
        demOnDinh = 0f;

        // [Claude] Moi lan hoi sinh (chet, roi nuoc, roi dung nham, roi khoi ban do) deu hoi day mau theo maxHealth thuc te.
        currentHealth = maxHealth; hitCount = 0; isDead = false;
        if (gameOverPanel) gameOverPanel.SetActive(false);
        if (lyDo == LyDoHoiSinh.Chet)
            Debug.Log($"Player đã hồi sinh | Máu hiện tại: {currentHealth:0.##}/{maxHealth:0.##}");
        else
            Debug.Log($"Player rơi xuống nước/dung nham, quay lại vị trí an toàn | Máu hiện tại: {currentHealth:0.##}/{maxHealth:0.##}");
    }

    // San nang chi duoc goi xuong lai khi Player hoi sinh o tang duoi, gan khu vuc san nang, ma san dang o/len tang tren
    // (giu nguyen tien do neu Player hoi sinh o tang tren, tren chinh san nang, hoac o khu vuc khac).
    void GoiLaiSanNangNeuCan(Vector3 viTri, Transform nen)
    {
        var ht = HanhTrinh;
        if (!ht || ht.TrongPhong || !ht.san) return;
        var san = ht.san;
        if (nen && (nen == san.transform || nen.IsChildOf(san.transform))) return;
        if (san.ViTri != Phanh_SanNangCang.TrangThai.DangNang && san.ViTri != Phanh_SanNangCang.TrangThai.HoanTat) return;
        if (!san.viTriSanNangTren || !san.matSan) return;
        if (Vector3.ProjectOnPlane(viTri - san.matSan.bounds.center, Vector3.up).magnitude > 6f) return;
        if (viTri.y < san.MatSanKhiOTren - .2f) san.SauHoiSinh();
    }

    // [Claude] Chon diem hoi sinh (khong chon theo khoang cach thang, vi diem gan nhat co the la buc Player chua toi).
    // Chi xet cac vi tri nam CUNG KHU VUC gameplay (Phanh_KhuVucHoiSinh) voi cho Player chet/roi, de khong hoi sinh nham Map:
    // 1. vi tri an toan MOI NHAT ma Player da thuc su dung qua, khong nam canh Enemy con song;
    // 2. (chet) cho vua chet neu van an toan va khong canh Enemy;
    // 3. diem hoi sinh mac dinh cua khu vuc (hoac diem xuat phat) neu khong canh Enemy;
    // 4. neu moi lua chon deu canh Enemy: vi tri an toan moi nhat, cho vua chet, roi diem mac dinh
    //    (da co thoi gian bao ve ngan sau hoi sinh).
    void ChonDiemHoiSinh(LyDoHoiSinh lyDo, out Vector3 viTri, out Quaternion huong, out Transform nen)
    {
        Vector3 noiXayRa = lyDo == LyDoHoiSinh.Chet ? ViTriThe(diemChet) : rb.position;
        var khuVuc = Phanh_KhuVucHoiSinh.Tai(noiXayRa);
        // Roi ra ngoai moi khu vuc (roi khoi ban do): lay khu vuc cua vi tri an toan moi nhat.
        if (!khuVuc && cacViTriAnToan.Count > 0) khuVuc = Phanh_KhuVucHoiSinh.Tai(ViTriThe(cacViTriAnToan[cacViTriAnToan.Count - 1]));

        if (TimDiemAnToan(true, khuVuc, out viTri, out huong, out nen)) return;
        bool coChoChet = false; Vector3 choChet = default; Transform nenChet = null;
        if (lyDo == LyDoHoiSinh.Chet)
        {
            huong = diemChet.huong;
            coChoChet = KiemTraViTri(ViTriThe(diemChet), huong, khoangCachAnToanMepSan * .5f, out choChet, out nenChet);
            if (coChoChet && !GanEnemy(choChet)) { viTri = choChet; nen = nenChet; return; }
        }
        Vector3 macDinh = choHoiSinh; Quaternion huongMacDinh = huongHoiSinh;
        if (khuVuc && khuVuc.diemHoiSinh) { macDinh = khuVuc.diemHoiSinh.position; huongMacDinh = Quaternion.Euler(0f, khuVuc.diemHoiSinh.eulerAngles.y, 0f); }
        bool coMacDinh = TimDatGanNhat(macDinh, out var datMacDinh);
        if (coMacDinh && !GanEnemy(datMacDinh)) { viTri = datMacDinh; huong = huongMacDinh; nen = null; return; }
        if (TimDiemAnToan(false, khuVuc, out viTri, out huong, out nen)) return;
        if (coChoChet) { viTri = choChet; huong = diemChet.huong; nen = nenChet; return; }
        viTri = coMacDinh ? datMacDinh : macDinh; huong = huongMacDinh; nen = null;
    }

    // Duyet tu vi tri an toan moi nhat ve cu hon; vi tri tren buc di chuyen duoc tinh lai theo vi tri hien tai cua buc.
    bool TimDiemAnToan(bool tranhEnemy, Phanh_KhuVucHoiSinh khuVuc, out Vector3 viTri, out Quaternion huong, out Transform nen)
    {
        viTri = default; huong = Quaternion.identity; nen = null;
        for (int i = cacViTriAnToan.Count - 1; i >= 0; i--)
        {
            var d = cacViTriAnToan[i];
            if (khuVuc && Phanh_KhuVucHoiSinh.Tai(ViTriThe(d)) != khuVuc) continue; // vi tri thuoc khu vuc / Map khac
            if (!KiemTraViTri(ViTriThe(d), d.huong, khoangCachAnToanMepSan, out var dat, out var n)) continue;
            if (tranhEnemy && GanEnemy(dat)) continue;
            viTri = dat; huong = d.huong; nen = n;
            return true;
        }
        return false;
    }

    // Tim mat dat an toan gan diem goc nhat (vong tron mo rong dan, toi da 3 m). Dung khi diem xuat phat bi ngap.
    bool TimDatGanNhat(Vector3 goc, out Vector3 dat)
    {
        for (float r = 0f; r <= 3.001f; r += .25f)
        {
            int n = r <= 0f ? 1 : Mathf.CeilToInt(2f * Mathf.PI * r / .25f);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = goc + Quaternion.Euler(0f, i * 360f / n, 0f) * Vector3.forward * r;
                if (TimMatDat(p + Vector3.up * 1.5f, 3f, out var h) &&
                    KiemTraViTri(h.point, huongHoiSinh, khoangCachAnToanMepSan, out dat, out _)) return true;
            }
        }
        dat = goc;
        return false;
    }

    // Enemy con song o gan diem p.
    bool GanEnemy(Vector3 p)
    {
        float r2 = khoangCachTranhEnemy * khoangCachTranhEnemy;
        foreach (var d in Phanh_DichCang.TatCa)
            if (d && d.MauHienTai > 0 && (d.Tam - p).sqrMagnitude < r2) return true;
        return false;
    }

    // Du phong: dang roi (chua cham dat) va da thap hon vi tri an toan gan nhat cua khu vuc qua doCaoRoiToiDa.
    bool DaRoiKhoiBanDo()
    {
        if (isGrounded || rb.isKinematic) return false;
        float moc = cacViTriAnToan.Count > 0 ? ViTriThe(cacViTriAnToan[cacViTriAnToan.Count - 1]).y : choHoiSinh.y;
        return transform.position.y < moc - doCaoRoiToiDa;
    }

    // Ghi vi tri an toan khi Player con song, dang tiep dat on dinh, khong sat mep, khong o tren Enemy/Trigger,
    // khong bi day lui, khong dang bi khoa (chuyen canh, giai do) va khong dung sat Enemy.
    void GhiNhanViTriAnToan()
    {
        if (dangHoiSinh || rb.isKinematic || !isGrounded || hasJumped || ignorePlatformUntilLanding ||
            Mathf.Abs(rb.linearVelocity.y) > .25f || knockbackTimer > 0f || DangKhoaDieuKhien)
        {
            demOnDinh = 0f;
            return;
        }
        demOnDinh += Time.fixedDeltaTime;
        if (demOnDinh < thoiGianXacNhanViTriAnToan || Time.time < lanGhiTiep) return;
        lanGhiTiep = Time.time + .2f;
        Vector3 p = rb.position;
        if (GanEnemy(p)) return;
        if (!KiemTraViTri(p, rb.rotation, khoangCachAnToanMepSan, out var dat, out var nen) || Mathf.Abs(p.y - dat.y) > .06f) return;
        var moi = TaoDiem(dat, rb.rotation, nen);
        int cuoi = cacViTriAnToan.Count - 1;
        if (cuoi >= 0 && cacViTriAnToan[cuoi].nen == nen && (ViTriThe(cacViTriAnToan[cuoi]) - dat).sqrMagnitude < .15f * .15f)
            cacViTriAnToan[cuoi] = moi;
        else
        {
            cacViTriAnToan.Add(moi);
            while (cacViTriAnToan.Count > Mathf.Max(1, soViTriAnToanLuuTru)) cacViTriAnToan.RemoveAt(0);
        }
        viTriAnToanGanNhat = dat;
    }

    DiemAnToan TaoDiem(Vector3 viTri, Quaternion huong, Transform nen)
    {
        return new DiemAnToan
        {
            viTri = viTri,
            huong = Quaternion.Euler(0f, huong.eulerAngles.y, 0f),
            nen = nen,
            cucBo = nen ? nen.InverseTransformPoint(viTri) : Vector3.zero
        };
    }

    // Vi tri tren buc di chuyen duoc tinh lai tu vi tri tuong doi tren buc tai thoi diem hoi sinh.
    Vector3 ViTriThe(DiemAnToan d) => d.nen ? d.nen.TransformPoint(d.cucBo) : d.viTri;

    bool KiemTraViTri(Vector3 p, Quaternion huong, float mep, out Vector3 viTriDat, out Transform nen)
    {
        viTriDat = p; nen = null;
        // Co mat san hop le ngay duoi chan (khong phai bien, Enemy, Trigger, vat the dong).
        // Phap tuyen tam chi bat buoc khi khong kiem tra mep: mat cau cang co canh van vat (n.y ~0.55)
        // nhung vung xung quanh phang thi van la cho dung an toan.
        if (!TimMatDat(p + Vector3.up * .15f, .6f, out var hit) || !LaMatDatHopLe(hit, mep <= 0f)) return false;
        Vector3 dat = hit.point;
        // Khong qua sat mep: cac tia xung quanh deu cham mat san co cung do cao.
        // Cho phep toi da 1/8 tia hut (tia roi vao khe giua hai tam van); sat mep that thi nhieu tia cung hut.
        if (mep > 0f)
        {
            int hut = 0;
            for (int i = 0; i < 8; i++)
            {
                Vector3 lech = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * mep;
                if (!TimMatDat(dat + lech + Vector3.up * .12f, .2f, out var hm) || !LaMatDatHopLe(hm, false) ||
                    Mathf.Abs(hm.point.y - dat.y) > .06f)
                    if (++hut > 1) return false;
            }
        }
        // Khong xuyen tuong, khong nam trong vat can. Bo qua go ghe thap hon DO_GO_GHE (dau dinh, mep van)
        // vi day capsule tron cua Player tu nang len duoc.
        if (KhongGianBiChan(dat + Vector3.up * DO_GO_GHE, huong)) return false;
        viTriDat = dat + Vector3.up * .005f;
        nen = LayNenDiDong(hit.collider);
        return true;
    }

    bool TimMatDat(Vector3 tu, float xa, out RaycastHit matDat)
    {
        int n = Physics.RaycastNonAlloc(tu, Vector3.down, ketQuaTia, xa, groundLayer, QueryTriggerInteraction.Ignore);
        matDat = default; float min = float.PositiveInfinity;
        for (int i = 0; i < n; i++)
        {
            var h = ketQuaTia[i];
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.distance < min) { min = h.distance; matDat = h; }
        }
        return min < float.PositiveInfinity;
    }

    const float DO_GO_GHE = .04f;

    bool LaMatDatHopLe(RaycastHit h, bool kiemPhapTuyen = true)
    {
        if (kiemPhapTuyen && h.normal.y < .6f) return false;
        if (h.normal.y < .2f) return false; // mat dung (vach, tuong) khong bao gio la mat san
        // Khong phai mat nuoc / dung nham cua khu vuc tai diem nay (moi vung chi tinh trong pham vi ngang cua no).
        if (Phanh_VungRoiXuongBien.LaDiemNguyHiem(h.point)) return false;
        if (h.collider.GetComponentInParent<Phanh_DichCang>()) return false;
        var vat = h.collider.attachedRigidbody;
        if (vat && !vat.isKinematic) return false;
        return true;
    }

    bool KhongGianBiChan(Vector3 day, Quaternion huong)
    {
        var cap = playerCollider as CapsuleCollider;
        Vector3 s = transform.lossyScale;
        float r, cao; Vector3 tamCucBo;
        if (cap)
        {
            r = cap.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
            cao = Mathf.Max(cap.height * Mathf.Abs(s.y), 2f * r);
            tamCucBo = Vector3.Scale(cap.center, s);
        }
        else
        {
            var e = playerCollider.bounds.extents;
            r = Mathf.Min(e.x, e.z); cao = e.y * 2f; tamCucBo = Vector3.up * e.y;
        }
        Vector3 tam = day + huong * tamCucBo;
        float doan = Mathf.Max(0f, cao * .5f - r);
        int n = Physics.OverlapCapsuleNonAlloc(tam + Vector3.up * doan, tam - Vector3.up * doan, r * .9f,
            vaChamKiemTra, groundLayer, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = vaChamKiemTra[i];
            if (c == playerCollider || c.transform.IsChildOf(transform)) continue;
            if (c.GetComponentInParent<Phanh_DichCang>()) continue; // Enemy di chuyen duoc, khong phai vat can co dinh
            return true;
        }
        return false;
    }

    Transform LayNenDiDong(Collider c)
    {
        if (!c) return null;
        var vat = c.attachedRigidbody;
        if (vat && vat.isKinematic && (vat.GetComponent<Phanh_BucGo>() || vat.GetComponent<Phanh_SanNangCang>() ||
            vat.CompareTag("MovingWood")))
            return vat.transform;
        if (c.CompareTag("MovingWood")) return c.transform;
        return null;
    }

    Transform NenDiDongDuoiChan()
    {
        return playerCollider && TimMatDat(playerCollider.bounds.center, playerCollider.bounds.extents.y + .1f, out var h)
            ? LayNenDiDong(h.collider) : null;
    }

    // =========================
    // HIEN THI PHAM VI
    // =========================

    void OnDrawGizmosSelected()
    {
        if(hanhTrinh && TryGetComponent<CapsuleCollider>(out var than)){
            Gizmos.color=Color.red;Vector3 tam=than.bounds.center;
            Gizmos.DrawRay(tam, Quaternion.AngleAxis(-44,Vector3.up)*transform.forward*tamDanhPhanh);
            Gizmos.DrawRay(tam, Quaternion.AngleAxis(44,Vector3.up)*transform.forward*tamDanhPhanh);
        }
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            machineDetectDistance
        );
    }
}
