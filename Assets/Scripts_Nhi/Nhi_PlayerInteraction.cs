
using UnityEngine;
using UnityEngine.InputSystem;

public class Nhi_PlayerInteraction : MonoBehaviour
{
    [Header("Khoang cach nhat item")]
    public float interactDistance = 1f;

    [Header("Animation")]
    public Animator animator;

    [Header("Thong tin thu thap")]
    public int totalItems = 0;

    [Header("Layer vat pham")]
    public LayerMask itemLayer = ~0;

    private Nhi_CollectibleItem nearestItem;

    void Start()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        FindNearestItem();

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            // Bang nhiem vu dang mo (E dung de dong) hoac nhiem vu da xu ly
            // phim E nay roi: khong nhat ruong cung luc.
            var mission = Nhi_MagicStoneMission.Instance;
            if (mission && (mission.IsPanelOpen || mission.HandledInteractThisFrame))
                return;

            if (nearestItem != null)
            {
                CollectItem();
            }
        }
    }

    /// <summary>Co ruong trong tam nhat (nhat ruong duoc uu tien hon goi y cua da).</summary>
    public bool HasItemInReach => nearestItem != null;

    /// <summary>Khung hinh gan nhat Player nhat ruong (de cac script khac bo qua phim E do).</summary>
    public static int LastCollectFrame { get; private set; } = -1;

    /// <summary>Nhat vat pham gan nhat (dung cho che do demo). Tra ve true neu nhat duoc.</summary>
    public bool CollectNearest()
    {
        FindNearestItem();
        if (nearestItem == null)
            return false;

        CollectItem();
        return true;
    }

    void FindNearestItem()
    {
        nearestItem = null;

        Collider[] colliders = Physics.OverlapSphere(
            transform.position,
            interactDistance,
            itemLayer,
            QueryTriggerInteraction.Collide
        );

        float minDistance = float.MaxValue;

        foreach (Collider col in colliders)
        {
            Nhi_CollectibleItem item =
                col.GetComponentInParent<Nhi_CollectibleItem>();

            if (item == null)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                item.transform.position
            );

            if (distance < minDistance)
            {
                minDistance = distance;
                nearestItem = item;
            }
        }
    }

    void CollectItem()
    {
        if (nearestItem == null)
            return;

        LastCollectFrame = Time.frameCount;

        // Animation nhat item
        if (animator != null)
        {
            animator.SetTrigger("Pick");
        }

        // Tang so luong item
        var inventory = Nhi_InventoryManager.Instance;
        if (inventory)
        {
            inventory.AddItem(nearestItem.amount);
            totalItems = inventory.totalItems;
        }
        else
        {
            totalItems += nearestItem.amount;
        }

        Debug.Log(
            "Tong item da thu thap: " + totalItems
        );

        Nhi_Sfx.Play(Nhi_Sfx.Sound.Collect);

        // Xoa vat pham
        nearestItem.Collect();

        nearestItem = null;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            interactDistance
        );
    }
}

