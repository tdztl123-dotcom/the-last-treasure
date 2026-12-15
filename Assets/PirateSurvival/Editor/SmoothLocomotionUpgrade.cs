using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

namespace PirateSurvival.Editor
{
    public static class SmoothLocomotionUpgrade
    {
        const string Folder="Assets/PirateSurvival/Animation/Locomotion";
        static readonly Dictionary<string,AnimationClip> clips=new Dictionary<string,AnimationClip>();
        sealed class Curves
        {
            public AnimationClip clip;public Dictionary<string,AnimationCurve> values;
            public Curves(AnimationClip c){clip=c;values=AnimationUtility.GetCurveBindings(c).Where(b=>b.type==typeof(Animator)).ToDictionary(b=>b.propertyName,b=>AnimationUtility.GetEditorCurve(c,b));}
            public float At(string name,float phase)
            {
                float time=Mathf.Repeat(phase,1)*clip.length;
                bool left=name.StartsWith("Left "),right=name.StartsWith("Right ");
                if(left||right)
                {
                    string channel=name.Substring(left?5:6);
                    bool running=clip.name.IndexOf("Run",StringComparison.OrdinalIgnoreCase)>=0;
                    bool idle=clip.name.IndexOf("Idle",StringComparison.OrdinalIgnoreCase)>=0;
                    float swing=0;AnimationCurve leg;
                    if(!idle&&values.TryGetValue((left?"Right":"Left")+" Upper Leg Front-Back",out leg))
                    {
                        var keys=leg.keys;float low=keys.Min(k=>k.value),high=keys.Max(k=>k.value);
                        swing=high-low>.01f?Mathf.Clamp((leg.Evaluate(time)-(low+high)*.5f)/((high-low)*.5f),-1,1):0;
                    }
                    // The source witch walk has shoulder values near -5 and raised arms.
                    // Use anatomical, relaxed arm channels driven by the opposite leg.
                    if(channel=="Shoulder Down-Up"||channel=="Shoulder Front-Back")return 0;
                    if(channel=="Arm Down-Up")return running?-.50f:-.64f;
                    if(channel=="Arm Front-Back")return (running?.16f:.10f)+swing*(running?.31f:.20f);
                    if(channel=="Arm Twist In-Out")return .03f+swing*.015f;
                    if(channel=="Forearm Stretch")return idle?.90f:(running?.38f:.86f)-(swing+1)*.5f*(running?.12f:.08f);
                    if(channel=="Forearm Twist In-Out")return .03f;
                    if(channel=="Hand Down-Up")return .02f;
                    if(channel=="Hand In-Out")return 0;
                }
                AnimationCurve c;return values.TryGetValue(name,out c)?c.Evaluate(time):name.EndsWith("Q.w")?1:0;
            }
        }
        static void Make(string name,float duration,Curves a,Curves b,float mix,bool loop,float phase=0,int turn=0,bool start=false,bool stop=false)
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/"+name+".anim");
            if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,Folder+"/"+name+".anim");}
            clip.ClearCurves();clip.name=name;clip.frameRate=60;
            var names=a.values.Keys.Union(b.values.Keys).ToArray();int frames=Mathf.CeilToInt(duration*60);
            foreach(string property in names)
            {
                var values=new float[frames+1];
                for(int f=0;f<=frames;f++)
                {
                    float t=f/(float)frames,weight=start||stop?Mathf.SmoothStep(0,1,t):mix;
                    float pa=start?t*duration/a.clip.length:stop?phase+t*duration/a.clip.length:t;
                    float pb=start?t*duration/b.clip.length:stop?0:t;
                    float value=Mathf.Lerp(a.At(property,pa),b.At(property,pb),weight);
                    if(property=="RootT.x"||property=="RootT.z")value=0;
                    if(turn!=0&&(property=="Chest Left-Right"||property=="Spine Left-Right"))value+=turn*.045f;
                    if(turn!=0&&property=="Chest Twist Left-Right")value+=turn*.055f;
                    values[f]=value;
                }
                // Filter the already-imported Humanoid curves, never decompose sampled
                // straight knees back into muscles (that introduced 75-degree flips).
                float[] filtered=(float[])values.Clone();
                if(loop)
                {
                    for(int f=0;f<frames;f++)filtered[f]=(values[(f-2+frames)%frames]+4*values[(f-1+frames)%frames]+6*values[f]+4*values[(f+1)%frames]+values[(f+2)%frames])/16;
                    filtered[frames]=filtered[0];
                }
                var keys=new Keyframe[frames+1];
                for(int f=0;f<=frames;f++)
                {
                    float slope=f==0?(loop?(filtered[1]-filtered[frames-1])/(2*duration/frames):0):f==frames?(loop?(filtered[1]-filtered[frames-1])/(2*duration/frames):0):(filtered[f+1]-filtered[f-1])/(2*duration/frames);
                    keys[f]=new Keyframe(duration*f/frames,filtered[f],slope,slope);
                }
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),property),new AnimationCurve(keys));
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.startTime=0;settings.stopTime=duration;settings.loopTime=loop;settings.loopBlend=loop;
            settings.keepOriginalOrientation=true;settings.keepOriginalPositionY=true;settings.keepOriginalPositionXZ=true;
            settings.loopBlendOrientation=true;settings.loopBlendPositionY=false;settings.loopBlendPositionXZ=true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);clips[name]=clip;
        }
        [MenuItem("Pirate Survival/Apply Smooth Locomotion")]
        public static void ApplyMenu(){Debug.Log(Apply());}
        public static string Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/PirateSurvival/Animation","Locomotion");
            clips.Clear();
            var walkClip=AssetDatabase.LoadAllAssetsAtPath("Assets/PirateSurvival/Animation/Mixamo/NativeWalking.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
            var walk=new Curves(walkClip);var run=new Curves(AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Project/Assets/_Games/Animations/Character/MainCharacter/Running.anim"));
            var idle=new Curves(AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/PirateSurvival/Animation/Mixamo/Idle.anim"));
            if(!walk.clip.humanMotion||!run.clip.humanMotion)throw new InvalidOperationException("Native Humanoid sources required");
            Make("Idle",idle.clip.length,idle,idle,0,true);
            Make("SlowWalk",1.38f,walk,walk,0,true);Make("Walk",walk.clip.length,walk,walk,0,true);
            Make("Jog",.82f,walk,run,.48f,true);Make("Run",run.clip.length,run,run,0,true);
            Make("WalkLeft",walk.clip.length,walk,walk,0,true,turn:-1);Make("WalkRight",walk.clip.length,walk,walk,0,true,turn:1);
            Make("RunLeft",run.clip.length,run,run,0,true,turn:-1);Make("RunRight",run.clip.length,run,run,0,true,turn:1);
            Make("StartWalk",.30f,idle,walk,0,false,start:true);Make("StartRun",.30f,idle,run,0,false,start:true);
            string[] stops={"StopLeft","StopLeftPassing","StopRight","StopRightPassing"};
            for(int i=0;i<stops.Length;i++){Make(stops[i],.36f,walk,idle,0,false,phase:i*.25f,stop:true);Make("Run"+stops[i],.42f,run,idle,0,false,phase:i*.25f,stop:true);}
            var player=UnityEngine.Object.FindObjectOfType<SurvivorMotor>();var rig=player.animationRig;var a=rig.animator;
            const string path=Folder+"/PlayerLocomotion.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if(controller==null){AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(a.runtimeAnimatorController),path);controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);}
            if(!controller.parameters.Any(p=>p.name=="Turn"))controller.AddParameter("Turn",AnimatorControllerParameterType.Float);
            var machine=controller.layers[0].stateMachine;
            var ground=machine.states.First(s=>s.state.name=="Locomotion").state;
            var tree=ground.motion as BlendTree;
            if(tree==null){tree=new BlendTree();AssetDatabase.AddObjectToAsset(tree,controller);}
            tree.name="Ground movement and turns";tree.blendType=BlendTreeType.FreeformCartesian2D;tree.blendParameter="Speed";tree.blendParameterY="Turn";tree.useAutomaticThresholds=false;
            tree.children=new[]{
                new ChildMotion{motion=clips["Idle"],position=new Vector2(0,0),timeScale=1},
                new ChildMotion{motion=clips["SlowWalk"],position=new Vector2(.85f,0),timeScale=1},
                new ChildMotion{motion=clips["Walk"],position=new Vector2(1.65f,0),timeScale=1},
                new ChildMotion{motion=clips["Jog"],position=new Vector2(3.2f,0),timeScale=1},
                new ChildMotion{motion=clips["Run"],position=new Vector2(5.2f,0),timeScale=1},
                new ChildMotion{motion=clips["WalkLeft"],position=new Vector2(1.65f,-1),timeScale=1},
                new ChildMotion{motion=clips["WalkRight"],position=new Vector2(1.65f,1),timeScale=1},
                new ChildMotion{motion=clips["RunLeft"],position=new Vector2(5.2f,-1),timeScale=1},
                new ChildMotion{motion=clips["RunRight"],position=new Vector2(5.2f,1),timeScale=1}};
            ground.motion=tree;EditorUtility.SetDirty(tree);EditorUtility.SetDirty(ground);
            foreach(string name in new[]{"StartWalk","StartRun"}.Concat(stops).Concat(stops.Select(n=>"Run"+n)))
            {
                var match=machine.states.FirstOrDefault(s=>s.state.name==name).state;var state=match==null?machine.AddState(name):match;
                state.motion=clips[name];state.iKOnFeet=false;EditorUtility.SetDirty(state);
            }
            foreach(var state in machine.states)state.state.iKOnFeet=false;
            var layers=controller.layers;layers[0].iKPass=true;controller.layers=layers;EditorUtility.SetDirty(controller);
            a.enabled=true;a.runtimeAnimatorController=controller;a.applyRootMotion=false;a.updateMode=AnimatorUpdateMode.Normal;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            rig.detailedLocomotion=true;rig.walkCycleLength=walk.clip.length;rig.runCycleLength=run.clip.length;
            rig.transform.localPosition=Vector3.zero;a.Rebind();a.SetFloat("Speed",0);a.Play("Locomotion",0,0);a.Update(0);
            rig.transform.localPosition=Vector3.up*(player.transform.position.y-SurvivalHumanoidUpgrade.LowestBoot(rig)+.004f);
            var grounding=rig.GetComponent<ActorGrounding>();grounding.enabled=true;grounding.baseOffset=rig.transform.localPosition.y;grounding.soleHeight=SurvivalHumanoidUpgrade.SoleThickness(rig);
            foreach(var renderer in rig.GetComponentsInChildren<SkinnedMeshRenderer>())renderer.quality=SkinQuality.Bone4;
            player.combat.startingWeapon=-1;player.combat.Equip(-1);
            EditorUtility.SetDirty(rig);EditorUtility.SetDirty(a);EditorUtility.SetDirty(grounding);EditorUtility.SetDirty(player.combat);
            PrefabUtility.RecordPrefabInstancePropertyModifications(a);PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(player.gameObject.scene);EditorSceneManager.SaveScene(player.gameObject.scene);
            return "19 ground movement clips: native Humanoid walk/run, idle, slow walk, jog, turns, starts and phase-matched stops";
        }
        public static string MeasureArms()
        {
            var p=UnityEngine.Object.FindObjectOfType<SurvivorMotor>();var temp=UnityEngine.Object.Instantiate(p.animationRig.gameObject);temp.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                foreach(var b in temp.GetComponentsInChildren<MonoBehaviour>())b.enabled=false;
                var a=temp.GetComponent<Animator>();a.enabled=true;
                var report=new List<string>();
                foreach(float speed in new[]{1.65f,3.2f,5.2f})
                {
                    a.Rebind();a.SetFloat("Speed",speed);a.SetFloat("Turn",0);a.Play("Locomotion",0,0);a.Update(0);
                    var arms=new[]{a.GetBoneTransform(HumanBodyBones.LeftUpperArm),a.GetBoneTransform(HumanBodyBones.RightUpperArm)};
                    var elbows=new[]{a.GetBoneTransform(HumanBodyBones.LeftLowerArm),a.GetBoneTransform(HumanBodyBones.RightLowerArm)};
                    var hands=new[]{a.GetBoneTransform(HumanBodyBones.LeftHand),a.GetBoneTransform(HumanBodyBones.RightHand)};
                    var previous=arms.Concat(elbows).Concat(hands).Select(t=>t.localRotation).ToArray();
                    float bendMin=180,bendMax=0,step=0,clearance=100;int crossed=0;
                    for(int f=0;f<240;f++)
                    {
                        a.Update(1f/60);
                        for(int i=0;i<2;i++)
                        {
                            float bend=180-Vector3.Angle(arms[i].position-elbows[i].position,hands[i].position-elbows[i].position);
                            bendMin=Mathf.Min(bendMin,bend);bendMax=Mathf.Max(bendMax,bend);clearance=Mathf.Min(clearance,arms[i].position.y-hands[i].position.y);
                            float x=temp.transform.InverseTransformPoint(hands[i].position).x;if((i==0&&x>0)||(i==1&&x<0))crossed++;
                        }
                        var bones=arms.Concat(elbows).Concat(hands).ToArray();
                        for(int i=0;i<bones.Length;i++){var q=bones[i].localRotation;step=Mathf.Max(step,Quaternion.Angle(previous[i],q));previous[i]=q;}
                    }
                    bool pass=bendMin>=0&&bendMax<115&&clearance>-.06f&&crossed==0&&step<16;
                    report.Add((pass?"PASS ":"FAIL ")+"speed "+speed.ToString("F2")+": elbow bend "+bendMin.ToString("F1")+".."+bendMax.ToString("F1")+" deg, arm peak "+step.ToString("F2")+" deg/frame, crossed-body frames "+crossed);
                }
                return string.Join("\n",report);
            }
            finally{UnityEngine.Object.DestroyImmediate(temp);}
        }
        public static string MeasureWalk()
        {
            var p=UnityEngine.Object.FindObjectOfType<SurvivorMotor>();var temp=UnityEngine.Object.Instantiate(p.animationRig.gameObject);temp.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                foreach(var b in temp.GetComponentsInChildren<MonoBehaviour>())b.enabled=false;
                var a=temp.GetComponent<Animator>();a.enabled=true;a.Rebind();a.SetFloat("Speed",1.65f);a.SetFloat("Turn",0);a.Play("Locomotion",0,0);a.Update(0);
                var bones=new[]{HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm};
                var previous=bones.Select(b=>a.GetBoneTransform(b).localRotation).ToArray();float[] peaks=new float[bones.Length];
                for(int f=0;f<360;f++){a.Update(1f/60);for(int i=0;i<bones.Length;i++){var q=a.GetBoneTransform(bones[i]).localRotation;peaks[i]=Mathf.Max(peaks[i],Quaternion.Angle(previous[i],q));previous[i]=q;}}
                return string.Join("\n",bones.Select((b,i)=>(peaks[i]<16?"PASS ":"FAIL ")+b+" maximum rotation per 60Hz frame: "+peaks[i].ToString("F2")+" degrees"));
            }
            finally{UnityEngine.Object.DestroyImmediate(temp);}
        }
    }
}
