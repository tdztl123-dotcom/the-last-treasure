using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [Claude] Man hinh chien thang cua Map Phanh (Figma: "Chiến thắng · Hoàn thiện", node 201:1082).
// Script CHI DOC trang thai thang cua gameplay roi hien bang; nhac thang do Phanh_AmThanhGame phat nhu cu.
// Man hinh thua KHONG nam o day: het mau van la hoat anh chet -> man den -> hoi sinh tai vi tri an toan (Phanh_nhanvat).
[DisallowMultipleComponent]
public sealed class Phanh_ManHinhChienThang : MonoBehaviour
{
    [Header("Tham chieu Scene")]
    public Phanh_nhanvat nguoiChoi;
    [Tooltip("Thang khi da nhat manh ban do trong ruong (HoanThanh)")]
    public Phanh_HanhTrinhCang hanhTrinh;

    [Header("Thanh phan giao dien")]
    [Tooltip("Goc cua moi hinh anh trong man hinh. De tat trong Scene, script tu bat khi thang")]
    public GameObject bang;
    public CanvasGroup nhom;
    [Tooltip("Cot noi dung o giua, phong nhe luc hien ra")]
    public RectTransform noiDung;
    public Button nutChoiLai;
    public Button nutTiepTuc;

    [Header("Thoi gian")]
    [Tooltip("Cho bao nhieu giay sau khi thang moi hien bang")]
    [Min(0f)] public float choTruocKhiHien = 1.5f;
    [Min(.01f)] public float giayHienDan = .45f;
    [Tooltip("Tu dong bam TIEP TUC sau bao nhieu giay (dong chu tren bang ghi 5 giay). 0 = khong tu dong")]
    [Min(0f)] public float giayTuTiepTuc = 5f;
    [Min(0f)] public float giayManDen = .6f;

    [Header("Sau khi bam TIEP TUC")]
    [Tooltip("Ten Scene mo tiep (phai co trong Build Settings). De trong = dong bang va choi tiep tren map nay")]
    public string tenSceneTiepTheo = "";
    [Tooltip("Game lon co the gan ham rieng vao day (mo khoa man, mo ban do...)")]
    public UnityEvent khiTiepTuc = new UnityEvent();

    public bool DangHien { get; private set; }
    // So lan doi nut / bam nut: Phanh_AmThanhGame doc de phat tieng.
    public int SoLanChon { get; private set; }
    public int SoLanBam { get; private set; }

    bool daHien, dangXuLy;
    float thangLuc = -1f, hienLuc;
    GameObject dangChon;

    bool DaThang => hanhTrinh && hanhTrinh.HoanThanh;

    void Awake()
    {
        bang.SetActive(false);
        nhom.alpha = 0f; nhom.interactable = false;
        nutChoiLai.onClick.AddListener(ChoiLai);
        nutTiepTuc.onClick.AddListener(TiepTuc);
        ReChuotThiChon(nutChoiLai); ReChuotThiChon(nutTiepTuc);
    }

    // Re chuot vao nut nao thi chon nut do, de khong co hai nut cung hien vong sang (mot cua chuot, mot cua ban phim).
    void ReChuotThiChon(Button nut)
    {
        var muc = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        muc.callback.AddListener(_ => { if (DangHien && nhom.interactable && EventSystem.current) EventSystem.current.SetSelectedGameObject(nut.gameObject); });
        nut.gameObject.AddComponent<EventTrigger>().triggers.Add(muc);
    }

    void Update()
    {
        if (!daHien)
        {
            if (!DaThang) return;
            if (thangLuc < 0f) thangLuc = Time.unscaledTime;
            // Cho Player dung yen tren dat, khong hien giua luc dang nhay, chet, hoi sinh hoac chuyen canh.
            if (Time.unscaledTime < thangLuc + choTruocKhiHien || nguoiChoi.DangKhoaDieuKhien || !nguoiChoi.DangChamDat) return;
            daHien = true; StartCoroutine(Hien()); return;
        }
        if (!DangHien || dangXuLy || !nhom.interactable) return;
        var su = EventSystem.current;
        if (su)
        {
            // Bam chuot ra ngoai nut lam mat lua chon: chon lai de ban phim / tay cam van dung duoc.
            if (!su.currentSelectedGameObject) su.SetSelectedGameObject(dangChon);
            else if (su.currentSelectedGameObject != dangChon) { dangChon = su.currentSelectedGameObject; SoLanChon++; }
        }
        if (giayTuTiepTuc > 0f && Time.unscaledTime >= hienLuc + giayTuTiepTuc) TiepTuc();
    }

    IEnumerator Hien()
    {
        DangHien = true;
        nguoiChoi.KhoaXemChienThang(true);
        bang.SetActive(true); hienLuc = Time.unscaledTime;
        for (float t = 0f; t < giayHienDan; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / giayHienDan);
            nhom.alpha = k; noiDung.localScale = Vector3.one * Mathf.Lerp(.92f, 1f, k);
            yield return null;
        }
        nhom.alpha = 1f; noiDung.localScale = Vector3.one;
        dangChon = nutTiepTuc.gameObject;
        nhom.interactable = true; // chi nhan phim sau khi hien xong, tranh bam nham luc dang choi
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(dangChon);
    }

    public void ChoiLai()
    {
        if (!DangHien || dangXuLy) return;
        SoLanBam++; StartCoroutine(ChuyenScene(null));
    }

    public void TiepTuc()
    {
        if (!DangHien || dangXuLy) return;
        SoLanBam++; khiTiepTuc.Invoke();
        if (string.IsNullOrEmpty(tenSceneTiepTheo)) { StartCoroutine(Dong()); return; }
        if (!Application.CanStreamedLevelBeLoaded(tenSceneTiepTheo))
        {
            Debug.LogWarning("Khong mo duoc Scene '" + tenSceneTiepTheo + "': chua co trong Build Settings. Dong bang va choi tiep.", this);
            StartCoroutine(Dong()); return;
        }
        StartCoroutine(ChuyenScene(tenSceneTiepTheo));
    }

    // Dong bang, tra dieu khien cho Player ngay tren map.
    IEnumerator Dong()
    {
        dangXuLy = true; nhom.interactable = false;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        for (float t = 0f; t < giayHienDan; t += Time.unscaledDeltaTime) { nhom.alpha = 1f - t / giayHienDan; yield return null; }
        nhom.alpha = 0f; bang.SetActive(false);
        nguoiChoi.KhoaXemChienThang(false);
        DangHien = false; dangXuLy = false;
    }

    // ten = null: choi lai chinh Scene nay.
    IEnumerator ChuyenScene(string ten)
    {
        dangXuLy = true; nhom.interactable = false;
        if (Phanh_ManDenChuyenCanh.HienTai) yield return Phanh_ManDenChuyenCanh.HienTai.ChuyenManDen(1f, giayManDen);
        if (ten != null) { SceneManager.LoadScene(ten); yield break; }
        Scene nay = gameObject.scene;
        if (nay.buildIndex >= 0) { SceneManager.LoadScene(nay.buildIndex); yield break; }
#if UNITY_EDITOR
        // Scene chua them vao Build Settings: trong Editor van choi lai duoc de thu.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(nay.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
    }
}
