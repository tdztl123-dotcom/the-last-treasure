using UnityEngine;
using System.Collections.Generic;

public class Tuan_DichCang : MonoBehaviour
{
    public Animator hoatAnh;
    public Tuan_nhanvat nguoiChoi;
    public CapsuleCollider than;
    public ParticleSystem mau;
    public Transform matCang;
    public Tuan_SanHangLinhTuan sanHang;
    [Header("Máu và tấn công")]
    [InspectorName("Máu tối đa")] public float mauToiDa = 30;
    [InspectorName("Sát thương")] public float satThuong = 10;
    [InspectorName("Tầm đánh")] public float tamDanh = .28f;
    [InspectorName("Thời gian hồi đòn")] public float hoiDon = .9f;
    [Range(.1f, .95f), InspectorName("Thời điểm trúng đòn")] public float lucTrung = .5f;
    [InspectorName("Giữ xác sau hoạt ảnh")] public float giuXac = 2;
    [InspectorName("Thời gian nháy sáng")] public float nhaySang = .12f;
    [Header("Tuần tra và truy đuổi")]
    [InspectorName("Điểm tuần tra (tọa độ thế giới)")] public Vector3[] diem;
    [InspectorName("Tốc độ tuần tra")] public float tuanTra = .18f;
    [InspectorName("Tốc độ đuổi")] public float truyDuoi = .46f;
    [InspectorName("Bán kính phát hiện")] public float phatHien = 1.15f;
    [InspectorName("Bán kính mất dấu")] public float matDau = 1.7f;
    [InspectorName("Giới hạn từ điểm đầu")] public float gioiHan = 1.7f;
    [InspectorName("Khoảng an toàn mép")] public float cachMep = .06f;
    [InspectorName("Tốc độ xoay")] public float tocDoXoay = 240;
    [InspectorName("Dừng tại điểm")] public float dung = .45f;
    [Header("Hien thi tren HUD")]
    [Tooltip("Ten hien tren thanh mau phia tren dau Enemy (Tuan_ThanhMauEnemyHUD). De trong = ten mac dinh cua HUD.")]
    public string tenHienThi = "";
    enum TrangThai { Dung, TuanTra, Duoi, Danh, Ve, Chet }
    TrangThai trangThai;
    public float MauHienTai { get; private set; }
    public Vector3 Tam => than.transform.TransformPoint(than.center);
    Vector3 goc;
    float cho, hoi, hetSang, thuLai;
    bool daDanh;
    int dich;
    Renderer[] da;
    MaterialPropertyBlock khoi;
    readonly List<Vector3> duongVe = new List<Vector3>();
    // [Claude] Moi khu vuc (matCang) co tap mat san rieng. Truoc day chi co MOT tap dung chung cho moi Enemy:
    // khi bat ca Map Phanh va Map Tuan, Enemy nao chay Start() sau se xoa mat san cua Map kia
    // -> Enemy Map kia khong tim thay san de buoc toi, dung yen hoac quay dau tai cho.
    static readonly Dictionary<Transform, HashSet<Collider>> sanTheoKhuVuc = new Dictionary<Transform, HashSet<Collider>>();
    HashSet<Collider> sanCang;
    // Danh sach Enemy dang hoat dong (Tuan_nhanvat dung de tranh hoi sinh ngay canh Enemy).
    public static readonly List<Tuan_DichCang> TatCa = new List<Tuan_DichCang>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void DatLaiTinh() { sanTheoKhuVuc.Clear(); TatCa.Clear(); }
    void OnEnable() { if (!TatCa.Contains(this)) TatCa.Add(this); }
    void OnDisable() { TatCa.Remove(this); }
    MaterialPropertyBlock[] mauBanDau;
    [Min(.01f)] public float thoiGianHoaPose = .07f;

    public AnimationClip hoatAnhChet;
    float hanXoa;

