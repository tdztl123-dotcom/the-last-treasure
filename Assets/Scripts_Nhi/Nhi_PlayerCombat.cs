using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles the player's melee attack. The Animator Controller already contains
/// the Attack trigger and the attach clip; this script only drives that trigger
/// and applies damage at the hit moment.
/// </summary>
public sealed class Nhi_PlayerCombat : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject weaponPrefab;
    [SerializeField] private Transform weaponMount;

    [Header("Attack")]
    [Min(1)] public int damage = 25;
    [Min(0.1f)] public float attackCooldown = 0.6f;
    [Min(0.05f)] public float attackHitDelay = 0.2f;
    [Min(0.1f)] public float attackDuration = 0.7f;
    [Min(0.1f)] public float attackRange = 3.2f;
    [Min(0.1f)] public float hitRadius = 1.35f;
    [Min(0.1f)] public float hitForwardOffset = 1.25f;

    [Header("Weapon visibility")]
    [Min(0.1f)] public float weaponRevealDistance = 18f;
    public bool hideWeaponWhenNoEnemy = true;
    public Vector3 fallbackWeaponLocalPosition = new(0.35f, 1.0f, 0.45f);
    public Vector3 fallbackWeaponLocalEulerAngles = new(0f, 90f, 0f);
    [Min(0.01f)] public float fallbackWeaponScale = 0.35f;

    private Nhi_PlayerController playerController;
    private Nhi_Health playerHealth;
    private GameObject weaponInstance;
    private Transform weaponHand;
    private bool hasAttackTrigger;
    private bool attacking;
    private float nextAttackTime;
    private float nextEnemyScanTime;
    private bool nearbyEnemy;
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int AttachStateHash = Animator.StringToHash("attach");

    [Header("Cam kiem (so voi xuong Hand_R)")]
    public Vector3 gripPositionOffset = Vector3.zero;
    public Vector3 gripRotationOffset = Vector3.zero;

    public bool IsAttacking => attacking;

    private void Awake()
    {
        ResolveReferences();
        CacheAttackParameter();
        CreateWeapon();
    }

    private void Start()
    {
        UpdateWeaponVisibility(true);
    }

    private void Update()
    {
        if (!ResolvePlayerIfNeeded())
            return;

        if (Time.unscaledTime >= nextEnemyScanTime)
        {
            nearbyEnemy = HasNearbyEnemy();
            nextEnemyScanTime = Time.unscaledTime + 0.15f;
            UpdateWeaponVisibility(false);
        }

        if (attacking || Time.time < nextAttackTime || !IsPlayerAlive())
            return;

        // The project uses the new Input System, so read the mouse from
        // Mouse.current instead of UnityEngine.Input (which would throw when
        // Active Input Handling is set to Input System Package Only).
        bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (mousePressed)
            StartCoroutine(AttackRoutine());
    }

    private void LateUpdate()
    {
        // Sau khi Animator cap nhat xuong: hien kiem dung luc dang o state "attach".
        UpdateWeaponVisibility(false);
        FollowHand();
    }

    /// <summary>Dat kiem vao long ban tay phai (theo xuong Hand_R da duoc animate).</summary>
    private void FollowHand()
    {
        if (!weaponInstance || !weaponHand || !weaponInstance.activeSelf)
            return;

        Quaternion rotation = weaponHand.rotation * Quaternion.Euler(gripRotationOffset);
        weaponInstance.transform.SetPositionAndRotation(
            weaponHand.TransformPoint(gripPositionOffset / Mathf.Max(0.0001f, weaponHand.lossyScale.x)),
            rotation);
    }

    /// <summary>Animator dang phat (hoac dang chuyen sang) state "attach".</summary>
    private bool IsInAttachState()
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            return false;

        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == AttachStateHash)
            return true;
        return animator.IsInTransition(0) &&
               animator.GetNextAnimatorStateInfo(0).shortNameHash == AttachStateHash;
    }

    /// <summary>Tan cong giong nhu nhan chuot trai (dung cho che do demo).</summary>
    public bool TryAttack()
    {
        if (!ResolvePlayerIfNeeded() || attacking || Time.time < nextAttackTime || !IsPlayerAlive())
            return false;

        StartCoroutine(AttackRoutine());
        return true;
    }

    private void ResolveReferences()
    {
        if (player == null)
        {
            playerController = FindFirstObjectByType<Nhi_PlayerController>();
            if (playerController != null)
                player = playerController.transform;
        }
        else
        {
            playerController = player.GetComponent<Nhi_PlayerController>();
        }

        if (player != null)
        {
            if (playerController == null)
                playerController = player.GetComponent<Nhi_PlayerController>();
            if (animator == null)
                animator = player.GetComponentInChildren<Animator>();
            playerHealth = player.GetComponent<Nhi_Health>();
        }
    }

    private bool ResolvePlayerIfNeeded()
    {
        if (player == null || playerController == null || playerHealth == null || animator == null)
        {
            ResolveReferences();
        }

        // Animator co the chua san sang luc Awake: kiem tra lai trigger Attack.
        if (animator != null && !hasAttackTrigger)
            CacheAttackParameter();

        return player != null;
    }

    private void CacheAttackParameter()
    {
        hasAttackTrigger = false;
        if (animator == null)
            return;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == AttackHash &&
                parameter.type == AnimatorControllerParameterType.Trigger)
            {
                hasAttackTrigger = true;
                break;
            }
        }
    }

    private void CreateWeapon()
    {
        GameObject sourceWeapon = weaponPrefab;
#if UNITY_EDITOR
        // Resolve the project asset directly in the Editor. This also repairs
        // old/broken YAML references that may point at a mesh sub-object
        // instead of the prefab GameObject.
        GameObject importedWeapon = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/PolygonPirates/Prefabs/Weapons/SM_Wep_Wooden_01.prefab");
        if (importedWeapon != null)
            sourceWeapon = importedWeapon;
#endif

        if (player == null || weaponInstance != null)
            return;

        // Kiem dat san duoi Player (menu "Window > Nhi Tools > Dat san vao scene"): dung luon.
        Transform placed = player.Find(EquippedWeaponName);
        if (placed != null)
        {
            weaponInstance = placed.gameObject;
            FixWeaponMaterials(weaponInstance); // phong khi vat lieu van la Standard (hien hong trong URP)
            weaponHand = weaponMount != null ? weaponMount : FindRightHand(player);
            if (weaponHand != null)
                FollowHand();
            SetWeaponActive(false);
            return;
        }

        if (sourceWeapon == null)
            return;

        try
        {
            // Use the locally resolved prefab rather than an old serialized
            // reference that may point to a mesh sub-object.
            weaponInstance = Instantiate(sourceWeapon);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Nhi_PlayerCombat: không thể instantiate SM_Wep_Wooden_01 ({exception.GetType().Name}). Dùng vũ khí dự phòng.", this);
            weaponInstance = CreateFallbackWeapon();
        }

        if (weaponInstance == null)
            return;

        weaponInstance.name = EquippedWeaponName;
        FixWeaponMaterials(weaponInstance);
        Transform mount = weaponMount != null ? weaponMount : FindRightHand(player);

        if (mount != null)
        {
            // Khong gan vao xuong tay: xuong "Root" cua nhan vat dang bi tat
            // (mesh van chay theo xuong) nen con cua Hand_R se khong bao gio hien.
            // Kiem nam duoi Player va bam theo Hand_R trong LateUpdate.
            weaponHand = mount;
            weaponInstance.transform.SetParent(player, false);
            Vector3 parentScale = player.lossyScale;
            Vector3 prefabScale = sourceWeapon.transform.localScale;
            weaponInstance.transform.localScale = new Vector3(
                prefabScale.x / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                prefabScale.y / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
                prefabScale.z / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
            FollowHand();
        }
        else
        {
            // Fallback keeps the weapon visible even when the imported model
            // does not expose a hand transform. No skeleton or animation is
            // modified here; attach remains the existing Animator clip.
            weaponInstance.transform.SetParent(player, false);
            weaponInstance.transform.localPosition = fallbackWeaponLocalPosition;
            weaponInstance.transform.localEulerAngles = fallbackWeaponLocalEulerAngles;
            weaponInstance.transform.localScale = Vector3.one * fallbackWeaponScale;
        }
        SetWeaponActive(false);
    }

    public const string EquippedWeaponName = "SM_Wep_Wooden_01_Equipped";

    private static GameObject CreateFallbackWeapon()
    {
        GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fallback.name = "SM_Wep_Wooden_01_Fallback";
        Collider collider = fallback.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);
        fallback.transform.localScale = new Vector3(0.12f, 0.8f, 0.12f);
        Renderer renderer = fallback.GetComponent<Renderer>();
        if (renderer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material material = new(shader);
            Color wood = new(0.34f, 0.12f, 0.035f, 1f);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", wood);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", wood);
            renderer.sharedMaterial = material;
        }
        return fallback;
    }

    /// <summary>
    /// Material PolygonPirates dung shader "Standard" (Built-in) nen bi hong
    /// trong URP/HDRP. Tao ban sao dung shader Lit cua pipeline hien tai.
    /// </summary>
    private static void FixWeaponMaterials(GameObject weapon)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
            lit = Shader.Find("HDRP/Lit");
        if (lit == null)
            return;

        foreach (Renderer renderer in weapon.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int index = 0; index < materials.Length; index++)
            {
                Material source = materials[index];
                if (source == null || source.shader == null || source.shader.name != "Standard")
                    continue;

                Material converted = new(lit) { name = source.name + "_Lit" };
                Texture mainTexture = source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
                Color color = source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                if (converted.HasProperty("_BaseMap"))
                    converted.SetTexture("_BaseMap", mainTexture);
                if (converted.HasProperty("_BaseColorMap"))
                    converted.SetTexture("_BaseColorMap", mainTexture);
                if (converted.HasProperty("_BaseColor"))
                    converted.SetColor("_BaseColor", color);
                materials[index] = converted;
                changed = true;
            }

            if (changed)
                renderer.sharedMaterials = materials;
        }
    }

    private static Transform FindRightHand(Transform root)
    {
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform candidate in transforms)
        {
            string key = candidate.name.Replace(" ", string.Empty).ToLowerInvariant();
            // Nhan vat Synty dung xuong ten "Hand_R".
            if (key == "hand_r" || key.Contains("righthand") || key.Contains("hand.r") ||
                key.Contains("mixamorig:righthand") || key == "r_hand")
                return candidate;
        }

        return null;
    }

    private IEnumerator AttackRoutine()
    {
        attacking = true;
        nextAttackTime = Time.time + attackCooldown;
        SetWeaponActive(true);

        if (animator != null && hasAttackTrigger)
        {
            animator.ResetTrigger(AttackHash);
            animator.SetTrigger(AttackHash);
        }
        else if (animator != null)
        {
            // Du phong: phat thang state "attach" neu khong co trigger Attack.
            animator.CrossFadeInFixedTime("attach", 0.05f);
        }

        yield return new WaitForSeconds(attackHitDelay);
        DealDamageInFront();

        float remaining = Mathf.Max(0f, attackDuration - attackHitDelay);
        if (remaining > 0f)
            yield return new WaitForSeconds(remaining);

        attacking = false;
        UpdateWeaponVisibility(true);
    }

    private void DealDamageInFront()
    {
        if (player == null)
            return;

        Vector3 center = player.position + Vector3.up * 0.8f +
                         player.forward * hitForwardOffset;
        Collider[] hits = Physics.OverlapSphere(center, hitRadius, ~0,
            QueryTriggerInteraction.Ignore);
        HashSet<Nhi_Health> alreadyHit = new();
        bool hitSomething = false;

        foreach (Collider hit in hits)
        {
            Nhi_Health health = hit.GetComponentInParent<Nhi_Health>();
            if (health == null || health.IsPlayer || health.IsDead ||
                !alreadyHit.Add(health))
                continue;

            if (Vector3.Distance(player.position, health.transform.position) <= attackRange)
            {
                health.TakeDamage(damage);
                hitSomething = true;
            }
        }

        // Mot tieng "hit" cho moi nhat chem trung quai.
        if (hitSomething)
            Nhi_Sfx.Play(Nhi_Sfx.Sound.Hit);
    }

    private bool HasNearbyEnemy()
    {
        if (player == null)
            return false;

        Nhi_EnemyCombat[] enemies = FindObjectsByType<Nhi_EnemyCombat>(FindObjectsSortMode.None);
        foreach (Nhi_EnemyCombat enemy in enemies)
        {
            if (enemy != null && Vector3.Distance(player.position, enemy.transform.position) <= weaponRevealDistance)
                return true;
        }

        return false;
    }

    private bool IsPlayerAlive()
    {
        return playerHealth == null || !playerHealth.IsDead;
    }

    private void UpdateWeaponVisibility(bool force)
    {
        if (weaponInstance == null)
            return;

        // Vu khi SM_Wep_Wooden_01 chi xuat hien trong luc danh.
        bool shouldShow = attacking || IsInAttachState() || !hideWeaponWhenNoEnemy;
        if (force || weaponInstance.activeSelf != shouldShow)
            SetWeaponActive(shouldShow);
    }

    private void SetWeaponActive(bool active)
    {
        if (weaponInstance != null && weaponInstance.activeSelf != active)
            weaponInstance.SetActive(active);
    }

    private void OnDrawGizmosSelected()
    {
        if (player == null)
            return;

        Gizmos.color = Color.red;
        Vector3 center = player.position + Vector3.up * 0.8f + player.forward * hitForwardOffset;
        Gizmos.DrawWireSphere(center, hitRadius);
    }
}
