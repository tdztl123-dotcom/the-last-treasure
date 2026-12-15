using TMPro;
using UnityEngine;

// Khung nhiem vu tren HUD: hien muc tieu hien tai theo KHU VUC Player dang dung va trang thai that cua game
// (chi duong den cong, ruong hoa, cau do hoa, ruong nhay cao, ban co).
// Khong co he thong nhiem vu moi va khong co so lieu gia: moi dong chu lay tu trang thai cac script san co.
public sealed class Tuan_NhiemVuHUD : MonoBehaviour
{
    [Header("Player")]
    public Tuan_nhanvat nguoiChoi;

    [Header("Khu vuc (Tuan_KhuVucHoiSinh)")]
    public Tuan_KhuVucHoiSinh khuThiTran, khuHang;

    [Header("Du lieu")]
    [Tooltip("UI chi duong dao thi tran: khi dang hien thi thi khung nhiem vu nhuong cho no (cung vi tri)")]
    public Tuan_ChiDuongDenCong chiDuong;
    public Tuan_BanSauHoa banHoa;
    public Tuan_RuongNhayCaoTuan ruongNhayCao;
    public Tuan_BanCoTruotTuan banCo;

    [Header("Giao dien")]
    public GameObject khung;
    public TMP_Text noiDung;

    // Vi tri muc tieu hien tai (Minimap ve dau muc tieu tai day). null = khong co.
    public Transform MucTieu { get; private set; }
    public bool MucTieuLaCong { get; private set; }

    // An toan bo HUD: chet, dang hoi sinh, dang giai cau do hoa (camera tu tren xuong, co UI luat choi rieng).
    public bool AnHUD => !nguoiChoi || nguoiChoi.IsDead || nguoiChoi.DangHoiSinh ||
                         (HoatDong(banHoa) && banHoa.DangChoi);

    // Dang o che do giai cau do hoa (camera tu tren xuong): tam an cac nhom HUD de khong che ban giai do / luat choi.
    public bool DangGiaiDoHoa => HoatDong(banHoa) && banHoa.DangChoi;

    static bool HoatDong(Behaviour b) => b && b.isActiveAndEnabled;

    void LateUpdate()
    {
        string s = TinhNhiemVu();
        bool hien = !AnHUD && !string.IsNullOrEmpty(s);
        if (khung && khung.activeSelf != hien) khung.SetActive(hien);
        if (hien && noiDung && noiDung.text != s) noiDung.text = s;
    }

    string TinhNhiemVu()
    {
        MucTieu = null; MucTieuLaCong = false;
        if (!nguoiChoi) return "";
        var kv = Tuan_KhuVucHoiSinh.Tai(nguoiChoi.transform.position);
        if (!kv) return "";

        if (kv == khuThiTran && HoatDong(chiDuong))
        {
            MucTieu = chiDuong.cong; MucTieuLaCong = true;
            return chiDuong.DangHien ? "" : chiDuong.loiNhan; // dang hien UI chi duong (cung noi dung) thi khong lap lai
        }

        if (kv == khuHang && HoatDong(banHoa))
        {
            if (!banHoa.DaMoRuong) { MucTieu = banHoa.napRuong; return "Mở rương để nhận 6 bông hoa"; }
            bool daNhanNhay = HoatDong(ruongNhayCao) && ruongNhayCao.DaNhan;
            if (!daNhanNhay)
            {
                if (!banHoa.HoanThanh) { MucTieu = banHoa.cuaVao; return "Giải câu đố hoa: " + banHoa.SoHoaDatDung + "/6"; }
                if (HoatDong(ruongNhayCao)) { MucTieu = ruongNhayCao.nap; return "Mở rương nhận sức mạnh nhảy cao"; }
            }
            if (HoatDong(banCo) && !banCo.DaThang)
            {
                if (banCo.tamO != null && banCo.tamO.Length > 4) MucTieu = banCo.tamO[4];
                return "Leo lên bàn cờ, đưa quân tướng đến ô đỏ";
            }
            if (HoatDong(banCo) && banCo.DaThang) return "Đã hoàn thành câu đố bàn cờ";
        }
        return "";
    }
}
