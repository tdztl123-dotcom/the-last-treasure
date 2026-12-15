using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PirateSurvival
{
    // Runs on a temporary Play Mode object; measures the final pose after Humanoid IK.
    public class MotionFlowProbe : MonoBehaviour
    {
        public bool done;public string result="Running";
        readonly List<string> checks=new List<string>();readonly HashSet<string> seen=new HashSet<string>();
        SurvivorMotor player;GameObject floor;OrbitCamera cameraRig;float oldCapture;
        Transform[] bones;Quaternion[] previous;float previousHip;bool sampled;
        float segmentMax,hipStep;int lostGround;
        IEnumerator Start()
        {
            var s=IslandSession.Main;player=s.player;s.persistenceEnabled=false;
            foreach(var e in s.enemies)e.gameObject.SetActive(false);
            s.InventoryOpen=s.JournalOpen=s.Paused=false;s.openPuzzle=null;
            oldCapture=Time.captureDeltaTime;Time.captureDeltaTime=1f/60;
            cameraRig=player.cameraRig;cameraRig.enabled=false;cameraRig.transform.rotation=Quaternion.identity;
            player.automatedInput=true;player.automatedMove=Vector2.zero;player.automatedSprint=false;
            floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Temporary motion continuity floor";floor.transform.position=new Vector3(-300,10,-300);floor.transform.localScale=new Vector3(80,1,80);
            player.Teleport(new Vector3(-300,10.55f,-300));player.transform.rotation=Quaternion.identity;
            var a=player.animationRig.animator;
            bones=new[]{HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot}.Select(a.GetBoneTransform).ToArray();
            previous=new Quaternion[bones.Length];yield return new WaitForSeconds(.8f);
            yield return Segment("walk start",Vector2.up,false,.65f,false);
            yield return Segment("steady walk",Vector2.up,false,2.2f,true);
            yield return Segment("walk stop",Vector2.zero,false,.9f,false);
            yield return Segment("slow walk",Vector2.up*.51f,false,1.2f,false);
            yield return Segment("jog",Vector2.up*.62f,true,1.2f,false);
            yield return Segment("run",Vector2.up,true,1.4f,false);
            yield return Segment("right turn",Vector2.right,true,1.1f,false);
            yield return Segment("left turn",Vector2.left,true,1.1f,false);
            yield return Segment("run stop",Vector2.zero,false,.9f,false);
            Check(seen.Contains("StartWalk")&&seen.Any(n=>n.StartsWith("Stop"))&&seen.Any(n=>n.StartsWith("RunStop")),"separate walk/run start and phase-matched stop clips play");
            Check(player.combat.weapon==-1&&!player.combat.sword.activeSelf,"movement keeps starting hands empty");
            Check(player.animationRig.animator.enabled&&player.animationRig.animator.isHuman,"Captain mesh is driven by the enabled Humanoid Animator");
            result=string.Join("\n",checks);done=true;Debug.Log(result);
            Time.captureDeltaTime=oldCapture;cameraRig.enabled=true;player.automatedMove=Vector2.zero;player.automatedSprint=false;player.Teleport(new Vector3(-38,1.55f,-50));Destroy(floor);
        }
        IEnumerator Segment(string label,Vector2 input,bool sprint,float duration,bool steady)
        {
            player.automatedMove=input;player.automatedSprint=sprint;segmentMax=hipStep=0;lostGround=0;
            float until=Time.time+duration;
            while(Time.time<until)
            {
                yield return null;
                seen.Add(player.animationRig.CurrentState);
                var hip=player.animationRig.animator.GetBoneTransform(HumanBodyBones.Hips);
                float y=player.transform.InverseTransformPoint(hip.position).y;
                if(sampled)
                {
                    for(int i=0;i<bones.Length;i++)segmentMax=Mathf.Max(segmentMax,Quaternion.Angle(previous[i],bones[i].localRotation));
                    hipStep=Mathf.Max(hipStep,Mathf.Abs(y-previousHip));
                }
                for(int i=0;i<bones.Length;i++)previous[i]=bones[i].localRotation;
                previousHip=y;sampled=true;if(!player.Grounded)lostGround++;
            }
            Check(segmentMax<(steady?18:24)&&hipStep<.045f&&lostGround==0,label+": final leg pose peak "+segmentMax.ToString("F2")+" deg/frame, hip step "+hipStep.ToString("F4")+"m, airborne glitches "+lostGround);
        }
        void Check(bool pass,string description){checks.Add((pass?"PASS ":"FAIL ")+description);}
        void OnDestroy(){Time.captureDeltaTime=oldCapture;if(cameraRig!=null)cameraRig.enabled=true;if(floor!=null)Destroy(floor);}
    }
}
