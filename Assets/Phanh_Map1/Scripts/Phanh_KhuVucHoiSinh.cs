using System.Collections.Generic;
using UnityEngine;

// [Claude] Mot khu vuc gameplay (Map Phanh: cang bien, phong thuyen truong).
// Khi Player chet hoac roi, Phanh_nhanvat chi dung cac vi tri an toan nam CUNG khu vuc voi cho Player chet/roi,
// nen khong bao gio hoi sinh nham sang Map khac (ca hai Map deu dang bat trong cung Scene).
// Khong co vi tri an toan nao trong khu vuc -> dung diemHoiSinh mac dinh cua khu vuc.
// Khu vuc nho hon (vd phong thuyen truong nam trong vung cang) duoc uu tien.
[RequireComponent(typeof(BoxCollider))]
public sealed class Phanh_KhuVucHoiSinh : MonoBehaviour
{
    [Tooltip("Diem hoi sinh mac dinh cua khu vuc (dung khi chua co vi tri an toan nao trong khu vuc)")]
    public Transform diemHoiSinh;

    [Header("Hien thi tren HUD")]
    [Tooltip("Ten khu vuc hien duoi Minimap")]
    public string tenKhuVuc;
    [Tooltip("Do cao camera Minimap phia tren Player (met). Thap hon tran hang / mai nha de khong bi che. 0 = an Minimap o khu vuc nay.")]
    [Min(0f)] public float doCaoMinimap = 6f;
    [Tooltip("Ban kinh vung Minimap hien thi quanh Player o khu vuc nay (met). 0 = dung gia tri mac dinh cua Phanh_MinimapHUD (khu nho nhu phong thuyen truong can ban kinh nho).")]
    [Min(0f)] public float banKinhMinimap = 0f;

    static readonly List<Phanh_KhuVucHoiSinh> tatCa = new List<Phanh_KhuVucHoiSinh>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void DatLai() { tatCa.Clear(); }

    BoxCollider vung;

    void OnEnable()
    {
        vung = GetComponent<BoxCollider>();
        vung.isTrigger = true; // chi dung de xac dinh pham vi, khong chan Player
        if (!tatCa.Contains(this)) tatCa.Add(this);
    }

    void OnDisable() { tatCa.Remove(this); }

    public bool Chua(Vector3 p) => vung && vung.enabled && vung.bounds.Contains(p);

    float TheTich { get { var s = vung.bounds.size; return s.x * s.y * s.z; } }

    // Khu vuc nho nhat chua diem p; khong co thi null.
    public static Phanh_KhuVucHoiSinh Tai(Vector3 p)
    {
        Phanh_KhuVucHoiSinh chon = null;
        foreach (var k in tatCa)
            if (k && k.Chua(p) && (!chon || k.TheTich < chon.TheTich)) chon = k;
        return chon;
    }

    void OnDrawGizmosSelected()
    {
        var b = GetComponent<BoxCollider>();
        if (!b) return;
        Gizmos.color = new Color(.2f, 1f, .4f, .25f);
        Gizmos.DrawWireCube(b.bounds.center, b.bounds.size);
        if (diemHoiSinh) Gizmos.DrawSphere(diemHoiSinh.position, .08f);
    }
}
