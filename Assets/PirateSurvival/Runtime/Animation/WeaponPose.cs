using System.Linq;
using UnityEngine;

namespace PirateSurvival
{
    [DefaultExecutionOrder(110)]
    public class WeaponPose : MonoBehaviour
    {
        public SurvivorCombat combat;public Transform hand,upperArm,elbow;
        [Header("Cutlass grip calibration")]
        public bool swordGripCalibrated;
        public Vector3 swordMeshGrip=new Vector3(0,-.025f,0);
        public Vector3 swordPalmLocal;
        public Quaternion swordMountLocal=Quaternion.identity;
        public Vector3 SwordGripWorld{get{return combat!=null&&combat.sword!=null?combat.sword.transform.TransformPoint(swordMeshGrip):Vector3.zero;}}
        public Vector3 SwordPalmWorld{get{return hand!=null?hand.TransformPoint(swordPalmLocal):Vector3.zero;}}
        public Vector3 SwordBladeDirection{get{return combat!=null&&combat.sword!=null?combat.sword.transform.TransformDirection(Vector3.up).normalized:Vector3.up;}}
        IslandItemUse itemUse;Transform head;
        readonly RaycastHit[] hits=new RaycastHit[32];
        void Awake(){if(combat==null)combat=GetComponent<SurvivorCombat>();itemUse=GetComponent<IslandItemUse>();var bones=GetComponentsInChildren<Transform>(true);head=bones.First(t=>t.name=="Head");if(hand==null)hand=bones.First(t=>t.name=="Hand_R");if(upperArm==null)upperArm=bones.First(t=>t.name=="Shoulder_R");if(elbow==null)elbow=bones.First(t=>t.name=="Elbow_R");}
        void LateUpdate()
        {
            ApplySwordGrip();
            if(itemUse!=null&&itemUse.Busy)
            {
                float weight=Mathf.SmoothStep(0,1,Mathf.Clamp01(itemUse.Progress/.3f))*Mathf.SmoothStep(0,1,Mathf.Clamp01((1-itemUse.Progress)/.15f));
                Vector3 target=itemUse.ItemId=="bandage"?transform.position+transform.forward*.25f+Vector3.up*1.05f:head.position+transform.forward*.09f-Vector3.up*.09f;
                ActorGrounding.Solve(upperArm,elbow,hand,Vector3.Lerp(hand.position,target,weight),transform.right-Vector3.up*.3f);hand.rotation=Quaternion.Slerp(hand.rotation,Quaternion.LookRotation(transform.forward,Vector3.up),weight);return;
            }
            if(combat==null||combat.weapon!=1||combat.motor.Swimming||combat.motor.Dead||!combat.Aiming)return;
            var camera=combat.motor.cameraRig.transform;Vector3 at=camera.position+camera.forward*90;float distance=90;int count=Physics.RaycastNonAlloc(camera.position,camera.forward,hits,90,~(1<<28),QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(!hits[i].collider.transform.IsChildOf(transform)&&hits[i].distance<distance){distance=hits[i].distance;at=hits[i].point;}
            Vector3 direction=(at-upperArm.position).normalized;Vector3 grip=upperArm.position+direction*.5f+transform.right*.04f;
            ActorGrounding.Solve(upperArm,elbow,hand,grip,transform.right-Vector3.up*.5f);
            var desired=Quaternion.LookRotation((at-hand.position).normalized,Vector3.up);
            hand.rotation=desired*Quaternion.Inverse(combat.pistol.transform.localRotation);
        }
        // The mesh origin is at the guard; its actual grip lies below it. Keep that point
        // inside the palm while the animated wrist drives the entire sword through a swing.
        public void ApplySwordGrip()
        {
            if(!swordGripCalibrated||combat==null||combat.sword==null||hand==null)return;
            var sword=combat.sword.transform;
            if(sword.parent!=hand)return;
            sword.localRotation=swordMountLocal;
            sword.localPosition=swordPalmLocal-swordMountLocal*Vector3.Scale(swordMeshGrip,sword.localScale);
        }
    }
}
