
using System;
using UnityEngine;
using TMPro;

public class Nhi_InventoryManager : MonoBehaviour
{
    public static Nhi_InventoryManager Instance;
    public event Action<int> ItemsChanged;

    [Header("So luong vat pham")]
    public int totalItems = 0;
    public int requiredItems = 3;

    [Header("UI hien thi")]
    public TMP_Text itemCountText;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void Start()
    {
        UpdateItemUI();
    }

    public void AddItem(int amount)
    {
        if (amount <= 0) return;
        totalItems += amount;
        // Nhi_MagicStoneMission nghe su kien nay de mo khoa da Xanh.
        ItemsChanged?.Invoke(totalItems);

        // Cap nhat UI sau khi nhat Item
        UpdateItemUI();

        Debug.Log(
            "Da thu thap: " + totalItems +
            "/" + requiredItems
        );
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void UpdateItemUI()
    {
        if (itemCountText != null)
        {
            itemCountText.text =
                "Vật phẩm: " +
                totalItems + "/" + requiredItems;
        }
    }
}

