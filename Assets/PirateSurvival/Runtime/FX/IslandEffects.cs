using UnityEngine;
using UnityEngine.Rendering;

namespace PirateSurvival
{
    public enum IslandEffect{Hit,Muzzle,Slash,Splash,Heal,Reward,Warning,Block,Footstep,Landing,Smoke}
    public class IslandEffects : MonoBehaviour
    {
        public Material smokeMaterial,decalMaterial,projectileMaterial;
        public float impactLifetime=45;
        ParticleSystem[] emitters;LineRenderer[] tracers,arcs;float[] tracerUntil,arcUntil;int next,nextLine,nextArc;
        Material glow,ownedSmoke,ownedDecal,ownedBullet;Texture2D ownedTexture;Mesh ownedDecalMesh;
        Projectile[] bullets;ImpactMark[] marks;int nextBullet,nextMark;
        readonly RaycastHit[] sweep=new RaycastHit[64],support=new RaycastHit[12];
        class Projectile{public Transform root,owner;public LineRenderer trail;public Vector3 position,velocity,source;public float damage,remaining;public bool active;}
        class ImpactMark{public Transform root,surface;public Renderer renderer;public Vector3 localPoint,localNormal;public float until,roll;public bool active;public MaterialPropertyBlock properties=new MaterialPropertyBlock();}
        public int ActiveProjectileCount{get{int n=0;if(bullets!=null)foreach(var p in bullets)if(p.active)n++;return n;}}
        public int ActiveImpactCount{get{int n=0;if(marks!=null)foreach(var p in marks)if(p.active)n++;return n;}}
        public Vector3 LastProjectileOrigin{get;private set;}public Vector3 LastProjectileDirection{get;private set;}
        public void Initialize(Material material)
        {
            if(emitters!=null)return;glow=material;
            if(smokeMaterial==null){var smokeShader=Shader.Find("Universal Render Pipeline/Particles/Unlit");ownedSmoke=new Material(smokeShader!=null?smokeShader:Shader.Find("Particles/Standard Unlit"));ownedSmoke.SetFloat("_Mode",2);ownedSmoke.SetFloat("_Surface",1);ownedSmoke.SetFloat("_Blend",0);ownedSmoke.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");ownedSmoke.SetOverrideTag("RenderType","Transparent");ownedSmoke.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);ownedSmoke.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);ownedSmoke.SetInt("_ZWrite",0);ownedSmoke.EnableKeyword("_ALPHABLEND_ON");ownedSmoke.renderQueue=3000;if(material!=null)ownedSmoke.mainTexture=material.mainTexture;smokeMaterial=ownedSmoke;}
            if(projectileMaterial==null){ownedBullet=new Material(IslandBuild.LitShader);ownedBullet.color=new Color(.37f,.28f,.16f);ownedBullet.SetFloat("_Metallic",.75f);ownedBullet.SetFloat("_Glossiness",.6f);ownedBullet.SetFloat("_Smoothness",.6f);projectileMaterial=ownedBullet;}
            if(decalMaterial==null){var shader=Shader.Find("Pirate Survival/Impact Decal");if(shader==null)shader=Shader.Find("Unlit/Transparent");ownedDecal=new Material(shader);ownedTexture=MakeImpactTexture();ownedDecal.mainTexture=ownedTexture;decalMaterial=ownedDecal;}
            emitters=new ParticleSystem[64];tracers=new LineRenderer[12];tracerUntil=new float[12];arcs=new LineRenderer[10];arcUntil=new float[10];
            for(int i=0;i<emitters.Length;i++){
                var g=new GameObject("Pooled_Burst_"+i);g.transform.SetParent(transform,false);var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var m=p.main;m.playOnAwake=false;m.loop=false;m.duration=1;m.startLifetime=.35f;m.startSpeed=2;m.startSize=.06f;m.maxParticles=80;m.simulationSpace=ParticleSystemSimulationSpace.World;
                var emission=p.emission;emission.enabled=false;var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=28;shape.radius=.025f;
                var fade=p.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.07f),new GradientAlphaKey(.8f,.55f),new GradientAlphaKey(0,1)});fade.color=gradient;
                var size=p.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.4f,1,1.1f));var renderer=p.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;emitters[i]=p;
            }
            for(int i=0;i<tracers.Length;i++)tracers[i]=Line("Pooled_Tracer_"+i,2,.022f);
            for(int i=0;i<arcs.Length;i++)arcs[i]=Line("Pooled_Slash_Ripple_"+i,16,.025f);
            bullets=new Projectile[24];for(int i=0;i<bullets.Length;i++){var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name="Pooled_MusketBall_"+i;g.transform.SetParent(transform,false);Destroy(g.GetComponent<Collider>());g.transform.localScale=Vector3.one*.027f;var r=g.GetComponent<Renderer>();r.sharedMaterial=projectileMaterial;r.shadowCastingMode=ShadowCastingMode.Off;var l=Line("Pooled_BulletTrail_"+i,2,.016f);l.startColor=new Color(1,.78f,.4f,.65f);l.endColor=Color.clear;g.SetActive(false);bullets[i]=new Projectile{root=g.transform,trail=l};}
            marks=new ImpactMark[40];ownedDecalMesh=DecalMesh();for(int i=0;i<marks.Length;i++){var g=new GameObject("Pooled_BulletMark_"+i,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(transform,false);g.GetComponent<MeshFilter>().sharedMesh=ownedDecalMesh;var r=g.GetComponent<Renderer>();r.sharedMaterial=decalMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;g.SetActive(false);marks[i]=new ImpactMark{root=g.transform,renderer=r};}
        }
        LineRenderer Line(string name,int points,float width){var g=new GameObject(name);g.transform.SetParent(transform,false);var l=g.AddComponent<LineRenderer>();l.sharedMaterial=glow;l.useWorldSpace=true;l.positionCount=points;l.startWidth=width;l.endWidth=0;l.startColor=new Color(1,.87f,.6f,.8f);l.endColor=Color.clear;l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;l.enabled=false;l.numCapVertices=2;return l;}
        public void Emit(Vector3 position,IslandEffect type)
        {
            EmitDirected(position,Vector3.up,type);
        }
        public void EmitDirected(Vector3 position,Vector3 direction,IslandEffect type)
        {
            IslandAudio.Effect(type,position);
            if(emitters==null)return;if(direction.sqrMagnitude<.001f)direction=Vector3.up;
            switch(type){
                case IslandEffect.Muzzle:Burst(position,direction,new Color(1,.72f,.2f),12,.075f,5.5f,.095f,18,.1f,false);Burst(position,direction,new Color(.66f,.66f,.6f,.46f),10,1.15f,.75f,.2f,25,-.08f,true);break;
                case IslandEffect.Hit:Burst(position,direction,new Color(1,.58f,.22f),14,.2f,3.3f,.035f,65,.6f,false);Burst(position,direction,new Color(.49f,.43f,.34f,.55f),9,.65f,.7f,.16f,55,.05f,true);break;
                case IslandEffect.Block:Burst(position,direction,new Color(1,.86f,.45f),22,.24f,4.5f,.038f,75,.7f,false);break;
                case IslandEffect.Slash:Slash(position,direction,0);break;
                case IslandEffect.Splash:Burst(position,Vector3.up,new Color(.5f,.83f,.9f,.85f),28,.62f,2.5f,.07f,58,1.1f,false);Ripple(position,.7f);break;
                case IslandEffect.Heal:Burst(position,Vector3.up,new Color(.27f,.85f,.63f,.6f),14,1.1f,.45f,.065f,40,-.05f,false);break;
                case IslandEffect.Reward:Burst(position,Vector3.up,new Color(1,.79f,.3f),44,1.2f,2.2f,.055f,52,.35f,false);Burst(position,Vector3.up,new Color(.23f,.78f,.7f,.45f),12,.85f,.7f,.2f,65,-.1f,true);break;
                case IslandEffect.Warning:Burst(position,Vector3.up,new Color(1,.32f,.16f,.7f),9,.55f,.25f,.065f,40,-.04f,false);break;
                case IslandEffect.Footstep:Burst(position,direction,new Color(.6f,.52f,.39f,.26f),4,.42f,.3f,.11f,70,.1f,true);break;
                case IslandEffect.Landing:Burst(position,direction,new Color(.59f,.5f,.37f,.32f),14,.5f,.75f,.15f,75,.15f,true);break;
                case IslandEffect.Smoke:Burst(position,direction,new Color(.62f,.6f,.52f,.45f),12,.9f,.6f,.2f,40,-.08f,true);break;
            }
        }
        void Burst(Vector3 point,Vector3 direction,Color color,int count,float lifetime,float speed,float size,float angle,float gravity,bool smoke)
        {
            ParticleSystem p=null;for(int k=0;k<emitters.Length;k++){var c=emitters[(next+k)%emitters.Length];if(c.particleCount==0){p=c;next=(next+k+1)%emitters.Length;break;}}if(p==null){p=emitters[next++%emitters.Length];p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}p.transform.SetPositionAndRotation(point,Quaternion.LookRotation(direction.normalized));var m=p.main;m.startColor=color;m.startLifetime=new ParticleSystem.MinMaxCurve(lifetime*.65f,lifetime);m.startSpeed=new ParticleSystem.MinMaxCurve(speed*.5f,speed);m.startSize=new ParticleSystem.MinMaxCurve(size*.6f,size);m.gravityModifier=gravity;m.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);var shape=p.shape;shape.angle=angle;shape.radius=smoke?.06f:.025f;var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=smoke?smokeMaterial:glow;r.renderMode=smoke?ParticleSystemRenderMode.Billboard:ParticleSystemRenderMode.Stretch;r.lengthScale=smoke?1:1.7f;r.velocityScale=smoke?0:.06f;p.Play();p.Emit(count);
        }
        public void Slash(Vector3 point,Vector3 forward,int combo)
        {
            IslandAudio.Sfx("whoosh",point,.55f);
            if(arcs==null)return;forward.y=0;if(forward.sqrMagnitude<.01f)forward=Vector3.forward;forward.Normalize();Vector3 side=Vector3.Cross(Vector3.up,forward);int i=nextArc++%arcs.Length;var l=arcs[i];l.widthMultiplier=1;l.startWidth=combo==2?.11f:.08f;l.endWidth=.01f;l.startColor=new Color(.92f,.97f,1,.85f);l.endColor=new Color(1,.72f,.35f,0);for(int k=0;k<l.positionCount;k++){float a=Mathf.Lerp(-65,65,k/(float)(l.positionCount-1))*Mathf.Deg2Rad;var offset=(forward*Mathf.Cos(a)+side*Mathf.Sin(a))*1.05f;offset.y+=combo==2?Mathf.Sin(a)*.45f:0;l.SetPosition(k,point+offset);}l.enabled=true;arcUntil[i]=Time.time+.17f;
        }
        public void Ripple(Vector3 point,float radius)
        {
            if(arcs==null)return;int i=nextArc++%arcs.Length;var l=arcs[i];l.widthMultiplier=1;l.startWidth=.02f;l.endWidth=.012f;l.startColor=new Color(.6f,.9f,.95f,.4f);l.endColor=new Color(.6f,.9f,.95f,.2f);for(int k=0;k<l.positionCount;k++){float a=k/(float)(l.positionCount-1)*Mathf.PI*2;l.SetPosition(k,point+new Vector3(Mathf.Sin(a)*radius,.012f,Mathf.Cos(a)*radius));}l.enabled=true;arcUntil[i]=Time.time+.38f;
        }
        public void Shot(Vector3 from,Vector3 to){if(tracers==null)return;int i=nextLine++%tracers.Length;tracers[i].SetPosition(0,from);tracers[i].SetPosition(1,to);tracers[i].widthMultiplier=1;tracers[i].enabled=true;tracerUntil[i]=Time.time+.09f;}
        public bool LaunchBullet(Transform owner,Vector3 from,Vector3 direction,float speed,float damage,float range=90)
        {
            if(bullets==null||direction.sqrMagnitude<.001f)return false;int index=-1;for(int k=0;k<bullets.Length;k++){int i=(nextBullet+k)%bullets.Length;if(!bullets[i].active){index=i;break;}}if(index<0)return false;
            nextBullet=(index+1)%bullets.Length;var p=bullets[index];p.owner=owner;p.source=owner!=null?owner.position:from;p.position=from;p.velocity=direction.normalized*Mathf.Max(1,speed);p.damage=damage;p.remaining=range;p.active=true;p.root.position=from;p.root.gameObject.SetActive(true);p.trail.enabled=true;p.trail.SetPosition(0,from);p.trail.SetPosition(1,from);LastProjectileOrigin=from;LastProjectileDirection=direction.normalized;return true;
        }
        void Update()
        {
            if(emitters==null)return;for(int i=0;i<tracers.Length;i++)if(tracers[i].enabled){if(Time.time>tracerUntil[i])tracers[i].enabled=false;else tracers[i].widthMultiplier=Mathf.Clamp01((tracerUntil[i]-Time.time)/.075f);}for(int i=0;i<arcs.Length;i++)if(arcs[i].enabled){if(Time.time>arcUntil[i])arcs[i].enabled=false;else arcs[i].widthMultiplier=Mathf.SmoothStep(0,1,Mathf.Clamp01((arcUntil[i]-Time.time)/.12f));}
            float dt=Mathf.Min(Time.deltaTime,.1f);foreach(var p in bullets){if(!p.active||dt<=0)continue;p.velocity+=Vector3.down*(.65f*dt);var delta=p.velocity*dt;float distance=Mathf.Min(delta.magnitude,p.remaining);float water=IslandSession.Main!=null&&IslandSession.Main.player!=null?IslandSession.Main.player.waterLevel:0;var end=p.position+delta.normalized*distance;bool entersWater=p.position.y>=water&&end.y<water;if(entersWater){float t=(p.position.y-water)/Mathf.Max(.0001f,p.position.y-end.y);distance*=t;end=p.position+delta.normalized*distance;}RaycastHit hit;
                if(Sweep(p.owner,p.position,delta.normalized,distance,out hit)){var enemy=hit.collider.GetComponentInParent<IslandEnemy>();var player=hit.collider.GetComponentInParent<SurvivorMotor>();if(enemy!=null){enemy.Damage(p.damage,p.source);EmitDirected(hit.point,hit.normal,IslandEffect.Hit);}else if(player!=null){player.Damage(p.damage,p.source);EmitDirected(hit.point,hit.normal,IslandEffect.Hit);}else Impact(hit);Disable(p);continue;}
                if(entersWater){Emit(end,IslandEffect.Splash);Disable(p);continue;}p.position=end;p.remaining-=distance;p.root.position=end;p.trail.SetPosition(0,end-p.velocity.normalized*Mathf.Min(.85f,distance));p.trail.SetPosition(1,end);if(p.remaining<=.001f||end.y<water-3)Disable(p);
            }
            foreach(var mark in marks){if(!mark.active)continue;if(mark.surface==null||Time.time>=mark.until){mark.active=false;mark.root.gameObject.SetActive(false);continue;}var normal=mark.surface.TransformDirection(mark.localNormal).normalized;mark.root.SetPositionAndRotation(mark.surface.TransformPoint(mark.localPoint)+normal*.003f,Quaternion.LookRotation(normal)*Quaternion.Euler(0,0,mark.roll));mark.properties.SetColor("_Color",new Color(1,1,1,Mathf.Clamp01((mark.until-Time.time)/3)));mark.renderer.SetPropertyBlock(mark.properties);}
        }
        bool Sweep(Transform owner,Vector3 from,Vector3 direction,float distance,out RaycastHit nearest)
        {
            nearest=new RaycastHit();int n=Physics.SphereCastNonAlloc(from,.018f,direction,sweep,distance,~(1<<28),QueryTriggerInteraction.Ignore);float closest=distance+.001f;bool found=false;for(int i=0;i<n;i++){var c=sweep[i].collider;if(c==null||owner!=null&&c.transform.IsChildOf(owner))continue;if(sweep[i].distance<closest){closest=sweep[i].distance;nearest=sweep[i];found=true;}}return found;
        }
        void Disable(Projectile p){p.active=false;p.root.gameObject.SetActive(false);p.trail.enabled=false;p.owner=null;}
        public void Impact(RaycastHit hit)
        {
            EmitDirected(hit.point+hit.normal*.008f,hit.normal,IslandEffect.Hit);if(marks==null||hit.collider==null||!hit.collider.enabled||hit.normal.sqrMagnitude<.5f)return;float size=.085f;var tangent=Vector3.Cross(hit.normal,Vector3.up);if(tangent.sqrMagnitude<.01f)tangent=Vector3.Cross(hit.normal,Vector3.right);tangent.Normalize();var across=Vector3.Cross(hit.normal,tangent).normalized;
            for(int corner=0;corner<4;corner++){var point=hit.point+tangent*((corner&1)==0?-size*.48f:size*.48f)+across*((corner&2)==0?-size*.48f:size*.48f);int n=Physics.RaycastNonAlloc(point+hit.normal*.06f,-hit.normal,support,.12f,~(1<<28),QueryTriggerInteraction.Ignore);bool supported=false;for(int k=0;k<n;k++)if(support[k].collider==hit.collider&&Vector3.Dot(support[k].normal,hit.normal)>.93f){supported=true;break;}if(!supported)return;}
            var mark=marks[nextMark++%marks.Length];mark.surface=hit.collider.transform;mark.localPoint=mark.surface.InverseTransformPoint(hit.point);mark.localNormal=mark.surface.InverseTransformDirection(hit.normal);mark.until=Time.time+impactLifetime;mark.roll=Random.Range(0f,360f);mark.active=true;mark.root.localScale=Vector3.one*size;mark.root.gameObject.SetActive(true);mark.properties.SetColor("_Color",Color.white);mark.renderer.SetPropertyBlock(mark.properties);
        }
        static Mesh DecalMesh(){var m=new Mesh{name="Pooled impact quad"};m.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};m.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};m.triangles=new[]{0,1,2,0,2,3};m.RecalculateNormals();m.RecalculateBounds();return m;}
        public static Texture2D MakeImpactTexture()
        {
            var t=new Texture2D(64,64,TextureFormat.RGBA32,true);t.name="Musket ball scorch";t.wrapMode=TextureWrapMode.Clamp;for(int y=0;y<64;y++)for(int x=0;x<64;x++){var p=(new Vector2(x+.5f,y+.5f)-new Vector2(32,32))/32;float a=Mathf.Atan2(p.y,p.x),d=p.magnitude*(1+.1f*Mathf.Sin(a*7)+.065f*Mathf.Cos(a*13));float alpha=Mathf.Clamp01((.92f-d)*2.5f)*.78f,tint=Mathf.Lerp(.055f,.25f,Mathf.SmoothStep(.22f,.75f,d));if(d<.2f)alpha=.98f;t.SetPixel(x,y,new Color(tint,tint*.79f,tint*.58f,alpha));}t.Apply();return t;
        }
        void OnDestroy(){if(ownedSmoke!=null)Destroy(ownedSmoke);if(ownedBullet!=null)Destroy(ownedBullet);if(ownedDecal!=null)Destroy(ownedDecal);if(ownedTexture!=null)Destroy(ownedTexture);if(ownedDecalMesh!=null)Destroy(ownedDecalMesh);}
    }
}
