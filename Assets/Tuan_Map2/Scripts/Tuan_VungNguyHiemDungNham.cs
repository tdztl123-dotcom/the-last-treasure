using UnityEngine;

// Vung Trigger nguy hiem cua Map Tuan (dung nham, hoac nuoc sau quanh khu giai do).
// Player cham vao -> dung co che hoi sinh san co cua Tuan_nhanvat: RoiXuongBien() -> Fade -> vi tri an toan
// moi nhat da thuc su dung qua (Last Safe Position). Khong tru mau (giong quy tac roi xuong bien hien tai).
// Khong dung Tuan_VungRoiXuongBien vi lop do ghi muc cao chung (static) cho ca Scene: dat o do cao dung nham
// se lam moi vi tri an toan thap hon (thi tran, hanh lang) bi coi la "duoi nuoc".
public sealed class Tuan_VungNguyHiemDungNham : MonoBehaviour
{
    [Header("Nhan dien Player")]
    [Tooltip("Tag cua Player chinh")]
    public string tagNguoiChoi = "Player";

    [Header("Chim xuong be mat")]
    [Tooltip("Mat hien thi (Plane dung nham hoac nuoc), dung de lay do cao be mat")]
    public Transform matHienThi;
    [Tooltip("Do sau (m) Player chim duoi be mat roi duoc giu yen trong luc cho man den")]
    [Min(0f)] public float doSauChim = .12f;

    // [Claude] Dang ky vao danh sach vung nguy hiem dung chung (chi co tac dung trong pham vi ngang cua vung nay),
    // de Tuan_nhanvat khong ghi nhan vi tri an toan tren mat dung nham / nuoc cua khu vuc nay.
    void OnEnable()
    {
        foreach (var c in GetComponents<Collider>())
            Tuan_VungRoiXuongBien.DangKyVung(c, matHienThi ? matHienThi.position.y : c.bounds.max.y);
    }

    void OnDisable()
    {
        foreach (var c in GetComponents<Collider>()) Tuan_VungRoiXuongBien.HuyDangKyVung(c);
    }

    void OnTriggerEnter(Collider c) => XuLy(c);
    void OnTriggerStay(Collider c) => XuLy(c);

    void XuLy(Collider c)
    {
        if (c.isTrigger) return;
        Rigidbody rb = c.attachedRigidbody;
        Tuan_nhanvat nv = rb ? rb.GetComponent<Tuan_nhanvat>() : c.GetComponentInParent<Tuan_nhanvat>();
        if (!nv || !nv.CompareTag(tagNguoiChoi)) return;
        if (!rb) rb = nv.GetComponent<Rigidbody>();

        // RoiXuongBien() tu bo qua khi Player da chet, dang hoi sinh hoac dang chuyen canh.
        if (!nv.IsDead && !nv.DangHoiSinh) nv.RoiXuongBien();

        // Dang cho man den: chim mot chut roi dung lai, khong roi xuyen xuong duoi Map.
        // DatLaiSauHoiSinh() cua Tuan_nhanvat tra lai isKinematic = false khi dich chuyen.
        if ((nv.DangHoiSinh || nv.IsDead) && rb && !rb.isKinematic && matHienThi &&
            rb.position.y < matHienThi.position.y - doSauChim)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }
}
