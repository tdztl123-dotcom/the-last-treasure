using UnityEngine;

[RequireComponent(typeof(Light))]
public sealed class Phanh_DenNenNhaySang : MonoBehaviour
{
    [Min(0)] public float cuongDoTrungBinh = .65f;
    [Range(0,.2f)] public float bienDoNhay = .075f;
    [Min(0)] public float tocDoNhay = 2.7f;
    Light den;
    float pha;

    void Awake()
    {
        den = GetComponent<Light>();
        pha = Random.Range(0f, 100f);
    }

    void Update()
    {
        float nhieu = 2f * Mathf.PerlinNoise(pha, Time.time * tocDoNhay) - 1f;
        den.intensity = cuongDoTrungBinh * (1 + bienDoNhay * nhieu);
    }
}
