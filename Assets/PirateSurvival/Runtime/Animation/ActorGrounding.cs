using UnityEngine;

namespace PirateSurvival
{
    [DefaultExecutionOrder(90)]
    public class ActorGrounding : MonoBehaviour
    {
        public ActorAnimation rig;
        public SurvivorMotor actor;
        public float baseOffset, soleHeight=.06f;
        public Quaternion leftFootRest=Quaternion.identity,rightFootRest=Quaternion.identity;
        readonly RaycastHit[] hits=new RaycastHit[32];
        readonly RaycastHit[] floors=new RaycastHit[2];
        readonly bool[] supported=new bool[2];
        readonly float[] gaps=new float[2],contact=new float[2];
        float pelvisOffset,pelvisVelocity,stepAt;
        readonly float[] contactVelocity=new float[2];
        SkinnedMeshRenderer soleRenderer;Vector3[] meshVertices;BoneWeight[] skinWeights;Matrix4x4[] bindPoses,skinMatrices;Transform[] skinBones;int[] soleVertices;byte[] soleSides;
        readonly Vector3[] lowest=new Vector3[2];
        bool leftStep;

        void CacheSoles()
        {
            if(soleRenderer!=null&&soleRenderer.gameObject.activeInHierarchy)return;
            soleRenderer=GetComponentInChildren<SkinnedMeshRenderer>();if(soleRenderer==null)return;
            var mesh=soleRenderer.sharedMesh;meshVertices=mesh.vertices;skinWeights=mesh.boneWeights;bindPoses=mesh.bindposes;skinBones=soleRenderer.bones;skinMatrices=new Matrix4x4[skinBones.Length];
            var indices=new System.Collections.Generic.List<int>();var sides=new System.Collections.Generic.List<byte>();
            for(int i=0;i<skinWeights.Length;i++){string n=skinBones[skinWeights[i].boneIndex0].name;if(n.StartsWith("Ankle_")||n.StartsWith("Ball_")||n.StartsWith("Toes_")){indices.Add(i);sides.Add((byte)(n.EndsWith("_L")?0:1));}}
            soleVertices=indices.ToArray();soleSides=sides.ToArray();
        }
        float VisibleSupportGap()
        {
            CacheSoles();if(soleRenderer==null||soleVertices.Length==0)return float.MaxValue;
            lowest[0]=lowest[1]=new Vector3(0,float.MaxValue,0);
            for(int i=0;i<skinBones.Length;i++)skinMatrices[i]=skinBones[i].localToWorldMatrix*bindPoses[i];
            for(int k=0;k<soleVertices.Length;k++)
            {
                int index=soleVertices[k];
                var w=skinWeights[index];var v=meshVertices[index];
                Vector3 world=skinMatrices[w.boneIndex0].MultiplyPoint3x4(v)*w.weight0;
                if(w.weight1>0)world+=skinMatrices[w.boneIndex1].MultiplyPoint3x4(v)*w.weight1;
                if(w.weight2>0)world+=skinMatrices[w.boneIndex2].MultiplyPoint3x4(v)*w.weight2;
                if(w.weight3>0)world+=skinMatrices[w.boneIndex3].MultiplyPoint3x4(v)*w.weight3;
                int side=soleSides[k];
                if(world.y<lowest[side].y)lowest[side]=world;
            }
            float gap=float.MaxValue;
            for(int i=0;i<2;i++){RaycastHit floor;if(lowest[i].y<float.MaxValue&&Ground(lowest[i]+Vector3.up*.5f,out floor))gap=Mathf.Min(gap,lowest[i].y-floor.point.y);}
            return gap;
        }

