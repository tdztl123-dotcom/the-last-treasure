using UnityEngine;

// Buc da tren dung nham di chuyen qua lai trai - phai (ngang qua duong nhay), cham va deu.
// Mot script dung chung, gan len tung vien da; moi vien chinh bien do / chu ky / do lech pha rieng trong Inspector.
// Di chuyen bang Rigidbody Kinematic + MovePosition (tuong thich vat ly): Player dung tren da duoc da dua theo
// nho co che "be di chuyen" san co cua Tuan_nhanvat (tag MovingWood), giong san nang va buc go o Map Phanh.
[RequireComponent(typeof(Rigidbody))]
public sealed class Tuan_DaDiChuyenTraiPhai : MonoBehaviour
{
    [Header("Chuyen dong trai - phai")]
    [Tooltip("Huong di chuyen trong the gioi (chi lay phuong ngang). Dat vuong goc voi huong tien cua duong nhay.")]
    public Vector3 huongDiChuyen = Vector3.forward;
    [Tooltip("Khoang lech toi da sang moi ben so voi vi tri ban dau (met)")]
    [Min(0f)] public float bienDoDiChuyen = .3f;
    [Tooltip("Thoi gian di het mot vong trai -> phai -> trai (giay). Lon hon = cham hon.")]
    [Min(.5f)] public float thoiGianMotChuKy = 6.5f;
    [Tooltip("Do lech pha (radian) de cac vien da khong cung luc di ve mot phia")]
    public float doLechPha;

    Rigidbody than;
    Vector3 viTriBanDau;
    Vector3 huong;

    void Awake()
    {
        than = GetComponent<Rigidbody>();
        than.isKinematic = true;   // khong bi trong luc keo xuong dung nham
        than.useGravity = false;
        than.interpolation = RigidbodyInterpolation.Interpolate; // hinh anh muot giua cac buoc vat ly
        viTriBanDau = than.position;
        huong = Vector3.ProjectOnPlane(huongDiChuyen, Vector3.up).normalized; // giu nguyen do cao
    }

    void FixedUpdate()
    {
        float goc = Time.time * (2f * Mathf.PI / thoiGianMotChuKy) + doLechPha;
        float doLech = Mathf.Sin(goc) * bienDoDiChuyen;
        than.MovePosition(viTriBanDau + huong * doLech); // chi tinh tien, khong doi Rotation / Scale
    }

    void OnDrawGizmosSelected()
    {
        var r = GetComponent<Renderer>();
        Vector3 tam = r ? r.bounds.center : transform.position;
        if (Application.isPlaying && than) tam += viTriBanDau - than.position;
        Vector3 h = Vector3.ProjectOnPlane(huongDiChuyen, Vector3.up).normalized * bienDoDiChuyen;
        Gizmos.color = new Color(1f, .55f, 0f);
        Gizmos.DrawLine(tam - h, tam + h);
        Gizmos.DrawWireSphere(tam - h, .06f);
        Gizmos.DrawWireSphere(tam + h, .06f);
    }
}
