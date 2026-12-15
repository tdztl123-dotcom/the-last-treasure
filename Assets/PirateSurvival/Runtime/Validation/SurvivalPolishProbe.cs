using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PirateSurvival
{
    // Installed only in Play Mode by the validation tool. Never save this component into the game scene.
    public class SurvivalPolishProbe : MonoBehaviour
    {
        public bool done;public string result="Running";
        readonly List<string> checks=new List<string>();
        readonly RaycastHit[] floorHits=new RaycastHit[32];
        IslandSession session;SurvivorMotor player;IslandInventory originalInventory;
        IslandItemUse use;Vector3 originalPosition;Quaternion originalRotation;
        float originalHealth,originalHunger,originalThirst,originalStamina,originalYaw,originalPitch;
        bool originalAuto;List<bool> enemyActive=new List<bool>(),enemyEnabled=new List<bool>();
        GameObject wall,platform;

        IEnumerator Start()
        {
            session=IslandSession.Main;
            if(session==null||session.player==null){Check(false,"session and player available");Finish();yield break;}
            player=session.player;use=player.GetComponent<IslandItemUse>();session.persistenceEnabled=false;
            originalInventory=session.inventory;originalPosition=player.transform.position;originalRotation=player.transform.rotation;
            originalHealth=player.health;originalHunger=player.hunger;originalThirst=player.thirst;originalStamina=player.stamina;originalAuto=player.automatedInput;originalYaw=player.cameraRig.yaw;originalPitch=player.cameraRig.pitch;
            foreach(var enemy in session.enemies){enemyActive.Add(enemy!=null&&enemy.gameObject.activeSelf);enemyEnabled.Add(enemy!=null&&enemy.enabled);if(enemy!=null)enemy.gameObject.SetActive(false);}
            session.InventoryOpen=session.JournalOpen=session.Paused=false;session.openPuzzle=null;session.SetCursor();
            player.automatedInput=true;player.automatedMove=Vector2.zero;player.automatedJump=player.automatedSprint=player.automatedDive=false;
            player.combat.Blocking=false;player.combat.ClearExternalBusy();player.combat.Equip(0);player.InvulnerableUntil=0;
            player.Teleport(new Vector3(-38,1.55f,-50));yield return new WaitForSeconds(.7f);
            Check(player.Grounded,"player capsule grounded on the harbor pier");
            var grounding=player.GetComponentInChildren<ActorGrounding>();Check(grounding!=null&&grounding.enabled,"foot grounding component enabled");
            float leftGap=FootGap("Ankle_L"),rightGap=FootGap("Ankle_R");
            float expected=grounding!=null?grounding.soleHeight:.06f;
            Check(Mathf.Abs(leftGap-expected)<.055f,"left ankle stays at calibrated sole depth: "+leftGap.ToString("0.000")+" m (target "+expected.ToString("0.000")+" m)");
            Check(Mathf.Abs(rightGap-expected)<.055f,"right ankle stays at calibrated sole depth: "+rightGap.ToString("0.000")+" m (target "+expected.ToString("0.000")+" m)");
            float geometryGap=VisibleFootGap();Check(geometryGap>=-.025f&&geometryGap<.055f,"actual skinned boot geometry touches the pier: "+geometryGap.ToString("0.000")+" m gap (maximum 0.055 m)");
            Check(use!=null,"interruptible item-use component present");
            Check(session.hud!=null&&IslandHUD.IconIds.All(id=>session.hud.IconFor(id)!=null),"all 14 item icons assigned");
            Check(session.hud!=null&&session.hud.GetComponentsInChildren<UnityEngine.UI.Button>(true).Count(b=>b.name.StartsWith("Slot_"))==24,"inventory creates exactly 24 image slots");

            if(use!=null)
            {
                var bag=new IslandInventory();bag.Initialize(24,35);bag.slots[0].id="berry";bag.slots[0].amount=3;bag.slots[1].id="berry";bag.slots[1].amount=4;bag.slots[2].id="bandage";bag.slots[2].amount=3;bag.slots[3].id="water";bag.slots[3].amount=2;session.inventory=bag;
                player.hunger=30;player.thirst=40;player.health=session.config.maxHealth;
                Vector3 handStart=use.grip!=null?player.transform.InverseTransformPoint(use.grip.position):Vector3.zero;
                session.InventoryOpen=true;session.SetCursor();session.UseItem(1);
                Check(use.Busy&&!session.InventoryOpen,"using from inventory closes the bag and begins a single action");
                Check(bag.slots[1].amount==4&&bag.slots[0].amount==3,"item is not charged immediately");
                Check(!use.Begin(1),"duplicate use input cannot start a second action");
                yield return new WaitForSeconds(.12f);
                var heldFood=player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Quả rừng trên tay");
                Check(heldFood!=null&&heldFood.gameObject.activeInHierarchy,"food appears in the character hand during use");
                if(heldFood!=null){var renderers=heldFood.GetComponentsInChildren<Renderer>();Bounds b=renderers.Length>0?renderers[0].bounds:new Bounds();foreach(var r in renderers)b.Encapsulate(r.bounds);Check(renderers.Length>0&&b.size.magnitude>.04f&&b.size.magnitude<.4f&&Vector3.Distance(b.center,use.grip.position)<.3f,"held food uses a sensible world size and grip position");}
                Check(!player.combat.sword.activeSelf&&!player.combat.pistol.activeSelf,"weapons are holstered during item use");
                yield return new WaitForSeconds(.28f);
                float handTravel=use.grip!=null?Vector3.Distance(handStart,player.transform.InverseTransformPoint(use.grip.position)):0;
                Check(handTravel>.1f,"UseItem animation visibly raises the hand: "+handTravel.ToString("0.000")+" m movement over about 0.4 s");
                yield return new WaitForSeconds(1.25f);
                Check(!use.Busy&&bag.slots[1].amount==3&&bag.slots[0].amount==3,"completion charges only the selected stack");
                Check(player.hunger>51.8f&&player.hunger<52.1f,"eating restores 22 hunger after completion");
                Check(heldFood!=null&&!heldFood.gameObject.activeSelf&&player.combat.sword.activeSelf,"held food disappears and equipped weapon returns");

                player.health=60;player.InvulnerableUntil=0;bool began=use.Begin(2);yield return new WaitForSeconds(.2f);player.Damage(10,player.transform.position-player.transform.forward);yield return new WaitForSeconds(.15f);
                Check(began&&!use.Busy&&bag.slots[2].amount==3,"damage interrupts bandaging without losing an item");
                Check(Mathf.Abs(player.health-50)<.1f,"interrupted bandage grants no healing");
                yield return new WaitForSeconds(.35f);Check(use.Begin(2),"bandage can restart after interruption");yield return new WaitForSeconds(2);
                Check(bag.slots[2].amount==2&&Mathf.Abs(player.health-85)<.1f,"completed bandage consumes one and restores 35 health");
                player.thirst=20;Check(use.Begin(3),"water use begins");yield return new WaitForSeconds(1.6f);
                Check(bag.slots[3].amount==1&&player.thirst>59.7f&&player.thirst<60.1f,"water consumes one and restores 40 thirst");
                player.hunger=player.thirst=100;player.health=session.config.maxHealth;int before=bag.Count("berry")+bag.Count("water")+bag.Count("bandage");
                Check(!use.Begin(1)&&!use.Begin(2)&&!use.Begin(3)&&before==bag.Count("berry")+bag.Count("water")+bag.Count("bandage"),"full stats reject consumption and preserve all items");
            }

            // An isolated temporary platform prevents map props from blocking the controlled projectile test.
            Vector3 testPosition=new Vector3(-38,45,-50);platform=GameObject.CreatePrimitive(PrimitiveType.Cube);platform.name="PolishProbe_TemporaryPlatform";platform.transform.position=testPosition-Vector3.up*.1f;platform.transform.localScale=new Vector3(12,.2f,12);player.Teleport(testPosition+Vector3.up*.03f);player.transform.rotation=Quaternion.identity;yield return new WaitForSeconds(.3f);
            Vector3 from=player.transform.position+Vector3.up;wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="PolishProbe_TemporaryTarget";wall.transform.position=from+Vector3.forward*5;wall.transform.localScale=new Vector3(2.5f,2.5f,.3f);Physics.SyncTransforms();
            int marksBefore=session.effects.ActiveImpactCount,projectilesBefore=session.effects.ActiveProjectileCount;
            Check(session.effects.LaunchBullet(player.transform,from,Vector3.forward,65,0,10),"projectile pool launches a musket ball");
            Check(session.effects.ActiveProjectileCount==projectilesBefore+1,"launched bullet exists as a moving object");
            Check(Vector3.Distance(session.effects.LastProjectileOrigin,from)<.001f&&Vector3.Dot(session.effects.LastProjectileDirection,player.transform.forward)>.999f,"bullet starts at requested origin and travels forward");
            yield return new WaitForSeconds(.25f);
            Check(session.effects.ActiveProjectileCount==projectilesBefore,"bullet is returned to its pool after wall impact");
            Check(session.effects.ActiveImpactCount>marksBefore,"solid wall receives a bullet mark");
            var collider=wall.GetComponent<Collider>();var mark=session.effects.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Pooled_BulletMark_")&&t.gameObject.activeSelf).OrderBy(t=>Vector3.Distance(t.position,wall.transform.position)).FirstOrDefault();
            Check(mark!=null&&Vector3.Distance(mark.position,collider.ClosestPoint(mark.position))<.015f,"bullet mark rests on the struck surface with a small depth offset");
            Check(mark!=null&&Vector3.Dot(mark.forward,-player.transform.forward)>.95f,"bullet mark faces away from the wall");
            wall.transform.position+=Vector3.right*.5f;Physics.SyncTransforms();yield return null;yield return null;
            Check(mark!=null&&Vector3.Distance(mark.position,collider.ClosestPoint(mark.position))<.015f,"bullet mark follows its surface when the object moves");
            Destroy(wall);wall=null;Destroy(platform);platform=null;RestorePlayer();yield return new WaitForSeconds(.3f);
            for(int i=0;i<session.enemies.Count;i++){var e=session.enemies[i];if(e!=null){e.gameObject.SetActive(enemyActive[i]);e.enabled=enemyEnabled[i];}}

            float total=0,worst=0;int frames=0;var samples=new List<float>();float benchmarkEnd=Time.realtimeSinceStartup+4;
            while(Time.realtimeSinceStartup<benchmarkEnd){float dt=Time.unscaledDeltaTime;total+=dt;worst=Mathf.Max(worst,dt);samples.Add(dt);frames++;yield return null;}
            samples.Sort();float percentile=samples.Count>0?samples[Mathf.Clamp(Mathf.CeilToInt(samples.Count*.95f)-1,0,samples.Count-1)]:0;
            checks.Add("MEASURE 4 s Editor harbor view with original enemy states: "+(frames/Mathf.Max(.01f,total)).ToString("0.0")+" average FPS, "+(percentile*1000).ToString("0.0")+" ms p95, "+(worst*1000).ToString("0.0")+" ms maximum frame. This is a local sample, not a hardware-independent guarantee.");
            RestorePlayer();Finish();
        }
        float FootGap(string boneName)
        {
            var foot=player.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name==boneName);if(foot==null)return 999;
            RaycastHit floor;return Floor(foot.position,out floor)?foot.position.y-floor.point.y:999;
        }
        float VisibleFootGap()
        {
            var baked=new Mesh();Vector3 lowest=new Vector3(0,float.MaxValue,0);bool found=false;
            foreach(var renderer in player.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;renderer.BakeMesh(baked,true);
                foreach(var vertex in baked.vertices){var world=renderer.transform.TransformPoint(vertex);if(world.y<lowest.y){lowest=world;found=true;}}
                baked.Clear();
            }
            Destroy(baked);RaycastHit floor;return found&&Floor(lowest,out floor)?lowest.y-floor.point.y:999;
        }
        bool Floor(Vector3 position,out RaycastHit floor)
        {
            int n=Physics.RaycastNonAlloc(position+Vector3.up*.4f,Vector3.down,floorHits,1,~((1<<28)|(1<<29)),QueryTriggerInteraction.Ignore);float distance=float.MaxValue;bool found=false;floor=new RaycastHit();
            for(int i=0;i<n;i++){var hit=floorHits[i];if(hit.collider!=null&&!hit.collider.transform.IsChildOf(player.transform)&&hit.normal.y>.45f&&hit.distance<distance){floor=hit;distance=hit.distance;found=true;}}
            return found;
        }
        void RestorePlayer()
        {
            if(session==null||player==null)return;if(use!=null&&use.Busy)use.Cancel(false);session.inventory=originalInventory;
            player.health=originalHealth;player.hunger=originalHunger;player.thirst=originalThirst;player.stamina=originalStamina;player.InvulnerableUntil=0;player.Teleport(originalPosition);player.transform.rotation=originalRotation;player.automatedInput=originalAuto;player.automatedMove=Vector2.zero;player.automatedJump=player.automatedSprint=player.automatedDive=false;player.cameraRig.yaw=originalYaw;player.cameraRig.pitch=originalPitch;player.combat.ClearExternalBusy();player.combat.Holster(false);player.combat.Equip(0);session.InventoryOpen=session.JournalOpen=session.Paused=false;session.openPuzzle=null;session.SetCursor();if(session.hud!=null)session.hud.Refresh();
        }
        void Check(bool pass,string label){checks.Add((pass?"PASS ":"FAIL ")+label);}
        void Finish()
        {
            result=string.Join("\n",checks);done=true;Debug.Log(result);
            #if UNITY_EDITOR
            string folder=System.IO.Path.Combine(Application.dataPath,"PirateSurvival/Preview");System.IO.Directory.CreateDirectory(folder);System.IO.File.WriteAllText(System.IO.Path.Combine(folder,"Polish_Validation.txt"),result);
            #endif
        }
        void OnDestroy(){if(wall!=null)Destroy(wall);if(platform!=null)Destroy(platform);}
    }
}
