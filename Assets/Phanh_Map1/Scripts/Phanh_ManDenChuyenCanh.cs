using System.Collections;
using UnityEngine;

// Man den (Fade) cua Map Phanh: dung khi vao phong thuyen truong, khi chet / hoi sinh va khi choi lai.
// Neu Phanh_HanhTrinhCang.manDen duoc gan thi Phanh_nhanvat uu tien tam den do.
public sealed class Phanh_ManDenChuyenCanh : MonoBehaviour
{
    // Ban the dang hoat dong trong Scene (Phanh_nhanvat goi khi khong co Phanh_HanhTrinhCang.manDen).
    public static Phanh_ManDenChuyenCanh HienTai { get; private set; }

    // Bat trong luc chuyen khu vuc: Phanh_nhanvat.DangKhoaDieuKhien = true -> khoa WASD, nhay, danh, E.
    public static bool DangKhoaNguoiChoi;

    [Header("Man den")]
    [Tooltip("CanvasGroup cua tam anh den phu toan man hinh")]
    public CanvasGroup manDen;
    [Tooltip("Canvas chua tam den: chi bat khi man hinh dang toi, tat khi trong suot")]
    public Canvas khungManDen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void DatLaiBienTinh() { HienTai = null; DangKhoaNguoiChoi = false; }

    void Awake()
    {
        HienTai = this;
        if (manDen) { manDen.alpha = 0f; manDen.blocksRaycasts = false; manDen.interactable = false; }
        if (khungManDen) khungManDen.enabled = false;
    }

    void OnDestroy()
    {
        if (HienTai == this) HienTai = null;
    }

    // Chuyen do den cua man hinh toi gia tri "den" (0 = trong suot, 1 = den hoan toan) trong "giay" giay.
    public IEnumerator ChuyenManDen(float den, float giay)
    {
        if (!manDen)
        {
            if (giay > 0f) yield return new WaitForSecondsRealtime(giay);
            yield break;
        }
        if (khungManDen) khungManDen.enabled = true;
        manDen.blocksRaycasts = true;
        float tu = manDen.alpha;
        for (float t = 0f; t < giay; t += Time.unscaledDeltaTime)
        {
            manDen.alpha = Mathf.Lerp(tu, den, Mathf.SmoothStep(0f, 1f, t / giay));
            yield return null;
        }
        manDen.alpha = den;
        manDen.blocksRaycasts = den > .001f;
        if (khungManDen) khungManDen.enabled = den > .001f;
    }
}
