using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PirateSurvival
{
    // Added only by the validation tool; never part of the shipping scene.
    public class SurvivalRuntimeProbe : MonoBehaviour
    {
        public string result="Running";public bool done;readonly List<string> checks=new List<string>();
        IEnumerator Start()
        {
            var s=IslandSession.Main;var p=s.player;s.persistenceEnabled=false;var start=p.transform.position;p.automatedInput=true;
            foreach(var enemy in s.enemies)enemy.gameObject.SetActive(false);
            yield return new WaitForSeconds(.6f);Check(p.Grounded,"spawn grounded");
            p.automatedMove=Vector2.up;yield return new WaitForSeconds(.9f);Check(Vector3.Distance(start,p.transform.position)>1.5f,"camera-relative walking moves player");p.automatedMove=Vector2.zero;yield return new WaitForSeconds(.35f);Check(p.Speed<.4f,"movement decelerates smoothly");
            float y=p.transform.position.y;p.automatedJump=true;yield return null;p.automatedJump=false;yield return new WaitForSeconds(.15f);Check(p.transform.position.y>y+.25f,"jump rises");yield return new WaitForSeconds(1);
            p.Teleport(new Vector3(-45,-1.8f,-77));yield return new WaitForSeconds(.2f);Check(p.Swimming,"water switches to swim");float oxygen=p.oxygen;p.automatedDive=true;yield return new WaitForSeconds(1);p.automatedDive=false;Check(p.oxygen<oxygen,"submerged oxygen drains");p.Teleport(start);yield return new WaitForSeconds(.3f);Check(!p.Swimming,"leaving water returns to land");
            var bag=s.inventory;bag.Add("wood",3);bag.Add("powder",3);Check(bag.Craft("ammo"),"ammo crafting in Play Mode");
            var first=s.puzzles[0];first.values=new[]{1,1,2};first.Check();Check(first.Solved&&bag.Count("anchor")==1,"balance unlocks unique seal");first.Check();Check(bag.Count("anchor")==1,"puzzle reward cannot be duplicated");
            var beacon=s.puzzles[1];beacon.Select(1);Check(beacon.progress==0,"wrong sequence resets");beacon.Select(0);beacon.Select(1);beacon.Select(2);Check(beacon.Solved,"beacon sequence solved");
            var monolith=s.puzzles[2];for(int i=0;i<3;i++)monolith.values[i]=monolith.solution[i];monolith.Check();Check(monolith.Solved,"monolith orientation solved");
            var cannon=s.puzzles[3];cannon.values[0]=4;cannon.values[1]=3;int ammo=bag.Count("ammo");cannon.FireCannon(0);cannon.FireCannon(1);cannon.Check();Check(cannon.Solved&&bag.Count("ammo")==ammo-2,"cannon targets and ammo cost");
            var library=s.puzzles[5];for(int i=0;i<3;i++)library.values[i]=library.solution[i];library.Check();Check(library.Solved,"library prerequisites and orientation");var north=s.puzzles[6];north.Select(0);north.Select(1);north.Select(2);Check(north.Solved,"north trail sequence");s.puzzles[7].Check();Check(s.puzzles[7].Solved,"two-seal arch cache");var treasure=s.puzzles[4];treasure.values=new[]{0,1,2};treasure.Check();Check(treasure.Solved&&bag.Count("treasure")==1,"final treasure chain");
            float health=p.health;p.InvulnerableUntil=0;p.Damage(15,p.transform.position+Vector3.forward);Check(p.health==health-15,"player damage");p.InvulnerableUntil=0;p.health=1;p.Damage(15,p.transform.position+Vector3.forward);yield return new WaitForSeconds(2.8f);Check(!p.Dead&&Vector3.Distance(p.transform.position,s.checkpoint)<.5f,"death respawns at checkpoint");
            var victim=s.enemies[0];victim.gameObject.SetActive(true);victim.enabled=false;var agent=victim.GetComponent<UnityEngine.AI.NavMeshAgent>();UnityEngine.AI.NavMeshHit nav;
            UnityEngine.AI.NavMesh.SamplePosition(p.transform.position+Vector3.forward*1.4f,out nav,3,UnityEngine.AI.NavMesh.AllAreas);agent.Warp(nav.position);agent.isStopped=true;p.transform.rotation=Quaternion.identity;float enemyHealth=victim.health;p.combat.Equip(0);p.combat.SendMessage("Swing");yield return new WaitForSeconds(.65f);Check(victim.health==enemyHealth-22,"melee damage once per swing");
            p.combat.enabled=false;p.combat.Blocking=true;p.combat.PerfectBlock=true;p.InvulnerableUntil=0;health=p.health;p.Damage(15,p.transform.position+Vector3.forward);Check(p.health==health,"perfect block prevents damage");p.combat.Blocking=false;p.combat.enabled=true;
            p.combat.Equip(1);p.cameraRig.yaw=0;p.cameraRig.pitch=0;yield return new WaitForSeconds(.3f);enemyHealth=victim.health;p.cameraRig.enabled=false;p.cameraRig.transform.LookAt(victim.transform.position+Vector3.up*.9f);p.combat.SendMessage("Fire");yield return new WaitForSeconds(.45f);Check(p.combat.magazine==0&&victim.health<enemyHealth,"pistol projectile hits aimed target and consumes chamber");p.cameraRig.enabled=true;int reserve=bag.Count("ammo");p.combat.Reload();yield return new WaitForSeconds(1.6f);Check(p.combat.magazine==1&&bag.Count("ammo")==reserve-1,"reload consumes reserve once");victim.Damage(1000,p.transform.position);Check(victim.Dead&&s.kills==1,"enemy death registers kill and drops loot");
            p.combat.Equip(0);p.stamina=100;p.cameraRig.yaw=0;p.cameraRig.pitch=15;p.Teleport(new Vector3(0,1.55f,-32));p.automatedMove=Vector2.up;p.automatedSprint=true;yield return new WaitForSeconds(6);Check(p.transform.position.y>12,"controller climbs fortress stairs");p.automatedMove=Vector2.zero;p.automatedSprint=false;
            p.Teleport(start);var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.transform.position=start+new Vector3(0,1.5f,-2);obstacle.transform.localScale=new Vector3(4,3,.2f);p.cameraRig.pitch=0;yield return new WaitForSeconds(.4f);Check(Vector3.Distance(p.cameraRig.transform.position,p.transform.position+Vector3.up*1.45f)<2.5f,"camera retracts before wall");Destroy(obstacle);
            IslandEnemy guard=null;foreach(var e in s.enemies)if(e!=null&&!e.Dead&&!e.ranged&&!e.boss){e.gameObject.SetActive(true);e.enabled=true;if(guard==null)guard=e;}
            p.combat.enabled=false;p.combat.Blocking=false;p.health=100;p.InvulnerableUntil=0;p.Teleport(guard.transform.position+Vector3.forward*1.25f);yield return new WaitForSeconds(2.2f);Check(p.health<100,"enemy telegraphs and lands melee attack");p.combat.enabled=true;p.Teleport(start);
            foreach(var e in s.enemies)if(e!=null&&!e.Dead){e.gameObject.SetActive(true);e.enabled=true;}
            p.automatedInput=false;float sum=0,max=0;int frames=0;float end=Time.realtimeSinceStartup+4;while(Time.realtimeSinceStartup<end){sum+=Time.unscaledDeltaTime;max=Mathf.Max(max,Time.unscaledDeltaTime);frames++;yield return null;}
            checks.Add("MEASURE editor average "+(frames/Mathf.Max(.01f,sum)).ToString("0.0")+" FPS; maximum frame "+(max*1000).ToString("0.0")+" ms (remaining guards enabled; spawn view)");result=string.Join("\n",checks);done=true;Debug.Log(result);
        }
        void Check(bool pass,string text){checks.Add((pass?"PASS ":"FAIL ")+text);}
    }
}
