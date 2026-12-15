using System;
using System.Collections.Generic;
using UnityEngine;

// [Claude] Am thanh cho Map Tuan.
// Script nay CHI DOC trang thai cua gameplay (Player, Enemy, ruong, cau do hoa, nhay cao, ban co...) roi phat tieng tuong ung.
// Khong script gameplay nao goi toi no: xoa GameObject AmThanh thi game van chay nhu cu, chi mat tieng.
// Tham chieu Scene duoc tim MOT LAN luc Start. Muon doi tieng: sua prefab Tuan_AmThanh trong cung thu muc. Nguon va giay phep: Tuan_NGUON_AM_THANH.md.
[DisallowMultipleComponent]
public sealed class Tuan_AmThanhGame : MonoBehaviour
{
    [Serializable]
    public class Tieng
    {
        [Tooltip("Moi lan phat chon ngau nhien mot clip, khong lap lai clip vua phat")]
        public AudioClip[] clip;
        [Tooltip("Am luong cua rieng tieng nay")]
        [Range(0f, 1f)] public float amLuong = .7f;
        [Tooltip("Cao do (1 = giu nguyen, thap hon = tram hon)")]
        [Range(.4f, 1.8f)] public float caoDo = 1f;
        [Tooltip("Do lech cao do ngau nhien moi lan phat, de tieng lap lai khong bi nham")]
        [Range(0f, .3f)] public float lechCaoDo = .05f;
        [NonSerialized] public int truoc = -1;
    }

    [Serializable]
    public class TiengLe
    {
        public Tieng tieng = new Tieng();
        [Tooltip("Khoang cach (giay) ngan nhat va dai nhat giua hai lan phat")]
        public Vector2 cachNhau = new Vector2(5f, 10f);
        [NonSerialized] public float lanToi;
    }

    [Serializable]
    public class KhuVuc
    {
        [Tooltip("Phai trung voi 'Ten Khu Vuc' cua Tuan_KhuVucHoiSinh trong Scene")]
        public string tenKhuVuc;
        public AudioClip nhac;
        [Range(0f, 1f)] public float amLuongNhac = .4f;
        [Tooltip("Tieng moi truong phat lap lien tuc (song bien, gio trong hang...)")]
        public AudioClip moiTruong;
        [Range(0f, 1f)] public float amLuongMoiTruong = .3f;
        [Tooltip("Tieng thinh thoang moi co: song vo, hai au, go cot ket, giot nuoc...")]
        public TiengLe[] tiengLe;
        public Tieng buocChan;
    }

    [Serializable]
    public class LoaiDich
    {
        [Tooltip("Ap dung cho Enemy co ten GameObject chua chuoi nay. De trong = moi Enemy con lai (dat cuoi danh sach)")]
        public string tenChua;
        public Tieng danh;
        public Tieng dau;
        public Tieng chet;
    }

    [Header("Am luong tong")]
    [Range(0f, 1f)] public float amLuongChung = 1f;
    [Range(0f, 1f)] public float amLuongNhac = 1f;
    [Range(0f, 1f)] public float amLuongMoiTruong = 1f;
    [Range(0f, 1f)] public float amLuongHieuUng = 1f;

    [Header("Nhac nen va moi truong theo khu vuc")]
    public KhuVuc[] khuVuc;
    [Tooltip("Thoi gian (giay) chuyen dan giua hai ban nhac khi doi khu vuc")]
    [Min(.05f)] public float thoiGianChuyenNhac = 2f;

    [Header("Chien thang / that bai")]
    [Tooltip("Phat khi thang ban co cuoi cung")]
    public AudioClip nhacThang;
    [Range(0f, 1f)] public float amLuongNhacThang = .6f;
    public AudioClip nhacThua;
    [Range(0f, 1f)] public float amLuongNhacThua = .8f;
    [Tooltip("Sau khi hoi sinh, nhac that bai nho dan trong khoang nay (giay)")]
    [Min(.05f)] public float thoiGianTatNhacThua = 1.2f;

