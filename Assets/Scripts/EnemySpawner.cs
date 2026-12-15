using UnityEngine;
using UnityEngine.AI;

public class EnemySpawner : MonoBehaviour
{
    public GameObject enemyPrefab;
    public Transform spawnPoint;
    private bool harborEnemySpawned;

    private void Start()
    {
        ha_spawnEnemy();
    }

    public void ha_spawnEnemy()
    {
        bool isHarbor = gameObject.scene.path == HAAdventureFlow.ScenePath;
        if (isHarbor && harborEnemySpawned) return;

        if (enemyPrefab == null || spawnPoint == null)
        {
            Debug.LogWarning("Chưa gán prefab hoặc điểm sinh quái.");
            return;
        }

        Vector3 spawnPosition = spawnPoint.position;
        var agent = enemyPrefab.GetComponentInChildren<NavMeshAgent>();
        if (isHarbor && agent != null)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            var offset = spawnPoint.rotation * Quaternion.Inverse(enemyPrefab.transform.rotation) * (agent.transform.position - enemyPrefab.transform.position);
            var probe = spawnPosition + offset;
            if (Physics.Raycast(probe + Vector3.up * 80f, Vector3.down, out var ground, 160f, ~0, QueryTriggerInteraction.Ignore)
                && !NavMesh.SamplePosition(probe, out _, 3f, filter))
                probe.y = ground.point.y;
            if (NavMesh.SamplePosition(probe, out var hit, 16f, filter))
                spawnPosition = hit.position - offset;
            else
            {
                Debug.LogWarning("Không tìm thấy đường đi tại điểm sinh " + spawnPoint.name, this);
                return;
            }
        }

        if (isHarbor) harborEnemySpawned = true;
        Instantiate(
            enemyPrefab,
            spawnPosition,
            spawnPoint.rotation
        );
    }
}   