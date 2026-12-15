using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
public sealed class Tuan_RuongNhayCaoTuan : MonoBehaviour
{
    public Tuan_BanSauHoa banHoa;
    public Transform nap;
    public GameObject hinhRuong;
    public ParticleSystem lapLanh;
    public float banKinhMo=.75f;
    [Tooltip("Luc nhay (jumpForce) khi co suc manh nhay cao. Do cao ti le voi BINH PHUONG luc: 4,7 cao khoang 3,7 m; 6,2 cao khoang 6,5 m; luc thuong 2 cao 0,66 m. Vach da truoc ban co cao 3,3 m so voi tang da cuoi: dat duoi 4,6 thi KHONG len duoc ban co.")]
    [Min(0f)] public float lucNhayMoi=4.7f;
    public bool DaNhan {get;private set;}
    bool daHien,dangGoi;

    // [Claude] Tat / bat suc manh nhay cao: nhay cao tren ban co lam nguoi choi kho thao tac.
    // - Tu tat khi Player DUNG (cham dat) tren khu vuc ban co lan dau moi lan len ban co.
    // - Phim H (sau khi da nhan suc manh) tat / bat lai, de Player roi khoi ban co van leo len lai duoc.
    // H khong co tac dung khi dang giai cau do hoa (H = dat hoa) hoac dang bi khoa dieu khien.
    [Header("Tat / bat suc manh nhay cao")]
    [Tooltip("Ban co cuoi. Khi Player dung len khu vuc ban co, suc manh nhay cao tu tat.")]
    public Tuan_BanCoTruotTuan banCo;
    [Tooltip("Mo rong vung ban co theo chieu ngang quanh cac o (met)")]
    [Min(0f)] public float leVungBanCo=1.5f;
    [Tooltip("Vung ban co theo chieu cao: tu (mat o - doThapHon) den (mat o + doCaoHon) (met)")]
    [Min(0f)] public float doThapHon=.6f, doCaoHon=1.5f;
    [Tooltip("Phim tat / bat suc manh nhay cao sau khi da nhan")]
    public Key phimTatBat=Key.H;
    public bool DangNhayCao {get;private set;}
    float lucNhayGoc;
    bool trenBanCoTruoc, coVungBanCo;
    Bounds vungBanCo;

    // [Claude] Che do trinh bay (Tuan_nhanvat.cheDoTrinhBay, mac dinh bat): ruong phan thuong hien san de Player toi la mo duoc,
    // khong bat buoc giai xong cau do hoa truoc. Cau do hoa van giu nguyen luat; giai xong van phat hieu ung nhu cu.
    void Start(){
        banHoa.khiHoanThanhGiaiDo.AddListener(MoKhoa);
        bool trinhBay=banHoa.nguoiChoi && banHoa.nguoiChoi.cheDoTrinhBay;
        hinhRuong.SetActive(trinhBay);daHien=trinhBay;
        if(banCo && banCo.tamO!=null){
            foreach(var o in banCo.tamO){if(!o)continue;
                if(!coVungBanCo){vungBanCo=new Bounds(o.position,Vector3.zero);coVungBanCo=true;}else vungBanCo.Encapsulate(o.position);}
            if(coVungBanCo){
                var min=vungBanCo.min-new Vector3(leVungBanCo,doThapHon,leVungBanCo);
                var max=vungBanCo.max+new Vector3(leVungBanCo,doCaoHon,leVungBanCo);
                vungBanCo.SetMinMax(min,max);
            }
        }
    }
    void OnDestroy(){if(banHoa)banHoa.khiHoanThanhGiaiDo.RemoveListener(MoKhoa);}
    void MoKhoa(){daHien=true;hinhRuong.SetActive(true);if(!DaNhan)lapLanh.Play();}
    void LateUpdate(){
        if(DaNhan){CapNhatNhayCao();return;}
        if(!daHien)return;
        var p=banHoa.nguoiChoi;bool gan=!p.DangKhoaDieuKhien && Vector3.Distance(p.transform.position,nap.position)<=banKinhMo;
        if(!gan){if(dangGoi)banHoa.giaoDien.CapNhat(false,6,"");dangGoi=false;return;}
        dangGoi=true;banHoa.giaoDien.CapNhat(false,6,"Nhấn E để mở rương",nap);
        if(!(p.interactAction && p.interactAction.action.WasPressedThisFrame()) && !(Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame))return;
        DaNhan=true;lucNhayGoc=p.jumpForce;p.jumpForce=Mathf.Max(p.jumpForce,lucNhayMoi);DangNhayCao=true;banHoa.giaoDien.CapNhat(false,6,"");
        banHoa.giaoDien.Bao("Bạn đã nhận được sức mạnh nhảy cao!\nNhấn H để tắt / bật lại sức mạnh này.");
        lapLanh.Play();StartCoroutine(MoNap());
    }
    // Player dang dung tren khu vuc ban co (cham dat, trong vung quanh cac o)
    public bool TrenBanCo(){
        var p=banHoa?banHoa.nguoiChoi:null;
        return p && coVungBanCo && p.DangChamDat && vungBanCo.Contains(p.transform.position);
    }
    void CapNhatNhayCao(){
        var p=banHoa.nguoiChoi;if(!p)return;
        bool trenBan=TrenBanCo();
        if(trenBan && !trenBanCoTruoc && DangNhayCao)
            DatNhayCao(false,"Đã lên bàn cờ: sức mạnh nhảy cao được tắt.\nNhấn H nếu cần bật lại.");
        trenBanCoTruoc=trenBan;
        if(p.IsDead || p.DangHoiSinh || p.DangKhoaDieuKhien || banHoa.DangChoi)return;
        var k=Keyboard.current;
        if(k==null || !k[phimTatBat].wasPressedThisFrame)return;
        if(DangNhayCao)DatNhayCao(false,"Đã tắt sức mạnh nhảy cao.\nNhấn H để bật lại.");
        else DatNhayCao(true,"Đã bật lại sức mạnh nhảy cao.\nNhấn H để tắt.");
    }
    void DatNhayCao(bool bat,string thongBao){
        DangNhayCao=bat;
        banHoa.nguoiChoi.jumpForce=bat?Mathf.Max(lucNhayGoc,lucNhayMoi):lucNhayGoc;
        banHoa.giaoDien.Bao(thongBao);
    }
    IEnumerator MoNap(){var a=nap.localRotation;var b=a*Quaternion.Euler(-100,0,0);
        for(float t=0;t<1;t+=Time.deltaTime/.7f){nap.localRotation=Quaternion.Slerp(a,b,Mathf.SmoothStep(0,1,t));yield return null;}nap.localRotation=b;}
}