    [Header("Nguoi choi")]
    public Tieng nhay;
    public Tieng tiepDat;
    public Tieng chem;
    [Tooltip("Tieng vu khi bat dau truoc luc trung don bao nhieu giay")]
    [Min(0f)] public float chemTruocLucTrung = .12f;
    [Tooltip("Tieng va dap khi Player bi danh trung")]
    public Tieng biDanhTrung;
    [Tooltip("Tieng keu dau cua Player khi bi danh trung")]
    public Tieng keuDau;
    public Tieng chet;
    public Tieng roiNuoc;
    public Tieng roiDungNham;
    public Tieng hoiSinh;
    [Tooltip("Pha cua clip 'run' luc chan trai cham dat (chan phai cach nua vong)")]
    [Range(0f, .5f)] public float phaChamDat = .2f;
    [Tooltip("Van toc di len toi thieu ngay khi roi mat dat de tinh la NHAY (khong phai buoc hut mep)")]
    [Min(0f)] public float vanTocNhayToiThieu = 1f;

    [Header("Enemy")]
    public LoaiDich[] loaiDich;
    [Tooltip("Vu khi cua Player trung Enemy")]
    public Tieng trungDich;
    public Tieng dichNgaDat;
    [Tooltip("Thoi diem than cham dat trong clip chet (0..1)")]
    [Range(0f, 1f)] public float lucNgaDat = .7f;
    [Tooltip("Thoi diem phat tieng vung cua Imp trong mot vong clip danh (0..1); tay phai vung nhanh nhat o khoang .37")]
    [Range(0f, 1f)] public float lucVungImp = .33f;

    [Header("Ruong")]
    public Tieng ruongMo;
    [Tooltip("Nhan 6 bong hoa trong ruong")]
    public Tieng nhanHoa;

    [Header("Tuong ban co truot")]
    public Tieng daBatDau;
    public AudioClip daTruot;
    [Range(0f, 1f)] public float amLuongDaTruot = .5f;
    public Tieng daDung;

    [Header("Cau do hoa va suc manh nhay cao")]
    public Tieng vaoGiaiDo;
    public Tieng hoaDung;
    public Tieng hoaSai;
    public Tieng danhDauLau;
    [Tooltip("Hoan thanh cau do sau bong hoa")]
    public Tieng giaiXong;
    public Tieng nhanSucManh;
    public Tieng batSucManh;
    public Tieng tatSucManh;

    [Header("Dung nham")]
    public AudioClip dungNham;
    [Range(0f, 1f)] public float amLuongDungNham = .5f;
    [Range(.4f, 1.5f)] public float caoDoDungNham = .65f;
    [Tooltip("Cach mat dung nham xa hon khoang nay (m) thi khong nghe thay")]
    [Min(.1f)] public float xaNhatDungNham = 4f;
    [Tooltip("Tuan_VungNguyHiemDungNham co ten chua chuoi nay la dung nham, con lai la nuoc")]
    public string tenVungDungNham = "DungNham";

    [Header("Man hinh chien thang")]
    [Tooltip("Doi lua chon giua hai nut")]
    public Tieng chonNut;
    public Tieng bamNut;

    [Header("Tieng 3D")]
    [Tooltip("Trong khoang nay (m, tinh tu Camera) tieng 3D to nhat")]
    [Min(.01f)] public float nguyenAmTrong = 1.2f;
    [Tooltip("Xa hon khoang nay thi khong nghe thay")]
    [Min(.1f)] public float khongNgheQua = 8f;
    [Tooltip("So tieng phat cung luc toi da")]
    [Range(4, 32)] public int soTiengCungLuc = 16;

#if UNITY_EDITOR
    // Chi dung de kiem thu trong Editor: bao moi tieng vua phat (ten muc, ten clip).
    public static Action<string, string> KhiPhat;
#endif

    // ---------- Tham chieu Scene (tim mot lan luc Start) ----------
    Tuan_nhanvat nguoiChoi;
    Rigidbody than;
    Tuan_ManHinhChienThang manThang;
    int lanChonTruoc, lanBamTruoc;
    Tuan_BanSauHoa banHoa;
    Tuan_RuongNhayCaoTuan ruongNhayCao;
    Tuan_BanCoTruotTuan banCo;
    Tuan_EnemyTuan[] imp = new Tuan_EnemyTuan[0];
    readonly List<Collider> vungDungNham = new List<Collider>();

