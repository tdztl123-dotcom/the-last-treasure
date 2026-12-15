using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField, Min(0)] private int currentHealth = 100;

    public int MaxHealth => Mathf.Max(1, maxHealth);
    public int CurrentHealth => currentHealth;

    private void Awake()
    {
        currentHealth = Mathf.Clamp(currentHealth, 0, MaxHealth);
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0 || damage <= 0) return;
        currentHealth = Mathf.Max(0, currentHealth - damage);
        Debug.Log($"Player còn {currentHealth} máu", this);
    }

    public void addHealth(int health)
    {
        if (currentHealth <= 0 || health <= 0) return;
        currentHealth += Mathf.Min(health, MaxHealth - currentHealth);
    }

    public bool TryRestoreFullHealth()
    {
        if (currentHealth <= 0 || currentHealth >= MaxHealth) return false;
        currentHealth = MaxHealth;
        return true;
    }
}
