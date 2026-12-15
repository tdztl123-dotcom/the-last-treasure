using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public sealed class Tuan_BanSauHoa : MonoBehaviour
{
    public Tuan_nhanvat nguoiChoi;
    public Camera mayQuay;
    public Transform napRuong, cuaVao, tamBan;
    public ParticleSystem anhRuong;
    public LineRenderer vienO;
    public Tuan_OGiaiDoHoa[] cacO;
    public GameObject prefabHoa, prefabDauLau;
    public Tuan_HuongDanSauHoa giaoDien;
    public Tuan_DichCang[] linhCanh;
    public float tamMoRuong=.62f, tamVaoBan=1.4f, thoiGianBaoDatSai=3, chuKyNhapNhay=.24f;
    public float doCaoCamera=9, khoangDemCamera=1.5f, thoiGianChuyenCamera=.6f;
    public UnityEvent khiHoanThanhGiaiDo;
    public bool DaMoRuong {get;private set;}
    public bool DangChoi {get;private set;}
    public bool HoanThanh {get;private set;}
    public int SoHoaDatDung {get;private set;}
    public int SoHoaConLai => DaMoRuong ? 6-SoHoaDatDung : 0;

    Rigidbody than; Collider vo; Tuan_ThirdPersonCamera bamTheo;
    List<int[]> nghiem;
    Bounds bien;
    Vector3 camCu; Quaternion gocCu, huongTrenBan;
    bool chieuCu, bamCu; float ganCu,coCu, batDau;
    const string Thang="Chúc mừng! Bạn đã hoàn thành câu đố sáu bông hoa.";
    void Start(){
        than=nguoiChoi.GetComponent<Rigidbody>();vo=nguoiChoi.GetComponent<Collider>();bamTheo=mayQuay.GetComponent<Tuan_ThirdPersonCamera>();
        nghiem=Tuan_NghiemSauHoa.Tim(cacO);bien=new Bounds(cacO[0].Tam,Vector3.zero);
        foreach(var o in cacO)bien.Encapsulate(o.Tam);
    }
    bool Gan(Vector3 p,float r){return Vector3.Distance(vo.bounds.center,p)<r;}
    // [Claude] Che do trinh bay (Tuan_nhanvat.cheDoTrinhBay, mac dinh bat): mo ruong hoa khong can diet het linh canh.
    // Linh van ton tai va chien dau binh thuong; tat che do trinh bay thi tro lai dieu kien cu.
    bool ConLinh(){return !nguoiChoi.cheDoTrinhBay && System.Array.Exists(linhCanh,d=>d && d.MauHienTai>0);}
    void Update(){
        if(nguoiChoi.IsDead || nguoiChoi.DangHoiSinh){if(DangChoi)Thoat();giaoDien.CapNhat(false,0,"");return;}
        var k=Keyboard.current;
        bool e=nguoiChoi.interactAction && nguoiChoi.interactAction.action.WasPressedThisFrame() || k!=null && k.eKey.wasPressedThisFrame;
        if(DangChoi){
            if(e || than.position.y < tamBan.position.y-1f){Thoat();return;}
            if(k==null || Time.time<batDau+thoiGianChuyenCamera || HoanThanh)return;
            var o=ODuoiChan();if(!o)return;
            if(k.hKey.wasPressedThisFrame)DatHoa(o);else if(k.xKey.wasPressedThisFrame)DanhDau(o);
            return;
        }
        string goi="";Transform vatGoi=null; // [Claude] vatGoi: chi de dat bang phim E canh vat (khong doi luat)
        if(!DaMoRuong && Gan(napRuong.position,tamMoRuong)){
            goi=ConLinh()?"Hãy tiêu diệt những kẻ địch còn lại.":"Nhấn E để mở rương";vatGoi=napRuong;
            if(e && !ConLinh())MoRuong();
        }else if(!HoanThanh && (Gan(cuaVao.position,tamVaoBan)||ODuoiChan())){
            goi=DaMoRuong?"Nhấn E để bắt đầu giải đố":"Bạn cần tìm đủ 6 bông hoa trước khi bắt đầu.";vatGoi=cuaVao;
            if(e && DaMoRuong && nghiem.Count>0)Vao();
        }
        giaoDien.CapNhat(DangChoi,SoHoaDatDung,goi,vatGoi);
    }
    void MoRuong(){if(DaMoRuong)return;DaMoRuong=true;StartCoroutine(MoNap());anhRuong.Play();giaoDien.Bao("Bạn đã nhận được 6 bông hoa!");}
    IEnumerator MoNap(){var a=napRuong.localRotation;var b=a*Quaternion.Euler(-100,0,0);
        for(float t=0;t<1;t+=Time.deltaTime/.75f){napRuong.localRotation=Quaternion.Slerp(a,b,Mathf.SmoothStep(0,1,t));yield return null;}napRuong.localRotation=b;}
    void Vao(){
        if(!nguoiChoi.isActiveAndEnabled)return;
        DangChoi=true;batDau=Time.time;nguoiChoi.VaoCheDoGiaiDo();huongTrenBan=than.rotation;
        than.linearVelocity=Vector3.zero;than.angularVelocity=Vector3.zero;
        than.position=tamBan.position+Vector3.up*(nguoiChoi.transform.position.y-vo.bounds.min.y+.015f);
        camCu=mayQuay.transform.position;gocCu=mayQuay.transform.rotation;chieuCu=mayQuay.orthographic;
        ganCu=mayQuay.nearClipPlane;coCu=mayQuay.orthographicSize;bamCu=bamTheo.enabled;bamTheo.enabled=false;
        mayQuay.orthographic=true;
        giaoDien.CapNhat(true,SoHoaDatDung,"");
    }
    void LateUpdate(){if(!DangChoi)return;
        if(!nguoiChoi.IsDead)nguoiChoi.transform.rotation=huongTrenBan;
        var oDangDung=ODuoiChan();
        vienO.enabled=oDangDung && !HoanThanh;
        if(vienO.enabled)vienO.transform.position=oDangDung.Tam+Vector3.up*.048f;
        float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-batDau)/Mathf.Max(.01f,thoiGianChuyenCamera)));
        float khung=Mathf.Max((bien.extents.x+.88f)*1.35f,(bien.extents.z+.88f)/mayQuay.aspect)+khoangDemCamera;
        mayQuay.orthographicSize=Mathf.Lerp(coCu,khung,t);
        mayQuay.nearClipPlane=Mathf.Lerp(ganCu,Mathf.Max(.05f,doCaoCamera-2),t);
        mayQuay.transform.SetPositionAndRotation(Vector3.Lerp(camCu,tamBan.position+Vector3.up*doCaoCamera,t),
            Quaternion.Slerp(gocCu,Quaternion.LookRotation(Vector3.down,Vector3.right),t));
    }
    void FixedUpdate(){
        if(!DangChoi || HoanThanh || nguoiChoi.IsDead || than.isKinematic)return;
        var k=Keyboard.current;Vector3 d=Vector3.zero;
        if(k!=null){d.x=(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0);d.z=(k.aKey.isPressed?1:0)-(k.dKey.isPressed?1:0);}
        d=Vector3.ClampMagnitude(d,1);var v=d*nguoiChoi.moveSpeed;var p=than.position;
        v.x=(Mathf.Clamp(p.x+v.x*Time.fixedDeltaTime,bien.min.x-.48f,bien.max.x+.48f)-p.x)/Time.fixedDeltaTime;
        v.z=(Mathf.Clamp(p.z+v.z*Time.fixedDeltaTime,bien.min.z-.48f,bien.max.z+.48f)-p.z)/Time.fixedDeltaTime;
        v.y=than.linearVelocity.y;than.linearVelocity=v;
        if(d.sqrMagnitude>.01f)huongTrenBan=Quaternion.LookRotation(d);
        than.MoveRotation(huongTrenBan);
        if(nguoiChoi.animator)nguoiChoi.animator.SetFloat("Speed",d.magnitude,.1f,Time.fixedDeltaTime);
    }
    public Tuan_OGiaiDoHoa ODuoiChan(){
        Vector3 p=vo.bounds.center;float kc=float.PositiveInfinity;Tuan_OGiaiDoHoa gan=null;
        foreach(var o in cacO){var v=p-o.Tam;if(Mathf.Abs(v.x)>.83f||Mathf.Abs(v.z)>.83f)continue;
            float d=v.x*v.x+v.z*v.z;if(d<kc){gan=o;kc=d;}}
        if(!gan || Mathf.Abs(vo.bounds.min.y-gan.Tam.y)>.12f || Mathf.Abs(than.linearVelocity.y)>.5f)return null;
        return gan;
    }
    GameObject Tao(GameObject mau,Tuan_OGiaiDoHoa o){var vat=Instantiate(mau,o.Tam,Quaternion.identity);vat.transform.SetParent(o.diemDatVatPham,true);return vat;}
    void DanhDau(Tuan_OGiaiDoHoa o){if(o.hoaDung || o.hoaSai)return;if(o.dauLau){Destroy(o.dauLau);o.dauLau=null;}else o.dauLau=Tao(prefabDauLau,o);}
    void DatHoa(Tuan_OGiaiDoHoa o){
        if(o.hoaDung||o.hoaSai||SoHoaConLai==0)return;
        int i=(o.hang-1)*6+o.cot-1;
        bool hopLe=nghiem.Any(n=>n[o.hang-1]==i && cacO.All(a=>!a.hoaDung || n[a.hang-1]==(a.hang-1)*6+a.cot-1));
        if(!hopLe){StartCoroutine(BaoSai(o));return;}
        if(o.dauLau){Destroy(o.dauLau);o.dauLau=null;}o.hoaDung=Tao(prefabHoa,o);SoHoaDatDung++;
        giaoDien.CapNhat(true,SoHoaDatDung,"");
        if(SoHoaDatDung!=6)return;
        HoanThanh=true;DonHoaSai();giaoDien.Bao(Thang);Debug.Log(Thang);Thoat();khiHoanThanhGiaiDo?.Invoke();
    }
    IEnumerator BaoSai(Tuan_OGiaiDoHoa o){
        if(o.dauLau)o.dauLau.SetActive(false);
        var vat=Tao(prefabHoa,o);o.hoaSai=vat;float t=0;
        while(t<thoiGianBaoDatSai && vat && o.hoaSai==vat){vat.SetActive(Mathf.FloorToInt(t/Mathf.Max(.05f,chuKyNhapNhay))%2==0);yield return null;t+=Time.deltaTime;}
        if(o.hoaSai==vat){if(vat)Destroy(vat);o.hoaSai=null;if(o.dauLau)o.dauLau.SetActive(true);}
    }
    void DonHoaSai(){foreach(var o in cacO){if(o.hoaSai){Destroy(o.hoaSai);o.hoaSai=null;}if(o.dauLau)o.dauLau.SetActive(true);}}

    void Thoat(){if(!DangChoi)return;DangChoi=false;vienO.enabled=false;DonHoaSai();
        mayQuay.orthographic=chieuCu;mayQuay.nearClipPlane=ganCu;mayQuay.orthographicSize=coCu;mayQuay.transform.SetPositionAndRotation(camCu,gocCu);
        bamTheo.enabled=bamCu;if(bamCu)bamTheo.TheoNgay();
        if(!than.isKinematic){var v=than.linearVelocity;than.linearVelocity=new Vector3(0,v.y,0);}
        giaoDien.CapNhat(false,SoHoaDatDung,"");
    }
    void OnDisable(){if(DangChoi)Thoat();}

}
