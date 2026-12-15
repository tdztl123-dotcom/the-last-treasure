using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Thanh mau + anh dai dien cua Player (giao dien theo Figma "HUD Health Bar").
// KHONG co he thong mau rieng: chi doc Phanh_nhanvat.currentHealth / Phanh_nhanvat.maxHealth moi khung hinh.
public sealed class Phanh_HUDNguoiChoi : MonoBehaviour
{
    [Header("Du lieu")]
    [Tooltip("Player chinh (script Phanh_nhanvat giu mau hien tai va mau toi da)")]
    public Phanh_nhanvat nguoiChoi;

    [Header("Giao dien")]
    [Tooltip("Image kieu Filled (Horizontal): fillAmount = mau hien tai / mau toi da")]
    public Image thanhMau;
    [Tooltip("Chu hien thi so mau, vd 75/100")]
    public TMP_Text textMau;
    [Tooltip("Khung nen cua thanh mau")]
    public Image khungMau;
    [Tooltip("Anh dai dien tron cua nhan vat")]
    public Image anhDaiDien;
    [Tooltip("Khung binh thuong va khung khi mau thap (vien do, theo Figma Level=Low)")]
    public Sprite khungThuong, khungMauThap;

    [Header("Thong so")]
    [Tooltip("Ti le mau duoc coi la thap (Figma: <= 25%)")]
    [Range(0f, 1f)] public float nguongMauThap = .25f;
    [Tooltip("Toc do thanh mau truot xuong gia tri that (chi la hinh anh, so mau luon dung ngay)")]
    [Min(.1f)] public float tocDoTruot = 3f;
    [Tooltip("Mau phu len anh dai dien khi mau thap (Figma Mini Face Hurt)")]
    public Color mauAnhKhiMauThap = new Color(1f, .55f, .55f);

    float tiLeHienThi = 1f;
    int mauCu = -1, toiDaCu = -1;

    void Start()
    {
        if (nguoiChoi) tiLeHienThi = TiLeThat();
    }

    float TiLeThat() => Mathf.Clamp01(nguoiChoi.currentHealth / Mathf.Max(1f, nguoiChoi.maxHealth));

    void LateUpdate()
    {
        if (!nguoiChoi || !thanhMau || !textMau) return;
        float tiLe = TiLeThat();
        // Mat mau: thanh do truot xuong nhe. Hoi mau (hoi sinh): len ngay de nguoi choi thay day mau.
        tiLeHienThi = tiLe >= tiLeHienThi ? tiLe : Mathf.MoveTowards(tiLeHienThi, tiLe, tocDoTruot * Time.unscaledDeltaTime);
        thanhMau.fillAmount = tiLeHienThi;

        int mau = Mathf.CeilToInt(nguoiChoi.currentHealth);
        int toiDa = Mathf.RoundToInt(Mathf.Max(1f, nguoiChoi.maxHealth));
        if (mau != mauCu || toiDa != toiDaCu)
        {
            textMau.text = mau + "/" + toiDa;
            mauCu = mau; toiDaCu = toiDa;
        }

        bool mauThap = tiLe <= nguongMauThap;
        if (khungMau && khungThuong && khungMauThap) khungMau.sprite = mauThap ? khungMauThap : khungThuong;
        if (anhDaiDien) anhDaiDien.color = mauThap ? mauAnhKhiMauThap : Color.white;
    }
}
