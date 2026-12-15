using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PirateSurvival
{
    // Diagnostic only. Added in Play Mode, never stored in the playable scene.
    public class SurvivalContactProbe : MonoBehaviour
    {
        public bool done;public string result="Running";
        readonly List<string> checks=new List<string>();
        readonly List<GameObject> drops=new List<GameObject>();
        IslandSession session;SurvivorMotor player;SkinnedMeshRenderer skin;Mesh baked;
        int[] bootVertices;Transform head;
        IEnumerator Start()
        {
            session=IslandSession.Main;player=session.player;session.persistenceEnabled=false;
            foreach(var enemy in session.enemies)enemy.gameObject.SetActive(false);
            session.InventoryOpen=session.JournalOpen=session.Paused=false;session.openPuzzle=null;
            player.automatedInput=true;player.automatedMove=Vector2.zero;player.automatedJump=player.automatedDive=player.automatedSprint=false;
            skin=player.animationRig.GetComponentInChildren<SkinnedMeshRenderer>();baked=new Mesh();
            var weights=skin.sharedMesh.boneWeights;var bones=skin.bones;
            bootVertices=Enumerable.Range(0,weights.Length).Where(i=>{var w=weights[i];string n=bones[w.boneIndex0].name;return n.StartsWith("Ankle_")||n.StartsWith("Ball_")||n.StartsWith("Toes_");}).ToArray();
            head=player.GetComponentsInChildren<Transform>().First(t=>t.name=="Head");
            Check(bootVertices.Length>20,"diagnostic identifies actual skinned boot vertices");
            Vector3[] places={new Vector3(-38,8,-50),new Vector3(-5,8,-34),new Vector3(0,30,-20)};
            string[] labels={"harbor wooden pier","sand at fortress entrance","fortress stair tread"};
            for(int i=0;i<places.Length;i++)
            {
                RaycastHit floor;if(!Floor(places[i],out floor,40)){Check(false,labels[i]+" supporting surface found");continue;}
                player.Teleport(floor.point+Vector3.up*.03f);player.transform.rotation=Quaternion.identity;
                yield return new WaitForSeconds(.8f);yield return new WaitForEndOfFrame();
                float min=100,max=-100;
                for(int sample=0;sample<12;sample++){float gap=VisibleBootGap();min=Mathf.Min(min,gap);max=Mathf.Max(max,gap);yield return new WaitForSeconds(.06f);yield return new WaitForEndOfFrame();}
                Check(player.Grounded&&min>-.04f&&max<.055f,"visible boots contact "+labels[i]+": "+min.ToString("F3")+".."+max.ToString("F3")+"m, measured with the renderer scale applied once");
            }
            player.Teleport(new Vector3(-38,1.55f,-50));yield return new WaitForSeconds(.5f);
            player.combat.Equip(0);yield return new WaitForEndOfFrame();var grip=player.GetComponent<WeaponPose>();
            Check(grip!=null&&Vector3.Distance(grip.SwordGripWorld,grip.SwordPalmWorld)<.005f,"sword handle rests inside the palm");
            Check(grip!=null&&Vector3.Dot(grip.SwordBladeDirection,player.transform.forward)>.55f,"idle sword blade points forward");
            Check(!session.hud.GetComponentsInChildren<UnityEngine.UI.Text>(true).Any(t=>t.text=="+"),"HUD contains no center crosshair");

            string[] ids={"berry","water","bandage","ammo","fiber","wood","powder","coin","anchor","moon","skull","library","north","treasure"};
            Check(ids.All(id=>session.pickupModels.Any(m=>m.id==id&&m.prefab!=null)),"every inventory item has a reusable 3D world model");
            for(int i=0;i<4;i++)
            {
                string id=ids[i];string key="contact_probe_"+id;
                bool created=IslandInteraction.SpawnLoot(player.transform.position+new Vector3(-.75f+i*.45f,0,1.3f),id,1,key);
                var drop=FindObjectsOfType<IslandInteraction>().FirstOrDefault(n=>n.id==key);
                Check(created&&drop!=null&&drop.GetComponentsInChildren<Renderer>().Any(r=>r.enabled),id+" drop has visible model");
                if(drop==null)continue;drops.Add(drop.gameObject);
                Check(drop.GetComponent<Rigidbody>()!=null&&drop.GetComponentsInChildren<Collider>().Any(c=>!c.isTrigger),id+" drop has solid physical body");
            }
            yield return new WaitForSeconds(1.4f);
            foreach(var drop in drops)
            {
                var bounds=drop.GetComponentsInChildren<Renderer>().First().bounds;
                foreach(var renderer in drop.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);
                RaycastHit floor;bool hit=Floor(new Vector3(bounds.center.x,bounds.min.y+.3f,bounds.center.z),out floor,3);
                Check(hit&&bounds.min.y-floor.point.y<.065f&&bounds.min.y-floor.point.y>-.07f,drop.name+" settles on supported ground");
                var trigger=drop.GetComponentsInChildren<Collider>().FirstOrDefault(c=>c.isTrigger&&c.gameObject.layer==28);
                Check(trigger!=null&&trigger.GetComponentInParent<IslandInteraction>()!=null,drop.name+" can be found through its child pickup trigger");
            }
            foreach(var drop in drops)Destroy(drop);

            player.Teleport(new Vector3(-45,-1.8f,-77));player.oxygen=100;
            yield return new WaitForSeconds(1.8f);
            int lostWater=0;float minHead=100,maxHead=-100;
            for(int i=0;i<50;i++){if(!player.Swimming)lostWater++;float y=head.position.y+.08f-player.waterLevel;minHead=Mathf.Min(minHead,y);maxHead=Mathf.Max(maxHead,y);yield return new WaitForSeconds(.04f);}
            Check(lostWater==0,"surface floating stays in swimming state without toggling");
            Check(minHead>-.14f&&maxHead<.3f,"floating keeps the face at the water surface: "+minHead.ToString("F3")+".."+maxHead.ToString("F3")+"m");
            player.automatedDive=true;float oxygen=player.oxygen;yield return new WaitForSeconds(1.3f);player.automatedDive=false;
            Check(player.Swimming&&head.position.y+.08f<player.waterLevel-.12f&&player.oxygen<oxygen,"diving submerges the actual head and drains oxygen");
            player.automatedJump=true;yield return new WaitForSeconds(1.7f);player.automatedJump=false;
            Check(player.Swimming&&head.position.y+.08f>player.waterLevel-.2f,"resurfacing restores the head to surface without a land jump");
            player.automatedMove=Vector2.up;yield return new WaitForSeconds(1);
            Check(player.Swimming&&player.Speed>1,"swim stroke moves forward in water");
            player.automatedMove=Vector2.zero;player.Teleport(new Vector3(-38,1.55f,-50));yield return new WaitForSeconds(.8f);
            Check(!player.Swimming&&player.Grounded,"returning to dry ground restores land locomotion");
            foreach(var enemy in session.enemies)if(!enemy.Dead)enemy.gameObject.SetActive(true);
            Destroy(baked);player.automatedInput=false;result=string.Join("\n",checks);done=true;Debug.Log(result);
        }
        float VisibleBootGap()
        {
            skin.BakeMesh(baked,true);var vertices=baked.vertices;Vector3 lowest=Vector3.up*100;
            foreach(int i in bootVertices){var world=skin.transform.TransformPoint(vertices[i]);if(world.y<lowest.y)lowest=world;}
            RaycastHit floor;return Floor(lowest+Vector3.up*.3f,out floor,1)?lowest.y-floor.point.y:100;
        }
        bool Floor(Vector3 origin,out RaycastHit floor,float length)
        {
            floor=new RaycastHit();bool found=false;float nearest=length;
            foreach(var hit in Physics.RaycastAll(origin,Vector3.down,length,~((1<<28)|(1<<29)),QueryTriggerInteraction.Ignore))
            {if(hit.collider.transform.IsChildOf(player.transform)||hit.collider.GetComponentInParent<IslandInteraction>()!=null||hit.normal.y<.45f||hit.distance>=nearest)continue;floor=hit;nearest=hit.distance;found=true;}return found;
        }
        void Check(bool pass,string description){checks.Add((pass?"PASS ":"FAIL ")+description);}
    }
}
