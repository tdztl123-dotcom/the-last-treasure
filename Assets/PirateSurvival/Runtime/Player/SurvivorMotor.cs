using UnityEngine;

namespace PirateSurvival
{
    [RequireComponent(typeof(CharacterController))]
    public class SurvivorMotor : MonoBehaviour
    {
        public IslandConfig config;public ActorAnimation animationRig;public OrbitCamera cameraRig;public SurvivorCombat combat;
        public float health=100,stamina=100,hunger=100,thirst=100,oxygen=100,waterLevel;
        public bool Swimming,Grounded;public float Speed;public Vector3 Velocity;
        [Tooltip("Height of the mouth above the actor origin in the authored horizontal swim pose.")]
        public float swimAirwayHeight=1.12f;
        public bool HeadUnderwater{get;private set;}
        public float SwimVerticalInput{get;private set;}
        public float InvulnerableUntil;
        [HideInInspector] public bool automatedInput,automatedJump,automatedSprint,automatedDive;
        [HideInInspector] public Vector2 automatedMove;
        CharacterController controller;Vector3 planar,planarSmoothing;float vertical,coyote,jumpBuffer,deathTime=-1,splashTime,waterEnteredAt,filteredAirwayHeight,lastSupport=-100;
        public bool Dead{get{return health<=0;}}
        public CharacterController Controller{get{if(controller==null)controller=GetComponent<CharacterController>();return controller;}}
        void Awake(){controller=GetComponent<CharacterController>();filteredAirwayHeight=swimAirwayHeight;}
        void Update()
        {
            var session=IslandSession.Main;if(session==null)return;
            float dt=Time.deltaTime;if(dt<=0)return;
            if(climbing){UpdateClimb(dt);return;}
            if(Dead){if(deathTime<0){deathTime=Time.time+2.6f;animationRig.Action("Death",2.5f);IslandDeathFx.Play(gameObject,.6f,false);session.Notify("Bạn đã gục ngã. Đang trở về trại…",3);}if(Time.time>deathTime){IslandDeathFx.Restore(gameObject);Teleport(session.checkpoint);health=config.maxHealth;stamina=config.maxStamina;oxygen=100;hunger=Mathf.Max(35,hunger);thirst=Mathf.Max(35,thirst);deathTime=-1;session.Save();}return;}
            bool wasSwimming=Swimming;
            float waterDepth=waterLevel-transform.position.y;
            // A shallow shoreline remains walkable. Separate enter/exit depths prevent the
            // repeated ground/swim switching that previously made the body pop at the surface.
            if(!Swimming)Swimming=waterDepth>.88f&&(!controller.isGrounded||waterDepth>1.14f);
            else if(waterDepth<.58f||(controller.isGrounded&&waterDepth<1.02f))Swimming=false;
            if(Swimming&&!wasSwimming){vertical=Mathf.Clamp(vertical,-1.2f,0);waterEnteredAt=Time.time;filteredAirwayHeight=swimAirwayHeight;}
            if(!Swimming&&wasSwimming){vertical=Mathf.Min(vertical,0);SwimVerticalInput=0;HeadUnderwater=false;}
            if(controller.isGrounded)lastSupport=Time.time;
            bool wasGrounded=Grounded;Grounded=!Swimming&&(controller.isGrounded||(Time.time-lastSupport<.09f&&vertical<=0));
            if(Grounded&&!wasGrounded&&vertical< -4){animationRig.Action("Land",.18f);session.effects.Emit(transform.position,IslandEffect.Landing);}
            if(Grounded){coyote=Time.time+.12f;if(vertical<0)vertical=-2;}
            if(wasSwimming!=Swimming&&Time.time>splashTime){splashTime=Time.time+.4f;session.effects.Emit(new Vector3(transform.position.x,waterLevel,transform.position.z),IslandEffect.Splash);}
            // Bản đơn giản: chỉ còn Máu. Không đói, khát, thể lực hay khí.
            hunger=thirst=stamina=100;
            Vector3 airway=animationRig!=null?animationRig.AirwayPosition:transform.position+Vector3.up*(controller.height-.15f);
            // Oxygen follows the animated head, including horizontal strokes and head lift.
            // The dead band avoids flicker when the mouth just touches the waterline.
            if(!Swimming)HeadUnderwater=false;
            else if(!HeadUnderwater&&airway.y<waterLevel-.055f)HeadUnderwater=true;
            else if(HeadUnderwater&&airway.y>waterLevel+.045f)HeadUnderwater=false;
            oxygen=100;
            if(Swimming&&Time.time-waterEnteredAt>.28f)
            {
                float measured=Mathf.Clamp(airway.y-transform.position.y,.55f,1.85f);
                filteredAirwayHeight=Mathf.Lerp(filteredAirwayHeight,measured,1-Mathf.Exp(-dt*7));
            }
            if(session.UIBlocked)
            {
                animationRig.SetMoveIntent(0);planar=Vector3.SmoothDamp(planar,Vector3.zero,ref planarSmoothing,.12f,Mathf.Infinity,dt);
                if(!Swimming)vertical=Mathf.Max(vertical-config.gravity*dt,-35);else UpdateSwimmingVertical(0,0,dt);
                controller.Move((planar+Vector3.up*vertical)*dt);Velocity=controller.velocity;Speed=new Vector2(Velocity.x,Velocity.z).magnitude;
                animationRig.SetSwimmingVelocity(Velocity);animationRig.Locomotion(Speed,Swimming,Grounded,false,false);return;
            }
            var input=automatedInput?automatedMove:new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));input=Vector2.ClampMagnitude(input,1);
            var forward=cameraRig.transform.forward;forward.y=0;forward.Normalize();var right=cameraRig.transform.right;right.y=0;right.Normalize();var desired=forward*input.y+right*input.x;
            if((automatedInput?automatedJump:Input.GetKeyDown(KeyCode.Space)))jumpBuffer=Time.time+.12f;
                        bool sprint=!Swimming&&(automatedInput?automatedSprint:Input.GetKey(KeyCode.LeftShift))&&input.sqrMagnitude>.1f&&!combat.Busy&&!combat.Aiming;
            float speed=Swimming?config.swimSpeed:sprint?config.sprintSpeed:config.walkSpeed;
            if(combat.Busy)speed*=.45f;if(combat.Blocking)speed*=.55f;
                        if(Swimming&&(automatedInput?automatedJump:Input.GetKeyDown(KeyCode.Space))&&TryStartClimb())return;
            if(Swimming)
            {
                float swimY=((automatedInput?automatedJump:Input.GetKey(KeyCode.Space))?1:0)-((automatedInput?automatedDive:Input.GetKey(KeyCode.LeftControl))?1:0);
                float pitched=HeadUnderwater&&Time.time-waterEnteredAt>.4f?cameraRig.transform.forward.y*input.y*.65f:0;
                UpdateSwimmingVertical(swimY,pitched,dt);coyote=0;jumpBuffer=0;
            }
            else
            {
                if(jumpBuffer>Time.time&&coyote>Time.time&&!combat.Busy){vertical=Mathf.Sqrt(2*config.gravity*config.jumpHeight);coyote=0;jumpBuffer=0;animationRig.Action("Jump",.35f);}
                vertical=Mathf.Max(vertical-config.gravity*dt,-35);
            }
            animationRig.SetMoveIntent(desired.magnitude*speed);
            planar=Vector3.SmoothDamp(planar,desired*speed,ref planarSmoothing,.12f,Mathf.Infinity,dt);
            if(desired.sqrMagnitude<.001f&&planar.sqrMagnitude<.0004f){planar=Vector3.zero;planarSmoothing=Vector3.zero;}
            Vector3 move=planar+Vector3.up*vertical+combat.DodgeVelocity;
            controller.Move(move*dt);Velocity=controller.velocity;Speed=new Vector2(Velocity.x,Velocity.z).magnitude;
            var face=combat.Aiming||combat.Blocking?forward:planar.sqrMagnitude>.03f?planar:desired;
            if(face.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(face),1-Mathf.Exp(-dt*10));
            animationRig.SetSwimmingVelocity(Velocity);animationRig.Locomotion(Speed,Swimming,Grounded,combat.Aiming,combat.Blocking);
            if(transform.position.y<-20){health=0;}
        }
        void UpdateSwimmingVertical(float input,float pitched,float dt)
        {
            SwimVerticalInput=input;
            float surfaceOrigin=waterLevel+.075f-filteredAirwayHeight;
            float surfaceError=surfaceOrigin-transform.position.y;
            float desired;
            if(input<-.1f)desired=-config.swimSpeed*.8f;
            else if(input>.1f)desired=Mathf.Min(config.swimSpeed*.85f,Mathf.Max(0,surfaceError+.04f)*5);
            else if(Mathf.Abs(pitched)>.12f)desired=pitched*config.swimSpeed;
            else desired=surfaceError>.8f?.24f:Mathf.Clamp(surfaceError*4-vertical*.65f,-1.2f,1.2f);
            // Always cap upward travel at the actual animated mouth clearance. Space means
            // resurfacing, rather than launching the swimmer out of the water into Fall.
            if(desired>0)desired=Mathf.Min(desired,Mathf.Max(0,surfaceError+.06f)*6);
            vertical=Mathf.MoveTowards(vertical,desired,dt*5.5f);
        }
        // ---- Leo từ nước lên bờ / cầu tàu / mép đá ----
        bool climbing;float climbTime;Vector3 climbFrom,climbTo;Quaternion climbFace;
        readonly RaycastHit[] climbHits=new RaycastHit[8];
        public bool Climbing{get{return climbing;}}
        bool TryStartClimb()
        {
            var forward=transform.forward;forward.y=0;if(forward.sqrMagnitude<.01f)return false;forward.Normalize();
            float r=Controller.radius,h=Controller.height;int mask=~(1<<28);
            // Tìm mép phía trước: quét xuống từ trên cao tại các khoảng cách 0.5–1.3 m.
            for(float d=.5f;d<=1.3f;d+=.2f)
            {
                var top=transform.position+forward*(d+r)+Vector3.up*(waterLevel-transform.position.y+2.4f);
                RaycastHit hit;
                if(!Physics.SphereCast(top,.12f,Vector3.down,out hit,3.4f,mask,QueryTriggerInteraction.Ignore))continue;
                if(hit.collider.transform.IsChildOf(transform)||hit.normal.y<.7f)continue;
                float rise=hit.point.y-waterLevel;
                if(rise<-.2f||rise>1.9f)continue; // quá thấp thì cứ bơi vào, quá cao thì không leo được
                var stand=hit.point+Vector3.up*.02f;
                // Phải đủ chỗ đứng cho nhân vật.
                var bottom=stand+Vector3.up*(r+.05f);var head=stand+Vector3.up*(h-r);
                if(Physics.CheckCapsule(bottom,head,r*.9f,mask,QueryTriggerInteraction.Ignore))continue;
                climbing=true;climbTime=0;climbFrom=transform.position;climbTo=stand;climbFace=Quaternion.LookRotation(forward);
                Swimming=false;HeadUnderwater=false;vertical=0;planar=planarSmoothing=Vector3.zero;
                animationRig.Action("Jump",.55f);
                var s=IslandSession.Main;if(s!=null){s.effects.Emit(new Vector3(transform.position.x,waterLevel,transform.position.z),IslandEffect.Splash);}
                return true;
            }
            return false;
        }
        void UpdateClimb(float dt)
        {
            const float duration=.55f;climbTime+=dt;float k=Mathf.Clamp01(climbTime/duration);
            // Lên cao trước, tiến tới sau: theo cung cong cho tự nhiên.
            float up=Mathf.SmoothStep(0,1,Mathf.Clamp01(k/.65f)),fwd=Mathf.SmoothStep(0,1,Mathf.Clamp01((k-.3f)/.7f));
            var target=new Vector3(Mathf.Lerp(climbFrom.x,climbTo.x,fwd),Mathf.Lerp(climbFrom.y,climbTo.y+.15f,up)-.15f*fwd,Mathf.Lerp(climbFrom.z,climbTo.z,fwd));
            var c=Controller;bool was=c.enabled;c.enabled=false;transform.position=target;c.enabled=was;
            transform.rotation=Quaternion.Slerp(transform.rotation,climbFace,1-Mathf.Exp(-dt*12));
            Velocity=Vector3.zero;Speed=0;animationRig.SetSwimmingVelocity(Vector3.zero);
            if(k>=1){climbing=false;Grounded=true;lastSupport=Time.time;vertical=-2;animationRig.Action("Land",.2f);}
        }
        public void Teleport(Vector3 p){climbing=false;var c=Controller;bool enabled=c.enabled;c.enabled=false;transform.position=p;c.enabled=enabled;vertical=0;planar=planarSmoothing=Vector3.zero;Velocity=Vector3.zero;Speed=0;Swimming=false;Grounded=false;lastSupport=-100;coyote=jumpBuffer=0;HeadUnderwater=false;SwimVerticalInput=0;filteredAirwayHeight=swimAirwayHeight;if(animationRig!=null)animationRig.ResetMovement();}
        public bool Spend(float amount){return true;} // không còn thể lực
        public void Damage(float damage,Vector3 source)
        {
            if(Dead||Time.time<InvulnerableUntil)return;
            if(combat.TryBlock(source)){damage*=.15f;if(combat.PerfectBlock)damage=0;}
            if(damage>0){health=Mathf.Max(0,health-damage);IslandFeedback.Hurt(Mathf.Clamp01(damage/30f)+.25f);InvulnerableUntil=Time.time+.3f;cameraRig.Shake(.12f);IslandSession.Main.effects.Emit(transform.position+Vector3.up,IslandEffect.Hit);if(!Dead)animationRig.Action("Hit",.3f);}
        }
    }
}
