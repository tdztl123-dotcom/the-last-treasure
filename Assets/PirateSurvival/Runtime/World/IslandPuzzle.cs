using System;
using System.Collections.Generic;
using UnityEngine;
using MapStudio3D.Core;

namespace PirateSurvival
{
    /// <summary>
    /// Năm câu đố tương tác thật với vật thể:
    /// P01 bê kiện hàng đặt lên bàn cân (cân nghiêng theo khối lượng),
    /// P02 thắp lửa ba trạm theo thứ tự, P03 xoay trụ đá (mỗi trụ chiếu một tia sáng theo hướng nhìn),
    /// P04 ngồi vào pháo, xoay bằng chuột và bắn đạn bay thật ra phao,
    /// P05 đặt ấn lên ba bệ trong hang.
    /// </summary>
    public class IslandPuzzle : MonoBehaviour
    {
        public MapPuzzleSite site;public string id,title,reward,clue;
        public Transform[] mechanisms,cargo;public Vector3[] cargoHome;public Transform[] targets;
        public int[] values=new int[3],solution=new int[3];public int progress;public bool firedA,firedB;
        public bool IsSequence{get{return id.StartsWith("P02")||id.StartsWith("P07");}}
        public bool Solved{get{return IslandSession.Main!=null&&IslandSession.Main.IsSolved(id);}}
        // Câu 1–4 giải theo thứ tự tùy ý; câu 5 (rương kho báu) cần mở cửa pháo đài và hạ thuyền trưởng.
        public bool Unlocked{get{return !id.StartsWith("P05")||(IslandFortDoor.IsOpen&&IslandWow.BossDefeated);}}
        // Các câu tương tác trực tiếp bằng E lên vật thể (không mở bảng nút).
        public bool HasDirectInputs{get{return id.StartsWith("P01")||id.StartsWith("P03")||id.StartsWith("P04")||id.StartsWith("P05");}}
        /// <summary>Đang bê kiện hàng hoặc đang ngồi pháo: phím E do câu đố xử lý.</summary>
        public static IslandPuzzle Busy;
        /// <summary>Khung hình vừa đặt/nhặt/rời pháo: chặn phím E của người chơi để không nhặt lại ngay.</summary>
        public static int InputLockFrame=-10;

        int carried=-1,carriedFrame,aimCannon=-1,aimFrame;float[] padBase;Vector3[] cannonModelForward=new Vector3[2];
        LineRenderer[] beams;LineRenderer arc;Transform landMark;readonly List<GameObject> flames=new List<GameObject>();
        Transform[] wheels,tops,numerals;
        static string Roman(int i){return i==0?"I":i==1?"II":"III";}bool[] lit=new bool[3];bool cranking;
        public bool IsLit(int i){return lit!=null&&i>=0&&i<lit.Length&&lit[i];}
        GameObject[] tokens;bool motorWasEnabled;
        // Câu 1: năm kiện, chia hai bàn cho bằng nhau: 47 + 68 + 115 = 96 + 134 = 230 (cách chia duy nhất).
        Transform[] cargoLabels;
        public static readonly int[] CargoMass={47,68,115,96,134};
        static readonly string[] Seals={"","anchor","moon","skull"};
        static readonly string[] SealNames={"(trống)","Ấn mỏ neo","Ấn mặt trăng","Ấn đầu lâu"};
        static readonly string[] Dirs={"Bắc","Đông Bắc","Đông","Đông Nam","Nam","Tây Nam","Tây","Tây Bắc"};

        void Start()
        {
            if(!IslandSession.IsActivePuzzle(id))return;
            if(id.StartsWith("P05"))values=new int[3];
            AdoptVisuals();
            if(id.StartsWith("P01")&&cargo!=null){values=new int[cargo.Length];var hh=new Vector3[cargo.Length];for(int k=0;k<cargo.Length;k++)if(cargo[k]!=null)hh[k]=cargo[k].position;cargoHome=hh; /* vị trí đặt trong scene */}
            if(id.StartsWith("P02"))solution=new[]{2,1,0};
            if(id.StartsWith("P03")){solution=new[]{6,5,6};if(!Solved)values=new[]{0,0,0};} // Tây, Tây Nam, Tây (bước 45°, 0 = Bắc)
            if(Solved){SolvedVisual();return;}
            CreateDirectInputs();
            foreach(var x in FindObjectsByType<IslandInteraction>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(x.puzzle!=this)continue;
                if(x.puzzleInput<0&&HasDirectInputs)x.enabled=false; // trạm bảng nút không dùng nữa
                if(x.puzzleInput>=0){x.radius=Mathf.Max(x.radius,3.2f);var c=x.GetComponent<SphereCollider>();if(c!=null)c.radius=Mathf.Max(c.radius,1.4f/Mathf.Max(.01f,x.transform.lossyScale.x));}
            }
        }

