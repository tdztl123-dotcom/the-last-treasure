using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PirateSurvival
{
    // Temporary Play Mode diagnostic; never attached to the saved scene.
    public class HumanoidMotionProbe : MonoBehaviour
    {
        public bool done;public string result="Running";
        readonly List<string> checks=new List<string>();
        SurvivorMotor player;SkinnedMeshRenderer skin;Mesh mesh;int[] boots;
        IEnumerator Start()
        {
            var s=IslandSession.Main;player=s.player;s.persistenceEnabled=false;
            foreach(var e in s.enemies)e.gameObject.SetActive(false);
            s.InventoryOpen=s.JournalOpen=s.Paused=false;s.openPuzzle=null;
            player.automatedInput=true;player.automatedMove=Vector2.zero;
            skin=player.GetComponentInChildren<SkinnedMeshRenderer>();mesh=new Mesh();
            var weights=skin.sharedMesh.boneWeights;
            boots=Enumerable.Range(0,weights.Length).Where(i=>{string n=skin.bones[weights[i].boneIndex0].name;return n.StartsWith("Ankle_")||n.StartsWith("Ball_")||n.StartsWith("Toes_");}).ToArray();
            Check(player.animationRig.animator.isHuman,"player uses a valid Humanoid avatar");
            Check(player.animationRig.animator.runtimeAnimatorController.animationClips.All(c=>c.humanMotion),"all assigned clips are Humanoid");
            Check(player.combat.weapon==-1&&!player.combat.sword.activeSelf&&!player.combat.pistol.activeSelf,"fresh game starts with empty hands");
            player.combat.Holster(true);player.combat.Holster(false);
            Check(player.combat.weapon==-1&&!player.combat.sword.activeSelf&&!player.combat.pistol.activeSelf,"item holster/restore keeps empty hands");
            player.combat.Equip(0);bool sword=player.combat.sword.activeSelf&&!player.combat.pistol.activeSelf;
            player.combat.Equip(1);bool pistol=player.combat.pistol.activeSelf&&!player.combat.sword.activeSelf;player.combat.Equip(-1);
            Check(sword&&pistol,"weapons remain available through explicit equip");
            #if UNITY_EDITOR
            var mocap=player.animationRig.animator.runtimeAnimatorController.animationClips.Where(c=>UnityEditor.AssetDatabase.GetAssetPath(c).Contains("/Locomotion/")&&UnityEditor.AnimationUtility.GetAnimationClipSettings(c).loopTime).ToArray();
            float seam=0,tangent=0;
            foreach(var clip in mocap)foreach(var binding in UnityEditor.AnimationUtility.GetCurveBindings(clip))
            {
                var keys=UnityEditor.AnimationUtility.GetEditorCurve(clip,binding).keys;
                seam=Mathf.Max(seam,Mathf.Abs(keys[0].value-keys[keys.Length-1].value));
                tangent=Mathf.Max(tangent,Mathf.Abs(keys[0].outTangent-keys[keys.Length-1].inTangent));
            }
            Check(mocap.Length>=5&&seam<.0001f&&tangent<.001f,"ground locomotion loops have continuous pose and velocity");
            #endif
            Check(s.hud.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text=="NguyenThiKimAnh_2023600803"),"author credit is visible in HUD");
            Check(FindObjectsOfType<VegetationWind>().Length>1000,"vegetation wind installed throughout islands");
            Vector3[] places={new Vector3(-38,8,-50),new Vector3(-5,8,-34),new Vector3(0,30,-20)};
            string[] labels={"wooden pier","sand","stair tread"};
            for(int i=0;i<places.Length;i++)
            {
                RaycastHit floor;if(!Floor(places[i],40,out floor)){Check(false,labels[i]+" exists");continue;}
                player.Teleport(floor.point+Vector3.up*.03f);player.transform.rotation=Quaternion.identity;
                yield return new WaitForSeconds(1);
                if(i==0)
                {
                    var a=player.animationRig.animator;var hip=a.GetBoneTransform(HumanBodyBones.Hips);var head=a.GetBoneTransform(HumanBodyBones.Head);
                    var left=a.GetBoneTransform(HumanBodyBones.LeftHand);var right=a.GetBoneTransform(HumanBodyBones.RightHand);
                    Check(head.position.y-hip.position.y>.5f&&hip.position.y-a.GetBoneTransform(HumanBodyBones.LeftFoot).position.y>.65f,"idle keeps an upright human stance");
                    Check(left.position.y<hip.position.y+.2f&&right.position.y<hip.position.y+.2f,"idle arms relax beside the body");
                }
                float min=100,max=-100;
                for(int k=0;k<18;k++){yield return null;float gap=BootGap();min=Mathf.Min(min,gap);max=Mathf.Max(max,gap);yield return new WaitForSeconds(.04f);}
                Check(player.Grounded&&min>-.04f&&max<.055f,labels[i]+" visible sole gap "+min.ToString("F3")+".."+max.ToString("F3")+"m");
            }
            var platform=GameObject.CreatePrimitive(PrimitiveType.Cube);platform.name="Temporary movement test floor";platform.transform.position=new Vector3(-300,10,-300);platform.transform.localScale=new Vector3(40,1,40);
            player.Teleport(new Vector3(-300,10.55f,-300));player.cameraRig.yaw=0;player.cameraRig.pitch=15;yield return new WaitForSeconds(.7f);
            for(int mode=0;mode<2;mode++)
            {
                player.automatedSprint=mode==1;player.automatedMove=Vector2.up;yield return new WaitForSeconds(.5f);
                float min=100,max=-100,total=0;int count=0;
                for(int k=0;k<45;k++){yield return null;float gap=BootGap();min=Mathf.Min(min,gap);max=Mathf.Max(max,gap);total+=Mathf.Abs(gap);count++;yield return new WaitForSeconds(.02f);}
                Check(player.Grounded&&player.Speed>(mode==0?player.config.walkSpeed*.85f:player.config.sprintSpeed*.85f)&&min>-.07f&&max<.13f&&total/count<.055f,(mode==0?"walk":"run")+" support sole gap "+min.ToString("F3")+".."+max.ToString("F3")+"m, mean "+(total/count).ToString("F3"));
            }
            player.automatedMove=Vector2.zero;player.automatedSprint=false;yield return new WaitForSeconds(.4f);
            float start=player.transform.position.y;player.automatedJump=true;yield return null;player.automatedJump=false;
            yield return new WaitForSeconds(.25f);Check(!player.Grounded&&player.transform.position.y>start+.4f,"jump releases grounded IK");
            yield return new WaitForSeconds(1);Check(player.Grounded&&Mathf.Abs(BootGap())<.055f,"landing restores sole contact");Destroy(platform);
            player.Teleport(new Vector3(-45,-1.8f,-77));yield return new WaitForSeconds(2.5f);
            float minHead=100,maxHead=-100;
            for(int k=0;k<50;k++){float h=player.animationRig.AirwayPosition.y-player.waterLevel;minHead=Mathf.Min(minHead,h);maxHead=Mathf.Max(maxHead,h);yield return new WaitForSeconds(.04f);}
            Check(player.Swimming&&minHead>-.14f&&maxHead<.3f,"stationary swimmer mouth clearance "+minHead.ToString("F3")+".."+maxHead.ToString("F3")+"m");
            player.Teleport(new Vector3(-38,1.55f,-50));player.automatedMove=Vector2.zero;yield return new WaitForSeconds(.7f);
            result=string.Join("\n",checks);done=true;Debug.Log(result);Destroy(mesh);
        }
        float BootGap()
        {
            skin.BakeMesh(mesh,true);var vertices=mesh.vertices;Vector3 lowest=Vector3.up*1000;
            foreach(int i in boots){var p=skin.transform.TransformPoint(vertices[i]);if(p.y<lowest.y)lowest=p;}
            RaycastHit floor;return Floor(lowest+Vector3.up*.35f,1.4f,out floor)?lowest.y-floor.point.y:100;
        }
        bool Floor(Vector3 from,float length,out RaycastHit floor)
        {
            foreach(var hit in Physics.RaycastAll(from,Vector3.down,length,~((1<<28)|(1<<29)),QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
            {if(hit.collider.transform.IsChildOf(player.transform)||hit.normal.y<.45f||hit.collider.GetComponentInParent<IslandInteraction>()!=null)continue;floor=hit;return true;}
            floor=new RaycastHit();return false;
        }
        void Check(bool pass,string text){checks.Add((pass?"PASS ":"FAIL ")+text);}
    }
}
