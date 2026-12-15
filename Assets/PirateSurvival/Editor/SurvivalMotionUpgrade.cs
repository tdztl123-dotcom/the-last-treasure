using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace PirateSurvival.Editor
{
    public static class SurvivalMotionUpgrade
    {
        const string Folder="Assets/PirateSurvival/Animation/Refined";
        const string Source="Assets/Project/Assets/_Games/Animations/Character/MainCharacter/";
        public const float AuthoredWalkSpeed=2.2f;
        static Dictionary<string,Quaternion> restLocal,restWorldRotation;
        static Dictionary<string,Vector3> restWorldPosition;
        sealed class HumanSampler : IDisposable
        {
            readonly HumanPoseHandler handler;readonly HumanPose rest;readonly Dictionary<string,AnimationCurve> curves;
            readonly string[] muscles=HumanTrait.MuscleName;readonly Vector3 startTranslation;readonly Quaternion startRotation;
            public HumanSampler(Avatar avatar,Transform root,AnimationClip clip)
            {
                handler=new HumanPoseHandler(avatar,root);var pose=new HumanPose();handler.GetHumanPose(ref pose);rest=pose;
                curves=new Dictionary<string,AnimationCurve>();foreach(var binding in AnimationUtility.GetCurveBindings(clip))if(binding.type==typeof(Animator))curves[binding.propertyName]=AnimationUtility.GetEditorCurve(clip,binding);
                startTranslation=Translation(0);startRotation=Rotation(0);
            }
            float Value(string name,float t,float fallback){AnimationCurve curve;return curves.TryGetValue(name,out curve)&&curve!=null?curve.Evaluate(t):fallback;}
            Vector3 Translation(float t){return new Vector3(Value("RootT.x",t,0),Value("RootT.y",t,0),Value("RootT.z",t,0));}
            Quaternion Rotation(float t){return Quaternion.Normalize(new Quaternion(Value("RootQ.x",t,0),Value("RootQ.y",t,0),Value("RootQ.z",t,0),Value("RootQ.w",t,1)));}
            public void Sample(float time)
            {
                var values=new float[muscles.Length];for(int i=0;i<values.Length;i++)values[i]=Mathf.Clamp(Value(muscles[i],time,rest.muscles[i]),-1,1);
                var delta=Translation(time)-startTranslation;
                var pose=new HumanPose{muscles=values,bodyPosition=rest.bodyPosition+new Vector3(0,delta.y,0),bodyRotation=rest.bodyRotation*Quaternion.Inverse(startRotation)*Rotation(time)};
                handler.SetHumanPose(ref pose);
            }
            public void Dispose(){handler.Dispose();}
        }
        public static string Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before upgrading motion");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/PirateSurvival/Animation","Refined");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonPirates/Prefabs/Characters/Character_Pirate_Deckhand_01.prefab");
            var sample=UnityEngine.Object.Instantiate(prefab);sample.name=prefab.name;sample.transform.position=Vector3.zero;sample.transform.rotation=Quaternion.identity;
            var animator=sample.GetComponent<Animator>();animator.runtimeAnimatorController=null;animator.applyRootMotion=false;
            var avatar=HumanAvatar(sample);if(!avatar.isValid||!avatar.isHuman)throw new InvalidOperationException("Pirate humanoid mapping failed");animator.avatar=avatar;
            var bones=sample.GetComponentsInChildren<Transform>();var bindPos=bones.Select(t=>t.localPosition).ToArray();var bindRot=bones.Select(t=>t.localRotation).ToArray();
            restLocal=bones.GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First().localRotation);restWorldPosition=bones.GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First().position);restWorldRotation=bones.GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First().rotation);
            var clips=new Dictionary<string,AnimationClip>();
            string[] names={"Idle","Walk","Run","Jump","Fall","Land","Aim","Block","Slash1","Slash2","Slash3","Dodge","Shoot","Reload","Hit","Death","Swim","Float","UseItem"};
            foreach(var name in names)
            {
                string file=name=="Run"?"Running.anim":name=="Slash1"?"Sword.anim":name=="Slash2"?"KnightAttack.anim":name=="Slash3"?"Axe.anim":"Idle1.anim";
                var source=AssetDatabase.LoadAssetAtPath<AnimationClip>(Source+file);if(source==null||!source.humanMotion)throw new InvalidOperationException("Humanoid source missing: "+file);
                float length=name=="Run"?.6f:name=="Walk"?.72f:name.StartsWith("Slash")?.65f:name=="Jump"?.52f:name=="Land"?.26f:name=="Dodge"?.55f:name=="Reload"?1.45f:name=="Shoot"?.4f:name=="UseItem"?1.35f:name=="Hit"?.3f:name=="Death"?1.2f:name=="Swim"?1.16f:name=="Float"?1.7f:source.length;
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/"+name+".anim");if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,Folder+"/"+name+".anim");}clip.ClearCurves();clip.name=name;clip.frameRate=60;
                var rotations=new AnimationCurve[bones.Length,4];var positions=new AnimationCurve[bones.Length,3];for(int i=0;i<bones.Length;i++){for(int j=0;j<4;j++)rotations[i,j]=new AnimationCurve();for(int j=0;j<3;j++)positions[i,j]=new AnimationCurve();}
                int frames=Mathf.CeilToInt(length*60);
                for(int i=0;i<bones.Length;i++){bones[i].localPosition=bindPos[i];bones[i].localRotation=bindRot[i];}
                var sampler=new HumanSampler(avatar,sample.transform,source);
                for(int f=0;f<=frames;f++)
                {
                    float t=f/(float)frames;for(int i=0;i<bones.Length;i++){bones[i].localPosition=bindPos[i];bones[i].localRotation=bindRot[i];}
                    // Evaluate verified Humanoid muscle curves through the pirate's own avatar.
                    // Sampling a disabled Animator can leave stale transforms, and forcing the
                    // ankles to a world rotation every frame destroys natural toe-off and landing.
                    sampler.Sample(t*source.length);
                    if(name=="Walk")Walk(sample,t,length);
                    else if(name=="Swim"||name=="Float")
                    {for(int i=0;i<bones.Length;i++){bones[i].localPosition=bindPos[i];bones[i].localRotation=bindRot[i];}SwimPose(sample,name=="Swim",t);}
                    else if(file=="Idle1.anim"&&name!="Idle")Pose(sample,name,t);
                    for(int i=0;i<bones.Length;i++)
                    {
                        var q=bones[i].localRotation;if(f>0){var prev=new Quaternion(rotations[i,0].keys[f-1].value,rotations[i,1].keys[f-1].value,rotations[i,2].keys[f-1].value,rotations[i,3].keys[f-1].value);if(Quaternion.Dot(prev,q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);}
                        for(int j=0;j<4;j++)rotations[i,j].AddKey(t*length,q[j]);
                        var p=bones[i].localPosition;if(bones[i].name=="Root")p=bindPos[i];if(bones[i].name=="Hips"){p.x=bindPos[i].x;p.z=bindPos[i].z;}
                        for(int j=0;j<3;j++)positions[i,j].AddKey(t*length,p[j]);
                    }
                }
                sampler.Dispose();
                for(int i=1;i<bones.Length;i++)
                {
                    var path=AnimationUtility.CalculateTransformPath(bones[i],sample.transform);for(int j=0;j<4;j++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[j]),rotations[i,j]);for(int j=0;j<3;j++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalPosition."+"xyz"[j]),positions[i,j]);
                }
                clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=new[]{"Idle","Walk","Run","Swim","Float","Fall","Aim","Block"}.Contains(name);settings.loopBlend=settings.loopTime;AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);clips[name]=clip;
            }
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder+"/SurvivorRefined.controller");if(controller==null)controller=AnimatorController.CreateAnimatorControllerAtPath(Folder+"/SurvivorRefined.controller");
            var machine=controller.layers[0].stateMachine;foreach(var state in machine.states)machine.RemoveState(state.state);foreach(var p in controller.parameters)controller.RemoveParameter(p);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
            var tree=new BlendTree{name="Ground locomotion",blendParameter="Speed",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(tree,controller);tree.AddChild(clips["Idle"],0);tree.AddChild(clips["Walk"],AuthoredWalkSpeed);tree.AddChild(clips["Run"],5.8f);var locomotion=machine.AddState("Locomotion");locomotion.motion=tree;machine.defaultState=locomotion;
            var waterTree=new BlendTree{name="Water locomotion",blendParameter="Speed",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(waterTree,controller);waterTree.AddChild(clips["Float"],0);waterTree.AddChild(clips["Swim"],1.35f);machine.AddState("Water").motion=waterTree;
            foreach(var name in names.Where(n=>n!="Idle"&&n!="Walk"&&n!="Run")){var state=machine.AddState(name);state.motion=clips[name];}
            foreach(var rig in UnityEngine.Object.FindObjectsOfType<ActorAnimation>())
            {
                rig.animator.runtimeAnimatorController=controller;rig.animator.applyRootMotion=false;rig.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var grounding=rig.GetComponent<ActorGrounding>();if(grounding==null)grounding=rig.gameObject.AddComponent<ActorGrounding>();grounding.rig=rig;grounding.actor=rig.GetComponentInParent<SurvivorMotor>();grounding.baseOffset=Calibrate(rig,clips["Idle"]);var ankles=rig.GetComponentsInChildren<Transform>().Where(b=>b.name.StartsWith("Ankle_")).ToArray();grounding.soleHeight=ankles.Average(t=>rig.transform.parent.InverseTransformPoint(t.position).y);grounding.leftFootRest=Quaternion.Inverse(rig.transform.parent.rotation)*ankles.First(t=>t.name=="Ankle_L").rotation;grounding.rightFootRest=Quaternion.Inverse(rig.transform.parent.rotation)*ankles.First(t=>t.name=="Ankle_R").rotation;
                if(grounding.actor!=null){float height=0;for(int i=0;i<4;i++){SampleBaked(clips["Swim"],rig.gameObject,clips["Swim"].length*i/4);var head=rig.GetComponentsInChildren<Transform>().First(b=>b.name=="Head");height+=head.position.y+.08f-grounding.actor.transform.position.y;}grounding.actor.swimAirwayHeight=Mathf.Clamp(height/4,.7f,1.5f);EditorUtility.SetDirty(grounding.actor);}SampleBaked(clips["Idle"],rig.gameObject,0);EditorUtility.SetDirty(grounding);EditorUtility.SetDirty(rig);
            }
            UnityEngine.Object.DestroyImmediate(sample);UnityEngine.Object.DestroyImmediate(avatar);EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
            return "19 clips: local Humanoid Idle1/Running/weapon attacks via HumanPose retarget; authored anatomical IK walk, front crawl and treading water. Set IslandSettings.walkSpeed to 2.2 for cadence. No external Mixamo clip claimed.";
        }
        static float Calibrate(ActorAnimation rig,AnimationClip idle)
        {
            rig.transform.localPosition=Vector3.zero;SampleBaked(idle,rig.gameObject,0);float min=float.MaxValue;foreach(var renderer in rig.GetComponentsInChildren<SkinnedMeshRenderer>()){var mesh=new Mesh();renderer.BakeMesh(mesh,true);foreach(var v in mesh.vertices)min=Mathf.Min(min,rig.transform.parent.InverseTransformPoint(renderer.transform.TransformPoint(v)).y);UnityEngine.Object.DestroyImmediate(mesh);}float offset=min==float.MaxValue?0:-min+.004f;rig.transform.localPosition=new Vector3(0,offset,0);return offset;
        }
        public static void SampleBaked(AnimationClip clip,GameObject root,float time)
        {
            var positions=new Dictionary<Transform,Vector3>();var rotations=new Dictionary<Transform,Quaternion>();
            foreach(var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if(binding.type!=typeof(Transform))continue;
                var bone=string.IsNullOrEmpty(binding.path)?root.transform:root.transform.Find(binding.path);if(bone==null)continue;
                var curve=AnimationUtility.GetEditorCurve(clip,binding);if(curve==null)continue;float value=curve.Evaluate(time);
                if(binding.propertyName.StartsWith("m_LocalPosition.")){Vector3 p;if(!positions.TryGetValue(bone,out p))p=bone.localPosition;int axis="xyz".IndexOf(binding.propertyName[binding.propertyName.Length-1]);if(axis>=0)p[axis]=value;positions[bone]=p;}
                else if(binding.propertyName.StartsWith("m_LocalRotation.")){Quaternion q;if(!rotations.TryGetValue(bone,out q))q=bone.localRotation;int axis="xyzw".IndexOf(binding.propertyName[binding.propertyName.Length-1]);if(axis>=0)q[axis]=value;rotations[bone]=q;}
            }
            foreach(var p in positions)p.Key.localPosition=p.Value;foreach(var q in rotations)q.Key.localRotation=Quaternion.Normalize(q.Value);
        }
        static void Walk(GameObject root,float t,float length)
        {
            var bones=root.GetComponentsInChildren<Transform>();Func<string,Transform> find=n=>bones.First(b=>b.name==n);
            var hip=find("Hips");hip.position+=Vector3.up*(restWorldPosition["Hips"].y-hip.position.y-.028f+Mathf.Sin(t*Mathf.PI*4)*.012f);
            float stride=AuthoredWalkSpeed*length*.55f;
            for(int i=0;i<2;i++)
            {
                string side=i==0?"_L":"_R";float phase=Mathf.Repeat(t+i*.5f,1);bool stance=phase<.55f;float swing=stance?0:(phase-.55f)/.45f;
                float z=stance?Mathf.Lerp(stride*.5f,-stride*.5f,phase/.55f):Mathf.Lerp(-stride*.5f,stride*.5f,Mathf.SmoothStep(0,1,swing));
                foreach(string name in new[]{"UpperLeg","LowerLeg","Ankle","Ball","Toes"}){var bone=bones.FirstOrDefault(b=>b.name==name+side);if(bone!=null)bone.localRotation=restLocal[name+side];}
                var foot=restWorldPosition["Ankle"+side]+new Vector3(0,stance?0:Mathf.Sin(swing*Mathf.PI)*.09f,z);
                Solve(find("UpperLeg"+side),find("LowerLeg"+side),find("Ankle"+side),foot,Vector3.forward);
                float roll=stance?Mathf.Clamp01((phase-.48f)/.07f)*7:-Mathf.Sin(swing*Mathf.PI)*10;
                find("Ankle"+side).rotation=Quaternion.AngleAxis(roll,Vector3.right)*restWorldRotation["Ankle"+side];
                float arm=Mathf.Sin((t+i*.5f)*Mathf.PI*2)*18;Rotate(find("Shoulder"+side),new Vector3(arm,0,0));Rotate(find("Elbow"+side),new Vector3(-7-Mathf.Max(0,-arm)*.25f,0,0));
            }
            Rotate(find("Spine_02"),new Vector3(2,Mathf.Sin(t*Mathf.PI*2)*3,0));
        }
        static void SwimPose(GameObject root,bool crawl,float t)
        {
            var bones=root.GetComponentsInChildren<Transform>();Func<string,Transform> find=n=>bones.First(b=>b.name==n);float wave=Mathf.Sin(t*Mathf.PI*2);
            var hip=find("Hips");hip.position+=Vector3.up*(crawl?Mathf.Sin(t*Mathf.PI*4)*.012f:-.035f+wave*.012f);
            Rotate(hip,new Vector3(crawl?80:7,0,crawl?wave*6:wave*1.3f));Rotate(find("Neck"),new Vector3(crawl?-12:0,0,0));Rotate(find("Head"),new Vector3(crawl?-18:wave*.8f,0,0));
            for(int i=0;i<2;i++)
            {
                string side=i==0?"_L":"_R";float sign=i==0?-1:1;float phase=Mathf.Repeat(t+i*.5f,1);Vector3 hand,pole;
                if(crawl)
                {
                    if(phase<.60f)
                    {
                        float pull=Mathf.Clamp01((phase-.13f)/.47f);
                        hand=hip.position+new Vector3(sign*(.20f+Mathf.Sin(pull*Mathf.PI)*.05f),-.025f-Mathf.Sin(pull*Mathf.PI)*.19f,Mathf.Lerp(.83f,-.13f,Mathf.SmoothStep(0,1,pull)));pole=new Vector3(sign,-.4f,.1f);
                    }
                    else
                    {
                        float recovery=(phase-.6f)/.4f;
                        hand=hip.position+new Vector3(sign*(.23f+Mathf.Sin(recovery*Mathf.PI)*.15f),.055f+Mathf.Sin(recovery*Mathf.PI)*.22f,Mathf.Lerp(-.13f,.83f,Mathf.SmoothStep(0,1,recovery)));pole=new Vector3(sign,1,.1f);
                    }
                    float kick=Mathf.Sin((t*2+i*.5f)*Mathf.PI*2);
                    var foot=hip.position+new Vector3(sign*.085f,-.135f+kick*.055f,-.755f+kick*.025f);
                    Solve(find("UpperLeg"+side),find("LowerLeg"+side),find("Ankle"+side),foot,Vector3.down+Vector3.back*.2f);Rotate(find("Ankle"+side),new Vector3(68+kick*5,0,0));
                }
                else
                {
                    float scull=Mathf.Sin(phase*Mathf.PI*2);
                    hand=hip.position+new Vector3(sign*(.35f+Mathf.Cos(phase*Mathf.PI*2)*.045f),.13f-scull*.035f,.19f+scull*.13f);pole=new Vector3(sign,-1,.3f);
                    var foot=hip.position+new Vector3(sign*(.12f+Mathf.Sin(phase*Mathf.PI*2)*.045f),-.67f+Mathf.Cos(phase*Mathf.PI*2)*.055f,.075f+scull*.10f);
                    Solve(find("UpperLeg"+side),find("LowerLeg"+side),find("Ankle"+side),foot,Vector3.forward+Vector3.right*sign*.25f);
                }
                Solve(find("Shoulder"+side),find("Elbow"+side),find("Hand"+side),hand,pole);
            }
        }
        static void Solve(Transform upper,Transform lower,Transform end,Vector3 target,Vector3 pole)
        {
            Vector3 origin=upper.position;float a=Vector3.Distance(origin,lower.position),b=Vector3.Distance(lower.position,end.position);var delta=target-origin;float distance=Mathf.Clamp(delta.magnitude,.001f,a+b-.0001f);var direction=delta.normalized;
            var bend=Vector3.ProjectOnPlane(pole,direction).normalized;if(bend.sqrMagnitude<.1f)bend=Vector3.ProjectOnPlane(Vector3.forward,direction).normalized;
            float along=(a*a+distance*distance-b*b)/(2*distance),height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));var joint=origin+direction*along+bend*height;
            upper.rotation=Quaternion.FromToRotation(lower.position-origin,joint-origin)*upper.rotation;lower.rotation=Quaternion.FromToRotation(end.position-lower.position,target-lower.position)*lower.rotation;
        }
        public static Avatar HumanAvatar(GameObject sample)
        {
            string[] human={"Hips","Spine","Chest","UpperChest","Neck","Head","LeftShoulder","RightShoulder","LeftUpperArm","RightUpperArm","LeftLowerArm","RightLowerArm","LeftHand","RightHand","LeftUpperLeg","RightUpperLeg","LeftLowerLeg","RightLowerLeg","LeftFoot","RightFoot","LeftToes","RightToes"};
            string[] bone={"Hips","Spine_01","Spine_02","Spine_03","Neck","Head","Clavicle_L","Clavicle_R","Shoulder_L","Shoulder_R","Elbow_L","Elbow_R","Hand_L","Hand_R","UpperLeg_L","UpperLeg_R","LowerLeg_L","LowerLeg_R","Ankle_L","Ankle_R","Ball_L","Ball_R"};
            var h=new HumanDescription{human=human.Select((n,i)=>new HumanBone{humanName=n,boneName=bone[i],limit=new HumanLimit{useDefaultValues=true}}).ToArray(),skeleton=sample.GetComponentsInChildren<Transform>().Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray(),armStretch=.05f,legStretch=.05f,upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f};return AvatarBuilder.BuildHumanAvatar(sample,h);
        }
        static void Pose(GameObject root,string name,float t)
        {
            var bones=root.GetComponentsInChildren<Transform>();Func<string,Transform> find=n=>bones.First(b=>b.name==n);float wave=Mathf.Sin(t*Mathf.PI*2);
            if(name=="Swim"||name=="Float")
            {
                Rotate(find("Hips"),new Vector3(name=="Swim"?78:15,0,0));for(int i=0;i<2;i++){string side=i==0?"_L":"_R";float phase=i==0?wave:-wave;Rotate(find("Shoulder"+side),new Vector3(-65+phase*55,0,(i==0?1:-1)*35));Rotate(find("Elbow"+side),new Vector3(-35,0,0));Rotate(find("UpperLeg"+side),new Vector3(phase*14,0,0));}
            }
            if(name=="Aim"||name=="Shoot"||name=="Reload")
            {Rotate(find("Shoulder_R"),new Vector3(-65,0,0));Rotate(find("Elbow_R"),new Vector3(-15,0,0));Rotate(find("Shoulder_L"),new Vector3(-38,0,15));Rotate(find("Elbow_L"),new Vector3(-55,0,0));if(name=="Shoot")Rotate(find("Shoulder_R"),new Vector3(-Mathf.Sin(t*Mathf.PI)*12,0,0));if(name=="Reload")Rotate(find("Elbow_L"),new Vector3(-Mathf.Sin(t*Mathf.PI)*45,0,0));}
            if(name=="UseItem"){float raise=Mathf.Sin(Mathf.Clamp01(t/.8f)*Mathf.PI);Rotate(find("Shoulder_R"),new Vector3(-raise*45,0,0));Rotate(find("Elbow_R"),new Vector3(-raise*110,0,0));Rotate(find("Head"),new Vector3(raise*6,0,0));}
            if(name=="Block"){Rotate(find("Shoulder_R"),new Vector3(-45,0,15));Rotate(find("Elbow_R"),new Vector3(-80,0,0));}
            if(name=="Jump"||name=="Fall"||name=="Land"){float bend=name=="Land"?Mathf.Sin(t*Mathf.PI)*22:18;Rotate(find("UpperLeg_L"),new Vector3(-bend,0,0));Rotate(find("UpperLeg_R"),new Vector3(-bend,0,0));Rotate(find("LowerLeg_L"),new Vector3(bend*1.8f,0,0));Rotate(find("LowerLeg_R"),new Vector3(bend*1.8f,0,0));}
            if(name=="Dodge")Rotate(find("Hips"),new Vector3(0,0,Mathf.Sin(t*Mathf.PI)*25));
            if(name=="Hit")Rotate(find("Spine_02"),new Vector3(-Mathf.Sin(t*Mathf.PI)*15,0,0));
            if(name=="Death")Rotate(find("Hips"),new Vector3(0,0,Mathf.SmoothStep(0,80,t)));
        }
        static void Rotate(Transform bone,Vector3 e){bone.rotation=Quaternion.Euler(e)*bone.rotation;}
    }
}
