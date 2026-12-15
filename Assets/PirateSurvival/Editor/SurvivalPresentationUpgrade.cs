using System.Linq;
using UnityEngine;
using UnityEditor;

namespace PirateSurvival.Editor
{
    public static class SurvivalPresentationUpgrade
    {
        public static string Apply()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play Mode before calibrating weapon grips");
            var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/PirateSurvival/Animation/Refined/Idle.anim");
            if(idle==null)throw new System.InvalidOperationException("Refined Idle clip is required to calibrate the hand grip");
            int swords=0;
            foreach(var rig in UnityEngine.Object.FindObjectsOfType<ActorAnimation>())
            {
                idle.SampleAnimation(rig.gameObject,0);
                var hand=rig.GetComponentsInChildren<Transform>().First(t=>t.name=="Hand_R");var actor=rig.transform.parent;
                var player=rig.GetComponentInParent<SurvivorMotor>();
                var palm=MeasurePalm(hand);
                var weapons=hand.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name=="SM_Wep_Cutlass_01");
                foreach(var mesh in weapons)
                {
                    var weapon=mesh.transform;
                    // Measured Cutlass_01: blade +Y, guard Y=.03, pommel Y=-.09,
                    // grip center (0,-.025,0). A low ready guard points forward and up.
                    var blade=actor.TransformDirection(new Vector3(0,.52f,.85f)).normalized;
                    var orientation=Quaternion.LookRotation(actor.right,blade);
                    var mount=Quaternion.Inverse(hand.rotation)*orientation;
                    var grip=new Vector3(0,-.025f,0);
                    weapon.localRotation=mount;weapon.localPosition=palm-mount*Vector3.Scale(grip,weapon.localScale);EditorUtility.SetDirty(weapon);swords++;
                    if(player!=null){var gripPose=player.GetComponent<WeaponPose>();if(gripPose==null)gripPose=player.gameObject.AddComponent<WeaponPose>();gripPose.swordGripCalibrated=true;gripPose.swordMeshGrip=grip;gripPose.swordPalmLocal=palm;gripPose.swordMountLocal=mount;EditorUtility.SetDirty(gripPose);}
                }
                if(player!=null){var pose=player.GetComponent<WeaponPose>();if(pose==null)pose=player.gameObject.AddComponent<WeaponPose>();pose.combat=player.combat;pose.hand=hand;pose.upperArm=rig.GetComponentsInChildren<Transform>().First(t=>t.name=="Shoulder_R");pose.elbow=rig.GetComponentsInChildren<Transform>().First(t=>t.name=="Elbow_R");}
            }
            return swords+" cutlasses calibrated: handle center in palm, blade forward/up in ready pose; original wrist animation retained";
        }
        static Vector3 MeasurePalm(Transform hand)
        {
            // Synty Hand_R is a wrist bone. The proximal finger bones locate the far
            // side of its palm; 70% of that span keeps the hilt inside the hand.
            var bases=hand.Cast<Transform>().Where(t=>t.name.StartsWith("Finger_01")||t.name.StartsWith("IndexFinger_01")).ToArray();
            if(bases.Length==0)return new Vector3(7,0,1.8f);
            Vector3 sum=Vector3.zero;foreach(var bone in bases)sum+=bone.localPosition;
            return sum/bases.Length*.7f;
        }
    }
}
