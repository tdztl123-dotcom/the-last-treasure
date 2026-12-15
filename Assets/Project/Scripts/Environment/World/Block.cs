using UnityEngine;

public abstract class Block : MonoBehaviour
{
    public Vector3 position;
    public Material material;

    public void RemoveBlock()
    {
        WorldGenerator world = WorldGenerator.Instance;

        // remove khỏi list
        world.worldObjects.Remove(this);

        // destroy block
        Destroy(gameObject);

        // rebuild merged mesh
        world.RebuildMergedMesh();
    }
}