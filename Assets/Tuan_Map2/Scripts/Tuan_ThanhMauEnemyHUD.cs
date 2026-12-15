using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Thanh mau lo lung tren dau Enemy (giao dien theo Figma "Enemy Health Bar" 45:368):
// bang ten tim + ranh 5 doan, moi doan = 20% mau. Chi DOC Tuan_DichCang.MauHienTai / mauToiDa (khong co he thong mau moi).
// Mot mau thanh (an trong Scene) duoc nhan ban cho Enemy dang o gan Player va dang nhin thay; dung lai thanh khi Enemy ra xa / chet.
// Enemy khong co mau trong code (vd ENEMYTUAN / Tuan_EnemyTuan.cs) thi khong co thanh mau.
public sealed class Tuan_ThanhMauEnemyHUD : MonoBehaviour
{
    [Header("Doi tuong")]
    public Tuan_nhanvat nguoiChoi;
    [Tooltip("Mau thanh mau (an trong Scene). Can co con: Tuan_Ten/Tuan_Chu (TMP) va Tuan_Ranh/Tuan_Doan*/Tuan_Day (Image Filled).")]
    public RectTransform mauThanh;
    [Tooltip("Khung nhiem vu: an thanh mau khi Player chet / hoi sinh / giai cau do hoa")]
    public Tuan_NhiemVuHUD nhiemVu;

    [Header("Hien thi")]
    [Tooltip("Chi hien thanh mau cua Enemy trong khoang cach nay quanh Player (met)")]
    [Min(0.1f)] public float khoangCachHien = 3.5f;
    [Tooltip("Do cao diem neo phia tren dinh than Enemy (met)")]
    public float doCaoTrenDau = .01f;
    [Tooltip("Lech tren man hinh so voi diem neo (don vi Canvas)")]
    public Vector2 lechManHinh = new Vector2(0f, 8f);
    [Tooltip("An thanh mau khi Enemy bi tuong / vat can che (kiem tra tia tu camera)")]
    public bool anKhiBiChe = true;
    [Tooltip("Ten khi Enemy chua dat Tuan_DichCang.tenHienThi")]
    public string tenMacDinh = "Kẻ địch";
    [Tooltip("Toc do thanh mau tut xuong khi Enemy mat mau (ty le / giay)")]
    [Min(0.1f)] public float tocDoTruot = 2.5f;

    sealed class Thanh
    {
        public Tuan_DichCang dich;
        public int ma; // InstanceID cua Enemy (van dung duoc sau khi Enemy bi Destroy)
        public RectTransform goc;
        public TMP_Text ten;
        public Image[] day;
        public float hienThi;
        public bool biChe;
        public float kiemTraLuc;
    }

    readonly Dictionary<int, Thanh> dangDung = new Dictionary<int, Thanh>();
    readonly Stack<Thanh> kho = new Stack<Thanh>();
    readonly List<Thanh> canTra = new List<Thanh>();
    readonly RaycastHit[] ketQuaTia = new RaycastHit[16];
    RectTransform cha;

    void Awake()
    {
        if (!mauThanh) return;
        mauThanh.gameObject.SetActive(false);
        cha = (RectTransform)mauThanh.parent;
    }

    void LateUpdate()
    {
        if (!mauThanh || !cha) return;
        var cam = Camera.main;
        bool anTatCa = !nguoiChoi || !cam || (nhiemVu && nhiemVu.AnHUD) || Tuan_ManDenChuyenCanh.DangKhoaNguoiChoi;

        foreach (var d in Tuan_DichCang.TatCa)
        {
            if (!d) continue;
            dangDung.TryGetValue(d.GetInstanceID(), out var t);
            Vector3 dau = Vector3.zero, man = Vector3.zero;
            bool hien = !anTatCa && NenHien(d, cam, out dau, out man);
            if (!hien) { if (t != null) Tra(t); continue; }
            if (t == null) t = Lay(d);
            CapNhat(t, cam, dau, man);
        }

        // Enemy da bi Destroy / tat (khong con trong Tuan_DichCang.TatCa): tra thanh ve kho
        canTra.Clear();
        foreach (var t in dangDung.Values) if (!t.dich || !Tuan_DichCang.TatCa.Contains(t.dich)) canTra.Add(t);
        foreach (var t in canTra) Tra(t);
    }