    // [Claude] Clip chet (Mixamo) nga ngua ra SAU lung. Truoc khi nga, chon huong co du mat dat (khong vach, khong mep),
    // sau do nghieng xac theo do doc cua san -> xac nam tren nen dat, khong xuyen vach va khong lo lung tren doc.
    [Header("Xac khi chet")]
    [Tooltip("Chieu dai cho trong can co phia sau lung de xac nam (m). 0 = khong can chinh (vd ca map).")]
    [Min(0f)] public float chieuDaiXac = 0f;
    static readonly float[] huongNga = { 0, 20, -20, 40, -40, 60, -60, 90, -90 };
    const float nghiengXacToiDa = 35f;
    Vector3 chanChet, lechGoc, chanXac;
    Quaternion xoayChet, xoayXac, nghiengXac;
    bool canChinhXac;
    bool MatDat(Vector3 p, out float y)
    {
        y = p.y; bool co = false;
        int n = Physics.SphereCastNonAlloc(p + Vector3.up * .16f, .02f, Vector3.down, ketQuaSan, .34f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = ketQuaSan[i];
            if (h.distance <= 0 || h.normal.y < .35f || h.collider.GetComponentInParent<Tuan_nhanvat>() || h.collider.GetComponentInParent<Tuan_DichCang>()) continue;
            if (!co || h.point.y > y) { y = h.point.y; co = true; }
        }
        return co;
    }
    // Chieu dai mat dat lien tuc tu 'chan' theo huong 'd': dung lai khi gap vach hoac mep san.
    float DoNen(Vector3 chan, Vector3 d, float dai)
    {
        const float buoc = .04f; var truoc = chan;
        for (float s = buoc; s <= dai; s += buoc)
        {
            var p = chan + d * s; p.y = truoc.y;
            if (!MatDat(p, out float y) || Mathf.Abs(y - truoc.y) > buoc * 1.2f) return s - buoc;
            p.y = y;
            if (Physics.Linecast(truoc + Vector3.up * .08f, p + Vector3.up * .08f, ~0, QueryTriggerInteraction.Ignore)) return s - buoc;
            truoc = p;
        }
        return dai;
    }
    void ChuanBiXac(Vector3 chan)
    {
        canChinhXac = true;
        // Xac nam lech khoi cho dung: tinh lai bounds theo xuong de khong bi an khi cho dung cu ra ngoai khung hinh.
        foreach (var r in da) if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
        if (MatDat(chan, out float y0)) chan.y = y0;
        chanChet = chan; lechGoc = transform.position - chan; xoayChet = transform.rotation;
        Vector3 sau = -Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        float gocChon = 0, daiNhat = -1;
        foreach (float g in huongNga)
        {
            float l = DoNen(chan, Quaternion.Euler(0, g, 0) * sau, chieuDaiXac);
            if (l > daiNhat + .001f) { daiNhat = l; gocChon = g; }
            if (l >= chieuDaiXac) break;
        }
        xoayXac = Quaternion.Euler(0, gocChon, 0); Vector3 d = xoayXac * sau, ngang = Vector3.Cross(Vector3.up, d);
        // Van thieu cho: lui xac ra phia truoc dung phan con thieu (neu phia truoc co san).
        chanXac = chan + (daiNhat < chieuDaiXac ? -d * DoNen(chan, -d, chieuDaiXac - daiNhat) : Vector3.zero);
        if (MatDat(chanXac, out float y1)) chanXac.y = y1;
        // Mat phang gan dung cua nen duoi xac: 5 diem doc than x 3 diem ngang.
        float tongY = 0, sS = 0, sSS = 0, sSY = 0, sTT = 0, sTY = 0; int dem = 0; float yGiua = chanXac.y;
        for (int i = 0; i < 5; i++)
        {
            float s = chieuDaiXac * i / 4f; var giua = chanXac + d * s; giua.y = yGiua;
            if (MatDat(giua, out float yg) && Mathf.Abs(yg - yGiua) < .12f) yGiua = yg;
            for (int k = -1; k <= 1; k++)
            {
                var p = giua + ngang * (k * .06f); p.y = yGiua;
                if (!MatDat(p, out float y) || Mathf.Abs(y - yGiua) > .06f) y = yGiua;
                float t = k * .06f; tongY += y; sS += s; sSS += s * s; sSY += s * y; sTT += t * t; sTY += t * y; dem++;
            }
        }
        float tbS = sS / dem, tbY = tongY / dem, docDoc = (sSY - dem * tbS * tbY) / (sSS - dem * tbS * tbS), docNgang = sTY / sTT;
        nghiengXac = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Vector3.up - d * docDoc - ngang * docNgang), nghiengXacToiDa);
        chanXac.y = tbY - docDoc * tbS;
    }
    void CanChinhXac(float tiLe)
    {
        float xoay = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .6f, tiLe)), nam = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, .78f, tiLe));
        Quaternion q = Quaternion.Slerp(Quaternion.identity, nghiengXac, nam) * Quaternion.Slerp(Quaternion.identity, xoayXac, xoay);
        Vector3 chan = Vector3.Lerp(chanChet, new Vector3(chanXac.x, chanChet.y, chanXac.z), xoay); chan.y = Mathf.Lerp(chanChet.y, chanXac.y, nam);
        transform.SetPositionAndRotation(chan + q * lechGoc, q * xoayChet);
    }
    void Start()
    {
        if (!sanHang && matCang && !sanTheoKhuVuc.TryGetValue(matCang, out sanCang))
        {
            sanCang = new HashSet<Collider>();
            foreach (var col in matCang.GetComponentsInChildren<Collider>())
                if (col.name.Contains("Dock") && !col.CompareTag("MovingWood")) sanCang.Add(col);
            sanTheoKhuVuc[matCang] = sanCang;
        }
        goc = Tam; MauHienTai = mauToiDa; cho = Time.time + Random.Range(.1f, .7f);
        da = GetComponentsInChildren<SkinnedMeshRenderer>(); khoi = new MaterialPropertyBlock();
        mauBanDau = new MaterialPropertyBlock[da.Length];
        for (int i = 0; i < da.Length; i++)
        {
            mauBanDau[i] = new MaterialPropertyBlock();
            da[i].GetPropertyBlock(mauBanDau[i]);
        }
    }
    readonly RaycastHit[] ketQuaSan = new RaycastHit[12];
    bool San(Vector3 p)
    {
        if(sanHang)return sanHang.LayMat(p,than.bounds.min.y,out _);
        float banKinh = Mathf.Min(.025f, cachMep * .4f);
        int n = Physics.SphereCastNonAlloc(p + Vector3.up * .05f, banKinh, Vector3.down,
            ketQuaSan, than.bounds.extents.y + .16f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var hit = ketQuaSan[i];
            if (hit.normal.y > .35f && Mathf.Abs(hit.point.y - than.bounds.min.y) < .095f &&
                sanCang != null && sanCang.Contains(hit.collider)) return true;
        }
        return false;
    }
    bool AnToan(Vector3 p, Vector3 d)
    {
        Vector3 ben = Vector3.Cross(Vector3.up, d) * cachMep;
        return San(p) && San(p + ben) && San(p - ben);
    }
    bool Thay(Vector3 muc)
    {
        if (Physics.Linecast(Tam, muc, out var hit, ~0, QueryTriggerInteraction.Ignore))
            return hit.collider.transform.IsChildOf(nguoiChoi.transform);
        return true;
    }
    void Xoay(Vector3 huong)
    {
        if (huong.sqrMagnitude < .00001f) return;
        Vector3 tam = Tam;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(huong), tocDoXoay * Time.fixedDeltaTime);
        transform.position += tam - Tam;
    }
    readonly RaycastHit[] vatCan = new RaycastHit[16];
    bool BiChan(Vector3 huong, float khoang)
    {
        int n = Physics.SphereCastNonAlloc(Tam, cachMep * .7f, huong, vatCan, khoang, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (!vatCan[i].collider.transform.IsChildOf(transform)) return true;
        return false;
    }
    static readonly float[] huongThu = { 0, 30, -30, 65, -65 };
    bool Di(Vector3 muc, float toc)
    {
        var mucTieu = Vector3.ProjectOnPlane(muc - Tam, Vector3.up).normalized;
        // [Claude] Da dung ngay tren/duoi muc tieu (khong con huong ngang): khong di duoc, tra ve false de doi diem.
        if (mucTieu.sqrMagnitude < .5f) return false;
        float buoc = toc * Time.fixedDeltaTime;
        foreach (float goc in huongThu)
        {
            var d = Quaternion.Euler(0, goc, 0) * mucTieu;
            if (BiChan(d, buoc + cachMep) || !AnToan(Tam + d * (buoc + cachMep), d)) continue;
            Xoay(d);
            var delta=d*buoc;
            if(sanHang){float cu=than.bounds.min.y;if(!sanHang.LayMat(Tam+delta,cu,out float y))continue;delta.y=y-cu;}
            transform.position += delta;
            return true;
        }
        return false;
    }
    float lanDo;
    bool coDuong;
    bool DuongToi(Vector3 muc)
    {
        if (Time.time < lanDo) return coDuong;
        lanDo = Time.time + .18f;
        Vector3 delta = Vector3.ProjectOnPlane(muc - Tam, Vector3.up);
        float kc = delta.magnitude;
        coDuong = true;
        if(sanHang){
            float y=than.bounds.min.y;
            for(float i=.08f;i<=kc;i+=.08f){if(!sanHang.LayMat(Tam+delta.normalized*i,y,out y)){coDuong=false;break;}}
            return coDuong;
        }
        for (float s = .09f; s < kc; s += .09f)
            if (!San(Tam + delta.normalized * s)) { coDuong = false; break; }
        return coDuong;
    }
    void Doi(TrangThai moi)
    {
        if (moi == trangThai) return;
        trangThai = moi;
        string ten = moi == TrangThai.Chet ? "Chet" : moi == TrangThai.Danh ? "Danh" : moi == TrangThai.Dung ? "Dung" : "Di";
        hoatAnh.CrossFadeInFixedTime(ten, moi == TrangThai.Chet ? Mathf.Min(.1f, thoiGianHoaPose) : thoiGianHoaPose, 0, 0);
    }
    void Ve() { thuLai = Time.time + 1.5f; Doi(TrangThai.Ve); }
    void FixedUpdate()
    {
        if (hetSang > 0 && Time.time >= hetSang) { for (int i=0;i<da.Length;i++) da[i].SetPropertyBlock(mauBanDau[i]); hetSang = 0; }
        var anim = hoatAnh.GetCurrentAnimatorStateInfo(0);
        if (trangThai == TrangThai.Chet)
        {
            if (canChinhXac && anim.IsName("Chet")) CanChinhXac(anim.normalizedTime);
            if (anim.IsName("Chet") && anim.normalizedTime >= 1 && cho == 0) { cho = Time.time + giuXac; }
            if ((cho > 0 && Time.time >= cho) || (Time.time>=hanXoa && (!anim.IsName("Chet") || !hoatAnh.isActiveAndEnabled || hoatAnh.speed<=0))) Destroy(gameObject);
            return;
        }
        Vector3 muc = nguoiChoi.transform.position + Vector3.up * .11f;
        float kc = Vector3.Distance(Tam, muc);
        bool thay = !nguoiChoi.IsDead && kc < matDau && Thay(muc) && DuongToi(muc) && Vector3.Distance(muc, goc) < gioiHan;
        if (trangThai == TrangThai.Danh)
        {
            if (!anim.IsName("Danh")) return;
            if (!daDanh && anim.normalizedTime >= lucTrung)
            {
                daDanh = true; if (thay && kc <= tamDanh && (!sanHang || Vector3.Angle(transform.forward,Vector3.ProjectOnPlane(muc-Tam,Vector3.up))<=55f)) nguoiChoi.NhanDonPhanh(satThuong, transform, Tam);
            }
            if (anim.normalizedTime >= 1) { hoi = Time.time + hoiDon; Doi(TrangThai.Duoi); }
            return;
        }
        if (trangThai != TrangThai.Ve && Time.time >= thuLai && thay && kc < phatHien && trangThai != TrangThai.Duoi) { duongVe.Clear(); duongVe.Add(Tam); Doi(TrangThai.Duoi); }
        if (trangThai == TrangThai.Duoi)
        {
            if (!thay) { Ve(); return; }
            if (kc <= tamDanh)
            {
                Xoay(Vector3.ProjectOnPlane(muc - Tam, Vector3.up));
                if (Time.time >= hoi && Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(muc - Tam, Vector3.up)) < 25) { daDanh = false; Doi(TrangThai.Danh); } else if (!hoatAnh.IsInTransition(0) && !anim.IsName("Dung")) hoatAnh.CrossFadeInFixedTime("Dung", thoiGianHoaPose);
                return;
            }
            if (!Di(muc, truyDuoi)) { Ve(); return; }
            if (!hoatAnh.GetCurrentAnimatorStateInfo(0).IsName("Di") && !hoatAnh.IsInTransition(0)) hoatAnh.CrossFadeInFixedTime("Di", thoiGianHoaPose);
            if (duongVe.Count == 0 || Vector3.Distance(Tam, duongVe[duongVe.Count - 1]) > .12f) duongVe.Add(Tam);
            return;
        }
        if (trangThai == TrangThai.Ve)
        {
            Vector3 diemVe = duongVe.Count > 0 ? duongVe[duongVe.Count - 1] : goc;
            if (Vector3.Distance(Tam, diemVe) < (duongVe.Count == 0 ? .12f : .085f))
            {
                if (duongVe.Count > 0) { duongVe.RemoveAt(duongVe.Count - 1); return; }
                cho = Time.time + dung; Doi(TrangThai.Dung);
            }
            else Di(diemVe, tuanTra);
            return;
        }
        if (Time.time < cho || diem.Length == 0) return;
        Doi(TrangThai.TuanTra);
        // [Claude] Den diem tuan tra tinh theo khoang cach NGANG. Truoc day dung khoang cach 3D: diem tuan tra cao hon
        // tam than Enemy ~7 cm (Linh_Tuan, Linh_Tuan (1)) nen khong bao gio "den noi" -> dung tai cho phat animation Di.
        if (Vector3.ProjectOnPlane(diem[dich] - Tam, Vector3.up).magnitude < .04f || !Di(diem[dich], tuanTra))
        {
            dich = (dich + 1) % diem.Length; cho = Time.time + dung;
            Doi(TrangThai.Dung);
        }
    }
    public void BiDanh(float so, Vector3 vitri)
    {
        if (MauHienTai <= 0) return;
        MauHienTai = Mathf.Max(0, MauHienTai - so);
        if (mau) { mau.transform.position = vitri; mau.Play(true); }
        foreach (var r in da) { r.GetPropertyBlock(khoi); khoi.SetColor("_BaseColor", Color.white * 3); khoi.SetColor("_Color", Color.white * 3); r.SetPropertyBlock(khoi); }
        hetSang = Time.time + nhaySang;
        if (MauHienTai == 0) { cho = 0; hanXoa=Time.time+(hoatAnhChet?hoatAnhChet.length:5f)+giuXac+.5f; var chan = new Vector3(Tam.x, than.bounds.min.y, Tam.z); than.enabled = false; if (chieuDaiXac > 0) ChuanBiXac(chan); Doi(TrangThai.Chet); }
    }
    void OnDrawGizmosSelected()
    {
        if (!than) return; Vector3 p = Application.isPlaying ? goc : Tam;
        Gizmos.color = Color.green; var truoc = p; if (diem != null) foreach (var d in diem) { Gizmos.DrawLine(truoc, d); Gizmos.DrawWireSphere(d, .035f); truoc = d; }
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(p, phatHien);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(Tam, tamDanh);
        Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(p, gioiHan);
    }
}
