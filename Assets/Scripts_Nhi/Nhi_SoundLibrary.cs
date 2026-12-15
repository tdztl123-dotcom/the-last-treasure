using UnityEngine;

/// <summary>
/// Danh sach am thanh hieu ung (asset Resources/Nhi_SoundLibrary).
/// Doi clip / am luong ngay tren asset trong Inspector.
/// </summary>
[CreateAssetMenu(menuName = "Nhi/Sound Library", fileName = "Nhi_SoundLibrary")]
public sealed class Nhi_SoundLibrary : ScriptableObject
{
    [Header("Nhat vat pham (ruong, chia khoa)")]
    public AudioClip collect;
    [Range(0f, 1f)] public float collectVolume = 1f;

    [Header("Danh trung quai")]
    public AudioClip hit;
    [Range(0f, 1f)] public float hitVolume = 1f;

    [Header("Nhay")]
    public AudioClip jump;
    [Range(0f, 1f)] public float jumpVolume = 0.8f;

    [Header("Thua")]
    public AudioClip lose;
    [Range(0f, 1f)] public float loseVolume = 1f;

    [Header("Thang")]
    public AudioClip win;
    [Range(0f, 1f)] public float winVolume = 1f;

    [Header("Buoc chan")]
    public AudioClip step;
    [Range(0f, 1f)] public float stepVolume = 0.45f;
    [Tooltip("Khoang cach giua 2 buoc chan (giay) khi di het toc do")]
    [Min(0.1f)] public float stepInterval = 0.38f;
}
