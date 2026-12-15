using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using MapStudio3D.Core;

namespace PirateSurvival.Editor
{
    public static class SurvivalInstaller
    {
        public const string Folder="Assets/PirateSurvival";
        public const string ScenePath=Folder+"/Scenes/PirateSurvival.unity";
        static IslandConfig config;static AnimatorController controller;static Avatar avatar;static Transform world;static MapRoot map;
        [MenuItem("Pirate Survival/Build playable island")]
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before installation");
            Ensure(Folder+"/Scenes");Ensure(Folder+"/Data");Ensure(Folder+"/Animation");Ensure(Folder+"/Prefabs");Ensure(Folder+"/Navigation");Ensure(Folder+"/Art");
            config=AssetDatabase.LoadAssetAtPath<IslandConfig>(Folder+"/Data/IslandSettings.asset");
            if(config==null){config=ScriptableObject.CreateInstance<IslandConfig>();AssetDatabase.CreateAsset(config,Folder+"/Data/IslandSettings.asset");}
            ImportArt();CreateEffects();AuthorAnimations();
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null&&!AssetDatabase.CopyAsset("Assets/MapStudio3D/Scenes/PirateFortress_Concept.unity",ScenePath))throw new InvalidOperationException("Concept scene missing");
            EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            map=UnityEngine.Object.FindObjectOfType<MapRoot>();if(map==null)throw new InvalidOperationException("Scene must contain MapRoot");
            if(PrefabUtility.IsAnyPrefabInstanceRoot(map.gameObject))PrefabUtility.UnpackPrefabInstance(map.gameObject,PrefabUnpackMode.OutermostRoot,InteractionMode.AutomatedAction);
            var old=GameObject.Find("PirateSurvival_Gameplay");if(old!=null)UnityEngine.Object.DestroyImmediate(old);
            foreach(var camera in UnityEngine.Object.FindObjectsOfType<Camera>())camera.gameObject.SetActive(false);
            foreach(var ev in UnityEngine.Object.FindObjectsOfType<EventSystem>())UnityEngine.Object.DestroyImmediate(ev.gameObject);
            var game=new GameObject("PirateSurvival_Gameplay");world=game.transform;
            var session=game.AddComponent<IslandSession>();session.config=config;
            var player=CreatePlayer();session.player=player;
            var cam=new GameObject("Survival Camera",typeof(Camera),typeof(AudioListener),typeof(OrbitCamera));cam.tag="MainCamera";cam.transform.SetParent(world);cam.transform.position=player.transform.position+new Vector3(0,2,-4.5f);cam.GetComponent<Camera>().nearClipPlane=.08f;cam.GetComponent<Camera>().farClipPlane=210;cam.GetComponent<Camera>().fieldOfView=60;
            cam.GetComponent<Camera>().backgroundColor=new Color(.34f,.65f,.75f);cam.GetComponent<Camera>().clearFlags=CameraClearFlags.Skybox;
            var orbit=cam.GetComponent<OrbitCamera>();orbit.target=player;player.cameraRig=orbit;
            var ui=new GameObject("Survival UI",typeof(RectTransform),typeof(IslandHUD));ui.transform.SetParent(world);var hud=ui.GetComponent<IslandHUD>();hud.font=AssetDatabase.LoadAssetAtPath<Font>(Folder+"/Art/SurvivalUI.ttf");hud.art=config.journalArt;hud.interactor=player.GetComponent<SurvivorInteractor>();session.hud=hud;
            var events=new GameObject("UI Events",typeof(EventSystem),typeof(StandaloneInputModule));events.transform.SetParent(world);
            var fx=new GameObject("Pooled VFX",typeof(IslandEffects));fx.transform.SetParent(world);session.effects=fx.GetComponent<IslandEffects>();
            SetupPuzzles();SetupResources();BakeNavigation();SetupEnemies();
            foreach(var node in UnityEngine.Object.FindObjectsOfType<IslandInteraction>())if(node.id.StartsWith("resource_"))node.respawnSeconds=90;
            var powder=Interaction("resource_powder_camp",new Vector3(-37.2f,2.2f,-48),InteractionKind.Loot,"Thuốc súng từ thùng tiếp tế");powder.item="powder";powder.amount=3;powder.respawnSeconds=120;
            var supply=GameObject.CreatePrimitive(PrimitiveType.Cube);supply.name="Thùng_Tiếp_Tế";supply.transform.SetParent(powder.transform,false);supply.transform.localPosition=new Vector3(0,-.4f,0);supply.transform.localScale=new Vector3(.45f,.6f,.45f);supply.GetComponent<Renderer>().sharedMaterial=ResourceMaterial("Camp",new Color(.34f,.25f,.12f));UnityEngine.Object.DestroyImmediate(supply.GetComponent<Collider>());
            session.puzzles=UnityEngine.Object.FindObjectsOfType<IslandPuzzle>().OrderBy(p=>p.id).ToArray();
            game.AddComponent<SurvivalPerformance>().mapRoot=map.transform;
            QualitySettings.shadowDistance=65;QualitySettings.shadowCascades=2;QualitySettings.vSyncCount=0;
            foreach(var light in UnityEngine.Object.FindObjectsOfType<Light>())if(light.type==LightType.Point){light.shadows=LightShadows.None;light.range=Mathf.Min(light.range,8);}
            SurvivalMotionUpgrade.Apply();InventoryVisualUpgrade.Apply();CombatVisualUpgrade.Apply();SurvivalPresentationUpgrade.Apply();IslandGeometryUpgrade.Apply();PickupVisualUpgrade.Apply();
            EditorSceneManager.SaveScene(game.scene,ScenePath);AssetDatabase.SaveAssets();Selection.activeGameObject=player.gameObject;
            var field=typeof(MapStudio3D.Editor.MapStudioWindow).GetField("currentMapRoot",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);foreach(var window in Resources.FindObjectsOfTypeAll<MapStudio3D.Editor.MapStudioWindow>())field.SetValue(window,map);MapStudio3D.Editor.MapStudioSceneView.targetMapRoot=map;
            Debug.Log("Pirate Survival installed: "+ScenePath);
        }
        static SurvivorMotor CreatePlayer()
        {
            var g=new GameObject("Survivor");g.transform.SetParent(world);g.transform.position=new Vector3(-38,1.52f,-50);
            var cc=g.AddComponent<CharacterController>();cc.height=1.7f;cc.radius=.32f;cc.center=Vector3.up*.87f;cc.stepOffset=.3f;cc.slopeLimit=48;cc.skinWidth=.035f;
            var model=Character("Character_Pirate_Deckhand_01",g.transform);var motor=g.AddComponent<SurvivorMotor>();motor.config=config;motor.animationRig=model.GetComponent<ActorAnimation>();
            var combat=g.AddComponent<SurvivorCombat>();combat.motor=motor;motor.combat=combat;g.AddComponent<SurvivorInteractor>();
            var hand=model.GetComponentsInChildren<Transform>().First(t=>t.name=="Hand_R");
            combat.sword=Weapon("SM_Wep_Cutlass_01",hand);combat.pistol=Weapon("SM_Wep_MusketPistol_01",hand);combat.pistol.SetActive(false);
            var muzzle=new GameObject("Muzzle");muzzle.transform.SetParent(combat.pistol.transform,false);muzzle.transform.localPosition=new Vector3(0,0,.55f);combat.muzzle=muzzle.transform;
            var trail=combat.sword.AddComponent<TrailRenderer>();trail.sharedMaterial=config.effectMaterial;trail.time=.18f;trail.startWidth=.16f;trail.endWidth=0;trail.startColor=new Color(.8f,1,1,.7f);trail.endColor=Color.clear;trail.emitting=false;combat.swordTrail=trail;
            PrefabUtility.SaveAsPrefabAsset(g,Folder+"/Prefabs/Survivor.prefab");return motor;
        }
        static GameObject Character(string name,Transform parent)
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonPirates/Prefabs/Characters/"+name+".prefab"),parent);
            g.transform.localPosition=new Vector3(0,.13f,0);g.transform.localRotation=Quaternion.identity;
            foreach(var collider in g.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);
            var a=g.GetComponent<Animator>();a.avatar=avatar;a.runtimeAnimatorController=controller;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
            var rig=g.AddComponent<ActorAnimation>();rig.animator=a;
            foreach(var renderer in g.GetComponentsInChildren<SkinnedMeshRenderer>()){renderer.updateWhenOffscreen=false;renderer.quality=SkinQuality.Bone2;}
            return g;
        }
        static GameObject Weapon(string name,Transform hand)
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonPirates/Prefabs/Weapons/"+name+".prefab"));g.transform.SetParent(hand,false);
            g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.Euler(0,90,90);g.transform.localScale=Vector3.one*100;
            foreach(var c in g.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);return g;
        }
        static void ImportArt()
        {
            var ti=(TextureImporter)AssetImporter.GetAtPath(Folder+"/Art/JournalChart.png");ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Single;ti.maxTextureSize=1024;ti.mipmapEnabled=false;ti.SaveAndReimport();config.journalArt=AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/Art/JournalChart.png");
        }
        static void CreateEffects()
        {
            var path=Folder+"/Art/ParticleGlow.png";if(!System.IO.File.Exists(path)){var tex=new Texture2D(32,32,TextureFormat.RGBA32,false);for(int y=0;y<32;y++)for(int x=0;x<32;x++){float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(16,16))/16;tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(1-d*d)));}tex.Apply();System.IO.File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);}
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Art/SurvivalParticles.mat");if(mat==null){mat=new Material(Shader.Find("Particles/Standard Unlit"));mat.SetFloat("_Mode",2);mat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.One);mat.SetFloat("_ZWrite",0);mat.EnableKeyword("_ALPHABLEND_ON");mat.renderQueue=3000;AssetDatabase.CreateAsset(mat,Folder+"/Art/SurvivalParticles.mat");}mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);config.effectMaterial=mat;EditorUtility.SetDirty(config);
        }
        static void AuthorAnimations()
        {
            var sample=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonPirates/Prefabs/Characters/Character_Pirate_Deckhand_01.prefab"));
            string av=Folder+"/Animation/SurvivorGeneric.asset";avatar=AssetDatabase.LoadAssetAtPath<Avatar>(av);if(avatar==null){avatar=AvatarBuilder.BuildGenericAvatar(sample,"Root");avatar.name="SurvivorGeneric";AssetDatabase.CreateAsset(avatar,av);}
            var cp=Folder+"/Animation/Survivor.controller";controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);if(controller==null)controller=AnimatorController.CreateAnimatorControllerAtPath(cp);
            var sm=controller.layers[0].stateMachine;foreach(var state in sm.states)sm.RemoveState(state.state);foreach(var p in controller.parameters)controller.RemoveParameter(p);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
            var names=new[]{"Idle","Walk","Run","Swim","Float","Jump","Fall","Aim","Block","Slash1","Slash2","Slash3","Dodge","Shoot","Reload","Hit","Death"};var clips=new Dictionary<string,AnimationClip>();
            foreach(var name in names){var path=Folder+"/Animation/"+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.name=name;clip.ClearCurves();clip.frameRate=30;float duration=name=="Walk"?.85f:name=="Run"?.6f:name.StartsWith("Slash")?.6f:name=="Death"?1.2f:name=="Reload"?1.45f:name=="Dodge"?.45f:name=="Hit"?.3f:name=="Shoot"?.4f:1;
                foreach(var bone in sample.GetComponentsInChildren<Transform>().Where(t=>new[]{"Hips","Spine_01","Spine_02","Spine_03","Head","Shoulder_L","Shoulder_R","Elbow_L","Elbow_R","UpperLeg_L","UpperLeg_R","LowerLeg_L","LowerLeg_R"}.Contains(t.name)))
                {
                    var curves=new[]{new AnimationCurve(),new AnimationCurve(),new AnimationCurve(),new AnimationCurve()};
                    for(int frame=0;frame<=30;frame++){float t=frame/30f;var offset=Pose(name,bone.name,t);var worldDelta=Quaternion.Euler(offset);var local=Quaternion.Inverse(bone.parent.rotation)*worldDelta*bone.rotation;curves[0].AddKey(t*duration,local.x);curves[1].AddKey(t*duration,local.y);curves[2].AddKey(t*duration,local.z);curves[3].AddKey(t*duration,local.w);}
                    var relative=AnimationUtility.CalculateTransformPath(bone,sample.transform);string[] axes={"x","y","z","w"};for(int j=0;j<4;j++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(relative,typeof(Transform),"m_LocalRotation."+axes[j]),curves[j]);
                    if(bone.name=="Hips")for(int axis=0;axis<3;axis++){var c=new AnimationCurve();for(int frame=0;frame<=30;frame++){float t=frame/30f;float v=bone.localPosition[axis];if(axis==1&&(name=="Walk"||name=="Run"))v+=Mathf.Abs(Mathf.Sin(t*Mathf.PI*2))*(name=="Run"?2.5f:1);if(axis==1&&name=="Death")v-=Mathf.SmoothStep(0,65,t);c.AddKey(t*duration,v);}AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(relative,typeof(Transform),"m_LocalPosition."+new[]{"x","y","z"}[axis]),c);}
                }
                clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=new[]{"Idle","Walk","Run","Swim","Float","Aim","Block","Fall"}.Contains(name);AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);clips[name]=clip;
            }
            var tree=new BlendTree{name="LocomotionBlend",blendParameter="Speed",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(tree,controller);tree.AddChild(clips["Idle"],0);tree.AddChild(clips["Walk"],3.4f);tree.AddChild(clips["Run"],5.8f);var locomotion=sm.AddState("Locomotion");locomotion.motion=tree;sm.defaultState=locomotion;
            foreach(var name in names.Where(n=>n!="Idle"&&n!="Walk"&&n!="Run")){var state=sm.AddState(name);state.motion=clips[name];}
            EditorUtility.SetDirty(controller);UnityEngine.Object.DestroyImmediate(sample);AssetDatabase.SaveAssets();
        }
        static Vector3 Pose(string state,string bone,float t)
        {
            float cycle=Mathf.Sin(t*Mathf.PI*2),opp=-cycle;bool left=bone.EndsWith("_L");bool shoulder=bone.StartsWith("Shoulder"),elbow=bone.StartsWith("Elbow"),thigh=bone.StartsWith("UpperLeg"),knee=bone.StartsWith("LowerLeg"),body=bone.StartsWith("Spine");float sign=left?1:-1;var e=Vector3.zero;
            if(shoulder)e.z=sign*78;if(elbow)e.x=-12;
            if(state=="Idle"&&body)e.x=Mathf.Sin(t*Mathf.PI*2)*1.4f;
            if(state=="Walk"||state=="Run"){float amp=state=="Run"?36:23;float phase=left?cycle:opp;if(thigh)e.x=phase*amp;if(knee)e.x=Mathf.Max(0,-phase)*(state=="Run"?65:38);if(shoulder)e.x=-phase*amp*.65f;if(elbow)e.x=state=="Run"?-48:-20;if(body)e.x=state=="Run"?9:3;}
            if(state=="Swim"||state=="Float"){if(bone=="Hips")e.x=state=="Swim"?70:18;if(shoulder){e.z=sign*(state=="Swim"?35:65);e.x=-60+(left?cycle:opp)*60;}if(elbow)e.x=-30;if(thigh)e.x=(left?cycle:opp)*15;if(knee)e.x=20;}
            if(state=="Aim"||state=="Shoot"||state=="Reload"){if(shoulder)e.x=-82;if(elbow)e.x=left?-75:-18;if(body)e.y=-10;if(state=="Shoot"&&shoulder)e.x-=Mathf.Sin(t*Mathf.PI)*20;if(state=="Reload"&&elbow)e.x-=Mathf.Sin(t*Mathf.PI)*50;}
            if(state=="Block"){if(shoulder)e.x=-85;if(elbow)e.x=-75;if(body)e.y=-18;}
            if(state.StartsWith("Slash")){float swing=Mathf.Sin(Mathf.Clamp01((t-.12f)/.68f)*Mathf.PI);float variant=state=="Slash2"?-1:1;if(shoulder&&!left){e.x=-90+swing*125;e.z=-35+variant*swing*45;}if(elbow&&!left)e.x=-45+swing*35;if(body)e.y=(-28+swing*55)*variant;if(thigh)e.x=left?-10:10;}
            if(state=="Jump"||state=="Fall"){if(shoulder){e.z=sign*50;e.x=-25;}if(thigh)e.x=left?-25:5;if(knee)e.x=35;}
            if(state=="Dodge"){if(bone=="Hips")e.x=t*360;if(shoulder)e.x=-70;if(thigh)e.x=-65;if(knee)e.x=95;}
            if(state=="Hit"&&body)e.x=-Mathf.Sin(t*Mathf.PI)*22;
            if(state=="Death"){if(bone=="Hips")e.z=Mathf.SmoothStep(0,80,t);if(shoulder)e.z=sign*40;}
            return e;
        }
        static void SetupPuzzles()
        {
            string[] titles={"Cân hàng của thuyền trưởng","Ba ngọn lửa dẫn đường","Vòng đá thủy triều","Pháo canh ngoài vịnh","Phong ấn kho báu","Hải đồ thư viện","Dấu vết đảo Bắc","Hai ấn dưới cổng đá"};
            foreach(var site in map.GetComponentsInChildren<MapPuzzleSite>())
            {
                int n=int.Parse(site.puzzleId.Substring(1,2));var g=new GameObject("Gameplay_"+site.puzzleId);g.transform.SetParent(world);g.transform.position=site.transform.position;var p=g.AddComponent<IslandPuzzle>();p.site=site;p.id=site.puzzleId;p.title=titles[n-1];p.mechanisms=site.interactionAnchors;
                p.reward=n==1?"anchor":n==3?"moon":n==4?"skull":n==5?"treasure":n==6?"library":n==7?"north":"coin";
                p.solution=n==6?new[]{5,3,7}:new[]{0,1,2};p.values=new int[3];
                p.clue=n==1?"Một kiện nặng bằng tổng hai kiện còn lại.":n==2?"Từ ngọn lửa gần cửa biển, qua phía hoàng hôn rồi tới phía bình minh.":n==3?"Ba trụ nhìn về hải đăng, xác tàu và thành trì. Hãy dùng la bàn.":n==4?"Phao I ở hướng Nam; phao II ở Đông Nam. Pháo dùng cùng tám hướng với la bàn.":n==5?"Mỏ neo bám đáy; mặt trăng soi đêm; đầu lâu giữ ký ức.":n==6?"Phòng cảng nhìn Tây Nam. Phòng di tích nhìn Đông Nam. Phòng trạm Bắc nhìn Tây Bắc.":n==7?"Mỏ neo chìm trước, kiện hàng lên bờ tiếp theo, đèn soi dấu cuối cùng.":"Hai ấn đến từ thư viện và hành trình đảo Bắc.";
                if(n==3){Vector3[] landmarks={new Vector3(-77,2,-21),new Vector3(35,-3.5f,-50),new Vector3(0,24,27)};for(int i=0;i<3;i++){var delta=landmarks[i]-p.mechanisms[i].position;p.solution[i]=(Mathf.RoundToInt(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg/45)+8)%8;}p.clue+="\nHướng từ mỗi trụ: "+string.Join(" / ",p.solution.Select(i=>new[]{"Bắc","Đông Bắc","Đông","Đông Nam","Nam","Tây Nam","Tây","Tây Bắc"}[i]).ToArray());}
                if(n==1){p.cargo=map.GetComponentsInChildren<MapSupport>().Where(s=>s.name.StartsWith("Kien_Can_Hang_")).OrderBy(s=>s.physicalMass).Select(s=>s.transform).ToArray();p.cargoHome=p.cargo.Select(t=>t.position).ToArray();}
                if(n==4){p.targets=new Transform[2];for(int i=0;i<2;i++){var direction=Quaternion.Euler(0,i==0?180:135,0)*Vector3.forward;var pos=p.mechanisms[i].position+direction*45;pos.y=.4f;var target=GameObject.CreatePrimitive(PrimitiveType.Cylinder);target.name="Phao_Bia_Phao_"+i;target.transform.SetParent(world);target.transform.position=pos;target.transform.localScale=new Vector3(1,.45f,1);target.GetComponent<Renderer>().sharedMaterial=config.effectMaterial;p.targets[i]=target.transform;}}
                if(n==3||n==4)for(int i=0;i<p.mechanisms.Length;i++){string prefix=n==3?"SM_Prop_Pillar_01":"SM_Prop_Cannon_01";var nearest=map.GetComponentsInChildren<MapSupport>().Where(s=>s.name.StartsWith(prefix)).OrderBy(s=>(s.transform.position-p.mechanisms[i].position).sqrMagnitude).FirstOrDefault();if(nearest!=null){nearest.transform.SetParent(p.mechanisms[i],true);nearest.gameObject.isStatic=false;}}
                if(p.IsSequence)for(int i=0;i<p.mechanisms.Length;i++){var point=p.mechanisms[i].position+Vector3.up*.7f;Interaction("Input_"+p.id+"_"+i,point,InteractionKind.Puzzle,"Kích hoạt "+(n==2?new[]{"tiền tiêu","trạm Tây","trạm Đông"}[i]:new[]{"mỏ neo","kiện hàng","đèn cổ"}[i]),p,i);}
                else Interaction("Puzzle_"+p.id,p.transform.position+Vector3.up*.8f,InteractionKind.Puzzle,p.title,p);
                var cluePoint=(p.mechanisms.Length>0?p.mechanisms[0].position:p.transform.position)+new Vector3(1.8f,.7f,-1.2f);var note=Interaction("Clue_"+p.id,cluePoint,InteractionKind.Clue,"Đọc ghi chú: "+p.title);note.clue=p.clue;
            }
        }
        static void SetupResources()
        {
            var camp=Interaction("camp_harbor",new Vector3(-36.5f,2.3f,-49),InteractionKind.Camp,"Trại ven cảng");camp.checkpoint=new Vector3(-38,1.55f,-50);
            var stand=GameObject.CreatePrimitive(PrimitiveType.Cylinder);stand.name="Trại_Lưu_Hành_Trình";stand.transform.SetParent(world);stand.transform.position=new Vector3(-36.5f,1.75f,-49);stand.transform.localScale=new Vector3(.6f,.25f,.6f);stand.GetComponent<Renderer>().sharedMaterial=ResourceMaterial("Camp",new Color(.34f,.25f,.12f));
            var water=Interaction("fresh_water",new Vector3(-43,2.3f,-48),InteractionKind.Water,"Thùng nước sạch");
            var barrel=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonPirates/Prefabs/Props/SM_Prop_Barrel_01.prefab"),water.transform);barrel.transform.localScale=Vector3.one*.7f;var bb=MapStudio3D.Editor.ConceptArchipelagoBuilder.BoundsOf(barrel);barrel.transform.position+=new Vector3(water.transform.position.x-bb.center.x,1.5f-bb.min.y,water.transform.position.z-bb.center.z);
            var routes=map.GetComponentsInChildren<MapExplorationRoute>();int number=0;
            foreach(var route in routes.Take(14))for(int i=1;i<route.points.Length;i+=2)
            {
                var position=route.transform.TransformPoint(route.points[i]);var offset=new Vector3(1.5f,0,.4f);RaycastHit hit;var hits=Physics.RaycastAll(position+offset+Vector3.up*3,Vector3.down,6,~0,QueryTriggerInteraction.Ignore).Where(h=>h.collider.GetComponent<MapIslandSurface>()!=null).OrderByDescending(h=>h.point.y).ToArray();if(hits.Length==0)continue;hit=hits[0];string item=number%3==0?"wood":number%3==1?"fiber":"berry";var interaction=Interaction("resource_"+number,hit.point+Vector3.up*.25f,InteractionKind.Loot,IslandItems.Get(item).name);interaction.item=item;interaction.amount=item=="wood"?3:item=="fiber"?4:3;var visual=GameObject.CreatePrimitive(item=="wood"?PrimitiveType.Cube:PrimitiveType.Sphere);visual.name="Nhặt_"+item;visual.transform.SetParent(interaction.transform,false);visual.transform.localScale=item=="wood"?new Vector3(.65f,.14f,.18f):Vector3.one*.22f;visual.transform.localPosition=Vector3.up*(item=="wood"?-.18f:-.14f);UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());visual.GetComponent<Renderer>().sharedMaterial=ResourceMaterial(item,item=="wood"?new Color(.45f,.28f,.12f):item=="fiber"?new Color(.23f,.5f,.23f):new Color(.72f,.18f,.24f));number++;
            }
        }
        static IslandInteraction Interaction(string id,Vector3 position,InteractionKind kind,string text,IslandPuzzle p=null,int index=-1)
        {var g=new GameObject(id);g.transform.SetParent(world);g.transform.position=position;g.layer=28;var c=g.AddComponent<SphereCollider>();c.isTrigger=true;c.radius=.45f;var x=g.AddComponent<IslandInteraction>();x.id=id;x.kind=kind;x.label=text;x.puzzle=p;x.puzzleInput=index;return x;}
        static Material ResourceMaterial(string name,Color color){string path=Folder+"/Art/Resource_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}m.color=color;m.SetFloat("_Glossiness",.1f);return m;}
        public static void BakeNavigation()
        {
            if(map==null)map=UnityEngine.Object.FindObjectOfType<MapRoot>();var sources=new List<NavMeshBuildSource>();
            foreach(var c in map.GetComponentsInChildren<Collider>())
            {
                if(c.isTrigger||c.name.Contains("Day_Bien")||!c.enabled)continue;
                var source=new NavMeshBuildSource{transform=c.transform.localToWorldMatrix,area=c.transform.IsChildOf(map.foliageParent)?1:0};
                if(c is MeshCollider){source.shape=NavMeshBuildSourceShape.Mesh;source.sourceObject=((MeshCollider)c).sharedMesh;if(source.sourceObject==null)continue;}
                else if(c is BoxCollider){var box=(BoxCollider)c;source.shape=NavMeshBuildSourceShape.Box;source.transform=c.transform.localToWorldMatrix*Matrix4x4.Translate(box.center);source.size=box.size;}
                else continue;sources.Add(source);
            }
            var settings=NavMesh.GetSettingsByID(0);settings.agentRadius=.32f;settings.agentHeight=1.7f;settings.agentClimb=.35f;settings.agentSlope=48;settings.overrideVoxelSize=true;settings.voxelSize=.14f;settings.overrideTileSize=true;settings.tileSize=128;settings.minRegionArea=1;
            var bounds=map.CalculateMapBounds();bounds.Expand(new Vector3(10,10,10));var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);if(data==null)throw new InvalidOperationException("NavMesh bake failed");
            string path=Folder+"/Navigation/IslandNavMesh.asset";var existing=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);if(existing!=null){EditorUtility.CopySerialized(data,existing);UnityEngine.Object.DestroyImmediate(data);data=existing;}else AssetDatabase.CreateAsset(data,path);
            NavMesh.RemoveAllNavMeshData();NavMesh.AddNavMeshData(data);var holder=new GameObject("Baked Navigation");holder.transform.SetParent(world);holder.AddComponent<IslandNavigation>().data=data;
            Debug.Log("Baked "+sources.Count+" navigation sources; triangles="+NavMesh.CalculateTriangulation().indices.Length/3);
        }
        static void SetupEnemies()
        {
            Vector3[] positions={new Vector3(-24,1.5f,-15),new Vector3(17,1.5f,-20),new Vector3(59,1.5f,-8),new Vector3(69,9,8),new Vector3(-61,14,26),new Vector3(56,14,31),new Vector3(-9,24,29),new Vector3(7,24,51),new Vector3(-8,24,56)};
            int made=0;
            for(int i=0;i<positions.Length;i++)
            {
                NavMeshHit hit;if(!NavMesh.SamplePosition(positions[i],out hit,6,NavMesh.AllAreas)||Mathf.Abs(hit.position.y-positions[i].y)>2)continue;
                var g=new GameObject("Enemy_"+i);g.layer=29;g.transform.SetParent(world);g.transform.position=hit.position;var agent=g.AddComponent<NavMeshAgent>();agent.radius=.32f;agent.height=1.7f;agent.speed=i==8?3.2f:2.7f;agent.acceleration=9;agent.angularSpeed=420;agent.stoppingDistance=1.4f;agent.obstacleAvoidanceType=ObstacleAvoidanceType.MedQualityObstacleAvoidance;agent.enabled=false;
                var model=Character(i==8?"Character_Pirate_Captain_01":"Character_Skeleton_0"+(i%3+1),g.transform);var c=g.AddComponent<CapsuleCollider>();c.radius=.35f;c.height=1.7f;c.center=Vector3.up*.88f;
                var enemy=g.AddComponent<IslandEnemy>();enemy.id="guard_"+i;enemy.boss=i==8;enemy.ranged=i==2||i==5;enemy.maxHealth=enemy.boss?280:enemy.ranged?70:90;enemy.displayName=enemy.boss?"Thuyền trưởng bị nguyền":enemy.ranged?"Xạ thủ xương":"Lính gác xương";enemy.animationRig=model.GetComponent<ActorAnimation>();enemy.patrol=new[]{hit.position,hit.position+new Vector3(2,0,0)};
                var hand=model.GetComponentsInChildren<Transform>().First(t=>t.name=="Hand_R");var w=Weapon(enemy.ranged?"SM_Wep_MusketPistol_01":"SM_Wep_Cutlass_01",hand);enemy.muzzle=w.transform;made++;
            }
            if(made<6)Debug.LogWarning("Only "+made+" guards placed; inspect NavMesh islands");
        }
        static void Ensure(string path){if(AssetDatabase.IsValidFolder(path))return;int i=path.LastIndexOf('/');Ensure(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));}
    }
}