        void OnAnimatorIK(int layer)
        {
            if(rig==null||rig.animator==null||!rig.animator.isHuman||actor==null)return;
            var animator=rig.animator;
            bool grounded=actor.Grounded&&!actor.Swimming&&!actor.Dead&&actor.Velocity.y<1;
            float minGap=float.MaxValue;
            for(int i=0;i<2;i++)
            {
                var foot=animator.GetBoneTransform(i==0?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
                supported[i]=grounded&&Ground(foot.position+Vector3.up*.5f,out floors[i]);
                if(!supported[i])continue;
                gaps[i]=foot.position.y-floors[i].point.y-soleHeight;
                minGap=Mathf.Min(minGap,gaps[i]);
            }
            // Follow the support foot; preserve the swing foot and evaluate inside Humanoid IK.
            float supportGap=minGap;
            if(actor.Speed<.2f&&supported[0]&&supported[1])supportGap=Mathf.Max(gaps[0],gaps[1]);
            if(actor.Speed>.2f){float visibleGap=VisibleSupportGap();if(visibleGap!=float.MaxValue)supportGap=visibleGap;}
            float wanted=minGap==float.MaxValue?0:Mathf.Clamp(-supportGap+.004f,actor.Speed>.2f?-.20f:-.42f,actor.Speed>.2f?.20f:.16f);
            pelvisOffset=Mathf.SmoothDamp(pelvisOffset,wanted,ref pelvisVelocity,actor.Speed>.2f?.07f:.11f,3,Time.deltaTime);
            if(grounded)animator.bodyPosition+=Vector3.up*pelvisOffset;
            bool uneven=supported[0]&&supported[1]&&(Mathf.Abs(floors[0].point.y-floors[1].point.y)>.035f||floors[0].normal.y<.98f||floors[1].normal.y<.98f);
            float terrainWeight=uneven?.65f:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,.08f,actor.Speed));
            for(int i=0;i<2;i++)
            {
                var goal=i==0?AvatarIKGoal.LeftFoot:AvatarIKGoal.RightFoot;
                float weight=supported[i]?(actor.Speed<.2f?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.11f,.025f,gaps[i]-minGap))):0;
                contact[i]=Mathf.SmoothDamp(contact[i],weight*terrainWeight,ref contactVelocity[i],.07f,10,Time.deltaTime);
                animator.SetIKPositionWeight(goal,contact[i]);animator.SetIKRotationWeight(goal,actor.Speed>.2f?0:contact[i]);
                var hint=i==0?AvatarIKHint.LeftKnee:AvatarIKHint.RightKnee;
                var knee=animator.GetBoneTransform(i==0?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
                animator.SetIKHintPositionWeight(hint,contact[i]);animator.SetIKHintPosition(hint,knee.position+actor.transform.forward*.3f);
                if(!supported[i])continue;
                var foot=animator.GetBoneTransform(i==0?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
                var at=foot.position;at.y=floors[i].point.y+soleHeight+.004f;
                animator.SetIKPosition(goal,at);
                var forward=Vector3.ProjectOnPlane(animator.GetIKRotation(goal)*Vector3.forward,floors[i].normal).normalized;
                if(forward.sqrMagnitude<.1f)forward=Vector3.ProjectOnPlane(actor.transform.forward,floors[i].normal).normalized;
                animator.SetIKRotation(goal,Quaternion.LookRotation(forward,floors[i].normal));
            }
            if(grounded&&actor.Speed>1&&Time.time>stepAt)
            {
                stepAt=Time.time+(actor.Speed>4?.30f:.51f); // nửa chu kỳ chạy (.6s) / đi bộ (1.017s) để bước chân khớp animationleftStep=!leftStep;
                var session=IslandSession.Main;
                if(session!=null&&supported[leftStep?0:1])session.effects.Emit(floors[leftStep?0:1].point,IslandEffect.Footstep);
            }
        }
        bool Ground(Vector3 from,out RaycastHit result)
        {
            int count=Physics.RaycastNonAlloc(from,Vector3.down,hits,1.4f,~((1<<28)|(1<<29)),QueryTriggerInteraction.Ignore);
            float nearest=float.MaxValue;result=new RaycastHit();bool found=false;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                if(hit.collider.transform.IsChildOf(actor.transform)||hit.normal.y<.5f||hit.distance>=nearest||hit.collider.GetComponentInParent<IslandInteraction>()!=null)continue;
                result=hit;nearest=hit.distance;found=true;
            }
            return found;
        }
        public static void Solve(Transform upper,Transform lower,Transform end,Vector3 target,Vector3 pole)
        {
            Vector3 origin=upper.position;float a=Vector3.Distance(origin,lower.position),b=Vector3.Distance(lower.position,end.position);Vector3 direction=target-origin;float distance=Mathf.Clamp(direction.magnitude,.01f,a+b-.0001f);direction.Normalize();Vector3 bend=Vector3.ProjectOnPlane(pole,direction).normalized;if(bend.sqrMagnitude<.1f)bend=Vector3.ProjectOnPlane(Vector3.forward,direction).normalized;float along=(a*a+distance*distance-b*b)/(2*distance);float height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));Vector3 joint=origin+direction*along+bend*height;
            upper.rotation=Quaternion.FromToRotation(lower.position-origin,joint-origin)*upper.rotation;lower.rotation=Quaternion.FromToRotation(end.position-lower.position,target-lower.position)*lower.rotation;
        }
    }
}
