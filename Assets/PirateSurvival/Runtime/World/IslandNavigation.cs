using UnityEngine;
using UnityEngine.AI;

namespace PirateSurvival
{
    public class IslandNavigation : MonoBehaviour
    {
        public NavMeshData data;NavMeshDataInstance instance;
        void OnEnable(){if(data!=null){NavMesh.RemoveAllNavMeshData();instance=NavMesh.AddNavMeshData(data);}}
        void OnDisable(){if(instance.valid)instance.Remove();}
    }
}
