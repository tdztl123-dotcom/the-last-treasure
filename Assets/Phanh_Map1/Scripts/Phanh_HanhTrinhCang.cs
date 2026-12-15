using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class Phanh_HanhTrinhCang : MonoBehaviour
{
    public Phanh_nhanvat nguoiChoi;
    public Phanh_SanNangCang san;
    public Transform cuaTau, diemVaoPhong, thanTau, diemLap, diemRuong;
    public Transform laBan, tranh, napRuong, banLeNap, manhBanDo;
    public Renderer matLaBan;
    public ParticleSystem chauBau;
    public CanvasGroup manDen, bangBao;
    public TMP_Text noiDungBao, huongDan;
    public UnityEvent khiHoanThanh = new UnityEvent();
    [Header("Chuyển phòng")] public float fadeToi=.5f, giuDen=.1f, fadeSang=.5f;
    [Header("Tương tác")] public float tamCua=.38f, tamVat=.65f;
    [Header("La bàn")] public float kichThuocLaBan=.24f, gocBanDau=135, thoiGianXoay=.24f;
    public enum Huong { N,E,S,W }
    public Huong dapAn=Huong.N;
    [Range(1,90)] public int gocMoiNac=45;
    [Header("Tranh và rương")] public float quangTruot=1.17f, thoiGianTruot=1.2f, gocMoNap=100, thoiGianMoNap=.8f;
    [Header("Che do giai do la ban")]
    [Tooltip("Collider noi that khong duoc chan tia kiem tra tuong tac phim E (vi du mat ban dat la ban). Collider van chan Player binh thuong.")]
    public Collider[] colliderKhongChanTuongTac;
    [Header("Phong thuyen truong")]
    [Tooltip("[Claude] Mo hinh ruong DONG NAP phu len ruong mo. Dung khi khong co nap rieng (napRuong de trong): mo ruong = an mo hinh nay de lo ruong mo ben duoi.")]
    public GameObject ruongDong;
    [Tooltip("[Claude] Nang diem kiem tra nhat la ban len tren mat la ban (met), de mep ban khong chan tia kiem tra tuong tac.")]
    [Min(0)] public float lechDiemNhatLaBan;
    [Tooltip("[Claude] Vung bao quanh phong thuyen truong. Co gan thi 'dang o trong phong' duoc tinh theo vi tri that cua Player (khong bi ket trang thai khi Player duoc dua ra ngoai).")]
    public Collider vungPhong;
    public bool DangFade {get;private set;}
    bool daVaoPhong;
    // [Claude] Player dang o trong phong thuyen truong: tam Collider Player nam trong vungPhong.
    // (Truoc day 'than' chi duoc gan trong Awake; khi Map Phanh tat luc bat dau choi, Awake khong chay -> than = null -> NullReferenceException.)
    public bool TrongPhong => vungPhong && than ? vungPhong.bounds.Contains(than.bounds.center) : daVaoPhong;
    public bool HoanThanh {get;private set;}
    // [Claude] Che do giai do: Player dung yen, mui ten chi xoay la ban, E lan nua de thoat.
    public bool DangGiaiDo {get;private set;}
    public bool CoTheThoatGiaiDo => DangGiaiDo && buoc==Buoc.DaLap && !xoay && Time.frameCount!=khungVaoGiaiDo;
    int khungVaoGiaiDo=-1;
    readonly RaycastHit[] tiaTuongTac=new RaycastHit[16];
    enum Buoc { TrenBan, DaNhat, DaLap, DangMoTranh, LoRuong, DangMoRuong, CoBanDo, Xong }
    Buoc buoc;
    Transform dich;
    Quaternion chuan;
    int nac;
    bool xoay;
    Coroutine bao;
    // Collider cua Player: lay khi can (khong phu thuoc Awake da chay hay chua).
    CapsuleCollider thanDaLay;
    CapsuleCollider than => thanDaLay ? thanDaLay : (thanDaLay = nguoiChoi ? nguoiChoi.GetComponent<CapsuleCollider>() : null);
    public Vector3 ViTriNhat => matLaBan.bounds.center+Vector3.up*lechDiemNhatLaBan;
    Transform ChuRuong => napRuong ? napRuong.parent : ruongDong ? ruongDong.transform.parent : diemRuong;
    void Awake(){
        if(manDen){manDen.alpha=0;manDen.blocksRaycasts=false;}
        if(bangBao)bangBao.alpha=0;
        HienHuongDan(false);}
    void HienHuongDan(bool hien){if(huongDan)huongDan.enabled=hien;}
    public float Diem(Vector3 viTri,float tam,Transform chu){
        Vector3 tu=than.bounds.center, delta=viTri-tu;
        if(delta.sqrMagnitude>tam*tam)return float.PositiveInfinity;
        if(VatCanDauTien(tu,delta,out var hit) &&
            !hit.transform.IsChildOf(chu) && !hit.transform.IsChildOf(nguoiChoi.transform) && hit.distance+.04f<delta.magnitude)return float.PositiveInfinity;
        return delta.magnitude+.045f*(1-Vector3.Dot(nguoiChoi.transform.forward,delta.normalized));
    }
    // [Claude] Giong Physics.Linecast cu (vat can dau tien tren duong ngam), nhung bo qua colliderKhongChanTuongTac.
    bool VatCanDauTien(Vector3 tu,Vector3 delta,out RaycastHit ganNhat){
        ganNhat=default;float dai=delta.magnitude;if(dai<1e-5f)return false;
        int n=Physics.RaycastNonAlloc(tu,delta/dai,tiaTuongTac,dai,~0,QueryTriggerInteraction.Ignore);
        float min=float.PositiveInfinity;
        for(int i=0;i<n;i++){var h=tiaTuongTac[i];
            if(colliderKhongChanTuongTac!=null && System.Array.IndexOf(colliderKhongChanTuongTac,h.collider)>=0)continue;
            if(h.distance<min){min=h.distance;ganNhat=h;}}
        return min<float.PositiveInfinity;
    }
    public void Chon(ref Transform muc,ref string chu,ref float diem){
        dich=null;if(DangFade)return;
        Transform ung=null;string goi=null;float k=float.PositiveInfinity;
        if(!TrongPhong){
            if(san && san.ViTri==Phanh_SanNangCang.TrangThai.Duoi && san.DangDung(nguoiChoi)){ung=san.transform;goi="Nhấn E để nâng sàn";k=0;}
            else if(cuaTau && Vector3.Dot(than.bounds.center-cuaTau.position,cuaTau.forward)>-.025f){
                ung=cuaTau;goi="Nhấn E để vào phòng thuyền trưởng";k=Diem(cuaTau.position,tamCua,cuaTau);}
        }else{
            if(buoc==Buoc.TrenBan || buoc==Buoc.DaNhat || buoc==Buoc.DaLap){
                ung=diemLap;goi=buoc==Buoc.TrenBan?"Cần tìm la bàn để mở khóa":buoc==Buoc.DaNhat?"Nhấn E để lắp la bàn":"Nhấn E để xoay la bàn";
                k=Diem(diemLap.position,tamVat,tranh);
                if(buoc==Buoc.TrenBan){float l=Diem(ViTriNhat,tamVat,laBan);if(l<k){k=l;ung=laBan;goi="Nhấn E để nhặt la bàn";}}
            }else if(buoc==Buoc.LoRuong || buoc==Buoc.CoBanDo){
                ung=diemRuong;goi=buoc==Buoc.LoRuong?"Nhấn E để mở rương báu":"Nhấn E để nhặt mảnh bản đồ";k=Diem(diemRuong.position,tamVat,ChuRuong);}
        }
        if(ung && k<diem){dich=ung;muc=ung;chu=goi;diem=k;}
    }
    public bool Dung(Transform muc){
        if(!muc || muc!=dich || DangFade)return false;
        if(san && muc==san.transform)san.VanHanh(nguoiChoi);
        else if(muc==cuaTau)StartCoroutine(VaoPhong());
        else if(muc==laBan && buoc==Buoc.TrenBan){buoc=Buoc.DaNhat;laBan.gameObject.SetActive(false);Bao("Bạn đã nhặt la bàn");}
        else if(muc==diemLap && buoc==Buoc.DaNhat){
            buoc=Buoc.DaLap;
            float duongKinh=matLaBan.bounds.size.x;
            laBan.SetParent(diemLap,true);laBan.localScale*=kichThuocLaBan/Mathf.Max(.001f,duongKinh);
            laBan.SetPositionAndRotation(diemLap.position,diemLap.rotation*Quaternion.Euler(90,0,0));
            laBan.gameObject.SetActive(true);laBan.position+=diemLap.position-matLaBan.bounds.center;
            chuan=diemLap.rotation;nac=Mathf.RoundToInt(gocBanDau/BuocGoc);
            diemLap.rotation=chuan*Quaternion.Euler(0,0,nac*BuocGoc);
            VaoGiaiDo();
        }else if(muc==diemLap && buoc==Buoc.DaLap)VaoGiaiDo();
        else if(muc==diemRuong && buoc==Buoc.LoRuong)StartCoroutine(MoRuong());
        else if(muc==diemRuong && buoc==Buoc.CoBanDo){
            NhanPhanThuong();}
        return true;
    }
    void NhanPhanThuong(){
        buoc=Buoc.Xong;HoanThanh=true;if(manhBanDo)manhBanDo.gameObject.SetActive(false);if(chauBau)chauBau.Stop();
        Bao("Bạn đã nhặt được mảnh bản đồ");Debug.Log("Chúc mừng bạn đã vượt qua màn chơi 1");khiHoanThanh.Invoke();}
    // [Claude] Muc tieu hien tai trong phong thuyen truong (cho khung nhiem vu HUD). Khong tiet lo dap an la ban.
    public string NhiemVuTrongPhong(out Transform mucTieu){
        switch(buoc){
            case Buoc.TrenBan: mucTieu=laBan; return "Cần tìm la bàn để mở khóa";
            case Buoc.DaNhat: mucTieu=diemLap; return "Lắp la bàn vào bức tranh";
            case Buoc.DaLap: case Buoc.DangMoTranh: mucTieu=diemLap; return "Xoay la bàn đúng hướng";
            case Buoc.LoRuong: case Buoc.DangMoRuong: mucTieu=diemRuong; return "Mở rương báu";
            case Buoc.CoBanDo: mucTieu=diemRuong; return "Nhặt mảnh bản đồ";
            default: mucTieu=null; return "Bạn đã nhặt được mảnh bản đồ";
        }
    }
    int SoNac=>Mathf.Max(4,4*Mathf.RoundToInt(90f/Mathf.Max(1,gocMoiNac)));
    float BuocGoc=>360f/SoNac;
    void VaoGiaiDo(){
        if(DangGiaiDo || buoc!=Buoc.DaLap || nguoiChoi.IsDead || nguoiChoi.DangHoiSinh || DangFade)return;
        DangGiaiDo=true;khungVaoGiaiDo=Time.frameCount;nguoiChoi.VaoCheDoGiaiDo();HienHuongDan(true);}
    // batBuoc: thoat ngay (Player chet / roi bien / chuyen canh). Khong batBuoc: E lan nua, khong cung lan nhan da vao.
    // Thoat giu nguyen goc la ban, khong thao la ban, khong reset cau do.
    public void ThoatGiaiDo(bool batBuoc=false){
        if(!DangGiaiDo || (!batBuoc && !CoTheThoatGiaiDo))return;
        DangGiaiDo=false;HienHuongDan(false);}
    void Update(){if(nguoiChoi.IsDead || nguoiChoi.DangHoiSinh || DangFade){ThoatGiaiDo(true);HienHuongDan(false);return;}
        HienHuongDan(DangGiaiDo && buoc==Buoc.DaLap);
        if(!DangGiaiDo||buoc!=Buoc.DaLap||xoay)return;
        if(Phanh_nhanvat.PhimVuaNhan(KeyCode.LeftArrow))Xoay(-1);
        else if(Phanh_nhanvat.PhimVuaNhan(KeyCode.RightArrow))Xoay(1);}
    public void Xoay(int buocNac){if(!xoay && buoc==Buoc.DaLap && !nguoiChoi.IsDead && Diem(diemLap.position,tamVat,tranh)<float.PositiveInfinity)StartCoroutine(Quay(buocNac<0?-1:1));}
    IEnumerator Quay(int buocNac){xoay=true;float goc=nac*BuocGoc;
        yield return NoiSuy(thoiGianXoay,t=>diemLap.rotation=chuan*Quaternion.Euler(0,0,goc+buocNac*BuocGoc*t));
        nac=(nac+buocNac+SoNac)%SoNac;xoay=false;
        if(nac==(SoNac-(int)dapAn*SoNac/4)%SoNac){buoc=Buoc.DangMoTranh;HienHuongDan(false);
            Vector3 dau=tranh.position;yield return NoiSuy(thoiGianTruot,t=>tranh.position=dau+chuan*Vector3.right*quangTruot*t);buoc=Buoc.LoRuong;
            ThoatGiaiDo(true);}} // [Claude] tranh mo hoan toan moi tra lai dieu khien
    IEnumerator MoRuong(){buoc=Buoc.DangMoRuong;float truoc=0;
        if(napRuong && banLeNap)
            yield return NoiSuy(thoiGianMoNap,t=>{float g=t*gocMoNap;napRuong.RotateAround(banLeNap.position,-banLeNap.right,g-truoc);truoc=g;});
        else if(ruongDong){yield return new WaitForSeconds(.15f);ruongDong.SetActive(false);}
        // [Claude] Khong co mo hinh manh ban do: nhan phan thuong ngay khi nap mo xong.
        if(!manhBanDo){NhanPhanThuong();yield break;}
        manhBanDo.gameObject.SetActive(true);if(chauBau)chauBau.Play();buoc=Buoc.CoBanDo;}
    // [Claude] Vao phong: dung chung man Fade, dat vi tri hoi sinh cua Player vao trong phong
    // (chet trong phong thi hoi sinh trong phong, khong ve cau cang ben ngoai).
    IEnumerator VaoPhong(){DangFade=true;nguoiChoi.KhoaChuyenPhong();
        yield return ChuyenManDen(1,fadeToi);yield return null;
        nguoiChoi.DatVaoKhuVucMoi(diemVaoPhong);daVaoPhong=true;
        yield return new WaitForSecondsRealtime(giuDen);
        yield return ChuyenManDen(0,fadeSang);DangFade=false;}
    // [Claude] Dung chung MOT man Fade cho ca Scene: FadePanel rieng neu co, neu khong thi Phanh_ManDenChuyenCanh.
    public IEnumerator ChuyenManDen(float den,float giay){
        if(!manDen){
            if(Phanh_ManDenChuyenCanh.HienTai)yield return Phanh_ManDenChuyenCanh.HienTai.ChuyenManDen(den,giay);
            else if(giay>0)yield return new WaitForSecondsRealtime(giay);
            yield break;}
        manDen.blocksRaycasts=true;float tu=manDen.alpha;
        yield return NoiSuy(giay,t=>manDen.alpha=Mathf.Lerp(tu,den,t));
        manDen.alpha=den;manDen.blocksRaycasts=den>.001f;}
    static IEnumerator NoiSuy(float giay,System.Action<float> capNhat){
        for(float t=0;t<1;){t=Mathf.Min(1,t+Time.unscaledDeltaTime/Mathf.Max(.02f,giay));capNhat(Mathf.SmoothStep(0,1,t));yield return null;}}
    void Bao(string s){Debug.Log(s);if(!bangBao||!noiDungBao)return;if(bao!=null)StopCoroutine(bao);bao=StartCoroutine(Hien(s));}
    IEnumerator Hien(string s){noiDungBao.text=s;bangBao.alpha=1;yield return new WaitForSecondsRealtime(1.4f);yield return NoiSuy(.45f,t=>bangBao.alpha=1-t);}
    void OnDrawGizmosSelected(){Gizmos.color=Color.magenta;if(cuaTau)Gizmos.DrawWireSphere(cuaTau.position,tamCua);if(diemLap){Gizmos.DrawRay(diemLap.position,diemLap.forward*.3f);Gizmos.DrawWireSphere(diemLap.position,tamVat);Gizmos.DrawLine(diemLap.position,diemLap.position+Vector3.right*quangTruot);}if(diemVaoPhong)Gizmos.DrawRay(diemVaoPhong.position,diemVaoPhong.forward*.35f);if(matLaBan)Gizmos.DrawWireSphere(ViTriNhat,tamVat);}
}
