using System.Collections.Generic;
using UnityEngine;

namespace PirateSurvival
{
    public class SurvivorCombat : MonoBehaviour
    {
        public SurvivorMotor motor;public Transform muzzle;public GameObject sword,pistol;public TrailRenderer swordTrail;
        public int weapon=-1,magazine=5;public const int MagazineSize=5; public bool Aiming,Blocking,PerfectBlock;
        [Tooltip("-1: empty hands, 0: sword, 1: pistol")]
        public int startingWeapon=-1;
        [Range(20,120)] public float bulletSpeed=65;
        public bool hideWeaponsWhileSwimming=true;
        public Vector3 DodgeVelocity;public bool Busy{get{return attackUntil>Time.time||reloadUntil>Time.time||dodgeUntil>Time.time||externalBusyUntil>Time.time||pendingShot;}}
        public Vector3 LastAimPoint{get;private set;}
        readonly Collider[] hitBuffer=new Collider[32];readonly RaycastHit[] rayBuffer=new RaycastHit[32];readonly HashSet<IslandEnemy> struck=new HashSet<IslandEnemy>();
        float attackStart,attackUntil,reloadUntil,dodgeUntil,blockStart,queuedUntil,lastSwing,shotUntil,externalBusyUntil,launchAt;int combo=-1;Vector3 dodgeDirection;bool pendingShot,holstered,slashEmitted;
        void Start(){magazine=MagazineSize;Equip(startingWeapon);}
        void Update()
        {
            var session=IslandSession.Main;if(session==null)return;
            if(motor.Dead){pendingShot=false;reloadUntil=0;Blocking=Aiming=PerfectBlock=false;DodgeVelocity=Vector3.zero;SetVisible(false);return;}
            SetVisible(!holstered&&(!hideWeaponsWhileSwimming||!motor.Swimming));
            if(pendingShot&&Time.time>=launchAt){pendingShot=false;LaunchShot();}
            if(reloadUntil>0&&Time.time>=reloadUntil){reloadUntil=0;int need=Mathf.Min(MagazineSize-magazine,session.inventory.Count("ammo"));if(need>0&&session.inventory.Remove("ammo",need))magazine+=need;session.Notify("Đã nạp "+magazine+" / "+MagazineSize+" viên",1.5f);session.hud.Refresh();}
            if(dodgeUntil>Time.time){DodgeVelocity=dodgeDirection*7;motor.InvulnerableUntil=Mathf.Max(motor.InvulnerableUntil,Time.time+.08f);}else DodgeVelocity=Vector3.zero;
            if(attackUntil>Time.time&&Time.time-attackStart>.18f&&Time.time-attackStart<.38f){if(!slashEmitted){slashEmitted=true;session.effects.Slash(transform.position+Vector3.up*1.02f,transform.forward,combo);}MeleeHit();}
            if(attackUntil>0&&Time.time>=attackUntil){attackUntil=0;if(queuedUntil>Time.time)Swing();}
            if(swordTrail!=null)swordTrail.emitting=attackUntil>Time.time&&Time.time-attackStart>.12f;
            if(session.UIBlocked||externalBusyUntil>Time.time){Aiming=false;Blocking=false;PerfectBlock=false;return;}
            if(Input.GetKeyDown(KeyCode.Alpha1)&&!Busy)Equip(0);if(Input.GetKeyDown(KeyCode.Alpha2)&&!Busy)Equip(1);
            bool block=weapon==0&&Input.GetMouseButton(1)&&!Busy&&!motor.Swimming;
            if(block&&!Blocking)blockStart=Time.time;Blocking=block;PerfectBlock=Blocking&&Time.time-blockStart<.2f;
            Aiming=weapon==1&&(Input.GetMouseButton(1)||pendingShot||Time.time<shotUntil-.35f)&&!motor.Swimming;
            if(Input.GetKeyDown(KeyCode.F)&&!Busy&&!motor.Swimming&&motor.Spend(22))
            {dodgeUntil=Time.time+.38f;dodgeDirection=motor.Velocity;dodgeDirection.y=0;if(dodgeDirection.sqrMagnitude<.1f)dodgeDirection=transform.forward;dodgeDirection.Normalize();motor.animationRig.Action("Dodge",.45f);}
            if(Input.GetMouseButtonDown(0)&&!motor.Swimming&&!Blocking)
            {if(weapon==0){if(attackUntil>Time.time){if(Time.time-attackStart>.2f)queuedUntil=Time.time+.5f;}else if(!Busy)Swing();}else if(weapon==1&&!Busy)Fire();}
            if(Input.GetKeyDown(KeyCode.R)||Input.GetKeyDown(KeyCode.T))Reload();
        }
        public void Reload(){var s=IslandSession.Main;if(s!=null&&!motor.Dead&&!motor.Swimming&&weapon==1&&!Busy&&magazine<MagazineSize){if(s.inventory.Count("ammo")<=0){s.Notify("Hết đạn dự trữ • tìm túi đạn trên đường",2);return;}reloadUntil=Time.time+1.2f;motor.animationRig.Action("Reload",1.2f);s.Notify("Đang nạp đạn…",1.5f);}}
        public void Equip(int mode){weapon=Mathf.Clamp(mode,-1,1);SetVisible(!holstered&&(!hideWeaponsWhileSwimming||!motor.Swimming));}
        void SetVisible(bool visible){if(sword!=null&&sword.activeSelf!=(visible&&weapon==0))sword.SetActive(visible&&weapon==0);if(pistol!=null&&pistol.activeSelf!=(visible&&weapon==1))pistol.SetActive(visible&&weapon==1);}
        public void Holster(bool value){holstered=value;SetVisible(!value&&(!hideWeaponsWhileSwimming||!motor.Swimming));}
        public void SetExternalBusy(float duration){externalBusyUntil=Mathf.Max(externalBusyUntil,Time.time+Mathf.Max(0,duration));Blocking=Aiming=PerfectBlock=false;}
        public void ClearExternalBusy(){externalBusyUntil=0;}
        void Swing(){if(externalBusyUntil>Time.time||motor.Swimming||motor.Dead||!motor.Spend(12))return;combo=Time.time-lastSwing>1?0:(combo+1)%3;lastSwing=Time.time;attackStart=Time.time;attackUntil=Time.time+.6f;queuedUntil=0;slashEmitted=false;struck.Clear();motor.animationRig.Action("Slash"+(combo+1),.6f);}
        void MeleeHit()
        {
            int n=Physics.OverlapSphereNonAlloc(transform.position+Vector3.up+transform.forward*.85f,1.1f,hitBuffer,1<<29,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++){var enemy=hitBuffer[i].GetComponentInParent<IslandEnemy>();if(enemy==null||struck.Contains(enemy))continue;var dir=enemy.transform.position-transform.position;dir.y=0;if(Vector3.Dot(transform.forward,dir.normalized)<.25f)continue;var from=transform.position+Vector3.up;var line=enemy.transform.position+Vector3.up-from;RaycastHit wall;if(Closest(new Ray(from,line.normalized),line.magnitude+.1f,out wall)&&wall.collider.GetComponentInParent<IslandEnemy>()!=enemy)continue;struck.Add(enemy);enemy.Damage(combo==2?32:22,transform.position);motor.cameraRig.Shake(.04f);}
        }
        void Fire()
        {
            var session=IslandSession.Main;if(session==null||Time.time<shotUntil||pendingShot||externalBusyUntil>Time.time||motor.Dead||motor.Swimming)return;if(magazine<=0){if(session.inventory.Count("ammo")>0)Reload();else session.Notify("Hết đạn • tìm túi đạn trên đường");return;}
            var assist=AssistTarget();var face=assist!=null?assist.transform.position-transform.position:motor.cameraRig.transform.forward;face.y=0;if(face.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(face);
            magazine--;shotUntil=Time.time+.55f;pendingShot=true;launchAt=Time.time+.08f;motor.animationRig.Action("Shoot",.4f);session.hud.Refresh();
        }
        void LaunchShot()
        {
            var session=IslandSession.Main;if(session==null||motor.Dead||motor.Swimming)return;
            var camera=motor.cameraRig.transform;Vector3 point=camera.position+camera.forward*90;RaycastHit nearest;if(Closest(new Ray(camera.position,camera.forward),90,out nearest))point=nearest.point;
            var assist=AssistTarget();if(assist!=null)point=assist.transform.position+Vector3.up*1.15f;
            Vector3 start=muzzle!=null?muzzle.position:transform.position+Vector3.up*1.25f+transform.forward*.4f;
            var direction=point-start;if(Vector3.Dot(direction,transform.forward)<.05f)direction=camera.forward*90;
            direction.Normalize();LastAimPoint=start+direction*90;
            var chest=transform.position+Vector3.up*1.25f;var barrel=start-chest;
            if(barrel.sqrMagnitude>.0025f&&Closest(new Ray(chest,barrel.normalized),barrel.magnitude,out nearest)){var enemy=nearest.collider.GetComponentInParent<IslandEnemy>();if(enemy!=null){enemy.Damage(46,transform.position);session.effects.EmitDirected(nearest.point,nearest.normal,IslandEffect.Hit);}else session.effects.Impact(nearest);}
            else if(!session.effects.LaunchBullet(transform,start,direction,bulletSpeed,46)){magazine++;session.Notify("Không thể bắn lúc này");return;}
            session.effects.EmitDirected(start,direction,IslandEffect.Muzzle);motor.cameraRig.Shake(.07f);session.hud.Refresh();
        }
        // Hỗ trợ ngắm: khi ngắm, hút về kẻ địch trong nón 6° quanh tâm; bắn không ngắm thì chọn kẻ gần nhất trong nón 35° phía trước (tối đa 20 m).
        public IslandEnemy AssistTarget()
        {
            var s=IslandSession.Main;if(s==null)return null;var cam=motor.cameraRig.transform;IslandEnemy best=null;float bestScore=float.MaxValue;
            foreach(var e in s.enemies)
            {
                if(e==null||e.Dead||!e.gameObject.activeInHierarchy)continue;var chest=e.transform.position+Vector3.up*1.15f;
                float range=Aiming?45:20;if((chest-transform.position).sqrMagnitude>range*range)continue;
                float angle=Aiming?Vector3.Angle(cam.forward,chest-cam.position):Vector3.Angle(Flat(cam.forward),Flat(chest-transform.position));
                if(angle>(Aiming?6:35))continue;
                RaycastHit h;var from=transform.position+Vector3.up*1.3f;if(Closest(new Ray(from,(chest-from).normalized),(chest-from).magnitude,out h)&&h.collider.GetComponentInParent<IslandEnemy>()!=e)continue;
                float score=Aiming?angle:(chest-transform.position).magnitude+angle*.1f;if(score<bestScore){bestScore=score;best=e;}
            }
            return best;
        }
        static Vector3 Flat(Vector3 v){v.y=0;return v;}
        bool Closest(Ray ray,float range,out RaycastHit nearest)
        {nearest=new RaycastHit();int n=Physics.RaycastNonAlloc(ray,rayBuffer,range,~(1<<28),QueryTriggerInteraction.Ignore);float min=range;bool found=false;for(int i=0;i<n;i++)if(!rayBuffer[i].collider.transform.IsChildOf(transform)&&rayBuffer[i].distance<min){nearest=rayBuffer[i];min=nearest.distance;found=true;}return found;}
        public bool TryBlock(Vector3 source)
        {if(!Blocking||Vector3.Dot(transform.forward,(source-transform.position).normalized)<.1f||!motor.Spend(10))return false;IslandSession.Main.effects.EmitDirected(transform.position+transform.forward*.7f+Vector3.up,(source-transform.position).normalized,IslandEffect.Block);return true;}
    }
}