    // ---------- Nguon phat ----------
    sealed class Kenh // hai AudioSource thay nhau de chuyen dan
    {
        public readonly AudioSource[] nguon = new AudioSource[2];
        public readonly float[] muc = new float[2];
        public int chinh;
        public float amLuong;
        public void Doi(AudioClip clip, float am)
        {
            amLuong = am;
            if (nguon[chinh].clip == clip) return;
            chinh = 1 - chinh;
            if (nguon[chinh].clip == clip && nguon[chinh].isPlaying) return; // dang nho dan: quay lai ban cu
            nguon[chinh].clip = clip; muc[chinh] = 0f;
            if (clip) nguon[chinh].Play(); else nguon[chinh].Stop();
        }
        public void CapNhat(float buoc, float heSo)
        {
            for (int i = 0; i < 2; i++)
            {
                muc[i] = Mathf.MoveTowards(muc[i], i == chinh ? amLuong : 0f, buoc * Mathf.Max(.05f, amLuong));
                nguon[i].volume = muc[i] * heSo;
                if (i != chinh && muc[i] <= 0f && nguon[i].isPlaying) { nguon[i].Stop(); nguon[i].clip = null; }
            }
        }
    }
    Kenh kenhNhac, kenhNen;
    AudioSource nguonKetQua, nguonDa, nguonDungNham;
    AudioSource[] kho;
    int khoTiep;
    float epNhac = 1f;
    bool dangThua;
    KhuVuc khuHienTai;
    float lanXetKhu;

    // ---------- Trang thai frame truoc ----------
    bool datTruoc = true, chetTruoc, hoiTruoc, daChem;
    float mauTruoc, trenKhong, roiNhanhNhat, phaDanhTruoc;
    int buocTruoc;
    static readonly int stateChay = Animator.StringToHash("run"), stateDanh = Animator.StringToHash("Attack"), thamSoToc = Animator.StringToHash("Speed");

    sealed class NhoDich { public float mau; public bool daDanh, daNga; public LoaiDich loai; public float phaTruoc; }
    readonly Dictionary<Tuan_DichCang, NhoDich> nhoDich = new Dictionary<Tuan_DichCang, NhoDich>();
    static readonly int dichDanh = Animator.StringToHash("Danh"), dichChet = Animator.StringToHash("Chet");
    int[] vongImp = new int[0];

    bool ruongHoaTruoc, dangChoiTruoc, hoaXongTruoc, nhanNhayTruoc, dangNhayCaoTruoc, truotTruoc, thangCoTruoc;
    int hoaDungTruoc, hoaSaiTruoc, dauLauTruoc;

    // =========================
    // KHOI TAO
    // =========================

    static Tuan_AmThanhGame dangChay;

    void OnDestroy() { if (dangChay == this) dangChay = null; }

    void Awake()
    {
        // Ghep hai man vao mot Scene co the con hai AmThanh: chi mot cai duoc phat, neu khong nhac se chong len nhau.
        if (dangChay && dangChay != this)
        {
            Debug.LogWarning("Scene co hai AmThanh: '" + name + "' duoc tat, chi '" + dangChay.name + "' phat tieng. Hay xoa bot mot cai.", this);
            enabled = false; return;
        }
        dangChay = this;
        kenhNhac = new Kenh(); kenhNen = new Kenh();
        for (int i = 0; i < 2; i++) { kenhNhac.nguon[i] = TaoNguon("Nhac " + i, true); kenhNen.nguon[i] = TaoNguon("MoiTruong " + i, true); }
        nguonKetQua = TaoNguon("NhacThangThua", false);
        nguonDa = TaoNguon("DaTruot", true);
        nguonDungNham = TaoNguon("DungNham", true);
        kho = new AudioSource[soTiengCungLuc];
        for (int i = 0; i < kho.Length; i++) kho[i] = TaoNguon("Tieng " + i, false);
    }

    AudioSource TaoNguon(string ten, bool lap)
    {
        var g = new GameObject(ten); g.transform.SetParent(transform, false);
        var a = g.AddComponent<AudioSource>();
        a.playOnAwake = false; a.loop = lap; a.dopplerLevel = 0f; a.spatialBlend = 0f; a.volume = 0f;
        a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = nguyenAmTrong; a.maxDistance = khongNgheQua;
        a.priority = lap ? 32 : 128;
        return a;
    }

