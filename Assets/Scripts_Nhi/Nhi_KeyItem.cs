using UnityEngine;

/// <summary>
/// Chia khoa mo cua go (object "Key_Nhi", prefab Perfabs_Nhi/Key_Nhi).
/// Xuat hien khi giai xong cau do da Xanh; nguoi choi nhan E de nhat
/// (Nhi_MagicStoneMission xu ly, kem animation "Picking Up").
/// Script nay chi lo hieu ung: xoay, nhap nho, den vang nhap nhay.
/// </summary>
public sealed class Nhi_KeyItem : MonoBehaviour
{
    [SerializeField] private Transform model;
    [SerializeField] private Light glow;
    [SerializeField, Min(0f)] private float spinSpeed = 90f;
    [SerializeField, Min(0f)] private float bobHeight = 0.12f;
    [SerializeField, Min(0f)] private float bobSpeed = 2f;

    private Vector3 modelStart;
    private float glowIntensity;

    private void Awake()
    {
        if (model)
            modelStart = model.localPosition;
        if (glow)
            glowIntensity = glow.intensity;
    }

    private void Update()
    {
        float t = Time.time;
        if (model)
        {
            model.localPosition = modelStart + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobHeight);
            model.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        }

        if (glow)
            glow.intensity = glowIntensity * (0.75f + 0.25f * Mathf.Sin(t * bobSpeed * 1.5f));
    }
}
