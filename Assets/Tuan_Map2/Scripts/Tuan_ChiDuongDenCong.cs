using TMPro;
using UnityEngine;

// UI chi duong den cong hang dong, chi hien khi Player THUC SU dang o tren dao thi tran (Map Tuan).
// Moi khung hinh kiem tra vi tri that cua Player voi vung BoxCollider (khong dua vao OnTriggerExit, vi Teleport /
// hoi sinh co the bo qua su kien Exit). Mui ten xoay theo huong tu Player toi cong, tinh theo goc nhin Camera.
public sealed class Tuan_ChiDuongDenCong : MonoBehaviour
{
    [Header("Doi tuong")]
    [Tooltip("Player chinh")]
    public Tuan_nhanvat nguoiChoi;
    [Tooltip("Diem dich: cong cuoi thi tran dan vao hang dong")]
    public Transform cong;
    [Tooltip("Camera dang theo Player (de trong thi dung Camera.main)")]
    public Camera mayQuay;
    [Tooltip("Ban giai do hoa: dang giai do thi an chi duong")]
    public Tuan_BanSauHoa banHoa;

    [Header("Vung hien thi")]
    [Tooltip("Vung bao quanh dao thi tran (BoxCollider Is Trigger). Player o ngoai vung thi an chi duong.")]
    public BoxCollider vungHienThi;

    [Header("Giao dien")]
    [Tooltip("Khung UI chi duong (bat/tat ca khung)")]
    public GameObject khungChiDuong;
    public TMP_Text noiDung;
    [Tooltip("Mui ten (xoay quanh tam)")]
    public RectTransform muiTen;
    [TextArea] public string loiNhan = "Tiến đến cổng cuối thị trấn để vào hang động";

    void Start()
    {
        if (!vungHienThi) vungHienThi = GetComponent<BoxCollider>();
        if (noiDung) noiDung.text = loiNhan;
        if (khungChiDuong) khungChiDuong.SetActive(false);
    }

    public bool DangHien => khungChiDuong && khungChiDuong.activeSelf;

    void LateUpdate()
    {
        bool hien = PlayerDangTrenDao();
        if (khungChiDuong && khungChiDuong.activeSelf != hien) khungChiDuong.SetActive(hien);
        if (!hien || !muiTen) return;

        Transform cam = mayQuay ? mayQuay.transform : (Camera.main ? Camera.main.transform : null);
        if (!cam) return;
        Vector3 toiCong = cong.position - nguoiChoi.transform.position;
        Vector3 truoc = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 phai = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        float goc = Mathf.Atan2(Vector3.Dot(toiCong, phai), Vector3.Dot(toiCong, truoc)) * Mathf.Rad2Deg;
        muiTen.localRotation = Quaternion.Euler(0f, 0f, -goc); // 0 do = mui ten huong len = di thang
    }

    bool PlayerDangTrenDao()
    {
        if (!nguoiChoi || !cong || !vungHienThi || !vungHienThi.enabled) return false;
        // An khi chet, dang hoi sinh, dang chuyen canh (qua cong) hoac dang giai do.
        if (nguoiChoi.IsDead || nguoiChoi.DangHoiSinh || nguoiChoi.DangKhoaDieuKhien) return false;
        if (banHoa && banHoa.DangChoi) return false;
        return vungHienThi.bounds.Contains(nguoiChoi.transform.position);
    }
}
