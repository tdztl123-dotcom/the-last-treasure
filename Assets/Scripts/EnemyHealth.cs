using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;

    [SerializeField] private bool showBossHealthBar;
    [SerializeField] private string hudName;

    public bool ShowBossHealthBar => showBossHealthBar;
    public string HudName => string.IsNullOrWhiteSpace(hudName)
        ? (showBossHealthBar ? "THUYỀN TRƯỞNG XƯƠNG" : "Cướp biển xương")
        : hudName;

    public static event Action<EnemyHealth> Enabled;
    public static event Action<EnemyHealth> Disabled;
    public static event Action<EnemyHealth> Died;

    private void OnEnable() => Enabled?.Invoke(this);
    private void OnDisable() => Disabled?.Invoke(this);
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        currentHealth = maxHealth;
    }
    public void ha_takeDamage(int damage)
    {
        if(currentHealth <=0 || damage <= 0)
        {
            return;
        }
        
        currentHealth = Mathf.Max(0, currentHealth - damage);
        Debug.Log("Enemy took " + damage + " damage. Current health: " + currentHealth);
        if (currentHealth <= 0)
        {   
            gameObject.SetActive(false);
            Died?.Invoke(this);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