    static void Dat3D(AudioSource a, bool ba) { a.spatialBlend = ba ? 1f : 0f; }

    static T Tim<T>() where T : UnityEngine.Object { return FindFirstObjectByType<T>(FindObjectsInactive.Include); }

    void Start()
    {
        nguoiChoi = Tim<Tuan_nhanvat>();
        than = nguoiChoi ? nguoiChoi.GetComponent<Rigidbody>() : null;
        manThang = Tim<Tuan_ManHinhChienThang>();
        banHoa = Tim<Tuan_BanSauHoa>(); ruongNhayCao = Tim<Tuan_RuongNhayCaoTuan>(); banCo = Tim<Tuan_BanCoTruotTuan>();
        imp = FindObjectsByType<Tuan_EnemyTuan>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var v in FindObjectsByType<Tuan_VungNguyHiemDungNham>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (v.name.Contains(tenVungDungNham)) vungDungNham.AddRange(v.GetComponents<Collider>());

        if (nguoiChoi) mauTruoc = nguoiChoi.currentHealth;
        vongImp = new int[imp.Length];
        if (ruongNhayCao) dangNhayCaoTruoc = ruongNhayCao.DangNhayCao;
        DatVongLap(nguonDa, daTruot, 1f); DatVongLap(nguonDungNham, dungNham, caoDoDungNham);
    }

    static void DatVongLap(AudioSource a, AudioClip c, float caoDo) { a.clip = c; a.pitch = caoDo; }

    // =========================
    // PHAT TIENG
    // =========================

    void Phat(Tieng t, string muc, Vector3? tai = null, float heSo = 1f)
    {
        if (t == null || t.clip == null || t.clip.Length == 0) return;
        int i = t.clip.Length == 1 ? 0 : UnityEngine.Random.Range(0, t.clip.Length);
        if (t.clip.Length > 1 && i == t.truoc) i = (i + 1) % t.clip.Length;
        t.truoc = i;
        var c = t.clip[i]; if (!c) return;
        var a = LayNguon();
        Dat3D(a, tai.HasValue); if (tai.HasValue) a.transform.position = tai.Value;
        a.clip = c; a.pitch = t.caoDo + UnityEngine.Random.Range(-t.lechCaoDo, t.lechCaoDo);
        a.volume = t.amLuong * heSo * amLuongHieuUng * amLuongChung;
        a.Play();
#if UNITY_EDITOR
        KhiPhat?.Invoke(muc, c.name);
#endif
    }

    AudioSource LayNguon()
    {
        for (int k = 0; k < kho.Length; k++)
        {
            khoTiep = (khoTiep + 1) % kho.Length;
            if (!kho[khoTiep].isPlaying) return kho[khoTiep];
        }
        khoTiep = (khoTiep + 1) % kho.Length; // het cho: thay tieng cu nhat
        return kho[khoTiep];
    }

    void PhatKetQua(AudioClip c, bool thua)
    {
        if (!c) return;
        dangThua = thua; nguonKetQua.clip = c; nguonKetQua.time = 0f; nguonKetQua.pitch = 1f;
        nguonKetQua.volume = (thua ? amLuongNhacThua : amLuongNhacThang) * amLuongNhac * amLuongChung;
        nguonKetQua.Play();
#if UNITY_EDITOR
        KhiPhat?.Invoke(thua ? "nhacThua" : "nhacThang", c.name);
#endif
    }

    void VongLap(AudioSource a, bool chay, float am, float giayVao = .15f)
    {
        if (!a.clip) return;
        float dich = chay ? am * amLuongHieuUng * amLuongChung : 0f;
        a.volume = Mathf.MoveTowards(a.volume, dich, Time.unscaledDeltaTime / giayVao);
        if (chay && !a.isPlaying) a.Play(); else if (!chay && a.volume <= 0f && a.isPlaying) a.Stop();
    }

    // =========================
    // MOI FRAME
    // =========================

