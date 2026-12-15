using UnityEngine;
using UnityEngine.UI;

public sealed class HarborMinimap : MonoBehaviour
{
    [Header("Minimap")]
    [Tooltip("Phần chiều rộng bản đồ được hiển thị. Giảm để phóng to.")]
    [Range(.1f, 1f)] public float zoomWidth = .6f;
    public RawImage geography;
    public Button openMap;
    public RectTransform playerPin;
    public RectTransform enemyTemplate;
}
