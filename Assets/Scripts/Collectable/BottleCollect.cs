using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class BottleCollect : MonoBehaviour
{
    private bool collected;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        var playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth == null || !playerHealth.TryRestoreFullHealth()) return;

        collected = true;
        HarborAudio.PlayAt(HarborAudio.Cue.Heal, transform);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
