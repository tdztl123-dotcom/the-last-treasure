using UnityEngine;
using UnityEngine.AI;

namespace PirateSurvival
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class IslandEnemy : MonoBehaviour
    {
        public string id,displayName="Bộ xương canh đảo";public float maxHealth=85,health=85;public bool ranged,boss;
        public ActorAnimation animationRig;public Transform muzzle;
        public Vector3[] patrol;Vector3 home;NavMeshAgent agent;float thinkAt,attackAt,windupUntil,recoverUntil,stunUntil;int waypoint;bool attacking;
        readonly RaycastHit[] sight=new RaycastHit[16];
        public bool Dead{get{return health<=0;}}
        public void ResetHome(){home=transform.position;}
        public static System.Action<bool> ShotHit;
        void Start(){home=transform.position;agent=GetComponent<NavMeshAgent>();health=maxHealth;var s=IslandSession.Main;if(s.defeated.Contains(id)){DropLoot();gameObject.SetActive(false);return;}agent.enabled=true;s.enemies.Add(this);thinkAt=Time.time+Random.Range(0,.2f);}
        void Update()
        {
            var session=IslandSession.Main;if(session==null||Dead||!agent.isOnNavMesh)return;var player=session.player;
            float distance=(player.transform.position-transform.position).sqrMagnitude;
            if(distance>session.config.enemyWakeDistance*session.config.enemyWakeDistance){agent.isStopped=true;if(animationRig.animator.enabled)animationRig.animator.enabled=false;return;}
            if(!animationRig.animator.enabled)animationRig.animator.enabled=true;
            if(Time.time<stunUntil){agent.isStopped=true;return;}
            if(attacking)
            {
                agent.isStopped=true;
                var face=player.transform.position-transform.position;face.y=0;if(face.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(face),Time.deltaTime*8);
                if(Time.time>=windupUntil){attacking=false;recoverUntil=Time.time+.8f;Attack(player);}
                return;
            }
            if(Time.time<recoverUntil)return;
            animationRig.Locomotion(agent.velocity.magnitude,false,true,false,false);
            if(Time.time<thinkAt)return;thinkAt=Time.time+.18f;
            if(player.Dead||Vector3.Distance(home,transform.position)>22||distance>16*16)
            {agent.isStopped=false;var point=home;if(patrol!=null&&patrol.Length>0){point=patrol[waypoint];if(Vector3.Distance(transform.position,point)<1)waypoint=(waypoint+1)%patrol.Length;}agent.SetDestination(point);return;}
            bool canSee=Visible(player);float range=ranged?9:1.9f;
            if(distance<range*range&&canSee&&Time.time>attackAt&&!player.Swimming)
            {attacking=true;windupUntil=Time.time+(boss?.8f:.65f);attackAt=Time.time+(boss?2:2.4f);agent.isStopped=true;animationRig.Action(ranged?"Aim":"Slash1",windupUntil-Time.time+.3f);session.effects.Emit(transform.position+Vector3.up*1.2f,IslandEffect.Warning);}
            else {agent.isStopped=false;agent.SetDestination(player.transform.position);}
        }
        bool Visible(SurvivorMotor p)
        {var from=transform.position+Vector3.up*1.3f;var delta=p.transform.position+Vector3.up-from;int n=Physics.RaycastNonAlloc(from,delta.normalized,sight,delta.magnitude,~(1<<28),QueryTriggerInteraction.Ignore);float closest=delta.magnitude+.1f;Collider hit=null;for(int i=0;i<n;i++)if(!sight[i].collider.transform.IsChildOf(transform)&&sight[i].distance<closest){closest=sight[i].distance;hit=sight[i].collider;}return hit==null||hit.transform.IsChildOf(p.transform);}
        void Attack(SurvivorMotor p)
        {
            if(p.Dead)return;float distance=Vector3.Distance(transform.position,p.transform.position);
            if(ranged&&distance<11&&Visible(p)){var from=muzzle!=null?muzzle.position:transform.position+Vector3.up;var direction=(p.transform.position+Vector3.up-from).normalized;IslandSession.Main.effects.LaunchBullet(transform,from,direction,48,15,15);IslandSession.Main.effects.EmitDirected(from,direction,IslandEffect.Muzzle);animationRig.Action("Shoot",.4f);}
            else if(!ranged&&distance<2.25f){p.Damage(boss?28:16,transform.position);}
            if(boss&&health<maxHealth*.5f){IslandSession.Main.effects.Emit(transform.position,IslandEffect.Slash);if(distance<3.5f)p.Damage(10,transform.position);}
        }
        public void Damage(float value,Vector3 source)
        {
            if(Dead)return;health=Mathf.Max(0,health-value);IslandSession.Main.effects.Emit(transform.position+Vector3.up,IslandEffect.Hit);
            {
                // Cảm giác đòn đánh: khựng hình, chớp đỏ, đẩy lùi, số sát thương, rung camera.
                var ss=IslandSession.Main;bool kill=health<=0;bool melee=(source-ss.player.transform.position).sqrMagnitude<9;
                IslandFeedback.HitStop(melee?(kill?.14f:.075f):(kill?.08f:.03f),animationRig!=null?animationRig.animator:null,melee?ss.player.animationRig.animator:null);
                IslandFeedback.Flash(transform,new Color(1f,.38f,.32f),.14f);
                if(agent!=null&&agent.enabled)IslandFeedback.Knockback(agent,transform.position-source,kill?1.1f:(boss?.2f:.5f));
                if(!melee&&ShotHit!=null)ShotHit(kill);
                IslandFeedback.DamageNumber(transform.position+Vector3.up*2.1f,value,kill||value>=30);
                ss.player.cameraRig.Shake(kill?.2f:melee?.09f:.05f);
                if(kill)IslandAudio.Sfx("land",transform.position,1f);
            }
            if(health>0){stunUntil=Time.time+.35f;attacking=false;animationRig.Action("Hit",.35f);return;}
            agent.isStopped=true;agent.enabled=false;animationRig.Action("Death",2);IslandDeathFx.Play(gameObject,1.2f,true);foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;
            var s=IslandSession.Main;s.kills++;s.defeated.Add(id);s.Notify("Đã hạ "+displayName);s.hud.Refresh();
            DropLoot();
        }
        // Hạ kẻ địch rơi túi đạn (boss rơi thêm băng cứu thương). Mã nhặt gắn theo id kẻ địch:
        // đã nhặt thì không rơi lại khi tải bản lưu, chưa nhặt thì túi vẫn nằm tại chỗ.
        public const int AmmoDrop = 4, RangedAmmoDrop = 6, BossAmmoDrop = 12;
        void DropLoot()
        {
            var p = transform.position + Vector3.up * .6f;
            int ammo = boss ? BossAmmoDrop : ranged ? RangedAmmoDrop : AmmoDrop;
            IslandInteraction.SpawnLoot(p, "ammo", ammo, "drop_ammo_" + id);
            if (boss) IslandInteraction.SpawnLoot(p + transform.right * .7f, "bandage", 2, "drop_bandage_" + id);
        }
        void OnDestroy(){if(IslandSession.Main!=null)IslandSession.Main.enemies.Remove(this);}
    }
}
