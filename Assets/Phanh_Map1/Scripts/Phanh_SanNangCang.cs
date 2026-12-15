using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Phanh_SanNangCang : MonoBehaviour
{
    public Transform viTriSanNangTren, viTriSanNangDuoi;
    public Collider matSan;
    [Min(.1f)] public float thoiGianHaSan = 4, thoiGianNangSan = 4;
    public AnimationCurve duongCongChuyenDong = AnimationCurve.EaseInOut(0,0,1,1);
    [Tooltip("[Claude] Bat: hai diem Tren/Duoi danh dau TAM MAT SAN (de canh trong Scene View). Tat: hai diem la vi tri pivot cua san (cach cu cua SampleScene).")]
    public bool diemLaTamMatSan;
    public enum TrangThai { Tren, DangHa, Duoi, DangNang, HoanTat }
    public TrangThai ViTri { get; private set; }
    Rigidbody than;
    Vector3 dau;
    Vector3 lechTam; // pivot - tam mat san (khong doi vi san chi tinh tien, khong xoay)
    float t;
    bool goiLai;
    void Awake(){
        than=GetComponent<Rigidbody>();
        than.isKinematic=true;than.useGravity=false; // san do script dieu khien, khong bi trong luc keo xuong
        lechTam=matSan?than.position-TamMatSan:Vector3.zero;
    }
    Vector3 TamMatSan{get{var b=matSan.bounds;return new Vector3(b.center.x,b.max.y,b.center.z);}}
    // Vi tri pivot ma san phai toi de khop voi diem dich.
    public Vector3 DiemDich(Transform diem)=>diemLaTamMatSan?diem.position+lechTam:diem.position;
    // Do cao mat san khi san dang o diem Tren (dung de biet Player hoi sinh o tang duoi hay tang tren).
    public float MatSanKhiOTren=>diemLaTamMatSan?viTriSanNangTren.position.y
        :viTriSanNangTren.position.y+(matSan.bounds.max.y-transform.position.y);
    public bool DangDiChuyen=>ViTri==TrangThai.DangHa||ViTri==TrangThai.DangNang;
    public void HaSan(){if(ViTri==TrangThai.Tren || ViTri==TrangThai.HoanTat) BatDau(TrangThai.DangHa);}
    public void SauHoiSinh(){if(ViTri==TrangThai.DangNang)goiLai=true;else if(ViTri==TrangThai.HoanTat)HaSan();}
    public bool DangDung(Phanh_nhanvat player){
        var c=player.GetComponent<CapsuleCollider>();var b=c.bounds;
        if(player.GetComponent<Rigidbody>().linearVelocity.y>.25f)return false;
        // [Claude] Quet hinh cau thay vi mot tia mong: tam Player dung ngay tren khe giua hai tam van van tinh la dang dung tren san.
        float r=b.extents.x*.7f;
        int n=Physics.SphereCastNonAlloc(b.center,r,Vector3.down,ketQua,b.extents.y-r+.03f,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(ketQua[i].collider==matSan && ketQua[i].normal.y>.55f)return true;
        return false;
    }
    readonly RaycastHit[] ketQua=new RaycastHit[8];
    // Chi nang khi san da ha xong, Player dang dung tren san; dang di chuyen thi bo qua (khong chay trung).
    public void VanHanh(Phanh_nhanvat player){if(ViTri==TrangThai.Duoi && DangDung(player)) BatDau(TrangThai.DangNang);}
    void BatDau(TrangThai trang){dau=than.position;t=0;ViTri=trang;}
    void FixedUpdate(){
        bool ha=ViTri==TrangThai.DangHa;
        if(!ha && ViTri!=TrangThai.DangNang)return;
        t=Mathf.Min(1,t+Time.fixedDeltaTime/Mathf.Max(.1f,ha?thoiGianHaSan:thoiGianNangSan));
        Vector3 cuoi=DiemDich(ha?viTriSanNangDuoi:viTriSanNangTren);
        than.MovePosition(Vector3.Lerp(dau,cuoi,t==1?1:duongCongChuyenDong.Evaluate(t)));
        if(t>=1){ViTri=ha?TrangThai.Duoi:TrangThai.HoanTat;if(goiLai&&!ha){goiLai=false;HaSan();}}
    }
    void OnDrawGizmosSelected(){if(!viTriSanNangTren||!viTriSanNangDuoi||!matSan)return;
        Vector3 a,b;
        if(diemLaTamMatSan){a=viTriSanNangTren.position;b=viTriSanNangDuoi.position;}
        else{var offset=matSan.bounds.center-transform.position;a=viTriSanNangTren.position+offset;b=viTriSanNangDuoi.position+offset;}
        Gizmos.color=Color.cyan;
        Gizmos.DrawLine(a,b);Gizmos.DrawWireSphere(a,.08f);Gizmos.DrawWireSphere(b,.08f);}
}
