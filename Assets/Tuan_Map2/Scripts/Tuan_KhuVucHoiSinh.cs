using System.Collections.Generic;
using UnityEngine;

// [Claude] Mot khu vuc gameplay (Map Tuan: dao thi tran, hang dong).
// Khi Player chet hoac roi, Tuan_nhanvat chi dung cac vi tri an toan nam CUNG khu vuc voi cho Player chet/roi,
// nen khong bao gio hoi sinh nham sang Map khac (ca hai Map deu dang bat trong cung Scene).
// Khong co vi tri an toan nao trong khu vuc -> dung diemHoiSinh mac dinh cua khu vuc.
// Khu vuc nho hon duoc uu tien.
[RequireComponent(typeof(BoxCollider))]
public sealed class Tuan_KhuVucHoiSinh : MonoBehaviour
{
    [Tooltip("Diem hoi sinh mac dinh cua khu vuc (dung khi chua co vi tri an toan nao trong khu vuc)")]
    public Transform diemHoiSinh;

    [Header("Hien thi tren HUD")]
    [Tooltip("Ten khu vuc hien duoi Minimap")]
    public string tenKhuVuc;
    [Tooltip("Do cao camera Minimap phia tren Player (met). Thap hon tran hang / mai nha de khong bi che. 0 = an Minimap o khu vuc nay.")]
    [Min(0f)] public float doCaoMinimap = 6f;
    [Tooltip("Ban kinh vung Minimap hien thi quanh Player o khu vuc nay (met). 0 = dung gia tri mac dinh cua Tuan_MinimapHUD (khu nho can ban kinh nho).")]
    [Min(0f)] public float banKinhMinimap = 0f;

    static readonly List<Tuan_KhuVucHoiSinh> tatCa = new List<Tuan_KhuVucHoiSinh>();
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
    public static Tuan_KhuVucHoiSinh Tai(Vector3 p)
    {
        Tuan_KhuVucHoiSinh chon = null;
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
