
using UnityEngine;

public class Nhi_CollectibleItem : MonoBehaviour
{
    [Header("Thong tin vat pham")]
    public string itemName = "Magic Item";
    public int amount = 1;

    public void Collect()
    {
        Debug.Log("Da thu thap: " + itemName);

        // Xoa vat pham khoi Scene
        Destroy(gameObject);
    }
}
