using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PirateSurvival.Editor
{
    public static class CombatVisualUpgrade
    {
        const string Art="Assets/PirateSurvival/Art/";
        // Weapon mount rotations belong to the authored hand stance. This operation fixes the
        // measured geometry endpoints, never guesses the hand rotation or changes source prefabs.
        public static string Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before upgrading combat visuals");
            string texturePath=Art+"BulletScorch.png";
            var texture=IslandEffects.MakeImpactTexture();File.WriteAllBytes(texturePath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=true;importer.maxTextureSize=64;importer.SaveAndReimport();
            var decal=Material("BulletScorch.mat","Pirate Survival/Impact Decal");decal.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);decal.color=Color.white;
            var smoke=Material("GunSmoke.mat","Particles/Standard Unlit");smoke.SetFloat("_Mode",2);smoke.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);smoke.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);smoke.SetInt("_ZWrite",0);smoke.EnableKeyword("_ALPHABLEND_ON");smoke.renderQueue=3000;smoke.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"ParticleGlow.png");
            var ball=Material("MusketBall.mat","Standard");ball.color=new Color(.35f,.27f,.15f);ball.SetFloat("_Metallic",.8f);ball.SetFloat("_Glossiness",.6f);
            int guns=0,swords=0;
            foreach(var fx in UnityEngine.Object.FindObjectsOfType<IslandEffects>(true)){fx.decalMaterial=decal;fx.smokeMaterial=smoke;fx.projectileMaterial=ball;EditorUtility.SetDirty(fx);}
            foreach(var c in UnityEngine.Object.FindObjectsOfType<SurvivorCombat>(true))
            {
                if(c.pistol!=null){c.muzzle=ConfigureMuzzle(c.pistol.transform);guns++;}
                if(c.sword!=null)
                {
                    var old=c.sword.GetComponentsInChildren<TrailRenderer>(true);foreach(var oldTrail in old)UnityEngine.Object.DestroyImmediate(oldTrail);
                    var tip=c.sword.transform.Find("BladeTip");if(tip==null){var go=new GameObject("BladeTip");tip=go.transform;tip.SetParent(c.sword.transform,false);}
                    tip.localPosition=new Vector3(.025f,.745f,0);tip.localRotation=Quaternion.identity;
                    c.swordTrail=tip.gameObject.AddComponent<TrailRenderer>();var trail=c.swordTrail;trail.time=.13f;trail.startWidth=.065f;trail.endWidth=0;trail.minVertexDistance=.025f;trail.startColor=new Color(.76f,.87f,.95f,.65f);trail.endColor=Color.clear;trail.emitting=false;trail.shadowCastingMode=ShadowCastingMode.Off;
                    if(c.motor!=null&&c.motor.config!=null)trail.sharedMaterial=c.motor.config.effectMaterial;
                    swords++;
                }
                c.hideWeaponsWhileSwimming=true;c.bulletSpeed=65;EditorUtility.SetDirty(c);
            }
            foreach(var e in UnityEngine.Object.FindObjectsOfType<IslandEnemy>(true))
            {
                if(!e.ranged)continue;var gun=e.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.StartsWith("SM_Wep_MusketPistol"));
                if(gun!=null){e.muzzle=ConfigureMuzzle(gun);EditorUtility.SetDirty(e);guns++;}
            }
            EditorUtility.SetDirty(decal);EditorUtility.SetDirty(smoke);EditorUtility.SetDirty(ball);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            return "Combat visual upgrade: "+guns+" measured barrel muzzles; "+swords+" blade tip trails; pooled smoke, musket balls and supported impact decals";
        }
        public static Transform ConfigureMuzzle(Transform gun)
        {
            var muzzle=gun.Find("Muzzle");if(muzzle==null){var go=new GameObject("Muzzle");muzzle=go.transform;muzzle.SetParent(gun,false);}
            // SM_Wep_MusketPistol_01 mesh extends to Z=.57. The barrel bore lies above the handle.
            muzzle.localPosition=new Vector3(0,.065f,.575f);muzzle.localRotation=Quaternion.identity;muzzle.localScale=Vector3.one;return muzzle;
        }
        static Material Material(string name,string shaderName)
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(Art+name);if(m==null){var shader=Shader.Find(shaderName);if(shader==null)throw new InvalidOperationException("Missing shader "+shaderName);m=new Material(shader);AssetDatabase.CreateAsset(m,Art+name);}return m;
        }
    }
}
