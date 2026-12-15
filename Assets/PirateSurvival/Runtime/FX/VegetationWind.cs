using UnityEngine;

namespace PirateSurvival
{
    // Animation is evaluated on the GPU, including the shadow pass. No per-frame plant scripts.
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public class VegetationWind : MonoBehaviour
    {
        public float amplitude=.12f,flutter=.025f,phase;
        void OnEnable(){Apply();}
        public void Apply()
        {
            var filter=GetComponent<MeshFilter>();var renderer=GetComponent<MeshRenderer>();
            if(filter.sharedMesh==null)return;
            var bounds=filter.sharedMesh.bounds;
            var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
            block.SetFloat("_WindBase",bounds.min.y);block.SetFloat("_WindHeight",bounds.size.y);
            block.SetFloat("_WindAmplitude",amplitude);block.SetFloat("_WindFlex",flutter);block.SetFloat("_WindSeed",phase);
            renderer.SetPropertyBlock(block);
            bounds.Expand(new Vector3((amplitude*1.5f+flutter)*2,0,(amplitude*1.5f+flutter)*2));
            renderer.localBounds=bounds;
        }
        void OnDisable(){var renderer=GetComponent<MeshRenderer>();renderer.SetPropertyBlock(null);renderer.ResetLocalBounds();}
    }
}
