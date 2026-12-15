using System.Collections.Generic;
using UnityEngine;
using MapStudio3D.Core;

namespace PirateSurvival
{
    public class SurvivalPerformance : MonoBehaviour
    {
        public Transform mapRoot;public float foliageDistance=75,smallPropDistance=60;
        /// <summary>Renderer không bao giờ bị ẩn theo khoảng cách (vật câu đố bị dời chỗ lúc chạy).</summary>
        public static readonly HashSet<Renderer> Exempt=new HashSet<Renderer>();
        CullingGroup culling;Renderer[] renderers;BoundingSphere[] spheres;
        void Start()
        {
            var map=mapRoot.GetComponent<MapRoot>();var batch=new List<GameObject>();var culled=new List<Renderer>();
            // Các vật câu đố có di chuyển/xoay (kiện hàng, trụ đá, pháo, bánh lái, rương) không được gộp static batch,
            // nếu không mesh đã gộp đứng yên trong khi transform đổi → nhìn như "không nhúc nhích".
            var animated=new List<Transform>();
            foreach(var p in FindObjectsByType<IslandPuzzle>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(p.mechanisms!=null)animated.AddRange(p.mechanisms);if(p.cargo!=null)animated.AddRange(p.cargo);
                if(p.site!=null){if(p.site.rewardAnchor!=null)animated.Add(p.site.rewardAnchor);if(p.site.gateAnchor!=null)animated.Add(p.site.gateAnchor);}
            }
            foreach(var r in mapRoot.GetComponentsInChildren<MeshRenderer>())
            {
                bool puzzlePart=false;foreach(var t in animated)if(t!=null&&r.transform.IsChildOf(t)){puzzlePart=true;break;}
                if(puzzlePart)continue;
                var support=r.GetComponentInParent<MapSupport>();bool moving=support!=null&&support.movable;
                if(!moving&&r.GetComponent<MeshFilter>()!=null&&r.GetComponent<MeshFilter>().sharedMesh!=null&&r.GetComponent<MeshFilter>().sharedMesh.isReadable)batch.Add(r.gameObject);
                if(r.transform.IsChildOf(map.foliageParent)||(r.transform.IsChildOf(map.propsParent)&&r.bounds.size.magnitude<4))culled.Add(r);
            }
            StaticBatchingUtility.Combine(batch.ToArray(),mapRoot.gameObject);
            renderers=culled.ToArray();spheres=new BoundingSphere[renderers.Length];for(int i=0;i<spheres.Length;i++)spheres[i]=new BoundingSphere(renderers[i].bounds.center,renderers[i].bounds.extents.magnitude);
            culling=new CullingGroup();culling.targetCamera=IslandSession.Main.player.cameraRig.GetComponent<Camera>();culling.SetDistanceReferencePoint(IslandSession.Main.player.transform);culling.SetBoundingDistances(new[]{foliageDistance});culling.SetBoundingSpheres(spheres);culling.SetBoundingSphereCount(spheres.Length);culling.onStateChanged=StateChanged;
        }
        void StateChanged(CullingGroupEvent e){var r=renderers[e.index];if(r==null)return;if(Exempt.Contains(r)){r.enabled=true;return;}r.enabled=e.isVisible&&e.currentDistance==0;}
        void OnDestroy(){if(culling!=null)culling.Dispose();}
    }
}
