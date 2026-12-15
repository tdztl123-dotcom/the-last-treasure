using TMPro;
using UnityEngine;

// Khung nhiem vu tren HUD: hien muc tieu hien tai theo KHU VUC Player dang dung va trang thai that cua game
// (may phu/may chinh, san nang, buoc giai la ban, ruong bau).
// Khong co he thong nhiem vu moi va khong co so lieu gia: moi dong chu lay tu trang thai cac script san co.
public sealed class Phanh_NhiemVuHUD : MonoBehaviour
{
    [Header("Player")]
    public Phanh_nhanvat nguoiChoi;

    [Header("Khu vuc (Phanh_KhuVucHoiSinh)")]
    public Phanh_KhuVucHoiSinh khuCang, khuPhong;

    [Header("Du lieu")]
    public Phanh_MayGat mayChinh;
    public Phanh_HanhTrinhCang hanhTrinh;

    [Header("Giao dien")]
    public GameObject khung;
    public TMP_Text noiDung;

    // Vi tri muc tieu hien tai (Minimap ve dau muc tieu tai day). null = khong co.
    public Transform MucTieu { get; private set; }

    // An toan bo HUD: chet, dang hoi sinh.
    public bool AnHUD => !nguoiChoi || nguoiChoi.IsDead || nguoiChoi.DangHoiSinh;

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
        MucTieu = null;
        if (!nguoiChoi) return "";
        var kv = Phanh_KhuVucHoiSinh.Tai(nguoiChoi.transform.position);
        if (!kv) return "";

        if (kv == khuPhong && HoatDong(hanhTrinh))
        {
            string s = hanhTrinh.NhiemVuTrongPhong(out var mt);
            MucTieu = mt; return s;
        }

        if (kv == khuCang && HoatDong(mayChinh))
        {
            if (!mayChinh.Xong)
            {
                if (mayChinh.TienDo < mayChinh.mayNho.Length)
                {
                    foreach (var m in mayChinh.mayNho) if (m && !m.Xong) { MucTieu = m.transform; break; }
                    return mayChinh.GoiY; // "Can kich hoat du 3 may nho (n/3)"
                }
                MucTieu = mayChinh.transform; return "Gạt cần máy chính";
            }
            if (HoatDong(hanhTrinh) && hanhTrinh.san && hanhTrinh.san.ViTri != Phanh_SanNangCang.TrangThai.HoanTat)
            {
                MucTieu = hanhTrinh.san.transform; return "Đứng lên sàn nâng, nhấn E để nâng sàn";
            }
            if (HoatDong(hanhTrinh)) { MucTieu = hanhTrinh.cuaTau; return "Đến thuyền chính, vào phòng thuyền trưởng"; }
            return "";
        }

        return "";
    }
}
