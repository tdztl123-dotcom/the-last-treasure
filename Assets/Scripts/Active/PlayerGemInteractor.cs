using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerGemInteractor : MonoBehaviour
{
    public PuzzleGem[] gems;
    public InputAction interact;
    public float interactDistance = 2f;

    private void OnEnable()
    {
        interact.Enable();
    }

    private void OnDisable()
    {
        interact.Disable();
    }

    private void Update()
    {
        if (interact.WasPressedThisFrame())
        {
            var gem = FindNearbyGem();
            if (gem != null)
                gem.ha_activate();
        }
    }

    internal PuzzleGem FindNearbyGem()
    {
        PuzzleGem closestGem = null;
        float closestDistance = interactDistance;

        foreach (PuzzleGem gem in gems)
        {
            if (gem == null || !gem.isActiveAndEnabled)
                continue;

            // The player interacts from the ground beside the pillar.
            Vector3 gemPosition = gem.transform.position;
            gemPosition.y = transform.position.y;
            float distance = Vector3.Distance(transform.position, gemPosition);

            if (distance <= closestDistance)
            {
                closestDistance = distance;
                closestGem = gem;
            }
        }

        return closestGem;
    }
}
