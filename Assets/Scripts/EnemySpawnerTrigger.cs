using UnityEngine;

public class EnemySpawnTrigger : MonoBehaviour
{
    public EnemySpawner spawner;

    private bool hasSpawned;

    private void OnTriggerEnter(Collider other)
    {
        if (hasSpawned)
        {
            return;
        }

        Move player = other.GetComponentInParent<Move>();

        if (player == null)
        {
            return;
        }

        if (spawner == null ||
            spawner.enemyPrefab == null ||
            spawner.spawnPoint == null)
        {
            Debug.LogWarning("Chưa cấu hình đủ EnemySpawner.");
            return;
        }

        spawner.ha_spawnEnemy();
        hasSpawned = true;
    }
}