using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PirateSurvival.Editor
{
    public static class InventoryVisualUpgrade
    {
        const string Folder="Assets/PirateSurvival";
        [MenuItem("Pirate Survival/Upgrade inventory visuals")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before upgrading the inventory");
            Ensure(Folder+"/Art");Ensure(Folder+"/Prefabs");
            string atlas=Folder+"/Art/InventoryIcons.png";
            if(!File.Exists(atlas))throw new FileNotFoundException("The generated 4 × 4 inventory icon atlas is required",atlas);
            AssetDatabase.ImportAsset(atlas,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(atlas);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;
            int width,height;importer.GetSourceTextureWidthAndHeight(out width,out height);
            float cellWidth=width/4f,cellHeight=height/4f;var slices=new SpriteMetaData[IslandHUD.IconIds.Length];
            for(int i=0;i<slices.Length;i++)slices[i]=new SpriteMetaData{name=IslandHUD.IconIds[i],alignment=(int)SpriteAlignment.Center,pivot=new Vector2(.5f,.5f),rect=new Rect(i%4*cellWidth,(3-i/4)*cellHeight,cellWidth,cellHeight)};
            importer.spritesheet=slices;importer.SaveAndReimport();
            var sprites=AssetDatabase.LoadAllAssetsAtPath(atlas).OfType<Sprite>().ToArray();
            var food=FoodPrefab();var water=WaterPrefab();var bandage=BandagePrefab();
            foreach(var hud in UnityEngine.Object.FindObjectsOfType<IslandHUD>()){hud.itemIcons=IslandHUD.IconIds.Select(id=>sprites.FirstOrDefault(s=>s.name==id)).ToArray();EditorUtility.SetDirty(hud);}
            foreach(var motor in UnityEngine.Object.FindObjectsOfType<SurvivorMotor>())
            {
                var action=motor.GetComponent<IslandItemUse>();if(action==null)action=motor.gameObject.AddComponent<IslandItemUse>();action.motor=motor;action.grip=motor.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Hand_R");action.foodPrefab=food;action.waterPrefab=water;action.bandagePrefab=bandage;EditorUtility.SetDirty(action);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Inventory upgraded: 14 item images, 24 icon slots, item details, drag preview, quick-use 3/4/5, and held use props.");
        }
        static void Ensure(string path){if(AssetDatabase.IsValidFolder(path))return;AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\','/'),Path.GetFileName(path));}
        static Material MaterialFor(string name,Color color)
        {
            string path=Folder+"/Art/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material==null){material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,path);}material.color=color;material.SetFloat("_Glossiness",.18f);return material;
        }
        static GameObject SaveProp(GameObject root,string path){var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);return prefab;}
        static GameObject Primitive(PrimitiveType shape,Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {var g=GameObject.CreatePrimitive(shape);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
        static GameObject FoodPrefab()
        {
            string path=Folder+"/Prefabs/Held_Berry.prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
            var root=new GameObject("Held_Berry");var berry=MaterialFor("HeldBerry",new Color(.55f,.13f,.2f));var leaf=MaterialFor("HeldLeaf",new Color(.15f,.39f,.17f));
            Primitive(PrimitiveType.Sphere,root.transform,"Quả A",new Vector3(-.026f,0,0),Vector3.one*.07f,berry);Primitive(PrimitiveType.Sphere,root.transform,"Quả B",new Vector3(.022f,.018f,0),Vector3.one*.065f,berry);var l=Primitive(PrimitiveType.Sphere,root.transform,"Lá",new Vector3(0,.064f,0),new Vector3(.074f,.012f,.03f),leaf);l.transform.localRotation=Quaternion.Euler(0,0,25);return SaveProp(root,path);
        }
        static GameObject WaterPrefab()
        {
            string path=Folder+"/Prefabs/Held_Water.prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
            var root=new GameObject("Held_Water");var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonPirates/Prefabs/Items/SM_Item_Flask_01.prefab");
            if(source!=null)
            {
                var bottle=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);bottle.transform.localPosition=Vector3.zero;bottle.transform.localRotation=Quaternion.identity;bottle.transform.localScale=Vector3.one;
                var renderers=bottle.GetComponentsInChildren<Renderer>();if(renderers.Length>0){Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);float scale=.24f/Mathf.Max(.01f,bounds.size.y);bottle.transform.localScale*=scale;bottle.transform.localPosition=-bounds.center*scale+new Vector3(0,.04f,0);}
                foreach(var c in bottle.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
            }
            else
            {
                var leather=MaterialFor("HeldFlask",new Color(.43f,.28f,.15f));Primitive(PrimitiveType.Capsule,root.transform,"Bình nước",Vector3.zero,new Vector3(.11f,.1f,.065f),leather);
            }
            return SaveProp(root,path);
        }
        static GameObject BandagePrefab()
        {
            string path=Folder+"/Prefabs/Held_Bandage.prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
            var root=new GameObject("Held_Bandage");var cloth=MaterialFor("HeldBandage",new Color(.87f,.84f,.7f));var core=MaterialFor("HeldBandageCore",new Color(.38f,.27f,.15f));
            var roll=Primitive(PrimitiveType.Cylinder,root.transform,"Cuộn băng",Vector3.zero,new Vector3(.095f,.03f,.095f),cloth);roll.transform.localRotation=Quaternion.Euler(90,0,0);var center=Primitive(PrimitiveType.Cylinder,root.transform,"Lõi",new Vector3(0,0,.031f),new Vector3(.038f,.002f,.038f),core);center.transform.localRotation=Quaternion.Euler(90,0,0);Primitive(PrimitiveType.Cube,root.transform,"Dải băng",new Vector3(.057f,-.038f,0),new Vector3(.06f,.06f,.008f),cloth);return SaveProp(root,path);
        }
    }
}