        // Gắn mô hình thật (trụ đá, khẩu pháo) vào trục xoay để chúng chuyển động.
        void AdoptVisuals()
        {
            if(mechanisms==null)return;
            if(id.StartsWith("P02"))
            {
                wheels=new Transform[mechanisms.Length];tops=new Transform[mechanisms.Length];lit=new bool[mechanisms.Length];
                foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))for(int i=0;i<mechanisms.Length;i++)
                {
                    if(mechanisms[i]==null)continue;float d=Vector3.Distance(r.bounds.center,mechanisms[i].position);
                    if(r.name.StartsWith("SM_Prop_ShipWheel")&&d<1.5f)wheels[i]=r.transform;
                    if(r.name=="Ngon_Lua_Hai_Dang"&&d<12f&&Mathf.Abs(r.bounds.center.x-mechanisms[i].position.x)<4&&Mathf.Abs(r.bounds.center.z-mechanisms[i].position.z)<4)tops[i]=r.transform;
                }
                for(int i=0;i<tops.Length;i++)if(tops[i]!=null)foreach(var r in tops[i].GetComponentsInChildren<Renderer>())r.enabled=false;
            }
            // Trụ đá / khẩu pháo đã được gắn vào trục xoay sẵn trong scene (IslandRedesign.Apply).
            if(id.StartsWith("P03")||id.StartsWith("P04"))
            {
                string key=id.StartsWith("P03")?"Pillar":"Cannon";
                for(int i=0;i<mechanisms.Length;i++)
                {
                    var m=mechanisms[i];if(m==null)continue;Renderer best=null;
                    foreach(var r in m.GetComponentsInChildren<MeshRenderer>(true)){if(best==null&&r.name.Contains(key))best=r;SurvivalPerformance.Exempt.Add(r);}
                    foreach(var r in m.GetComponentsInChildren<Renderer>(true)){SurvivalPerformance.Exempt.Add(r);r.enabled=true;}
                    if(id.StartsWith("P04")&&i<2)cannonModelForward[i]=best!=null?m.InverseTransformDirection(best.transform.forward):Vector3.forward;
                }
                if(id.StartsWith("P04"))PlaceBuoysFar();
            }
            if(id.StartsWith("P01")&&mechanisms.Length>=2){padBase=new float[2];for(int i=0;i<2;i++)padBase[i]=mechanisms[i].position.y;}
            if(id.StartsWith("P05")){tokens=new GameObject[mechanisms.Length];foreach(var m in mechanisms)if(m!=null)foreach(var r in m.GetComponentsInChildren<Renderer>())r.enabled=false;}
        }
        static LineRenderer Line(string name,Transform parent,Color color,float width)
        {
            var g=new GameObject(name);g.transform.SetParent(parent,false);var l=g.AddComponent<LineRenderer>();
            l.positionCount=2;l.useWorldSpace=true;l.material=new Material(Shader.Find("Sprites/Default"));l.startColor=color;l.endColor=new Color(color.r,color.g,color.b,0);
            l.widthMultiplier=width;l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;l.numCapVertices=2;return l;
        }

        void CreateDirectInputs()
        {
            if(!HasDirectInputs)return;
            if(id.StartsWith("P05")){var anchor=IslandWow.TreasureChest!=null?IslandWow.TreasureChest:(mechanisms!=null&&mechanisms.Length>0?mechanisms[0]:transform);var cg=new GameObject("DirectInput_"+id+"_Chest");cg.layer=28;cg.transform.position=anchor.position+Vector3.up*.8f+Vector3.back*.6f;cg.transform.SetParent(transform,true);var cc=cg.AddComponent<SphereCollider>();cc.isTrigger=true;cc.radius=1.4f;var cx=cg.AddComponent<IslandInteraction>();cx.id=cg.name;cx.kind=InteractionKind.Puzzle;cx.puzzle=this;cx.puzzleInput=0;cx.radius=3.4f;cx.label=title;return;}
            var parts=id.StartsWith("P01")?cargo:mechanisms;if(parts==null)return;
            int count=id.StartsWith("P04")?Mathf.Min(2,parts.Length):Mathf.Min(parts.Length,values.Length);
            for(int i=0;i<count;i++)
            {
                if(parts[i]==null)continue;
                var g=new GameObject("DirectInput_"+id+"_"+i);g.layer=28;g.transform.SetParent(parts[i],false);g.transform.localPosition=Vector3.up*.5f;
                var c=g.AddComponent<SphereCollider>();c.isTrigger=true;c.radius=1.4f;
                var x=g.AddComponent<IslandInteraction>();x.id=g.name;x.kind=InteractionKind.Puzzle;x.puzzle=this;x.puzzleInput=i;x.radius=3.2f;x.label=title;
            }
        }

        bool IsCorrect()
        {
            var s=IslandSession.Main;
            if(id.StartsWith("P01")){int l=0,r=0;int[] mass=CargoMass;for(int i=0;i<values.Length&&i<mass.Length;i++){if(values[i]==0)return false;if(values[i]==1)l+=mass[i];if(values[i]==2)r+=mass[i];}return l==r&&carried<0;}
            if(id.StartsWith("P04"))return firedA&&firedB;
            if(id.StartsWith("P08"))return s.inventory.Count("library")>0&&s.inventory.Count("north")>0;
            if(id.StartsWith("P05"))return Unlocked;
            if(IsSequence)return progress==3;
            return values[0]==solution[0]&&values[1]==solution[1]&&values[2]==solution[2];
        }

        public string Description
        {
            get{
                if(Solved)return "Cơ chế đã mở. Phần thưởng đã nằm trong hành trang.";
                if(!Unlocked)return !IslandFortDoor.IsOpen?"Cửa đá pháo đài còn đóng. Cần đủ 4 vật phẩm từ bốn câu đố trên đảo.":"Thuyền trưởng bị nguyền đang canh rương trên mái pháo đài. Hạ hắn trước.";
                if(id.StartsWith("P01"))return "Đọc tờ lời dặn ghim trên vách nhà kho cũ ở cảng.";
                if(IsSequence)return "Tìm cuốn nhật ký người gác đèn ở cửa biển phía Nam.";
                if(id.StartsWith("P04"))return "Ngồi vào pháo (E), xoay bằng chuột, bắn trúng hai phao cờ đỏ ngoài vịnh.";
                if(id.StartsWith("P05"))return "Mở rương kho báu trên mái pháo đài.";
                return "Xoay ba trụ đá (E). Mỗi trụ chiếu tia sáng theo hướng nó nhìn. Đọc phiến đá cổ ở vòng đá.";
            }
        }

        public void Select(int index)
        {
            var s=IslandSession.Main;if(Solved){s.Notify("Cơ chế đã mở");return;}if(!Unlocked){s.Notify(Description);return;}
            if(IsSequence)
            {
                if(progress>=solution.Length){s.Complete(this);return;}
                if(id.StartsWith("P02")){if(!cranking&&!IsLit(index))StartCoroutine(Crank(index));return;}
                if(index==solution[progress]){progress++;Flame(index,true);s.effects.Emit(mechanisms[index].position+Vector3.up,IslandEffect.Reward);s.Notify("Ngọn lửa bùng cháy ("+progress+" / 3)");if(progress==3)s.Complete(this);}
                else{progress=0;Flame(-1,false);IslandAudio.Ui("error");s.effects.Emit(mechanisms[index].position+Vector3.up,IslandEffect.Smoke);s.Notify("Gió thổi tắt cả ba ngọn lửa — thứ tự chưa đúng");}
            }
            else if(id.StartsWith("P01")){if(carried<0)PickUp(index);}
            else if(id.StartsWith("P04")){EnterCannon(index);}
            else if(id.StartsWith("P05")){Finish();s.hud.Refresh();return;}
            else
            {
                values[index]=(values[index]+1)%8;IslandAudio.Sfx("stone",mechanisms[index].position,.7f);
                s.effects.Emit(mechanisms[index].position+Vector3.up*.2f,IslandEffect.Landing);
            }
            if(!IsSequence&&!Solved&&IsCorrect())Finish();
            s.hud.Refresh();
        }
        void Finish(){var s=IslandSession.Main;s.Complete(this);if(Solved&&s.openPuzzle==this){s.openPuzzle=null;s.SetCursor();}}

        // ---------------- P01: bê kiện hàng ----------------
        void PickUp(int i)
        {
            var s=IslandSession.Main;carried=i;carriedFrame=Time.frameCount;InputLockFrame=Time.frameCount;values[i]=0;Busy=this;
            s.Notify("Đang bê kiện "+CargoMass[i]+" kg • E để đặt xuống (lên bàn cân hoặc mặt đất)",4);IslandAudio.Sfx("land",cargo[i].position,.5f);
        }
        void Drop()
        {
            var s=IslandSession.Main;var p=s.player.transform.position;int side=-1;float best=2.8f;
            for(int k=0;k<2;k++){var d=new Vector2(mechanisms[k].position.x-p.x,mechanisms[k].position.z-p.z).magnitude;if(d<best){best=d;side=k;}}
            int i=carried;carried=-1;if(Busy==this)Busy=null;InputLockFrame=Time.frameCount;
            if(side>=0)values[i]=side+1;
            else{values[i]=0;var spot=p+s.player.transform.forward*1.1f+Vector3.up*2;RaycastHit h;if(Physics.Raycast(spot,Vector3.down,out h,5,~(1<<28|1<<29),QueryTriggerInteraction.Ignore))spot=h.point;if(spot.y<p.y-.6f||spot.y>p.y+1.2f)spot=new Vector3(spot.x,p.y,spot.z);spot.y+=cargo[i].position.y-CargoBounds(cargo[i]).min.y;cargoHome[i]=spot;}
            IslandAudio.Sfx("land",p,.8f);s.effects.Emit(p+s.player.transform.forward,IslandEffect.Landing);
            s.Notify(side>=0?"Đặt kiện lên bàn cân "+(side==0?"trái":"phải"):"Đặt kiện xuống đất");
            if(IsCorrect())Finish();
        }
        void PlaceCargo()
        {
            for(int i=0;i<cargo.Length;i++)
            {
                if(i==carried)continue;
                if(values[i]==0){cargo[i].position=Vector3.Lerp(cargo[i].position,cargoHome[i]+(CargoPivotOffset(i)),.5f);continue;}
                int side=values[i]-1;var pad=mechanisms[side];float top=pad.position.y;
                for(int prior=0;prior<i;prior++)if(prior!=carried&&values[prior]==values[i])top=Mathf.Max(top,CargoBounds(cargo[prior]).max.y);
                var bounds=CargoBounds(cargo[i]);cargo[i].position+=new Vector3(pad.position.x-bounds.center.x,top-bounds.min.y,pad.position.z-bounds.center.z);
            }
        }
        Vector3 CargoPivotOffset(int i){return Vector3.zero;}
        public static Bounds CargoBounds(Transform cargo){var rr=cargo.GetComponentsInChildren<Renderer>();bool any=false;var b=new Bounds(cargo.position,Vector3.zero);foreach(var r in rr){if(r.GetComponent<TextMesh>()!=null)continue;if(!any){b=r.bounds;any=true;}else b.Encapsulate(r.bounds);}return b;} // bỏ qua nhãn số

        // ---------------- P02: lửa hiệu ----------------
        // Quay bánh lái: ròng rọc kéo mồi lửa lên đỉnh tháp, rồi mới biết thứ tự đúng hay sai.
        System.Collections.IEnumerator Crank(int index)
        {
            var s=IslandSession.Main;cranking=true;Busy=this;s.Notify("Quay bánh lái… mồi lửa đang được kéo lên đỉnh tháp");
            var w=wheels!=null?wheels[index]:null;float t=0;
            while(t<1.4f){t+=Time.deltaTime;if(w!=null)w.Rotate(0,0,Time.deltaTime*400f,Space.Self);
                if(UnityEngine.Random.value<.25f)s.effects.Emit(Vector3.Lerp(mechanisms[index].position,TopPos(index),t/1.4f),IslandEffect.Smoke);yield return null;}
            // Lia máy quay ra xa, ngước lên đỉnh tháp để thấy lửa bùng lên.
            var oc=s.player.cameraRig.GetComponent<OrbitCamera>();var cam=Camera.main;Vector3 cp0=cam!=null?cam.transform.position:Vector3.zero;Quaternion cr0=cam!=null?cam.transform.rotation:Quaternion.identity;
            Vector3 top=TopPos(index);Vector3 away=s.player.transform.position-mechanisms[index].position;away.y=0;if(away.sqrMagnitude<.01f)away=Vector3.back;away.Normalize();
            Vector3 shot=new Vector3(top.x,mechanisms[index].position.y,top.z)+away*13f+Vector3.up*(top.y-mechanisms[index].position.y)*.55f;
            if(oc!=null)oc.enabled=false;
            if(cam!=null)for(float k=0;k<1;k+=Time.deltaTime/.7f){float e=k*k*(3-2*k);cam.transform.position=Vector3.Lerp(cp0,shot,e);cam.transform.rotation=Quaternion.Slerp(cr0,Quaternion.LookRotation(top-shot),e);yield return null;}
            if(index==solution[progress]){progress++;Flame(index,true);s.effects.Emit(TopPos(index),IslandEffect.Reward);s.Notify("Lửa hiệu bùng cháy trên đỉnh tháp ("+progress+" / 3)");if(progress==3)s.Complete(this);}
            else{progress=0;Flame(-1,false);IslandAudio.Ui("error");s.effects.Emit(TopPos(index),IslandEffect.Smoke);s.Notify("Lửa vừa lên tới đỉnh thì gió thổi tắt cả — thứ tự chưa đúng");}
            yield return new WaitForSeconds(1.8f);
            if(cam!=null)for(float k=0;k<1;k+=Time.deltaTime/.5f){cam.transform.position=Vector3.Lerp(shot,cp0,k);cam.transform.rotation=Quaternion.Slerp(Quaternion.LookRotation(top-shot),cr0,k);yield return null;}
            if(oc!=null)oc.enabled=true;
            cranking=false;if(Busy==this)Busy=null;InputLockFrame=Time.frameCount;
        }
        Vector3 TopPos(int i){return tops!=null&&i<tops.Length&&tops[i]!=null?tops[i].position:mechanisms[i].position+Vector3.up*1.6f;}
        void Flame(int index,bool on)
        {
            if(!on){foreach(var f in flames)if(f!=null)Destroy(f);flames.Clear();if(lit!=null)for(int k=0;k<lit.Length;k++)lit[k]=false;
                if(tops!=null)foreach(var tp in tops)if(tp!=null)foreach(var r in tp.GetComponentsInChildren<Renderer>())r.enabled=false;return;}
            if(lit!=null&&index<lit.Length)lit[index]=true;
            if(tops!=null&&index<tops.Length&&tops[index]!=null)foreach(var r in tops[index].GetComponentsInChildren<Renderer>())r.enabled=true;
            var g=new GameObject("Lua_Hieu");g.transform.position=TopPos(index);flames.Add(g);
            var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.6f,.2f);l.range=14;l.intensity=2.4f;l.shadows=LightShadows.None;
            var ps=g.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var m=ps.main;m.startLifetime=.9f;m.startSpeed=2.6f;m.startSize=new ParticleSystem.MinMaxCurve(.25f,.55f);m.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.85f,.3f),new Color(1,.35f,.1f));m.maxParticles=80;
            var e=ps.emission;e.rateOverTime=30;var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Cone;sh.angle=12;sh.radius=.25f;sh.rotation=new Vector3(-90,0,0);
            var col=ps.colorOverLifetime;col.enabled=true;var gr=new Gradient();gr.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.red,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});col.color=gr;
            var pr=g.GetComponent<ParticleSystemRenderer>();pr.material=new Material(Shader.Find("Sprites/Default"));pr.material.mainTexture=ToonUI.Circle.texture;ps.Play();
        }

        // ---------------- P04: ngồi pháo ----------------
        // Bắn thật theo đường đạn: chuột trái/phải xoay hướng, chuột lên/xuống nâng hạ nòng.
        // Chỉ thấy một đoạn đầu của quỹ đạo, không có vòng báo điểm rơi; đạn va tường thì nổ tại tường.
        public float[] elevation={12,12};
        const float CannonSpeed=18f,Gravity=9.81f,HitRadius=4.5f;float aimNotifyAt;
        readonly List<Vector3> simPts=new List<Vector3>();
        void EnterCannon(int i)
        {
            var s=IslandSession.Main;if((i==0&&firedA)||(i==1&&firedB)){s.Notify("Khẩu pháo này đã bắn trúng phao của nó");return;}
            aimCannon=i;aimFrame=Time.frameCount;Busy=this;motorWasEnabled=s.player.enabled;
            {Vector3 d0;Muzzle(i,out d0);s.player.Teleport(mechanisms[i].position-d0*1.8f+Vector3.up*.3f);s.player.transform.rotation=Quaternion.LookRotation(d0);var oc=s.player.cameraRig.GetComponent<OrbitCamera>();if(oc!=null){oc.yaw=Mathf.Atan2(d0.x,d0.z)*Mathf.Rad2Deg;oc.pitch=22;}}
            s.player.enabled=false;
            if(arc==null){arc=Line("Quy_Dao",transform,new Color(1,.85f,.3f,.9f),.1f);}
            if(landMark==null){var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Destroy(ring.GetComponent<Collider>());ring.name="Diem_Roi";ring.transform.localScale=new Vector3(2.4f,.03f,2.4f);var mr=ring.GetComponent<Renderer>();mr.material=new Material(Shader.Find("Sprites/Default"));mr.material.color=new Color(1,.25f,.2f,.75f);landMark=ring.transform;}
            arc.gameObject.SetActive(false);landMark.gameObject.SetActive(false);
            // (ngắm qua vai, xem bên dưới)
            // Ngắm qua vai như ngắm súng: camera sau vai nhân vật; giữ Ctrl để ngắm (phóng to + tâm ngắm).
            var oc2=s.player.cameraRig.GetComponent<OrbitCamera>();if(oc2!=null)oc2.enabled=false;var cam=Camera.main;scopeFov0=cam.fieldOfView;scopeFov=scopeFov0;
            {Vector3 d1;Muzzle(i,out d1);scopeYaw=Mathf.Atan2(d1.x,d1.z)*Mathf.Rad2Deg;scopePitch=10;}
            Scope(false);
            s.Notify("Rê chuột để xoay pháo • Giữ Ctrl để ngắm qua vai • Giữ Ctrl + chuột trái: khai hỏa • E: rời pháo",7);
        }
        void ExitCannon()
        {
            var s=IslandSession.Main;aimCannon=-1;if(Busy==this)Busy=null;InputLockFrame=Time.frameCount;s.player.enabled=true;
            if(arc!=null)arc.gameObject.SetActive(false);if(landMark!=null)landMark.gameObject.SetActive(false);
            Scope(false);var oc=s.player.cameraRig.GetComponent<OrbitCamera>();if(oc!=null)oc.enabled=true;if(Camera.main!=null&&scopeFov0>1)Camera.main.fieldOfView=scopeFov0;
        }
        Vector3 Muzzle(int i,out Vector3 dir){var m=mechanisms[i];dir=m.rotation*cannonModelForward[i];dir.y=0;dir.Normalize();return m.position+Vector3.up*1.0f+dir*1.4f;}
        Vector3 LaunchVelocity(Vector3 flatDir,float elev){return (flatDir*Mathf.Cos(elev*Mathf.Deg2Rad)+Vector3.up*Mathf.Sin(elev*Mathf.Deg2Rad))*CannonSpeed;}
        // Mô phỏng đường đạn; dừng khi chạm vật thể (tường, đá) hoặc mặt nước. Trả về điểm rơi và có chạm vật không.
        Vector3 Simulate(Vector3 from,Vector3 vel,List<Vector3> pts,out bool hitSolid)
        {
            hitSolid=false;if(pts!=null)pts.Clear();var p=from;float waterY=targets!=null&&targets.Length>0?targets[0].position.y:.4f;var me=IslandSession.Main.player.transform;
            for(int k=0;k<400;k++)
            {
                if(pts!=null)pts.Add(p);var v2=vel+Vector3.down*Gravity*.03f;var n=p+(vel+v2)*.015f;vel=v2;
                RaycastHit h;if(Physics.Linecast(p,n,out h,~(1<<28),QueryTriggerInteraction.Ignore)&&!h.transform.IsChildOf(me)&&!IsCannonPart(h.transform)){if(pts!=null)pts.Add(h.point);hitSolid=h.point.y>waterY+1.2f;return h.point;}
                if(n.y<=waterY){var t=(p.y-waterY)/Mathf.Max(.0001f,p.y-n.y);var q=Vector3.Lerp(p,n,t);if(pts!=null)pts.Add(q);return q;}
                p=n;
            }
            return p;
        }
        // Điểm ngắm: tia từ giữa màn hình chạm mặt nước/đất (bỏ qua người chơi và pháo), giới hạn tầm 70 m.
        Vector3 AimPoint(int i)
        {
            // Điểm ngắm = chỗ tâm ngắm chạm vào thứ nhìn thấy đầu tiên: vật nổi trên mặt nước (đá, phao, bờ) hoặc chính mặt nước.
            // Mặt nước không có collider nên tia đi xuyên xuống đáy biển; trước đây lấy điểm đáy biển đó (rồi nâng lên mặt nước)
            // khiến đạn rơi xa hơn chỗ ngắm hàng chục mét khi ngắm thấp ra phao xa. Giờ cắt tia tại mặt nước.
            var cam=Camera.main;var ray=new Ray(cam.transform.position,cam.transform.forward);float waterY=targets[0].position.y;var me=IslandSession.Main.player.transform;
            float waterDist=ray.direction.y<-.0001f?(waterY-ray.origin.y)/ray.direction.y:float.MaxValue;
            float bestDist=Mathf.Min(waterDist,MaxCannonRange+30);Vector3? best=null;
            foreach(var h in Physics.RaycastAll(ray,MaxCannonRange+30,~(1<<28),QueryTriggerInteraction.Ignore))
            {
                if(h.transform.IsChildOf(me)||IsCannonPart(h.transform))continue;
                if(Vector3.Distance(h.point,mechanisms[i].position)<4)continue;
                if(h.distance<bestDist&&h.point.y>=waterY-.05f){bestDist=h.distance;best=h.point;}
            }
            if(best!=null)return ClampRange(i,best.Value);
            if(waterDist<float.MaxValue)return ClampRange(i,ray.origin+ray.direction*waterDist);
            return ClampRange(i,ray.origin+ray.direction*MaxCannonRange);
        }
        // Phao đặt xa ngoài vịnh (phao I ~50 m, phao II ~65 m tính từ khẩu pháo của nó) để phải ngắm thật; tầm ngắm tối đa 90 m.
        public static readonly float[] BuoyDistance={50f,65f};const float MaxCannonRange=90f;
        void PlaceBuoysFar()
        {
            if(targets==null||mechanisms==null)return;
            for(int t=0;t<targets.Length&&t<mechanisms.Length&&t<BuoyDistance.Length;t++)
            {
                var b=targets[t];var m=mechanisms[t];if(b==null||m==null)continue;
                var dir=b.position-m.position;dir.y=0;if(dir.sqrMagnitude<.01f)continue;dir.Normalize();
                float waterY=b.position.y;Vector3 best=b.position;
                // Lùi dần từ tầm mong muốn về phía pháo cho tới khi điểm đặt là mặt nước thoáng (không phải bãi cát/đá).
                for(float dist=BuoyDistance[t];dist>=new Vector2(b.position.x-m.position.x,b.position.z-m.position.z).magnitude;dist-=2f)
                {
                    var c=m.position+dir*dist;c.y=waterY;
                    if(OpenWater(c,waterY,b)){best=c;break;}
                }
                var delta=best-b.position;if(delta.sqrMagnitude<.01f)continue;b.position=best;
                foreach(var lr in b.GetComponentsInChildren<LineRenderer>())if(lr.useWorldSpace)for(int k=0;k<lr.positionCount;k++)lr.SetPosition(k,lr.GetPosition(k)+delta);
            }
            buoyBase=null;
        }
        // Mặt nước thoáng: tại điểm và bốn điểm quanh bán kính 3 m (đủ chỗ phao trôi) không có địa hình nhô trên mặt nước.
        bool OpenWater(Vector3 c,float waterY,Transform buoy)
        {
            foreach(var o in new[]{Vector3.zero,Vector3.forward*3,Vector3.back*3,Vector3.left*3,Vector3.right*3,Vector3.left*6,Vector3.right*6})
                foreach(var h in Physics.RaycastAll(c+o+Vector3.up*60,Vector3.down,60f-.3f,~(1<<28|1<<29),QueryTriggerInteraction.Ignore))
                    if(!h.transform.IsChildOf(buoy)&&h.point.y>waterY+.2f)return false;
            return true;
        }
        Vector3 ClampRange(int i,Vector3 p){var d=p-mechanisms[i].position;var fl=new Vector3(d.x,0,d.z);if(fl.magnitude>MaxCannonRange){fl=fl.normalized*MaxCannonRange;p=mechanisms[i].position+fl;p.y=targets[0].position.y;}return p;}
        Vector3 Arc(Vector3 from,Vector3 to,float t){var p=Vector3.Lerp(from,to,t);p.y+=Mathf.Sin(t*Mathf.PI)*Mathf.Max(5,(to-from).magnitude*.2f);return p;}
        float scopeYaw,scopePitch,scopeFov=22,scopeFov0,aimBlend;GameObject scopeUI;
        Vector3[] buoyBase;
        // Phao đầu tiên đứng yên; bắn trúng một phao thì phao còn lại bắt đầu trôi qua lại cho khó ngắm.
        void MoveBuoys()
        {
            if(targets==null||Solved)return;if(buoyBase==null){buoyBase=new Vector3[targets.Length];for(int t=0;t<targets.Length;t++)if(targets[t]!=null)buoyBase[t]=targets[t].position;}
            if(!(firedA||firedB))return;
            for(int t=0;t<targets.Length;t++)
            {
                var b=targets[t];if(b==null||!b.gameObject.activeSelf)continue;
                var side=Vector3.Cross(Vector3.up,(buoyBase[t]-transform.position).normalized);if(side.sqrMagnitude<.01f)side=Vector3.right;
                var np=buoyBase[t]+side.normalized*Mathf.Sin(Time.time*.25f)*6f; /* trôi chậm (tối đa ~1.5 m/s): đạn bay ~1 s nên chỉ cần đón đầu chút ít */var delta=np-b.position;b.position=np;
                foreach(var lr in b.GetComponentsInChildren<LineRenderer>())if(lr.useWorldSpace)for(int k=0;k<lr.positionCount;k++)lr.SetPosition(k,lr.GetPosition(k)+delta);
            }
        }
        void Scope(bool on)
        {
            if(on&&scopeUI==null)
            {
                scopeUI=new GameObject("Ong_Ngam_Phao",typeof(RectTransform));var c=scopeUI.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=45;
                var sc=scopeUI.AddComponent<UnityEngine.UI.CanvasScaler>();sc.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1920,1080);sc.matchWidthOrHeight=1;
                System.Action<Vector2,Vector2,Color> bar=(pos,size,col)=>{var g=new GameObject("v",typeof(RectTransform));g.transform.SetParent(scopeUI.transform,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;var im=g.AddComponent<UnityEngine.UI.Image>();im.color=col;im.raycastTarget=false;};
                var w=new Color(1,1,1,.95f);var sh=new Color(0,0,0,.6f);
                foreach(var o in new[]{new Vector2(0,16),new Vector2(0,-16)}){bar(o,new Vector2(5,16),sh);bar(o,new Vector2(3,14),w);}
                foreach(var o in new[]{new Vector2(16,0),new Vector2(-16,0)}){bar(o,new Vector2(16,5),sh);bar(o,new Vector2(14,3),w);}
                bar(Vector2.zero,new Vector2(6,6),new Color(1,.2f,.1f));
            }
            if(scopeUI!=null)scopeUI.SetActive(on);
        }
        bool IsTargetPart(Transform t){if(targets!=null)foreach(var x in targets)if(x!=null&&t.IsChildOf(x))return true;return false;}
        bool IsCannonPart(Transform t){foreach(var m in mechanisms)if(m!=null&&t.IsChildOf(m))return true;return false;}
        public void FireCannon(int index)
        {
            var s=IslandSession.Main;if(Solved||!Unlocked||targets==null||index>=targets.Length)return;if(!s.inventory.Remove("ammo",1)){s.Notify("Cần đạn dự trữ — mở rương tiếp tế để lấy đạn");return;}
            Vector3 dir;var from=Muzzle(index,out dir);
            // Gọi trực tiếp (không ngồi pháo, ví dụ từ script kiểm thử): xoay theo values như la bàn.
            if(aimCannon!=index){dir=Quaternion.Euler(0,values[index]*45,0)*Vector3.forward;from=mechanisms[index].position+Vector3.up+dir*1.4f;}
            var aim=aimCannon==index?AimPoint(index):mechanisms[index].position+dir*Vector3.Distance(new Vector3(targets[index].position.x,0,targets[index].position.z),new Vector3(mechanisms[index].position.x,0,mechanisms[index].position.z));
            var pts=new List<Vector3>();bool solid=false;var land=aim;var me=s.player.transform;
            for(int k=0;k<=40;k++){var a0=Arc(from,aim,k/40f);if(k>0){RaycastHit h;var prev=pts[pts.Count-1];if(Physics.Linecast(prev,a0,out h,~(1<<28),QueryTriggerInteraction.Ignore)&&!h.transform.IsChildOf(me)&&!IsCannonPart(h.transform)&&!IsTargetPart(h.transform)&&k<38){pts.Add(h.point);land=h.point;solid=true;break;}}pts.Add(a0);}
            StartCoroutine(Ball(index,pts,land,solid));
            s.effects.EmitDirected(from,dir,IslandEffect.Muzzle);s.player.cameraRig.Shake(.15f);IslandAudio.Sfx("land",from,1f);s.hud.Refresh();
        }
        System.Collections.IEnumerator Ball(int index,List<Vector3> pts,Vector3 land,bool solid)
        {
            var s=IslandSession.Main;var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);Destroy(ball.GetComponent<Collider>());ball.transform.localScale=Vector3.one*.45f;ball.GetComponent<Renderer>().material.color=new Color(.12f,.12f,.12f);
            const float flight=1f;for(float tt=0;tt<flight;tt+=Time.deltaTime){float f=tt/flight*(pts.Count-1);int k=Mathf.Min((int)f,pts.Count-2);ball.transform.position=Vector3.Lerp(pts[k],pts[k+1],f-k);yield return null;}ball.transform.position=pts[pts.Count-1];
            Destroy(ball);
            int hitT=-1;float miss=999;
            for(int t=0;t<targets.Length;t++){if(targets[t]==null||!targets[t].gameObject.activeSelf)continue;float mm=new Vector2(land.x-targets[t].position.x,land.z-targets[t].position.z).magnitude;if(mm<miss){miss=mm;hitT=t;}}
            if(!solid&&hitT>=0&&miss<HitRadius)
            {
                if(index==0)firedA=true;else firedB=true;
                if(IslandWow.Main!=null)IslandWow.Main.WaterBurst(targets[hitT].position);
                targets[hitT].gameObject.SetActive(false);
                s.Notify("TRÚNG PHAO "+(index==0?"I":"II")+"!",3);if(aimCannon==index)ExitCannon();
                if(IsCorrect())Finish();
            }
            else if(solid){s.effects.Emit(land,IslandEffect.Smoke);IslandAudio.Sfx("stone",land,.9f);s.Notify("Đạn đập vào vật cản — đổi chỗ ngắm");}
            else{s.effects.Emit(land,IslandEffect.Splash);IslandAudio.Sfx("splash",land,.8f);s.Notify("Trượt — đạn rơi cách phao "+Mathf.RoundToInt(miss)+" m");}
        }

        // ---------------- P05: ấn trên bệ ----------------
        void UpdateToken(int i)
        {
            if(tokens[i]!=null)Destroy(tokens[i]);int v=values[i];if(v==0)return;
            var root=new GameObject("An_"+Seals[v]);root.transform.SetParent(mechanisms[i],false);root.transform.localPosition=Vector3.up*1.1f;
            Color gold=new Color(1,.78f,.25f),bone=new Color(.93f,.9f,.82f),iron=new Color(.25f,.27f,.3f);
            if(v==1){Part(root,PrimitiveType.Cylinder,new Vector3(0,0,0),new Vector3(.12f,.35f,.12f),iron,0);Part(root,PrimitiveType.Cylinder,new Vector3(0,.28f,0),new Vector3(.08f,.22f,.08f),iron,90);Part(root,PrimitiveType.Sphere,new Vector3(0,-.38f,0),new Vector3(.55f,.18f,.18f),iron,0);}
            else if(v==2){Part(root,PrimitiveType.Sphere,Vector3.zero,new Vector3(.6f,.6f,.18f),gold,0);Part(root,PrimitiveType.Sphere,new Vector3(.18f,.08f,-.02f),new Vector3(.5f,.5f,.22f),new Color(.2f,.16f,.1f),0);}
            else{Part(root,PrimitiveType.Sphere,Vector3.zero,new Vector3(.5f,.45f,.45f),bone,0);Part(root,PrimitiveType.Cube,new Vector3(0,-.25f,.05f),new Vector3(.3f,.15f,.3f),bone,0);Part(root,PrimitiveType.Sphere,new Vector3(-.11f,.02f,.2f),Vector3.one*.12f,Color.black,0);Part(root,PrimitiveType.Sphere,new Vector3(.11f,.02f,.2f),Vector3.one*.12f,Color.black,0);}
            tokens[i]=root;
        }
        static void Part(GameObject root,PrimitiveType t,Vector3 pos,Vector3 scale,Color c,float rotZ)
        {var g=GameObject.CreatePrimitive(t);Destroy(g.GetComponent<Collider>());g.transform.SetParent(root.transform,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.transform.localRotation=Quaternion.Euler(0,0,rotZ);var r=g.GetComponent<Renderer>();r.material.color=c;r.material.SetFloat("_Glossiness",.6f);}

        void Update()
        {
            var s=IslandSession.Main;if(s==null||!IslandSession.IsActivePuzzle(id))return;
            if(id.StartsWith("P01")&&cargo!=null&&padBase!=null)
            {
                int l=0,r=0;int[] mass=CargoMass;for(int i=0;i<values.Length&&i<mass.Length;i++){if(values[i]==1)l+=mass[i];if(values[i]==2)r+=mass[i];}
                float tilt=Mathf.Clamp((l-r)*.006f,-.3f,.3f);
                for(int k=0;k<2;k++){var p=mechanisms[k].position;p.y=Mathf.MoveTowards(p.y,padBase[k]+(k==0?-tilt:tilt),Time.deltaTime*.6f);mechanisms[k].position=p;}
                if(carried>=0)
                {
                    var c=cargo[carried];var b=CargoBounds(c);var want=s.player.transform.position+Vector3.up*2.05f+s.player.transform.forward*.15f;
                    c.position+=Vector3.Lerp(Vector3.zero,want-new Vector3(b.center.x,b.min.y,b.center.z),Time.deltaTime*14);
                    s.player.combat.SetExternalBusy(.15f);
                    if(Time.frameCount>carriedFrame&&Input.GetKeyDown(KeyCode.E)&&!s.UIBlocked)Drop();
                    if(s.player.Dead){carried=-1;if(Busy==this)Busy=null;}
                }
                PlaceCargo();
            }
            if(id.StartsWith("P03")&&mechanisms!=null)
            {
                // Mỗi trụ nhìn theo hướng values[i]*45° (0 = Bắc) và chiếu một tia sáng theo hướng đó.
                if(beams==null||beams.Length!=mechanisms.Length){beams=new LineRenderer[mechanisms.Length];for(int i=0;i<mechanisms.Length;i++)if(mechanisms[i]!=null)beams[i]=Line("Tia_"+i,mechanisms[i],new Color(1,1,1,.6f),.12f);}
                for(int i=0;i<mechanisms.Length&&i<values.Length;i++)
                {
                    var m=mechanisms[i];if(m==null)continue;m.rotation=Quaternion.RotateTowards(m.rotation,Quaternion.Euler(0,values[i]*45,0),Time.deltaTime*120);
                    if(beams[i]==null)continue;var from=m.position+Vector3.up*2.6f;var dir=m.rotation*Vector3.forward;
                    RaycastHit h;var to=from+dir*40;if(Physics.Raycast(from+dir*.8f,dir,out h,40,~(1<<28|1<<29),QueryTriggerInteraction.Ignore))to=h.point;
                    beams[i].SetPosition(0,from);beams[i].SetPosition(1,to);
                    var col=Solved?new Color(1,.8f,.3f,.95f):new Color(1,1,1,.6f);beams[i].startColor=col;beams[i].endColor=new Color(col.r,col.g,col.b,.15f);
                }
            }
            if(id.StartsWith("P04"))MoveBuoys();
            if(id.StartsWith("P04")&&aimCannon>=0)
            {
                int i=aimCannon;var cam=s.player.cameraRig.transform;var f=cam.forward;f.y=0;
                // Ngắm qua vai: chuột xoay; giữ Ctrl phóng to + tâm ngắm; tâm chỉ vào đâu đạn rơi vào đó.
                var cm=Camera.main;bool aiming=!s.UIBlocked&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl));
                if(!s.UIBlocked){float sens=aiming?1.1f:2.2f;scopeYaw+=Input.GetAxisRaw("Mouse X")*sens;scopePitch=Mathf.Clamp(scopePitch-Input.GetAxisRaw("Mouse Y")*sens,-8,40);}
                aimBlend=Mathf.MoveTowards(aimBlend,aiming?1:0,Time.deltaTime*6);Scope(aimBlend>.6f);
                {var rot=Quaternion.Euler(scopePitch,scopeYaw,0);var pl=s.player.transform;var pivot=pl.position+Vector3.up*1.75f;
                 var off=Vector3.Lerp(new Vector3(.6f,.25f,-3.6f),new Vector3(.75f,.05f,-1.5f),aimBlend);var want=pivot+rot*off;
                 RaycastHit ch;if(Physics.SphereCast(pivot,.2f,want-pivot,out ch,(want-pivot).magnitude,~(1<<28|1<<29),QueryTriggerInteraction.Ignore)&&!ch.transform.IsChildOf(pl)&&!IsCannonPart(ch.transform))want=pivot+(want-pivot).normalized*Mathf.Max(.4f,ch.distance-.1f);
                 cm.transform.rotation=rot;cm.transform.position=want;cm.fieldOfView=Mathf.Lerp(scopeFov0>1?scopeFov0:60,24,aimBlend);
                 var face=rot*Vector3.forward;face.y=0;if(face.sqrMagnitude>.01f)pl.rotation=Quaternion.LookRotation(face);}
                Vector3 aim=AimPoint(i);var flat=aim-mechanisms[i].position;flat.y=0;
                if(flat.sqrMagnitude>.01f){var want=Quaternion.LookRotation(flat.normalized)*Quaternion.AngleAxis(-12,Vector3.right)*Quaternion.Inverse(Quaternion.LookRotation(cannonModelForward[i]));mechanisms[i].rotation=Quaternion.RotateTowards(mechanisms[i].rotation,want,Time.deltaTime*120);}
                Vector3 dir;var from=Muzzle(i,out dir);

                if(Input.GetMouseButtonDown(0)&&!s.UIBlocked){if(aimBlend>.6f)FireCannon(i);else s.Notify("Giữ Ctrl để ngắm rồi mới bấm chuột trái",2);}
                if(aimCannon>=0&&Time.frameCount>aimFrame&&(Input.GetKeyDown(KeyCode.E)||s.player.Dead))ExitCannon();
            }
                    }

        public string Choice(int i)
        {
            if(id.StartsWith("P01"))return carried>=0?"Đặt kiện xuống":"Bê kiện "+CargoMass[i]+" kg";
            if(IsSequence)return id.StartsWith("P07")?new[]{"Mỏ neo","Kiện hàng","Đèn cổ"}[i]:(IsLit(i)?"Lửa đã cháy trên tháp":"Quay bánh lái – kéo lửa lên tháp");
            if(id.StartsWith("P04"))return "Ngồi vào pháo "+(i==0?"I":"II");
            if(id.StartsWith("P05"))return Unlocked?"Mở rương kho báu":"Rương kho báu (còn khóa)";
            return "Xoay trụ đá "+Roman(i)+" (đang nhìn hướng "+Dirs8[values!=null&&i<values.Length?values[i]%8:0]+")";
        }
        static readonly string[] Dirs8={"Bắc","Đông Bắc","Đông","Đông Nam","Nam","Tây Nam","Tây","Tây Bắc"};
        public void Check()
        {
            var s=IslandSession.Main;if(Solved||!Unlocked)return;
            if(IsCorrect())s.Complete(this);else{IslandAudio.Ui("error");s.Notify("Chưa khớp. Quan sát hướng, trọng lượng hoặc dấu ấn còn thiếu.");}
        }
        public void SolvedVisual()
        {
            // Câu 5: nắp rương kho báu mở trong đoạn phim; chỉ mở ngay khi nạp bản lưu đã giải.
            if(!id.StartsWith("P05")||Time.timeSinceLevelLoad<3)IslandChests.OpenNear(this,false);
            if(site.rewardAnchor!=null){var renderer=site.rewardAnchor.GetComponentInChildren<Renderer>();if(renderer!=null){renderer.material.EnableKeyword("_EMISSION");renderer.material.SetColor("_EmissionColor",new Color(.24f,.15f,.03f));}}
            if(site.gateAnchor!=null){foreach(var c in site.gateAnchor.GetComponentsInChildren<Collider>())c.enabled=false;}
            if(id.StartsWith("P02")&&mechanisms!=null&&flames.Count==0)for(int i=0;i<mechanisms.Length;i++)if(mechanisms[i]!=null)Flame(i,true);
            if(id.StartsWith("P04")&&targets!=null)foreach(var t in targets)if(t!=null)t.gameObject.SetActive(false);
                        if(id.StartsWith("P01")&&cargo!=null&&values.Length==cargo.Length){for(int i=0;i<values.Length;i++)values[i]=i<3?1:2;PlaceCargo();}
            if(id.StartsWith("P03")&&mechanisms!=null)for(int i=0;i<mechanisms.Length&&i<solution.Length;i++)values[i]=solution[i];
        }
        void OnDisable(){if(Busy==this)Busy=null;}


        // Tư thế bê hàng: hai tay giơ lên đỡ kiện trên đầu (ghi đè sau animator).
        void LateUpdate()
        {
            if(numerals!=null&&Camera.main!=null)foreach(var n in numerals)if(n!=null)n.rotation=Quaternion.LookRotation(n.position-Camera.main.transform.position);
            // Số kg nổi ngay trên nắp mỗi kiện, luôn quay về camera (không bị ngược / khuất).
            if(cargoLabels!=null&&Camera.main!=null)for(int i=0;i<cargoLabels.Length;i++)if(cargoLabels[i]!=null){var lb=CargoBounds(cargo[i]);cargoLabels[i].position=new Vector3(lb.center.x,lb.max.y+.18f,lb.center.z);var d=cargoLabels[i].position-Camera.main.transform.position;d.y=0;if(d.sqrMagnitude>.01f)cargoLabels[i].rotation=Quaternion.LookRotation(d);}
            if(carried<0)return;var s=IslandSession.Main;if(s==null)return;
            var an=s.player.GetComponentInChildren<Animator>();if(an==null||!an.isHuman)return;
            var c=cargo[carried];var b=CargoBounds(c);var fwd=s.player.transform.forward;var right=s.player.transform.right;
            Arm(an,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,new Vector3(b.center.x,b.min.y,b.center.z)-right*.28f+fwd*.05f);
            Arm(an,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,new Vector3(b.center.x,b.min.y,b.center.z)+right*.28f+fwd*.05f);
        }
        static void Arm(Animator an,HumanBodyBones up,HumanBodyBones low,HumanBodyBones hand,Vector3 target)
        {
            var u=an.GetBoneTransform(up);var l=an.GetBoneTransform(low);var h=an.GetBoneTransform(hand);if(u==null||l==null||h==null)return;
            // Cánh tay trên hướng lên-chéo ra ngoài, cẳng tay hướng vào điểm đỡ kiện.
            var elbowGoal=Vector3.Lerp(u.position,target,.5f)+(u.position-an.transform.position).normalized*.0f+Vector3.up*.02f;
            var dirU=(l.position-u.position);u.rotation=Quaternion.FromToRotation(dirU,(elbowGoal-u.position))*u.rotation;
            var dirL=(h.position-l.position);l.rotation=Quaternion.FromToRotation(dirL,(target-l.position))*l.rotation;
        }
    }
}
