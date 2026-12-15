using UnityEngine;

public sealed class Phanh_ThuyenDiChuyenNgauNhien : MonoBehaviour
{
    [Min(0.005f)] public float tocDoToiDa = .045f;
    [Min(0.01f)] public float khoangDiChuyen = .18f;
    [Min(0.005f)] public float giaToc = .035f;
    [Min(0)] public float thoiGianDungToiThieu = .8f;
    [Min(0)] public float thoiGianDungToiDa = 3.2f;
    public Vector3 huongDi = Vector3.right;
    Vector3 goc, truc;
    float viTri, dich, vanToc, cho;
    bool veBenDuong;

    void Start()
    {
        goc = transform.position;
        truc = Vector3.ProjectOnPlane(huongDi, Vector3.up).normalized;
        veBenDuong = Random.value < .5f;
        ChonDich();
    }

    void ChonDich()
    {
        cho = Random.Range(thoiGianDungToiThieu, Mathf.Max(thoiGianDungToiThieu, thoiGianDungToiDa));
        dich = (veBenDuong ? 1 : -1) * Random.Range(.45f, 1f) * khoangDiChuyen;
        veBenDuong = !veBenDuong;
    }

    void Update()
    {
        if (cho > 0) { cho -= Time.deltaTime; return; }
        float conLai = Mathf.Abs(dich - viTri);
        float tocDo = Mathf.Min(tocDoToiDa, Mathf.Sqrt(2 * giaToc * conLai));
        vanToc = Mathf.MoveTowards(vanToc, tocDo, giaToc * Time.deltaTime);
        viTri = Mathf.MoveTowards(viTri, dich, vanToc * Time.deltaTime);
        transform.position = goc + truc * viTri;
        if (viTri == dich) { vanToc = 0; ChonDich(); }
    }
}
