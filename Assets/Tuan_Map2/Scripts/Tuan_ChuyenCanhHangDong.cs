using System.Collections;
using UnityEngine;

// Cong cuoi thi tran (Canh Cong Tuan): Player buoc qua vung Trigger -> khoa dieu khien -> man hinh toi
// -> dich chuyen toi DiemBatDauHangDong (Camera theo ngay, diem nay thanh vi tri hoi sinh moi) -> sang lai.
// Dich chuyen noi bo trong cung Scene, khong LoadScene, khong can nhan E.
[RequireComponent(typeof(BoxCollider))]
public sealed class Tuan_ChuyenCanhHangDong : MonoBehaviour
{
    [Header("Diem den")]
    [Tooltip("Vi tri va huong nhin cua Player khi xuat hien o dau hanh lang hang dong")]
    public Transform diemBatDauHangDong;

    [Header("Fade")]
    [Tooltip("Man den dung chung cua Map Tuan")]
    public Tuan_ManDenChuyenCanh manDen;
    [Tooltip("Thoi gian man hinh toi dan (giay)")]
    [Range(.5f, .8f)] public float thoiGianFadeRa = .6f;
    [Tooltip("Thoi gian giu man hinh den sau khi dich chuyen (giay)")]
    [Range(0f, .5f)] public float thoiGianGiuManDen = .2f;
    [Tooltip("Thoi gian man hinh sang tro lai (giay)")]
    [Range(.5f, .8f)] public float thoiGianFadeVao = .6f;

    [Header("Nhan dien Player")]
    [Tooltip("Tag cua Player chinh")]
    public string tagNguoiChoi = "Player";

    [Header("Trang thai (chi doc)")]
    [Tooltip("Dang chuyen canh: moi lan kich hoat tiep theo deu bi bo qua")]
    public bool dangChuyenCanh;

    void OnTriggerEnter(Collider c) => ThuKichHoat(c);
    void OnTriggerStay(Collider c) => ThuKichHoat(c);

    void ThuKichHoat(Collider c)
    {
        if (dangChuyenCanh || !diemBatDauHangDong || c.isTrigger) return;
        Tuan_nhanvat nv = c.attachedRigidbody ? c.attachedRigidbody.GetComponent<Tuan_nhanvat>() : c.GetComponentInParent<Tuan_nhanvat>();
        if (!nv || !nv.CompareTag(tagNguoiChoi)) return;
        // Khong chuyen canh khi Player da chet, dang hoi sinh hoac dang o mot qua trinh khoa khac.
        if (nv.IsDead || nv.DangHoiSinh || nv.DangKhoaDieuKhien) return;
        StartCoroutine(ChuyenCanh(nv));
    }

    Tuan_nhanvat nguoiChoiDangChuyen;

    IEnumerator ChuyenCanh(Tuan_nhanvat nv)
    {
        dangChuyenCanh = true;
        nguoiChoiDangChuyen = nv;
        Tuan_ManDenChuyenCanh.DangKhoaNguoiChoi = true;
        nv.KhoaChuyenPhong();

        Tuan_ManDenChuyenCanh md = manDen ? manDen : Tuan_ManDenChuyenCanh.HienTai;
        yield return Fade(md, 1f, thoiGianFadeRa);
        yield return null; // bao dam khung hinh den hoan toan da duoc ve truoc khi dich chuyen

        nv.DatVaoKhuVucMoi(diemBatDauHangDong);

        if (thoiGianGiuManDen > 0f) yield return new WaitForSecondsRealtime(thoiGianGiuManDen);
        yield return Fade(md, 0f, thoiGianFadeVao);

        Tuan_ManDenChuyenCanh.DangKhoaNguoiChoi = false;
        dangChuyenCanh = false;
        nguoiChoiDangChuyen = null;
    }

    static IEnumerator Fade(Tuan_ManDenChuyenCanh md, float den, float giay)
    {
        if (md) yield return md.ChuyenManDen(den, giay);
        else if (giay > 0f) yield return new WaitForSecondsRealtime(giay);
    }

    void OnDisable()
    {
        if (!dangChuyenCanh) return;
        // Bi tat giua chung: khong de Player bi khoa hoac man hinh den vinh vien.
        Tuan_ManDenChuyenCanh.DangKhoaNguoiChoi = false;
        dangChuyenCanh = false;
        Tuan_ManDenChuyenCanh md = manDen ? manDen : Tuan_ManDenChuyenCanh.HienTai;
        if (md && md.manDen) { md.manDen.alpha = 0f; md.manDen.blocksRaycasts = false; }
        // KhoaChuyenPhong() da dat Rigidbody kinematic: tra lai neu chua kip dich chuyen.
        if (nguoiChoiDangChuyen && nguoiChoiDangChuyen.TryGetComponent(out Rigidbody rb)) rb.isKinematic = false;
        nguoiChoiDangChuyen = null;
    }
}
