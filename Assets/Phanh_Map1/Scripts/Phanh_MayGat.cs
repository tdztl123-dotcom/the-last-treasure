using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class Phanh_MayGat : MonoBehaviour
{
    public Transform can;
    public Renderer[] bong;
    public Light[] den;
    public Phanh_MayGat[] mayNho;
    [InspectorName("Bán kính tương tác")] public float phamVi = .58f;
    [InspectorName("Góc gạt")] public float gocGat = 68;
    [InspectorName("Trục trong hệ tọa độ cần")] public Vector3 truc = Vector3.forward;
    [InspectorName("Tâm bản lề trong hệ tọa độ cần")] public Vector3 banLe;
    [InspectorName("Thời gian gạt")] public float thoiGian = .5f;
    [InspectorName("Màu chờ")] public Color mauCho = Color.red;
    [InspectorName("Màu hoàn thành")] public Color mauXong = Color.green;
    public UnityEvent khiHoanThanh;
    public bool Xong { get; private set; }
    bool dangGat;
    int soDen = -1;
    public int TienDo { get { int n = 0; foreach (var m in mayNho) if (m.Xong) n++; return n; } }
    public string GoiY { get; private set; }
    public Vector3 ViTri => can.TransformPoint(banLe);
    void Start() { CapNhatDen(); }
    void LateUpdate() { if (TienDo != soDen) CapNhatDen(); }
    void CapNhatDen()
    {
        soDen = TienDo;
        GoiY = Xong ? "Đã kích hoạt" : soDen < mayNho.Length
            ? "Cần kích hoạt đủ 3 máy nhỏ (" + soDen + "/3)" : "Nhấn E để gạt cần";
        for (int i = 0; i < bong.Length; i++)
        {
            Color c = (mayNho.Length > 0 ? mayNho[i].Xong : Xong) ? mauXong : mauCho;
            var block = new MaterialPropertyBlock(); bong[i].GetPropertyBlock(block);
            block.SetColor("_BaseColor", c); block.SetColor("_Color", c); block.SetColor("_EmissionColor", c * 2);
            bong[i].SetPropertyBlock(block); den[i].color = c;
        }
    }
    public void Gat() { if (!Xong && !dangGat && TienDo == mayNho.Length) StartCoroutine(ChuyenDong()); }
    IEnumerator ChuyenDong()
    {
        dangGat = true; Vector3 tam = ViTri, axis = can.TransformDirection(truc).normalized;
        float cu = 0;
        for (float t = 0; t < 1;)
        {
            t = Mathf.Min(1, t + Time.deltaTime / Mathf.Max(.05f, thoiGian));
            float goc = Mathf.SmoothStep(0, gocGat, t); can.RotateAround(tam, axis, goc - cu); cu = goc;
            yield return null;
        }
        Xong = true; dangGat = false; CapNhatDen(); khiHoanThanh.Invoke();
    }
    void OnDrawGizmosSelected() { if (can) { Gizmos.color = Color.magenta; Gizmos.DrawWireSphere(ViTri, phamVi); } }
}