    // LateUpdate: sau khi gameplay da cap nhat xong trang thai cua frame.
    void LateUpdate()
    {
        if (!nguoiChoi) return;
        NguoiChoi();
        KeDich();
        if (banHoa) CauDoHoa();
        if (ruongNhayCao) SucManhNhayCao();
        if (banCo) BanCo();
        VongLap(nguonDa, truotTruoc, amLuongDaTruot);
        if (manThang)
        {
            if (manThang.SoLanBam != lanBamTruoc) Phat(bamNut, "bamNut"); else if (manThang.SoLanChon != lanChonTruoc) Phat(chonNut, "chonNut");
            lanBamTruoc = manThang.SoLanBam; lanChonTruoc = manThang.SoLanChon;
        }
        Nen();
    }

    void NguoiChoi()
    {
        var p = nguoiChoi; bool chetNay = p.IsDead, hoiNay = p.DangHoiSinh; Vector3 vt = p.transform.position;

        // Trung don / chet
        if (p.currentHealth < mauTruoc - .01f)
        {
            Phat(biDanhTrung, "biDanhTrung");
            if (!chetNay) Phat(keuDau, "keuDau");
        }
        mauTruoc = p.currentHealth;
        if (chetNay && !chetTruoc) { Phat(chet, "chet"); PhatKetQua(nhacThua, true); }

        // Roi xuong nuoc / dung nham (hoi sinh ma khong chet), sau do hoi sinh xong
        if (hoiNay && !hoiTruoc && !chetNay)
        {
            if (TrenDungNham(vt)) Phat(roiDungNham, "roiDungNham");
            else if (Tuan_VungRoiXuongBien.MucNguyHiemTai(vt) > float.NegativeInfinity) Phat(roiNuoc, "roiNuoc");
        }
        if (!hoiNay && hoiTruoc) Phat(hoiSinh, "hoiSinh");
        chetTruoc = chetNay; hoiTruoc = hoiNay;

        // Nhay / tiep dat
        bool dat = p.DangChamDat;
        float vy = than && !than.isKinematic ? than.linearVelocity.y : 0f;
        if (hoiNay) { trenKhong = 0f; roiNhanhNhat = 0f; }
        else if (!dat)
        {
            if (datTruoc && vy > vanTocNhayToiThieu) Phat(nhay, "nhay");
            trenKhong += Time.deltaTime; roiNhanhNhat = Mathf.Min(roiNhanhNhat, vy);
        }
        else
        {
            if (!datTruoc && trenKhong > .12f) Phat(tiepDat, "tiepDat", null, Mathf.Lerp(.45f, 1f, Mathf.InverseLerp(.8f, 5f, -roiNhanhNhat)));
            trenKhong = 0f; roiNhanhNhat = 0f;
        }
        datTruoc = dat;

        var an = p.animator; if (!an || !an.isActiveAndEnabled) return;
        var st = an.GetCurrentAnimatorStateInfo(0);

        // Buoc chan: theo pha clip chay, nen khop luc ban chan cham dat
        if (st.shortNameHash == stateChay)
        {
            int buoc = Mathf.FloorToInt((st.normalizedTime - phaChamDat) * 2f);
            if (buocTruoc == int.MinValue) buocTruoc = buoc; // vua bat dau chay: cho toi lan cham dat dau tien
            if (buoc != buocTruoc && dat && !hoiNay && an.GetFloat(thamSoToc) > .2f) Phat(khuHienTai != null ? khuHienTai.buocChan : null, "buocChan");
            buocTruoc = buoc;
        }
        else buocTruoc = int.MinValue;

        // Vung vu khi: ngay truoc luc trung don
        if (st.shortNameHash != stateDanh && an.IsInTransition(0)) st = an.GetNextAnimatorStateInfo(0);
        if (st.shortNameHash == stateDanh)
        {
            if (st.normalizedTime < phaDanhTruoc) daChem = false;
            phaDanhTruoc = st.normalizedTime;
            if (!daChem && st.normalizedTime >= p.tiLeTrungDon - chemTruocLucTrung / Mathf.Max(.01f, st.length)) { daChem = true; Phat(chem, "chem"); }
        }
        else { daChem = false; phaDanhTruoc = 0f; }
    }

    bool TrenDungNham(Vector3 vt)
    {
        foreach (var c in vungDungNham)
        {
            if (!c || !c.gameObject.activeInHierarchy) continue;
            var b = c.bounds;
            if (vt.x >= b.min.x && vt.x <= b.max.x && vt.z >= b.min.z && vt.z <= b.max.z && vt.y <= b.max.y + 1.2f && vt.y >= b.min.y - 1f) return true;
        }
        return false;
    }

