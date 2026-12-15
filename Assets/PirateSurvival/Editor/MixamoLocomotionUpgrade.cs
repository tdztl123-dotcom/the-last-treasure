using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

namespace PirateSurvival.Editor
{
    // Source: Mixamo Soldier motions distributed in the official three.js blending example.
    public static class MixamoLocomotionUpgrade
    {
        const string Folder="Assets/PirateSurvival/Animation/Mixamo";
        [Serializable] class Source {public Node[] nodes;public Take[] animations;}
        [Serializable] class Node {public string name;public int parent;public float[] position,rotation,scale;}
        [Serializable] class Take {public string name;public float duration;public Channel[] channels;}
        [Serializable] class Channel {public int node;public string path;public Key[] keys;}
        [Serializable] class Key {public float time;public Vector4 value;}
        // Retarget only the skeleton: preserve its semantic left/right and +Z forward.
        // Reflecting X as a mesh importer would do swaps the Humanoid anatomical axes.
        static Vector3 Position(float[] v){return new Vector3(v[0],v[1],v[2]);}
        static Quaternion Rotation(float[] v){return new Quaternion(v[0],v[1],v[2],v[3]);}
        static void Sample(Take take,Transform[] bones,float time)
        {
            foreach(var c in take.channels)
            {
                int lo=0,hi=c.keys.Length-1;
                while(hi-lo>1){int m=(lo+hi)/2;if(c.keys[m].time<=time)lo=m;else hi=m;}
                var a=c.keys[lo];var b=c.keys[hi];float t=Mathf.InverseLerp(a.time,b.time,time);
                var v=Vector4.Lerp(a.value,b.value,t);
                if(c.path=="translation")bones[c.node].localPosition=new Vector3(v.x,v.y,v.z);
                else if(c.path=="scale")bones[c.node].localScale=new Vector3(v.x,v.y,v.z);
                else if(c.path=="rotation")bones[c.node].localRotation=Quaternion.Slerp(new Quaternion(a.value.x,a.value.y,a.value.z,a.value.w),new Quaternion(b.value.x,b.value.y,b.value.z,b.value.w),t);
            }
        }
        static void SmoothLoop(AnimationCurve curve,bool loop=true)
        {
            var keys=curve.keys;int last=keys.Length-1;if(loop)keys[last].value=keys[0].value;
            for(int i=0;i<=last;i++)
            {
                float slope=i==0||i==last?(keys[1].value-keys[last-1].value)/(keys[1].time+keys[last].time-keys[last-1].time):(keys[i+1].value-keys[i-1].value)/(keys[i+1].time-keys[i-1].time);
                keys[i].inTangent=keys[i].outTangent=slope;keys[i].weightedMode=WeightedMode.None;
            }
            curve.keys=keys;
        }
        static void BasicPose(string name,float t,float[] muscles,float[] rest)
        {
            bool idle=name=="Idle",basic=idle||name=="Jump"||name=="Fall"||name=="Land";
            float bend=name=="Jump"?Mathf.Sin(t*Mathf.PI):name=="Land"?Mathf.Sin(t*Mathf.PI):name=="Fall"?.32f:0;
            for(int i=0;i<muscles.Length;i++)
            {
                string n=HumanTrait.MuscleName[i];
                if(!basic){if(n.Contains("Twist In-Out"))muscles[i]=Mathf.Clamp(muscles[i],-.55f,.55f);continue;}
                muscles[i]=idle?Mathf.Lerp(rest[i],muscles[i],.20f):rest[i];
                if(n.Contains("Upper Leg Front-Back"))muscles[i]=rest[i]+bend*(name=="Jump"?.18f:.10f);
                else if(n.Contains("Upper Leg In-Out"))muscles[i]=rest[i]+.025f;
                else if(n.Contains("Lower Leg Stretch"))muscles[i]=.98f-bend*(name=="Jump"?.35f:.19f);
                else if(n.Contains("Arm Down-Up"))muscles[i]=-.62f+bend*.12f;
                else if(n.Contains("Arm Front-Back"))muscles[i]=.10f+bend*.16f;
                else if(n.Contains("Forearm Stretch"))muscles[i]=.90f-bend*.12f;
                else if(n.Contains("Twist In-Out"))muscles[i]=rest[i];
                else if(n.Contains("Foot ")||n.Contains("Toes "))muscles[i]=rest[i];
            }
        }
        public static string Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            var data=JsonUtility.FromJson<Source>(System.IO.File.ReadAllText(Folder+"/Source/locomotion.json"));
            var root=new GameObject("MixamoSource");var nodes=new Transform[data.nodes.Length];
            for(int i=0;i<nodes.Length;i++)nodes[i]=new GameObject(data.nodes[i].name).transform;
            for(int i=0;i<nodes.Length;i++)
            {
                var n=data.nodes[i];nodes[i].SetParent(n.parent<0?root.transform:nodes[n.parent],false);
                nodes[i].localPosition=Position(n.position);nodes[i].localRotation=Rotation(n.rotation);nodes[i].localScale=new Vector3(n.scale[0],n.scale[1],n.scale[2]);
            }
            Sample(data.animations.First(a=>a.name=="TPose"),nodes,0);
            string[] human={"Hips","Spine","Chest","UpperChest","Neck","Head","LeftShoulder","RightShoulder","LeftUpperArm","RightUpperArm","LeftLowerArm","RightLowerArm","LeftHand","RightHand","LeftUpperLeg","RightUpperLeg","LeftLowerLeg","RightLowerLeg","LeftFoot","RightFoot","LeftToes","RightToes"};
            string[] bone={"Hips","Spine","Spine1","Spine2","Neck","Head","LeftShoulder","RightShoulder","LeftArm","RightArm","LeftForeArm","RightForeArm","LeftHand","RightHand","LeftUpLeg","RightUpLeg","LeftLeg","RightLeg","LeftFoot","RightFoot","LeftToeBase","RightToeBase"};
            var description=new HumanDescription
            {
                human=human.Select((n,i)=>new HumanBone{humanName=n,boneName="mixamorig:"+bone[i],limit=new HumanLimit{useDefaultValues=true}}).ToArray(),
                skeleton=root.GetComponentsInChildren<Transform>().Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray(),
                armStretch=.05f,legStretch=.05f,upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f
            };
            var avatar=AvatarBuilder.BuildHumanAvatar(root,description);
            if(!avatar.isHuman||!avatar.isValid)throw new InvalidOperationException("Mixamo source avatar invalid");
            var clips=new Dictionary<string,AnimationClip>();
            using(var handler=new HumanPoseHandler(avatar,root.transform))
            {
            var neutral=new HumanPose();handler.GetHumanPose(ref neutral);var rest=(float[])neutral.muscles.Clone();
            foreach(string name in new[]{"Idle","Walk","Run","Jump","Fall","Land"})
            {
                bool authored=name=="Jump"||name=="Fall"||name=="Land",loop=!authored||name=="Fall";
                var take=data.animations.First(a=>a.name==(authored?"Idle":name));float duration=name=="Jump"?.50f:name=="Land"?.26f:name=="Fall"?1f:take.duration;
                var pose=new HumanPose();int count=HumanTrait.MuscleCount,frames=Mathf.CeilToInt(duration*60);
                var curves=Enumerable.Range(0,count+7).Select(_=>new AnimationCurve()).ToArray();Quaternion previous=Quaternion.identity;
                for(int f=0;f<=frames;f++)
                {
                    float t=duration*f/frames;Sample(take,nodes,authored?0:t);handler.GetHumanPose(ref pose);
                    BasicPose(name,t/duration,pose.muscles,rest);
                    for(int i=0;i<count;i++)curves[i].AddKey(t,Mathf.Clamp(pose.muscles[i],-1,1));
                    float bodyY=authored?neutral.bodyPosition.y:name=="Idle"?Mathf.Lerp(neutral.bodyPosition.y,pose.bodyPosition.y,.15f):pose.bodyPosition.y;
                    if(name=="Land")bodyY-=Mathf.Sin(t/duration*Mathf.PI)*.045f;
                    curves[count].AddKey(t,0);curves[count+1].AddKey(t,bodyY);curves[count+2].AddKey(t,0);
                    var q=authored?neutral.bodyRotation:name=="Idle"?Quaternion.Slerp(neutral.bodyRotation,pose.bodyRotation,.15f):pose.bodyRotation;
                    if(f>0&&Quaternion.Dot(previous,q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);previous=q;
                    for(int i=0;i<4;i++)curves[count+3+i].AddKey(t,q[i]);
                }
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/"+name+".anim");
                if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,Folder+"/"+name+".anim");}
                clip.ClearCurves();clip.name=(authored?"Basic ":"Mixamo ")+name;clip.frameRate=60;
                foreach(var curve in curves)SmoothLoop(curve,loop);
                for(int i=0;i<count;i++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),HumanTrait.MuscleName[i]),curves[i]);
                for(int i=0;i<3;i++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),"RootT."+"xyz"[i]),curves[count+i]);
                for(int i=0;i<4;i++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),"RootQ."+"xyzw"[i]),curves[count+3+i]);
                var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.startTime=0;settings.stopTime=duration;settings.loopTime=loop;settings.loopBlend=loop;
                settings.keepOriginalPositionY=true;settings.keepOriginalPositionXZ=true;settings.keepOriginalOrientation=true;settings.loopBlendOrientation=true;settings.loopBlendPositionXZ=true;
                AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);clips[name]=clip;
            }
            }
            UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(avatar);
            var player=UnityEngine.Object.FindObjectOfType<SurvivorMotor>();var rig=player.animationRig;var animator=rig.animator;
            const string controllerPath=Folder+"/PlayerMixamo.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(controller==null){AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(animator.runtimeAnimatorController),controllerPath);controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);}
            var state=controller.layers[0].stateMachine.states.First(s=>s.state.name=="Locomotion").state;
            var tree=state.motion as BlendTree;
            // Align the contact phases of the mocap cycles and keep idle out of cruising blends.
            tree.children=new[]{new ChildMotion{motion=clips["Idle"],threshold=0,timeScale=1},new ChildMotion{motion=clips["Walk"],threshold=1.65f,timeScale=1,cycleOffset=0},new ChildMotion{motion=clips["Run"],threshold=5.2f,timeScale=1,cycleOffset=0}};
            tree.useAutomaticThresholds=false;EditorUtility.SetDirty(tree);state.iKOnFeet=false;
            foreach(var child in controller.layers[0].stateMachine.states)
            {AnimationClip replacement;if(clips.TryGetValue(child.state.name,out replacement)){child.state.motion=replacement;child.state.iKOnFeet=false;EditorUtility.SetDirty(child.state);}}
            animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.Rebind();animator.Play("Locomotion",0,0);animator.Update(0);
            rig.transform.localPosition=Vector3.zero;animator.Update(0);
            float boot=SurvivalHumanoidUpgrade.LowestBoot(rig);rig.transform.localPosition=new Vector3(0,player.transform.position.y-boot+.004f,0);
            var grounding=rig.GetComponent<ActorGrounding>();grounding.baseOffset=rig.transform.localPosition.y;
            grounding.enabled=true;grounding.soleHeight=SurvivalHumanoidUpgrade.SoleThickness(rig);
            player.config.walkSpeed=1.65f;player.config.sprintSpeed=5.2f;player.combat.startingWeapon=-1;player.combat.Equip(-1);
            EditorUtility.SetDirty(player.config);EditorUtility.SetDirty(player.combat);EditorUtility.SetDirty(grounding);EditorUtility.SetDirty(animator);
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(player.gameObject.scene);EditorSceneManager.SaveScene(player.gameObject.scene);
            return "Basic Humanoid locomotion: relaxed idle, Mixamo walk/run, restrained jump/fall/land; starts unarmed";
        }
    }
}
