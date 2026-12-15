using System;
using UnityEngine;

/// <summary>
/// Shared health component for the player and other damageable objects.
/// </summary>
public sealed class Nhi_Health : MonoBehaviour
{
    [Header("Health")]
    [Min(1)] public int maxHealth = 100;
    [SerializeField] private bool isPlayer;

    public bool IsPlayer
    {
        get => isPlayer;
        set => isPlayer = value;
    }

    public int CurrentHealth { get; private set; }

    /// <summary>Mau khong giam xuong duoi muc nay (che do demo dat > 0 de khong chet).</summary>
    [System.NonSerialized] public int MinimumHealth;
    public bool IsDead => CurrentHealth <= 0;
    public event Action<int, int> HealthChanged;
    public event Action Died;

    private bool deathRaised;

    private void Awake()
    {
        CurrentHealth = Mathf.Clamp(CurrentHealth <= 0 ? maxHealth : CurrentHealth, 0, maxHealth);
    }

    [Tooltip("Quai co animation nga (trigger Die): giu xac bao lau truoc khi xoa (giay)")]
    [Min(0.15f)] public float deathAnimationTime = 2.5f;

    private static readonly int DieHash = Animator.StringToHash("Die");

    /// <summary>
    /// Quai co trigger "Die" trong Animator: cho nga xuong, tat collider de khong
    /// chan Player. Tra ve false neu khong co animation chet.
    /// </summary>
    private bool PlayDeathAnimation()
    {
        Animator animator = GetComponentInChildren<Animator>();
        if (!animator)
            return false;

        bool hasDie = false;
        foreach (AnimatorControllerParameter parameter in animator.parameters)
            hasDie |= parameter.nameHash == DieHash && parameter.type == AnimatorControllerParameterType.Trigger;
        if (!hasDie)
            return false;

        animator.SetFloat("Speed", 0f);
        animator.SetTrigger(DieHash);
        foreach (Collider body in GetComponentsInChildren<Collider>())
            body.enabled = false;
        return true;
    }

    public void ResetHealth()
    {
        deathRaised = false;
        CurrentHealth = maxHealth;
        HealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (isPlayer)
        {
            Nhi_PlayerController controller = GetComponent<Nhi_PlayerController>();
            if (controller)
                controller.enabled = true;
        }
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0)
            return;

        CurrentHealth = Mathf.Max(Mathf.Max(0, MinimumHealth), CurrentHealth - amount);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth > 0 || deathRaised)
            return;

        deathRaised = true;
        Died?.Invoke();

        if (!isPlayer)
        {
            Nhi_BloodFx.SpawnForDeath(transform);
            Destroy(gameObject, PlayDeathAnimation() ? deathAnimationTime : 0.15f);
        }
        else
        {
            Debug.Log("Nhi_Health: Player da chet (het mau) - khong the di chuyen/tan cong nua.", this);
            Nhi_PlayerController controller = GetComponent<Nhi_PlayerController>();
            if (controller)
                controller.enabled = false;

            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb)
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }
}