    LoaiDich TimLoai(string ten)
    {
        if (loaiDich != null) foreach (var l in loaiDich) if (string.IsNullOrEmpty(l.tenChua) || ten.Contains(l.tenChua)) return l;
        return null;
    }

    void KeDich()
    {
        var ds = Tuan_DichCang.TatCa;
        for (int i = 0; i < ds.Count; i++)
        {
            var d = ds[i]; if (!d || !d.hoatAnh) continue;
            if (!nhoDich.TryGetValue(d, out var n)) nhoDich[d] = n = new NhoDich { mau = d.MauHienTai, loai = TimLoai(d.name) };
            if (d.MauHienTai < n.mau - .01f)
            {
                Phat(trungDich, "trungDich", d.Tam);
                if (n.loai != null) { if (d.MauHienTai > 0f) Phat(n.loai.dau, "dichDau", d.Tam); else Phat(n.loai.chet, "dichChet", d.Tam); }
            }
            n.mau = d.MauHienTai;
            var st = d.hoatAnh.GetCurrentAnimatorStateInfo(0);
            if (st.shortNameHash == dichDanh)
            {
                if (st.normalizedTime < n.phaTruoc) n.daDanh = false;
                n.phaTruoc = st.normalizedTime;
                if (!n.daDanh && st.normalizedTime >= d.lucTrung - chemTruocLucTrung / Mathf.Max(.01f, st.length)) { n.daDanh = true; if (n.loai != null) Phat(n.loai.danh, "dichDanh", d.Tam); }
            }
            else { n.daDanh = false; n.phaTruoc = 0f; }
            if (!n.daNga && st.shortNameHash == dichChet && st.normalizedTime >= lucNgaDat) { n.daNga = true; Phat(dichNgaDat, "dichNgaDat", d.transform.position); }
        }
        for (int i = 0; i < imp.Length; i++) // Imp cua Map Tuan: danh lap lai chung nao Player con trong tam
        {
            var e = imp[i]; if (!e || !e.isActiveAndEnabled || !e.animator || !e.animator.isActiveAndEnabled) continue;
            if (!e.animator.GetBool(e.attackParameter)) { vongImp[i] = int.MinValue; continue; }
            if (e.animator.IsInTransition(0)) continue; // state hien tai con la Walking
            int vong = Mathf.FloorToInt(e.animator.GetCurrentAnimatorStateInfo(0).normalizedTime - lucVungImp);
            if (vongImp[i] == int.MinValue) vongImp[i] = vong;
            if (vong != vongImp[i]) { var l = TimLoai(e.name); if (l != null) Phat(l.danh, "impDanh", e.transform.position); }
            vongImp[i] = vong;
        }
    }

    void CauDoHoa()
    {
        var b = banHoa;
        if (b.DaMoRuong && !ruongHoaTruoc) { Phat(ruongMo, "ruongMo"); Phat(nhanHoa, "nhanHoa"); }
        ruongHoaTruoc = b.DaMoRuong;
        if (b.DangChoi != dangChoiTruoc) Phat(vaoGiaiDo, b.DangChoi ? "vaoGiaiDo" : "thoatGiaiDo");
        dangChoiTruoc = b.DangChoi;

        int sai = 0, lau = 0;
        foreach (var o in b.cacO) { if (!o) continue; if (o.hoaSai) sai++; if (o.dauLau) lau++; }
        bool xong = b.HoanThanh && !hoaXongTruoc;
        if (xong) Phat(giaiXong, "giaiXong");
        else if (b.SoHoaDatDung > hoaDungTruoc) Phat(hoaDung, "hoaDung");
        else if (sai > hoaSaiTruoc) Phat(hoaSai, "hoaSai");
        else if (lau != dauLauTruoc) Phat(danhDauLau, "danhDauLau");
        hoaXongTruoc = b.HoanThanh; hoaDungTruoc = b.SoHoaDatDung; hoaSaiTruoc = sai; dauLauTruoc = lau;
    }

