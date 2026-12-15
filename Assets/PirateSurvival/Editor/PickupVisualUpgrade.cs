using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PirateSurvival.Editor
{
    public static class PickupVisualUpgrade
    {
        const string Folder="Assets/PirateSurvival/Resources/ItemPickups";
        [MenuItem("Pirate Survival/Upgrade pickup models")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before upgrading pickup models");
            Ensure(Folder);Ensure(Folder+"/Meshes");Ensure(Folder+"/Materials");
            var session=UnityEngine.Object.FindObjectOfType<IslandSession>();if(session==null)throw new InvalidOperationException("Open the PirateSurvival scene first");
            var models=IslandItems.All.Select(i=>new ItemWorldModel(i.id,BuildModel(i.id),PickupVisual.CanFloat(i.id))).ToArray();session.pickupModels=models;EditorUtility.SetDirty(session);
            int count=0;
            foreach(var node in UnityEngine.Object.FindObjectsOfType<IslandInteraction>(true))
            {
                if(node.kind!=InteractionKind.Loot||string.IsNullOrEmpty(node.item))continue;
                var entry=models.FirstOrDefault(m=>m.id==node.item);if(entry==null)continue;
                var oldVisual=node.GetComponent<PickupVisual>();if(oldVisual!=null)UnityEngine.Object.DestroyImmediate(oldVisual);
                foreach(Transform child in node.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
                foreach(var renderer in node.GetComponents<Renderer>())UnityEngine.Object.DestroyImmediate(renderer);foreach(var filter in node.GetComponents<MeshFilter>())UnityEngine.Object.DestroyImmediate(filter);
                PickupVisual.Attach(node,entry,false);EditorUtility.SetDirty(node);count++;
            }
            // Water stations already have a grounded Polygon barrel. Add one where an interaction lacks a model.
            foreach(var node in UnityEngine.Object.FindObjectsOfType<IslandInteraction>(true))if(node.kind==InteractionKind.Water)
            {
                if(node.GetComponentsInChildren<Renderer>(true).Length==0){var barrel=Source("Props/SM_Prop_Barrel_01",node.transform);Normalize(barrel,.8f);Bounds bounds=WorldBounds(barrel);barrel.transform.position-=new Vector3(bounds.center.x-node.transform.position.x,bounds.min.y-node.transform.position.y,bounds.center.z-node.transform.position.z);}
                GroundWaterStation(node);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());Debug.Log("Pickup visuals upgraded: 14 grounded reusable models; "+count+" world pickup nodes replaced. Dynamic drops have solid geometry and separate interaction triggers.");
        }
        public static GameObject BuildModel(string id)
        {
            string path=Folder+"/"+id+".prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
            var root=new GameObject("Pickup_"+id);float size=.3f;
            switch(id)
            {
                case "wood":
                    var first=Source("Props/SM_Prop_WoodPlank_01",root.transform);first.transform.localRotation=Quaternion.Euler(0,12,0);Normalize(first,.65f);
                    var second=Source("Props/SM_Prop_WoodPlank_02",root.transform);second.transform.localRotation=Quaternion.Euler(0,-8,0);Normalize(second,.58f);second.transform.localPosition=new Vector3(.025f,0,.045f);second.transform.position+=Vector3.up*(WorldBounds(first).max.y-WorldBounds(second).min.y+.001f);size=.7f;break;
                case "fiber":LayFlat(Source("Items/SM_Item_Rope_Attachment_01",root.transform));size=.3f;break;
                case "berry":CreateBerries(root.transform);size=.24f;break;
                case "water":Source("Items/SM_Item_Flask_01",root.transform);size=.24f;break;
                case "bandage":var roll=Source("Items/SM_Item_Roll_Attachment_01",root.transform);LayFlat(roll);foreach(var r in roll.GetComponentsInChildren<Renderer>())r.sharedMaterial=MaterialFor("Linen bandage",new Color(.86f,.82f,.67f));size=.23f;break;
                case "ammo":Source("Props/SM_Prop_Crate_Cannonballs_01",root.transform);size=.32f;break;
                case "powder":Source("Props/SM_Prop_Barrel_01",root.transform);size=.3f;break;
                case "coin":LayFlat(Source("Items/SM_Item_Coins_03",root.transform));size=.23f;break;
                case "anchor":LayFlat(Source("Props/SM_Prop_Anchor_01",root.transform));size=.28f;break;
                case "moon":CreateMoon(root.transform);size=.23f;break;
                case "skull":Source("Items/SM_Item_Skull_01",root.transform);size=.23f;break;
                case "library":LayFlat(Source("Items/SM_Item_Map_02",root.transform));size=.3f;break;
                case "north":LayFlat(Source("Items/SM_Item_Compass_01",root.transform));size=.23f;break;
                case "treasure":LayFlat(Source("Items/SM_Item_Map_03",root.transform));size=.4f;break;
                default:UnityEngine.Object.DestroyImmediate(root);throw new InvalidOperationException("Unknown pickup item: "+id);
            }
            Normalize(root,size);
            // Prefab roots stay at scale one; model scaling lives on children and survives runtime attachment.
            Vector3 scale=root.transform.localScale;root.transform.localScale=Vector3.one;foreach(Transform child in root.transform){child.localPosition=Vector3.Scale(child.localPosition,scale);child.localScale=Vector3.Scale(child.localScale,scale);}
            Bounds b=WorldBounds(root);foreach(Transform child in root.transform)child.position-=new Vector3(b.center.x,b.min.y,b.center.z);
            foreach(var collider in root.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);foreach(var body in root.GetComponentsInChildren<Rigidbody>())UnityEngine.Object.DestroyImmediate(body);
            var result=PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);return result;
        }
        static GameObject Source(string path,Transform parent)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonPirates/Prefabs/"+path+".prefab");if(prefab==null)throw new FileNotFoundException("Polygon pickup model missing: "+path);
            var source=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);source.transform.localPosition=Vector3.zero;source.transform.localRotation=Quaternion.identity;source.transform.localScale=Vector3.one;return source;
        }
        static void Normalize(GameObject root,float largestSize)
        {
            Bounds b=WorldBounds(root);float largest=Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z));if(largest<.0001f)throw new InvalidOperationException("Pickup has no visible mesh: "+root.name);root.transform.localScale*=largestSize/largest;
        }
        static void LayFlat(GameObject source){Bounds b=WorldBounds(source);if(b.size.z<b.size.y&&b.size.z<=b.size.x)source.transform.Rotate(90,0,0,Space.World);else if(b.size.x<b.size.y&&b.size.x<=b.size.z)source.transform.Rotate(0,0,90,Space.World);}
        static Bounds WorldBounds(GameObject root)
        {
            var renderers=root.GetComponentsInChildren<Renderer>();if(renderers.Length==0)return new Bounds();Bounds bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);return bounds;
        }
        static void GroundWaterStation(IslandInteraction node)
        {
            var floors=Physics.RaycastAll(node.transform.position+Vector3.up*3,Vector3.down,30,~((1<<28)|(1<<29)),QueryTriggerInteraction.Ignore).Where(h=>h.normal.y>.4f&&!h.collider.transform.IsChildOf(node.transform)&&h.collider.GetComponentInParent<SurvivorMotor>()==null&&h.collider.GetComponentInParent<PickupVisual>()==null).OrderBy(h=>h.distance).ToArray();if(floors.Length==0)return;
            Bounds bounds=WorldBounds(node.gameObject);float shift=floors[0].point.y+.004f-bounds.min.y;foreach(Transform child in node.transform)child.position+=Vector3.up*shift;
        }
        static Material MaterialFor(string name,Color color)
        {
            string path=Folder+"/Materials/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material==null){material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,path);}material.color=color;material.SetFloat("_Glossiness",.16f);return material;
        }
        static void CreateBerries(Transform parent)
        {
            string path=Folder+"/Meshes/Berry.mesh.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh==null){mesh=BerryMesh();AssetDatabase.CreateAsset(mesh,path);}
            var material=MaterialFor("Forest berry",new Color(.51f,.09f,.16f));
            Vector3[] at={new Vector3(-.038f,0,-.025f),new Vector3(.023f,.01f,-.032f),new Vector3(.045f,0,.025f),new Vector3(-.013f,.014f,.038f),new Vector3(-.006f,.061f,.005f)};
            for(int i=0;i<at.Length;i++){var berry=new GameObject("Quả rừng "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));berry.transform.SetParent(parent,false);berry.transform.localPosition=at[i];berry.transform.localScale=new Vector3(.05f,.052f,.046f);berry.GetComponent<MeshFilter>().sharedMesh=mesh;berry.GetComponent<Renderer>().sharedMaterial=material;}
            var leaves=Source("Environments/SM_Env_GroundLeaves_01",parent);Normalize(leaves,.16f);leaves.transform.localPosition=new Vector3(0,-.04f,0);
        }
        static Mesh BerryMesh()
        {
            const int sides=8,rings=4;var points=new List<Vector3>();points.Add(Vector3.up);
            for(int r=1;r<rings;r++){float lat=r*Mathf.PI/rings;for(int j=0;j<sides;j++){float angle=j*Mathf.PI*2/sides;float irregular=1+.045f*Mathf.Sin(j*3.1f+r);points.Add(new Vector3(Mathf.Sin(lat)*Mathf.Cos(angle)*irregular,Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(angle)*irregular));}}
            int bottom=points.Count;points.Add(Vector3.down);var tris=new List<int>();for(int j=0;j<sides;j++){tris.Add(0);tris.Add(1+(j+1)%sides);tris.Add(1+j);}
            for(int r=0;r<rings-2;r++)for(int j=0;j<sides;j++){int a=1+r*sides+j,b=1+r*sides+(j+1)%sides,c=a+sides,d=b+sides;tris.AddRange(new[]{a,b,c,b,d,c});}
            for(int j=0;j<sides;j++){tris.Add(bottom);tris.Add(1+(rings-2)*sides+j);tris.Add(1+(rings-2)*sides+(j+1)%sides);}
            return FlatMesh("Authored low-poly forest fruit",points,tris);
        }
        static void CreateMoon(Transform parent)
        {
            string path=Folder+"/Meshes/MoonSeal.mesh.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh==null){mesh=MoonMesh();AssetDatabase.CreateAsset(mesh,path);}
            var moon=new GameObject("Ấn mặt trăng",typeof(MeshFilter),typeof(MeshRenderer));moon.transform.SetParent(parent,false);moon.transform.localRotation=Quaternion.Euler(90,0,0);moon.GetComponent<MeshFilter>().sharedMesh=mesh;moon.GetComponent<Renderer>().sharedMaterial=MaterialFor("Ancient brass",new Color(.64f,.46f,.19f));
        }
        static Mesh MoonMesh()
        {
            const int count=18;var points=new List<Vector3>();for(int i=0;i<=count;i++){float a=Mathf.Lerp(60,300,i/(float)count)*Mathf.Deg2Rad;float y=Mathf.Sin(a);points.Add(new Vector3(Mathf.Cos(a)*.1f,y*.1f,-.009f));points.Add(new Vector3(.034f+Mathf.Cos(a)*.064f,y*.089f,-.009f));points.Add(new Vector3(Mathf.Cos(a)*.1f,y*.1f,.009f));points.Add(new Vector3(.034f+Mathf.Cos(a)*.064f,y*.089f,.009f));}
            var tris=new List<int>();for(int i=0;i<count;i++){int a=i*4,b=a+4;tris.AddRange(new[]{a,b,a+1,b,b+1,a+1,a+2,a+3,b+2,b+2,a+3,b+3,a,a+2,b,b,b+2,a+2,a+1,b+1,a+3,b+1,b+3,a+3});}tris.AddRange(new[]{0,1,2,1,3,2,count*4,count*4+2,count*4+1,count*4+1,count*4+2,count*4+3});return FlatMesh("Authored crescent seal",points,tris);
        }
        static Mesh FlatMesh(string name,List<Vector3> points,List<int> indices)
        {
            var vertices=new Vector3[indices.Count];var triangles=new int[indices.Count];for(int i=0;i<indices.Count;i++){vertices[i]=points[indices[i]];triangles[i]=i;}var mesh=new Mesh{name=name,vertices=vertices,triangles=triangles};mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static void Ensure(string path){if(AssetDatabase.IsValidFolder(path))return;string parent=Path.GetDirectoryName(path).Replace('\\','/');Ensure(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
    }
}
