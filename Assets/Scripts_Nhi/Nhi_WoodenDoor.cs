using System.Collections;
using UnityEngine;

/// <summary>
/// Cua go cuoi man. Cua luon dong cho toi khi nguoi choi da co chia khoa,
/// dung gan cua va nhan E (Nhi_MagicStoneMission goi OpenWithKey).
/// Cua mo ra (animation "Open") roi moi tinh la qua man.
/// </summary>
public sealed class Nhi_WoodenDoor : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("Khoang cach toi cua (met) de nhan E mo cua, ngoai vung trigger.")]
    [Min(0.5f)] public float openDistance = 3f;
    [Tooltip("Cho animation mo cua bao lau roi moi hien man chien thang (giay).")]
    [Min(0f)] public float completeDelay = 1.5f;

    private static readonly int Open = Animator.StringToHash("Open");

    private bool opened;
    private bool playerInside;
    private Collider[] parts;

    public bool IsOpen => opened;

    private void Awake()
    {
        // Cua bat dau o trang thai dong.
        if (animator)
            animator.SetBool(Open, false);
    }

    /// <summary>Nguoi choi dang dung trong vung cua hoac du gan de mo.</summary>
    public bool IsPlayerNear(Transform player)
    {
        if (playerInside)
            return true;
        if (!player)
            return false;

        parts ??= GetComponentsInChildren<Collider>(true);
        Vector3 body = player.position + Vector3.up * 0.9f;
        foreach (Collider part in parts)
        {
            if (part && part.enabled && part.gameObject.activeInHierarchy &&
                Vector3.Distance(part.ClosestPoint(body), body) <= openDistance)
                return true;
        }
        return Vector3.Distance(player.position, transform.position) <= openDistance;
    }

    /// <summary>Mo cua bang chia khoa, sau completeDelay giay thi qua man.</summary>
    public void OpenWithKey()
    {
        if (opened)
            return;
        opened = true;
        if (animator)
            animator.SetBool(Open, true);
        StartCoroutine(CompleteAfterOpen());
    }

    private IEnumerator CompleteAfterOpen()
    {
        yield return new WaitForSeconds(completeDelay);
        Nhi_MagicStoneMission.Instance?.CompleteDoor();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<Nhi_PlayerController>())
            playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<Nhi_PlayerController>())
            playerInside = false;
    }

    private void OnDisable() => playerInside = false;
}