    void SucManhNhayCao()
    {
        var r = ruongNhayCao;
        if (r.DaNhan && !nhanNhayTruoc) { Phat(ruongMo, "ruongMo"); Phat(nhanSucManh, "nhanSucManh"); }
        else if (r.DangNhayCao != dangNhayCaoTruoc) { if (r.DangNhayCao) Phat(batSucManh, "batSucManh"); else Phat(tatSucManh, "tatSucManh"); }
        nhanNhayTruoc = r.DaNhan; dangNhayCaoTruoc = r.DangNhayCao;
    }

    void BanCo()
    {
        if (banCo.DangTruot != truotTruoc) { if (banCo.DangTruot) Phat(daBatDau, "tuongBatDau"); else Phat(daDung, "tuongDung"); }
        truotTruoc = banCo.DangTruot;
        if (banCo.DaThang && !thangCoTruoc) PhatKetQua(nhacThang, false);
        thangCoTruoc = banCo.DaThang;
    }

    // =========================
    // NHAC NEN, MOI TRUONG
    // =========================

    void Nen()
    {
        Vector3 vt = nguoiChoi.transform.position; float dt = Time.unscaledDeltaTime;
        if (Time.unscaledTime >= lanXetKhu)
        {
            lanXetKhu = Time.unscaledTime + .25f;
            var k = Tuan_KhuVucHoiSinh.Tai(vt); KhuVuc moi = null;
            if (k && khuVuc != null) foreach (var x in khuVuc) if (x.tenKhuVuc == k.tenKhuVuc) { moi = x; break; }
            if (moi == null && khuHienTai == null && khuVuc != null && khuVuc.Length > 0) moi = khuVuc[0];
            if (moi != null && moi != khuHienTai) // ngoai moi khu vuc: giu nhac dang phat
            {
                khuHienTai = moi;
                kenhNhac.Doi(moi.nhac, moi.amLuongNhac); kenhNen.Doi(moi.moiTruong, moi.amLuongMoiTruong);
                if (moi.tiengLe != null) foreach (var t in moi.tiengLe) t.lanToi = Time.unscaledTime + UnityEngine.Random.Range(0f, t.cachNhau.y) * .5f;
#if UNITY_EDITOR
                KhiPhat?.Invoke("khuVuc", moi.tenKhuVuc);
#endif
            }
        }

        // Nhac thang / thua: nhac nen nhuong cho, sau do tu tro lai
        bool ket = nguonKetQua.isPlaying;
        if (ket && dangThua && !nguoiChoi.DangHoiSinh)
        {
            nguonKetQua.volume = Mathf.MoveTowards(nguonKetQua.volume, 0f, amLuongNhacThua * dt / thoiGianTatNhacThua);
            if (nguonKetQua.volume <= 0f) nguonKetQua.Stop();
            ket = false;
        }
        else if (ket && !dangThua && nguonKetQua.time > nguonKetQua.clip.length * .7f) ket = false; // doan cuoi chi con am vang
        epNhac = Mathf.MoveTowards(epNhac, ket ? 0f : 1f, dt / (ket ? .35f : 1.5f));

        float buoc = dt / thoiGianChuyenNhac;
        kenhNhac.CapNhat(buoc, epNhac * amLuongNhac * amLuongChung);
        kenhNen.CapNhat(buoc, amLuongMoiTruong * amLuongChung);

        if (khuHienTai != null && khuHienTai.tiengLe != null)
            foreach (var t in khuHienTai.tiengLe)
                if (Time.unscaledTime >= t.lanToi) { t.lanToi = Time.unscaledTime + UnityEngine.Random.Range(t.cachNhau.x, t.cachNhau.y); Phat(t.tieng, "moiTruongLe", null, amLuongMoiTruong); }

        // Dung nham: to dan khi lai gan
        float gan = float.PositiveInfinity;
        foreach (var c in vungDungNham) if (c && c.gameObject.activeInHierarchy) gan = Mathf.Min(gan, Mathf.Sqrt(c.bounds.SqrDistance(vt)));
        float tiLe = Mathf.Clamp01(1f - gan / xaNhatDungNham);
        VongLap(nguonDungNham, tiLe > 0f, amLuongDungNham * tiLe * amLuongMoiTruong, 1f);
    }
}
