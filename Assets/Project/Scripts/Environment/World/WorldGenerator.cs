using System.Collections.Generic;
using UnityEngine;

public class WorldGenerator : Singleton<WorldGenerator>
{
    public List<Block> worldObjects = new List<Block>();
    public GameObject blockPrefab;
    public Transform blockParent;

    public GameObject mergeBlockObject;

    public int width = 20;
    public int length = 20;
    public int height = 5;

    void Start()
    {
        GenerateWorld();
        mergeBlockObject = MergeMesh();
    }

    void GenerateWorld()
    {
        float scale = 0.1f;

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < length; z++)
            {
                float noise = Mathf.PerlinNoise(x * scale, z * scale);
                int terrainHeight = Mathf.FloorToInt(noise * height);

                for (int y = 0; y < terrainHeight; y++)
                {
                    Vector3 pos = new Vector3(x, y, z);

                    var obj = Instantiate(blockPrefab, pos, Quaternion.identity, blockParent);
                    var block = obj.GetComponent<Block>();

                    block.position = pos;
                    worldObjects.Add(block);
                }
            }
        }
    }

    public GameObject MergeMesh()
    {
        // nếu đã có mesh cũ thì xóa
        if (mergeBlockObject != null)
        {
            Destroy(mergeBlockObject);
        }

        MeshFilter[] meshFilters = blockParent.GetComponentsInChildren<MeshFilter>();

        CombineInstance[] combine = new CombineInstance[meshFilters.Length];

        for (int i = 0; i < meshFilters.Length; i++)
        {
            combine[i].mesh = meshFilters[i].sharedMesh;
            combine[i].transform = meshFilters[i].transform.localToWorldMatrix;
        }

        mergeBlockObject = new GameObject("MergedWorld");
        mergeBlockObject.transform.position = Vector3.zero;

        MeshFilter mf = mergeBlockObject.AddComponent<MeshFilter>();
        MeshRenderer mr = mergeBlockObject.AddComponent<MeshRenderer>();

        Mesh combinedMesh = new Mesh();
        combinedMesh.CombineMeshes(combine);

        mf.mesh = combinedMesh;

        // copy material
        mr.material = meshFilters[0].GetComponent<MeshRenderer>().sharedMaterial;

        // disable old blocks
        blockParent.gameObject.SetActive(false);

        return mergeBlockObject;
    }
    
    public void RebuildMergedMesh()
    {
        if (mergeBlockObject != null)
        {
            Destroy(mergeBlockObject);
            mergeBlockObject = null;
        }

        blockParent.gameObject.SetActive(true);

        mergeBlockObject = MergeMesh();
    }
}