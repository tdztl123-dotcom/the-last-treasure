using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

namespace PirateSurvival.Editor
{
    public static class SurvivalHumanoidUpgrade
    {
        const string Folder="Assets/PirateSurvival/Animation/Humanoid";
        const string Pirate="Assets/PolygonPirates/Prefabs/Characters/Character_Pirate_Deckhand_01.prefab";
        public static string Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/PirateSurvival/Animation","Humanoid");
            var player=UnityEngine.Object.FindObjectOfType<SurvivorMotor>();
            var original=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/PirateSurvival/Animation/Refined/SurvivorRefined.controller");
            var sample=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Pirate));
            sample.name="HumanoidSampler";sample.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            var animator=sample.GetComponent<Animator>();animator.runtimeAnimatorController=null;animator.enabled=false;
            var avatar=SurvivalMotionUpgrade.HumanAvatar(sample);avatar.name="SurvivorHumanoid";
            if(!avatar.isValid||!avatar.isHuman)throw new InvalidOperationException("Invalid Humanoid avatar");
            var saved=AssetDatabase.LoadAssetAtPath<Avatar>(Folder+"/SurvivorHumanoid.asset");
            if(saved==null){AssetDatabase.CreateAsset(avatar,Folder+"/SurvivorHumanoid.asset");saved=avatar;}
            else{EditorUtility.CopySerialized(avatar,saved);UnityEngine.Object.DestroyImmediate(avatar);}
            animator.avatar=saved;
            var bones=sample.GetComponentsInChildren<Transform>();var pos=bones.Select(b=>b.localPosition).ToArray();var rot=bones.Select(b=>b.localRotation).ToArray();
            var clips=new Dictionary<string,AnimationClip>();
            using(var handler=new HumanPoseHandler(saved,sample.transform))
            foreach(var source in original.animationClips.Distinct())
            {
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/"+source.name+".anim");
                if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,Folder+"/"+source.name+".anim");}
                clip.ClearCurves();clip.name=source.name;clip.frameRate=60;
                int count=HumanTrait.MuscleCount;var curves=new AnimationCurve[count+7];
                for(int j=0;j<curves.Length;j++)curves[j]=new AnimationCurve();
                int frames=Mathf.CeilToInt(source.length*60);var pose=new HumanPose();Quaternion previous=Quaternion.identity;
                for(int f=0;f<=frames;f++)
                {
                    for(int b=0;b<bones.Length;b++){bones[b].localPosition=pos[b];bones[b].localRotation=rot[b];}
                    float time=source.length*f/frames;
                    SurvivalMotionUpgrade.SampleBaked(source,sample,time);handler.GetHumanPose(ref pose);
                    for(int j=0;j<count;j++)curves[j].AddKey(time,Mathf.Clamp(pose.muscles[j],-1,1));
                    curves[count].AddKey(time,0);curves[count+1].AddKey(time,pose.bodyPosition.y);curves[count+2].AddKey(time,0);
                    var q=pose.bodyRotation;if(f>0&&Quaternion.Dot(previous,q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);previous=q;
                    for(int j=0;j<4;j++)curves[count+3+j].AddKey(time,q[j]);
                }
                for(int j=0;j<count;j++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),HumanTrait.MuscleName[j]),curves[j]);
                for(int j=0;j<3;j++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),"RootT."+"xyz"[j]),curves[count+j]);
                for(int j=0;j<4;j++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),"RootQ."+"xyzw"[j]),curves[count+3+j]);
                var settings=AnimationUtility.GetAnimationClipSettings(source);
                settings.keepOriginalOrientation=true;settings.keepOriginalPositionY=true;settings.keepOriginalPositionXZ=true;
                settings.loopBlendOrientation=true;settings.loopBlendPositionY=true;settings.loopBlendPositionXZ=true;
                AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);clips[source.name]=clip;
            }
            UnityEngine.Object.DestroyImmediate(sample);
            string controllerPath=Folder+"/SurvivorHumanoid.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(controller==null){AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original),controllerPath);controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);}
            var layers=controller.layers;layers[0].iKPass=true;controller.layers=layers;
            foreach(var state in controller.layers[0].stateMachine.states){state.state.motion=Replace(state.state.motion,clips);state.state.iKOnFeet=false;EditorUtility.SetDirty(state.state);}
            EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
            // Each different character gets an avatar built from its untouched prefab bind pose.
            foreach(var rig in UnityEngine.Object.FindObjectsOfType<ActorAnimation>())
            {
                string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(rig.gameObject);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(prefab==null)continue;
                var bind=UnityEngine.Object.Instantiate(prefab);bind.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                var own=SurvivalMotionUpgrade.HumanAvatar(bind);own.name=rig.name+"Avatar";
                string avPath=Folder+"/"+rig.name+"Avatar.asset";var existing=AssetDatabase.LoadAssetAtPath<Avatar>(avPath);
                if(existing==null){AssetDatabase.CreateAsset(own,avPath);existing=own;}else{EditorUtility.CopySerialized(own,existing);UnityEngine.Object.DestroyImmediate(own);}
                UnityEngine.Object.DestroyImmediate(bind);
                var a=rig.animator;a.enabled=true;a.avatar=existing;a.runtimeAnimatorController=controller;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                rig.transform.localPosition=Vector3.zero;a.Rebind();a.Play("Locomotion",0,0);a.Update(0);
                float min=LowestBoot(rig);rig.transform.localPosition=new Vector3(0,rig.transform.parent.position.y-min+.004f,0);
                var grounding=rig.GetComponent<ActorGrounding>();if(grounding==null)grounding=rig.gameObject.AddComponent<ActorGrounding>();
                grounding.enabled=true;grounding.rig=rig;grounding.actor=rig.GetComponentInParent<SurvivorMotor>();grounding.baseOffset=rig.transform.localPosition.y;
                grounding.soleHeight=SoleThickness(rig);
                if(grounding.actor!=null)
                {
                    a.Play("Float",0,0);a.Update(0);
                    grounding.actor.swimAirwayHeight=Mathf.Clamp(rig.AirwayPosition.y-grounding.actor.transform.position.y,.55f,1.85f);
                    a.Play("Locomotion",0,0);a.Update(0);EditorUtility.SetDirty(grounding.actor);
                }
                EditorUtility.SetDirty(grounding);EditorUtility.SetDirty(a);EditorUtility.SetDirty(rig);
                PrefabUtility.RecordPrefabInstancePropertyModifications(a);PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            }
            player.Controller.skinWidth=.02f;player.Controller.minMoveDistance=0;
            player.config.walkSpeed=SurvivalMotionUpgrade.AuthoredWalkSpeed;EditorUtility.SetDirty(player.config);
            EditorUtility.SetDirty(player.Controller);
            SurvivalPresentationUpgrade.Apply();
            foreach(var rig in UnityEngine.Object.FindObjectsOfType<ActorAnimation>()){rig.animator.Play("Locomotion",0,0);rig.animator.Update(0);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            EditorSceneManager.SaveScene(player.gameObject.scene);
            return clips.Count+" Humanoid muscle clips; avatars valid; foot IK and boot calibration applied";
        }
        static Motion Replace(Motion source,Dictionary<string,AnimationClip> clips)
        {
            var clip=source as AnimationClip;if(clip!=null)return clips[clip.name];
            var tree=source as BlendTree;if(tree!=null){var children=tree.children;for(int i=0;i<children.Length;i++)children[i].motion=Replace(children[i].motion,clips);tree.children=children;EditorUtility.SetDirty(tree);}return source;
        }
        public static float LowestBoot(ActorAnimation rig)
        {
            float min=float.MaxValue;
            foreach(var renderer in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh=new Mesh();renderer.BakeMesh(mesh,true);var weights=renderer.sharedMesh.boneWeights;var vertices=mesh.vertices;var bones=renderer.bones;
                for(int i=0;i<vertices.Length;i++){string bone=bones[weights[i].boneIndex0].name;if(bone.StartsWith("Ankle_")||bone.StartsWith("Ball_")||bone.StartsWith("Toes_"))min=Mathf.Min(min,renderer.transform.TransformPoint(vertices[i]).y);}
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            if(min==float.MaxValue)throw new InvalidOperationException("No boot vertices found");return min;
        }
        public static float SoleThickness(ActorAnimation rig)
        {
            // Use the original flat-foot bind pose. A toe-off pose overestimates the
            // sole thickness and floats both boots after IK levels the foot again.
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(rig.gameObject));
            var bind=prefab==null?null:UnityEngine.Object.Instantiate(prefab);
            var body=bind==null?rig.gameObject:bind;
            if(bind!=null)
            {
                bind.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);bind.GetComponent<Animator>().enabled=false;
                var visible=rig.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r=>r.sharedMesh.name).ToArray();
                foreach(var r in bind.GetComponentsInChildren<SkinnedMeshRenderer>(true))r.gameObject.SetActive(visible.Contains(r.sharedMesh.name));
            }
            float[] lowest={float.MaxValue,float.MaxValue};
            foreach(var renderer in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh=new Mesh();renderer.BakeMesh(mesh,true);var weights=renderer.sharedMesh.boneWeights;var vertices=mesh.vertices;
                for(int i=0;i<vertices.Length;i++)
                {
                    string bone=renderer.bones[weights[i].boneIndex0].name;
                    if(!bone.StartsWith("Ankle_")&&!bone.StartsWith("Ball_")&&!bone.StartsWith("Toes_"))continue;
                    int side=bone.EndsWith("_L")?0:1;lowest[side]=Mathf.Min(lowest[side],renderer.transform.TransformPoint(vertices[i]).y);
                }
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            var bones=body.GetComponentsInChildren<Transform>();
            float result=Mathf.Clamp(((bones.First(t=>t.name=="Ankle_L").position.y-lowest[0])+(bones.First(t=>t.name=="Ankle_R").position.y-lowest[1]))*.5f,.025f,.10f);
            if(bind!=null)UnityEngine.Object.DestroyImmediate(bind);return result;
        }
        public static string AddWind()
        {
            var shader=Shader.Find("PirateSurvival/Vegetation Wind");if(shader==null)throw new InvalidOperationException("Wind shader missing");
            const string materials="Assets/PirateSurvival/Art/Wind";if(!AssetDatabase.IsValidFolder(materials))AssetDatabase.CreateFolder("Assets/PirateSurvival/Art","Wind");
            int count=0;
            foreach(var filter in UnityEngine.Object.FindObjectsOfType<MeshFilter>())
            {
                string n=filter.sharedMesh==null?"":filter.sharedMesh.name;
                if(!System.Text.RegularExpressions.Regex.IsMatch(n,"^SM_Env_(Grass|Plants|Palm|Bush|Fern|Tree)"))continue;
                var renderer=filter.GetComponent<MeshRenderer>();if(renderer==null)continue;
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    var original=mats[i];if(original==null)continue;
                    if(original.shader==shader){original.enableInstancing=true;EditorUtility.SetDirty(original);continue;}
                    string path=materials+"/"+original.name+"_Wind.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(material==null){material=new Material(original);material.shader=shader;AssetDatabase.CreateAsset(material,path);}
                    material.enableInstancing=true;EditorUtility.SetDirty(material);
                    mats[i]=material;
                }
                renderer.sharedMaterials=mats;
                var flags=GameObjectUtility.GetStaticEditorFlags(filter.gameObject);GameObjectUtility.SetStaticEditorFlags(filter.gameObject,flags&~StaticEditorFlags.BatchingStatic);
                var wind=filter.GetComponent<VegetationWind>();if(wind==null)wind=filter.gameObject.AddComponent<VegetationWind>();
                bool tree=n.Contains("Tree")||n.Contains("Canopy");float height=filter.sharedMesh.bounds.size.y;
                wind.amplitude=height*(tree?.022f:.09f);wind.flutter=height*(tree?.004f:.012f);
                var at=filter.transform.position;wind.phase=Mathf.Repeat(at.x*.73f+at.z*.47f,6.283f);wind.Apply();
                EditorUtility.SetDirty(renderer);EditorUtility.SetDirty(wind);count++;
            }
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());return count+" vegetation meshes with anchored GPU wind and animated shadows";
        }
    }
}
