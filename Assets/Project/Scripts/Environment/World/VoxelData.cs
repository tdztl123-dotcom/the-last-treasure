using UnityEngine;

public static class VoxelData
{
    public static int ChunkWidth = 16;
    public static int ChunkHeight = 16;

    public static Vector3[] voxelVerts = new Vector3[8]
    {
        new Vector3(0,0,0),
        new Vector3(1,0,0),
        new Vector3(1,1,0),
        new Vector3(0,1,0),
        new Vector3(0,0,1),
        new Vector3(1,0,1),
        new Vector3(1,1,1),
        new Vector3(0,1,1)
    };

    public static int[,] voxelTris = new int[6,4]
    {
        {0,3,1,2}, // back
        {5,6,4,7}, // front
        {3,7,2,6}, // top
        {1,5,0,4}, // bottom
        {4,7,0,3}, // left
        {1,2,5,6}  // right
    };
}