using TMPro;
using UnityEngine;

// Bang tuong tac phim E (giao dien theo Figma "Interaction Prompt" + "Keycap", giu phim E cua game).
// KHONG thay co che tuong tac: Phanh_nhanvat van tu chon vat tuong tac va ghi loi nhac vao Text cu (chuTuongTac) va bat/tat
// "UI machine" nhu truoc. Script nay chi doc lai loi nhac do, tach "Nhan E de ..." thanh o phim E + hanh dong,
// va dat bang canh vat dang tuong tac. Phan hinh anh cu cua "UI machine" duoc an di (khong hien song song).
// Cac script khac co the gui loi nhac qua Phanh_BangTuongTacE.YeuCau() thay vi tu ve chu rieng.
public sealed class Phanh_BangTuongTacE : MonoBehaviour
{
    public static Phanh_BangTuongTacE HienTai { get; private set; }

    [Header("Du lieu")]
    public Phanh_nhanvat nguoiChoi;
    [Tooltip("Text goc ma Phanh_nhanvat ghi loi nhac (Phanh_nhanvat.chuTuongTac)")]
    public TMP_Text nguonChu;
    [Tooltip("Luong man 1 (Map Phanh). Khi dang xoay la ban, an bang E de khong che mat la ban (dong huong dan duoi man hinh da ghi phim E). Co the de trong.")]
    public Phanh_HanhTrinhCang hanhTrinh;

    [Header("Giao dien")]
    public RectTransform khung;
    public GameObject oPhim;
    public TMP_Text chuHanhDong;

    [Header("Vi tri")]
    [Tooltip("Do cao diem neo phia tren vat tuong tac (met)")]
    public float doCaoTrenVat = .22f;
    [Tooltip("Lech tren man hinh so voi diem neo (don vi Canvas)")]
    public Vector2 lechManHinh = new Vector2(0f, 46f);
    [Tooltip("Vi tri khi khong co vat cu the: cach mep duoi man hinh (don vi Canvas)")]
    public float cachMepDuoi = 170f;

    const string TIEN_TO = "Nhấn E để ";
    string yeuCau;
    Transform vatYeuCau;
    int khungYeuCau = -10;

    Collider thanNguoiChoi;

    void Awake() { HienTai = this; if (nguoiChoi) thanNguoiChoi = nguoiChoi.GetComponent<Collider>(); }
    void OnDestroy() { if (HienTai == this) HienTai = null; }

    // Goi moi khung hinh khi can hien loi nhac (khong co vat tuong tac cua Phanh_nhanvat).
    // vat: vat dang duoc nhac, de bang hien canh vat; null = hien phia tren dau Player.
    public static void YeuCau(string noiDung, Transform vat = null)
    {
        if (!HienTai || string.IsNullOrEmpty(noiDung)) return;
        HienTai.yeuCau = noiDung; HienTai.vatYeuCau = vat; HienTai.khungYeuCau = Time.frameCount;
    }

    void LateUpdate()
    {
        string s = null; Transform vat = null;
        bool khoa = !nguoiChoi || nguoiChoi.IsDead || nguoiChoi.DangHoiSinh || Phanh_ManDenChuyenCanh.DangKhoaNguoiChoi
                    || (hanhTrinh && hanhTrinh.isActiveAndEnabled && hanhTrinh.DangGiaiDo);
        if (!khoa && nguoiChoi.machineUI && nguoiChoi.machineUI.activeInHierarchy && nguonChu && !string.IsNullOrEmpty(nguonChu.text))
        { s = nguonChu.text; vat = nguoiChoi.currentMachine; }
        else if (!khoa && Time.frameCount - khungYeuCau <= 1) { s = yeuCau; vat = vatYeuCau; }
        bool trenDau = false;
        if (!vat && nguoiChoi) { vat = nguoiChoi.transform; trenDau = true; } // khong ro vat: hien tren dau Player (Player dang dung sat vat)

        bool hien = !string.IsNullOrEmpty(s);
        if (khung.gameObject.activeSelf != hien) khung.gameObject.SetActive(hien);
        if (!hien) return;

        bool coPhim = s.StartsWith(TIEN_TO);
        string hanhDong = coPhim ? s.Substring(TIEN_TO.Length) : s;
        if (hanhDong.Length > 0) hanhDong = char.ToUpper(hanhDong[0]) + hanhDong.Substring(1);
        if (oPhim && oPhim.activeSelf != coPhim) oPhim.SetActive(coPhim);
        if (chuHanhDong.text != hanhDong) chuHanhDong.text = hanhDong;

        // Vi tri: canh vat tuong tac (doi toa do the gioi -> man hinh), neu khong co thi o giua phia duoi
        var cha = (RectTransform)khung.parent;
        Vector2 viTri = new Vector2(0f, -cha.rect.height * .5f + cachMepDuoi);
        var cam = Camera.main;
        if (vat && cam)
        {
            Vector3 diem = vat.position + Vector3.up * doCaoTrenVat;
            if (trenDau && thanNguoiChoi) diem = new Vector3(vat.position.x, thanNguoiChoi.bounds.max.y + .05f, vat.position.z);
            Vector3 sp = cam.WorldToScreenPoint(diem);
            if (sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(cha, sp, null, out var local))
                viTri = local + lechManHinh;
        }
        Vector2 nua = khung.rect.size * .5f, gioiHan = cha.rect.size * .5f - nua - new Vector2(12f, 12f);
        viTri.x = Mathf.Clamp(viTri.x, -gioiHan.x, gioiHan.x);
        viTri.y = Mathf.Clamp(viTri.y, -gioiHan.y, gioiHan.y);
        khung.anchoredPosition = viTri;
    }
}
