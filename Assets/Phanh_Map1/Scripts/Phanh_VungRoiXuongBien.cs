using System.Collections.Generic;
using UnityEngine;

// [Claude] Vung trigger phat hien Player roi xuong bien.
// Dat tren GameObject co BoxCollider Is Trigger (layer Ignore Raycast), mat tren nam thap hon mat nuoc mot chut
// nen Player chi bi bat khi da cham/xuong nuoc. Chi phan ung voi Player (Phanh_nhanvat); viec hoi sinh do
// Phanh_nhanvat.RoiXuongBien() xu ly (dung chung mot he thong hoi sinh).
//
// Lop nay cung giu DANH SACH CAC VUNG NGUY HIEM (bien, nuoc, dung nham) cua ca Scene. Moi vung chi co tac dung
// trong pham vi ngang (X, Z) cua chinh no, nen mat nuoc Map Phanh khong lam hong vi tri an toan o Map Tuan
// (truoc day dung mot muc cao chung cho ca Scene).
[RequireComponent(typeof(BoxCollider))]
public class Phanh_VungRoiXuongBien : MonoBehaviour
{
    [Header("Muc nuoc")]
    [Tooltip("Do cao mat nuoc nhin thay duoc (the gioi). Mat dat thap hon muc nay trong pham vi vung khong duoc coi la vi tri an toan. De 0 de dung mat tren cua vung trigger.")]
    public float mucMatNuoc;

    // ---- Danh sach vung nguy hiem dung chung (Phanh_VungRoiXuongBien va VungNguyHiemDungNham deu dang ky) ----
    struct Vung { public Collider vung; public float mucMat; }
    static readonly List<Vung> cacVung = new List<Vung>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void DatLai() { cacVung.Clear(); }

    public static void DangKyVung(Collider vung, float mucMat)
    {
        HuyDangKyVung(vung);
        cacVung.Add(new Vung { vung = vung, mucMat = mucMat });
    }

    public static void HuyDangKyVung(Collider vung)
    {
        for (int i = cacVung.Count - 1; i >= 0; i--)
            if (cacVung[i].vung == vung || !cacVung[i].vung) cacVung.RemoveAt(i);
    }

    // Diem nam trong pham vi ngang cua mot vung nguy hiem va khong cao hon mat nuoc/dung nham cua vung do.
    public static bool LaDiemNguyHiem(Vector3 p, float duPhong = .02f)
    {
        for (int i = 0; i < cacVung.Count; i++)
        {
            var v = cacVung[i];
            if (!v.vung || !v.vung.enabled || !v.vung.gameObject.activeInHierarchy) continue;
            var b = v.vung.bounds;
            if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
            if (p.y <= v.mucMat + duPhong && p.y >= b.min.y - 1f) return true;
        }
        return false;
    }

    // Muc mat nuoc/dung nham cao nhat tai vi tri ngang cua p (vung chua p). Khong co vung: am vo cung.
    public static float MucNguyHiemTai(Vector3 p)
    {
        float muc = float.NegativeInfinity;
        for (int i = 0; i < cacVung.Count; i++)
        {
            var v = cacVung[i];
            if (!v.vung || !v.vung.enabled || !v.vung.gameObject.activeInHierarchy) continue;
            var b = v.vung.bounds;
            if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
            if (p.y < b.min.y - 1f) continue;
            muc = Mathf.Max(muc, v.mucMat);
        }
        return muc;
    }

    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }

    void OnEnable()
    {
        var vung = GetComponent<BoxCollider>();
        vung.isTrigger = true;
        DangKyVung(vung, mucMatNuoc != 0f ? mucMatNuoc : vung.bounds.max.y);
    }

    void OnDisable() { HuyDangKyVung(GetComponent<BoxCollider>()); }

    void OnTriggerEnter(Collider other) { XuLy(other); }
    void OnTriggerStay(Collider other) { XuLy(other); }

    static void XuLy(Collider other)
    {
        if (other.isTrigger) return;
        var nguoiChoi = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<Phanh_nhanvat>() : other.GetComponentInParent<Phanh_nhanvat>();
        if (nguoiChoi) nguoiChoi.RoiXuongBien();
    }

    void OnDrawGizmosSelected()
    {
        var vung = GetComponent<BoxCollider>();
        if (!vung) return;
        Gizmos.color = new Color(0f, .5f, 1f, .35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(vung.center, vung.size);
    }
}
