using UnityEngine;
using System.Collections.Generic;

public class Tuan_GayDameTUAN : MonoBehaviour
{
    [Header("Enemy")]
    public Tuan_EnemyTuan enemyAI;

    [Header("Sát thương")]
    public float damageInterval = 0.8f;

    // Lưu thời điểm đánh tiếp theo của từng Player
    private Dictionary<Tuan_nhanvat, float> nextDamageTime =
        new Dictionary<Tuan_nhanvat, float>();

    private void Start()
    {
        if (enemyAI == null)
            enemyAI = GetComponentInParent<Tuan_EnemyTuan>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (enemyAI == null)
            return;

        // Chỉ gây sát thương khi Enemy đang tấn công
        if (enemyAI.animator == null ||
            !enemyAI.animator.GetBool(enemyAI.attackParameter))
            return;

        // Tìm script máu trên Player hoặc object cha
        Tuan_nhanvat player = other.GetComponentInParent<Tuan_nhanvat>();

        if (player == null)
            return;

        // Không đánh Player đã chết
        if (player.IsDead)
            return;

        // Kiểm tra thời gian giữa hai lần gây sát thương
        if (nextDamageTime.ContainsKey(player))
        {
            if (Time.time < nextDamageTime[player])
                return;
        }

        // Gây sát thương
        player.TakeDamage();

        // Đặt thời gian cho lần đánh tiếp theo
        nextDamageTime[player] = Time.time + damageInterval;

        Debug.Log("Vũ khí Enemy đã đánh trúng Player!");
    }
}
