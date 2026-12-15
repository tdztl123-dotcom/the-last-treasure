using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Phanh_BucGo : MonoBehaviour
{
    [InspectorName("Quãng đường một lượt"), Min(.01f)] public float quangDuong = .16f;
    [InspectorName("Thời gian một lượt"), Min(.1f)] public float motLuot = 2.2f;
    [InspectorName("Hướng di chuyển (thế giới)")] public Vector3 huong = Vector3.right;
    [InspectorName("Chờ lúc bắt đầu")] public float cho = .15f;
    Rigidbody than;
    Vector3 dau;
    float daChay;

    void Awake()
    {
        than = GetComponent<Rigidbody>();
        dau = than.position;
    }

    void FixedUpdate()
    {
        daChay += Time.fixedDeltaTime;
        float t = Mathf.Max(0, daChay - cho) / Mathf.Max(.1f, motLuot);
        float khoang = quangDuong * (.5f - .5f * Mathf.Cos(Mathf.PI * t));
        than.MovePosition(dau + huong.normalized * khoang);
    }

    void OnDrawGizmosSelected()
    {
        if (!TryGetComponent<Renderer>(out var mesh)) return;
        Vector3 a = mesh.bounds.center;
        if (Application.isPlaying && than) a -= than.position - dau;
        Vector3 b = a + huong.normalized * quangDuong;
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawWireSphere(a, .035f);
        Gizmos.DrawWireSphere(b, .035f);
    }
}