    bool NenHien(Tuan_DichCang d, Camera cam, out Vector3 dau, out Vector3 man)
    {
        dau = man = Vector3.zero;
        if (!d || !d.isActiveAndEnabled || d.MauHienTai <= 0f || d.mauToiDa <= 0f || !d.than || !d.than.enabled) return false;
        if (!d.hoatAnh) return false; // Enemy khong co hinh (thieu model) thi khong ve thanh mau lo lung giua khong trung
        if (Vector3.Distance(nguoiChoi.transform.position, d.Tam) > khoangCachHien) return false;
        var b = d.than.bounds;
        dau = new Vector3(b.center.x, b.max.y + doCaoTrenDau, b.center.z);
        man = cam.WorldToScreenPoint(dau);
        return man.z > 0f && man.x > -80f && man.x < Screen.width + 80f && man.y > -40f && man.y < Screen.height + 80f;
    }

    void CapNhat(Thanh t, Camera cam, Vector3 dau, Vector3 man)
    {
        // Kiem tra vat can theo chu ky ngan (khong ban tia moi frame)
        if (Time.unscaledTime >= t.kiemTraLuc)
        {
            t.kiemTraLuc = Time.unscaledTime + .15f;
            // Bi che = khong thay ca giua than lan dinh dau Enemy (mai che ngay tren dau khong lam mat thanh mau)
            var b = t.dich.than.bounds; var tu = cam.transform.position;
            t.biChe = anKhiBiChe && BiChe(tu, b.center, t.dich) && BiChe(tu, new Vector3(b.center.x, b.max.y - .01f, b.center.z), t.dich);
        }
        if (t.goc.gameObject.activeSelf == t.biChe) t.goc.gameObject.SetActive(!t.biChe);
        if (t.biChe) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(cha, man, null, out var local))
            t.goc.anchoredPosition = local + lechManHinh;

        float tiLe = Mathf.Clamp01(t.dich.MauHienTai / t.dich.mauToiDa);
        t.hienThi = tiLe >= t.hienThi ? tiLe : Mathf.MoveTowards(t.hienThi, tiLe, tocDoTruot * Time.unscaledDeltaTime);
        int n = t.day.Length;
        for (int i = 0; i < n; i++)
        {
            float f = Mathf.Clamp01(t.hienThi * n - i);
            if (!Mathf.Approximately(t.day[i].fillAmount, f)) t.day[i].fillAmount = f;
        }
    }

    bool BiChe(Vector3 tu, Vector3 den, Tuan_DichCang d)
    {
        Vector3 huong = den - tu; float dai = huong.magnitude;
        if (dai < .01f) return false;
        int n = Physics.RaycastNonAlloc(tu, huong / dai, ketQuaTia, dai - .02f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = ketQuaTia[i].collider;
            if (!c) continue;
            if (c.GetComponentInParent<Tuan_DichCang>() == d || c.GetComponentInParent<Tuan_nhanvat>()) continue;
            return true;
        }
        return false;
    }

    Thanh Lay(Tuan_DichCang d)
    {
        var t = kho.Count > 0 ? kho.Pop() : TaoMoi();
        t.dich = d; t.ma = d.GetInstanceID();
        t.ten.text = string.IsNullOrEmpty(d.tenHienThi) ? tenMacDinh : d.tenHienThi;
        t.hienThi = Mathf.Clamp01(d.MauHienTai / d.mauToiDa);
        t.biChe = false; t.kiemTraLuc = 0f;
        t.goc.gameObject.SetActive(true);
        dangDung[t.ma] = t;
        return t;
    }

    void Tra(Thanh t)
    {
        if (t.goc) t.goc.gameObject.SetActive(false);
        dangDung.Remove(t.ma);
        t.dich = null;
        kho.Push(t);
    }

    Thanh TaoMoi()
    {
        var goc = Instantiate(mauThanh, cha);
        goc.name = "Tuan_ThanhMauEnemy";
        var ranh = goc.Find("Tuan_Ranh");
        var day = new List<Image>();
        for (int i = 0; i < ranh.childCount; i++)
        {
            var d = ranh.GetChild(i).Find("Tuan_Day");
            if (d) day.Add(d.GetComponent<Image>());
        }
        return new Thanh { goc = goc, ten = goc.Find("Tuan_Ten/Tuan_Chu").GetComponent<TMP_Text>(), day = day.ToArray() };
    }
}
