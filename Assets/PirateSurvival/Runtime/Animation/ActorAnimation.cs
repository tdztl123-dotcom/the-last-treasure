using UnityEngine;

namespace PirateSurvival
{
    [DefaultExecutionOrder(25)]
    public class ActorAnimation : MonoBehaviour
    {
        public Animator animator;
        public bool detailedLocomotion;
        public float walkCycleLength=1.016667f,runCycleLength=.6f;
        float moveIntent,groundUntil,lastYaw;bool hasIntent,wasMoving;string groundState="";
        Transform head,hips;float actionUntil,waterPitch,targetWaterPitch,waterSpeed;string current="";bool swimming;
        public Vector3 AirwayPosition{get{CacheBones();return head!=null?head.position+Vector3.up*.08f:transform.position+Vector3.up*1.55f;}}
        public string CurrentState{get{return current;}}
        void Awake(){CacheBones();lastYaw=transform.parent!=null?transform.parent.eulerAngles.y:transform.eulerAngles.y;if(animator!=null)animator.enabled=true;}
        public void SetMoveIntent(float speed){moveIntent=speed;hasIntent=true;}
        public void ResetMovement(){wasMoving=false;hasIntent=false;groundUntil=0;groundState="";}
        void CacheBones()
        {
            if(head!=null&&hips!=null)return;
            foreach(var bone in GetComponentsInChildren<Transform>(true)){if(bone.name=="Head")head=bone;else if(bone.name=="Hips")hips=bone;}
        }
        public void Action(string state,float duration)
        {
            if(animator==null||(swimming&&state!="Death"))return;
            if(state=="Death")swimming=false;groundUntil=0;groundState="";
            actionUntil=Time.time+duration;current=state;animator.CrossFadeInFixedTime(state,state=="Land"?.10f:.12f);
        }
        public void SetSwimmingVelocity(Vector3 velocity)
        {
            float horizontal=new Vector2(velocity.x,velocity.z).magnitude;
            // Buoyancy must not blend a stationary swimmer into the horizontal crawl.
            waterSpeed=horizontal;
            targetWaterPitch=horizontal>.35f?-Mathf.Atan2(velocity.y,horizontal)*Mathf.Rad2Deg:0;
            targetWaterPitch=Mathf.Clamp(targetWaterPitch,-26,28);
        }
        public void Locomotion(float speed,bool swim,bool grounded,bool aim,bool block)
        {
            if(animator==null)return;
            bool changedWater=swimming!=swim;swimming=swim;
            // Keep the locomotion blend updated through attacks and landings. Water interrupts
            // a jump/attack gracefully; it does not leave the swimmer stuck in a ground action.
            float targetSpeed=swim?waterSpeed:speed;
            animator.SetFloat("Speed",targetSpeed,targetSpeed>animator.GetFloat("Speed")?.10f:.14f,Time.deltaTime);
            if(detailedLocomotion)
            {
                float yaw=transform.parent!=null?transform.parent.eulerAngles.y:transform.eulerAngles.y;
                float turn=speed>.2f?Mathf.Clamp(Mathf.DeltaAngle(lastYaw,yaw)/Mathf.Max(.001f,Time.deltaTime)/160,-1,1):0;
                lastYaw=yaw;animator.SetFloat("Turn",turn,.16f,Time.deltaTime);
            }
            if(changedWater)actionUntil=0;
            if(Time.time<actionUntil)return;
            bool hasWater=animator.HasState(0,Animator.StringToHash("Water"));
            string state=swim?(hasWater?"Water":speed>.2f?"Swim":"Float"):!grounded?"Fall":block?"Block":aim?"Aim":"Locomotion";
            if(detailedLocomotion&&state=="Locomotion")
            {
                bool moving=hasIntent?moveIntent>.12f:speed>.2f;
                string transition="";
                if(moving&&!wasMoving&&speed<.8f)transition=moveIntent>3?"StartRun":"StartWalk";
                else if(!moving&&wasMoving&&speed>.12f)
                {
                    float phase=Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime,1);
                    int footPhase=Mathf.RoundToInt(phase*4)%4;
                    transition=(speed>3?"Run":"")+new[]{"StopLeft","StopLeftPassing","StopRight","StopRightPassing"}[footPhase];
                }
                wasMoving=moving;
                if(transition!="")
                {
                    groundState=transition;groundUntil=Time.time+(transition.StartsWith("Start")?.30f:transition.StartsWith("RunStop")?.42f:.36f);
                    animator.CrossFadeInFixedTime(transition,.16f,0,0);current=transition;return;
                }
                if(Time.time<groundUntil)return;
                if(groundState!="")
                {
                    float offset=groundState.StartsWith("Start")?.30f:0;
                    animator.CrossFadeInFixedTime("Locomotion",.16f,0,offset);current="Locomotion";groundState="";return;
                }
            }
            else if(detailedLocomotion){groundUntil=0;groundState="";wasMoving=false;}
            if(state!=current){animator.CrossFadeInFixedTime(state,changedWater?.32f:state=="Locomotion"?.20f:.18f);current=state;}
        }
        void LateUpdate()
        {
            if(!swimming||animator==null||!animator.enabled)return;
            CacheBones();if(hips==null)return;
            waterPitch=Mathf.Lerp(waterPitch,targetWaterPitch,1-Mathf.Exp(-Time.deltaTime*5));
            float weight=Mathf.Clamp01(waterSpeed/1.1f);
            hips.rotation=Quaternion.AngleAxis(waterPitch*weight,transform.right)*hips.rotation;
        }
    }
}
