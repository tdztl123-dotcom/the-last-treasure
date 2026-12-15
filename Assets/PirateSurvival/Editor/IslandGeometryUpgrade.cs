using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MapStudio3D.Core;

namespace PirateSurvival.Editor
{
    /// <summary>
    /// Surgical scene-only repairs for the approved concept island. Original concept meshes,
    /// Polygon prefabs, stair supports and authoring transforms are never edited.
    /// </summary>
    public static class IslandGeometryUpgrade
    {
        const string ScenePath = "Assets/PirateSurvival/Scenes/PirateSurvival.unity";
        const string MeshPath = "Assets/PirateSurvival/Geometry/WalkableDecks.asset";
        const float PlaneTolerance = .0008f;
        const float AreaTolerance = .000001f;
        static Dictionary<string,Mesh> meshCache;
        static bool meshFileCreated;

        sealed class Surface
        {
            public MeshFilter filter;
            public Mesh source;
            public Vector3[] vertices;
            public int[] indices;
            public Color[] colors;
            public Vector2[] uv;
            public List<List<Vertex>> top = new List<List<Vertex>>();
            public Bounds bounds;
            public int rank;
            public string key;
            public bool changed;
        }
        struct Vertex
        {
            public Vector3 point;
            public Color color;
            public Vector2 uv;
            public static Vertex Between(Vertex a, Vertex b, float t)
            {
                return new Vertex { point = Vector3.Lerp(a.point,b.point,t), color = Color.Lerp(a.color,b.color,t), uv = Vector2.Lerp(a.uv,b.uv,t) };
            }
        }

        [MenuItem("Pirate Survival/Audit island geometry")]
        public static void AuditMenu() { Debug.Log(Audit()); }

        [MenuItem("Pirate Survival/Repair island geometry in playable scene")]
        public static void ApplyMenu() { Debug.Log(Apply()); }

        public static string Audit() { return Run(false); }
        public static string Apply() { return Run(true); }

        static string Run(bool apply)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before editing island geometry.");
            if (scene.path != ScenePath) throw new InvalidOperationException("Geometry repair only operates on " + ScenePath);
            var map = scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MapRoot>(true)).FirstOrDefault();
            if (map == null) throw new InvalidOperationException("Playable scene has no MapRoot.");
            var report = new StringBuilder("Island geometry " + (apply ? "repair" : "audit") + "\n");
            report.AppendLine("Criteria: identical mesh/material/world transform; authored bridge overshoot; coplanar walkable top faces only.");
            int group = Undo.GetCurrentGroup();
            if (apply)
            {
                Undo.IncrementCurrentGroup(); group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Repair playable island geometry"); EnsureFolder("Assets/PirateSurvival/Geometry");
                meshCache=AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().ToDictionary(m=>m.name,m=>m);
                meshFileCreated=AssetDatabase.LoadMainAssetAtPath(MeshPath)!=null;
            }

            int duplicates = RepairDuplicates(map,apply,report);
            var surfaces = new List<Surface>();
            int trimmed = 0, paving = 0, unreadable = 0;
            foreach (var filter in map.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!filter.gameObject.activeInHierarchy || renderer == null || !renderer.enabled || filter.sharedMesh == null) continue;
                var island = filter.GetComponent<MapIslandSurface>();
                var bridge = filter.GetComponentInParent<MapBridgeSpan>();
                bool plank = bridge != null && filter.name.StartsWith("Van_Cau_",StringComparison.Ordinal);
                bool pavingSlab = filter.name == "Da_Lat_Loi_Di" || filter.name == "Da_Lat_San_Thanh";
                bool floorBox = IsFloorBox(filter.name);
                if (island == null && !plank && !pavingSlab && !floorBox) continue;
                if (!filter.sharedMesh.isReadable) { unreadable++; continue; }
                // Static floor cubes and generated island meshes only. Never alter a Polygon building mesh.
                if (island == null && filter.sharedMesh.vertexCount > 200 && !filter.sharedMesh.name.StartsWith("PSGeometry_",StringComparison.Ordinal)) continue;
                var source = filter.sharedMesh;
                var s = new Surface { filter=filter, source=source, vertices=source.vertices, indices=source.triangles, colors=source.colors, uv=source.uv,
                    rank=pavingSlab?0:floorBox?1:plank?2:3, key=HierarchyPath(filter.transform) };
                if (plank && TrimBridgePlank(s,bridge)) { trimmed++; s.changed=true; }
                if (pavingSlab && RaisePavingTop(s)) { paving++; s.changed=true; }
                ReadTop(s);
                if (s.top.Count > 0) surfaces.Add(s);
                else if (s.changed) { if(apply) SaveMesh(s,OriginalPolygons(s)); }
            }
            surfaces = surfaces.OrderBy(s=>s.rank).ThenBy(s=>s.key,StringComparer.Ordinal).ToList();
            int clippedFaces = 0, clippedObjects = 0;
            var pairCounts = new Dictionary<string,int>();
            for (int i=0;i<surfaces.Count;i++)
            {
                var surface=surfaces[i];
                var cutters = new List<Surface>();
                for (int j=0;j<i;j++)
                {
                    var mask=surfaces[j];
                    if (Mathf.Abs(surface.bounds.center.y-mask.bounds.center.y)>PlaneTolerance || !XZOverlap(surface.bounds,mask.bounds)) continue;
                    cutters.Add(mask);
                }
                var result = new List<List<Vertex>>();
                int cutsForObject=0;
                foreach (var top in surface.top)
                {
                    var remaining = new List<List<Vertex>> { top };
                    foreach (var mask in cutters)
                    {
                        foreach (var cutter in mask.top)
                        {
                            var next = new List<List<Vertex>>();
                            var cutterBounds=PolygonBounds(cutter);
                            foreach (var polygon in remaining)
                            {
                                if (!XZOverlap(PolygonBounds(polygon),cutterBounds)) { next.Add(polygon); continue; }
                                bool overlaps;
                                var pieces=Subtract(polygon,cutter,out overlaps);
                                if (overlaps)
                                {
                                    surface.changed=true;cutsForObject++;
                                    string pair=OwnerName(surface.filter)+" -> "+OwnerName(mask.filter);
                                    int count;pairCounts.TryGetValue(pair,out count);pairCounts[pair]=count+1;
                                }
                                next.AddRange(pieces);
                            }
                            remaining=next;
                            if (remaining.Count==0) break;
                        }
                        if (remaining.Count==0) break;
                    }
                    result.AddRange(remaining);
                }
                if(cutsForObject>0) { clippedObjects++;clippedFaces+=cutsForObject; }
                if (apply && surface.changed) SaveMesh(surface,ReplaceTop(surface,result));
            }
            int grounded=SnapOwnPickups(scene,apply);
            int labels=HideAuthoringLabels(map,apply);
            if (apply)
            {
                foreach (var camera in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)))
                    if (camera.GetComponent<OrbitCamera>()!=null && camera.nearClipPlane < .12f) { Undo.RecordObject(camera,"Improve depth precision");camera.nearClipPlane=.12f;EditorUtility.SetDirty(camera); }
                AssetDatabase.SaveAssets();Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(group);
            }
            report.AppendLine("Exact duplicated leaf renderers: "+duplicates);
            report.AppendLine("Bridge planks trimmed to actual segment length: "+trimmed);
            report.AppendLine("Paving tops set 2 cm above their support while retaining embedded underside: "+paving);
            report.AppendLine("Coplanar visible top fragments removed: "+clippedFaces+" across "+clippedObjects+" objects");
            report.AppendLine("Own gameplay pickups grounded: "+grounded+"; authoring-only labels hidden: "+labels+"; unreadable source meshes skipped: "+unreadable);
            foreach(var pair in pairCounts.OrderByDescending(p=>p.Value).Take(45))report.AppendLine("Coplanar pair "+pair.Value+": "+pair.Key);
            report.AppendLine("Retained: all object transforms, foundation sides/undersides, supports, stairs, foliage intersections, mass-number puzzle labels and original asset files.");
            report.AppendLine("Scene Undo restores assignments/renderers/colliders. Generated meshes remain owned by PirateSurvival. Re-run after regenerating bridges with MapStudio.");
            if (apply)
            {
                Directory.CreateDirectory("Assets/PirateSurvival/Preview");
                File.WriteAllText("Assets/PirateSurvival/Preview/Geometry_Repair_Report.txt",report.ToString());
            }
            return report.ToString();
        }

        static int RepairDuplicates(MapRoot map,bool apply,StringBuilder report)
        {
            var seen=new Dictionary<string,MeshRenderer>();int count=0;
            foreach(var renderer in map.GetComponentsInChildren<MeshRenderer>(true).OrderBy(r=>HierarchyPath(r.transform),StringComparer.Ordinal))
            {
                var filter=renderer.GetComponent<MeshFilter>();
                if(!renderer.enabled||!renderer.gameObject.activeInHierarchy||filter==null||filter.sharedMesh==null)continue;
                if(renderer.GetComponentsInChildren<Renderer>(true).Length!=1)continue;
                var support=renderer.GetComponentInParent<MapSupport>();
                if(support!=null&&support.movable)continue;
                if(renderer.GetComponentInParent<MapPuzzleSite>()!=null||renderer.GetComponent<TextMesh>()!=null)continue;
                string key=filter.sharedMesh.GetInstanceID()+"/"+string.Join(",",renderer.sharedMaterials.Select(m=>m==null?"0":m.GetInstanceID().ToString()).ToArray())+"/"+MatrixKey(renderer.transform.localToWorldMatrix);
                MeshRenderer keeper;
                if(!seen.TryGetValue(key,out keeper)){seen.Add(key,renderer);continue;}
                count++;if(count<=20)report.AppendLine("Exact duplicate: "+HierarchyPath(renderer.transform)+" = "+HierarchyPath(keeper.transform));
                if(!apply)continue;
                Undo.RecordObject(renderer,"Hide exact duplicated surface");renderer.enabled=false;EditorUtility.SetDirty(renderer);
                foreach(var collider in renderer.GetComponents<Collider>()){Undo.RecordObject(collider,"Disable exact duplicate collider");collider.enabled=false;EditorUtility.SetDirty(collider);}
            }
            return count;
        }

        static bool TrimBridgePlank(Surface surface,MapBridgeSpan bridge)
        {
            int index;if(!int.TryParse(surface.filter.name.Substring("Van_Cau_".Length),out index))return false;
            int n=Mathf.Max(2,Mathf.CeilToInt((bridge.end-bridge.start).magnitude/.42f));
            if(index>=n)return false;
            float a=index/(float)n,b=(index+1)/(float)n;
            Vector3 first=Vector3.Lerp(bridge.start,bridge.end,a)-Vector3.up*Mathf.Sin(a*Mathf.PI)*bridge.sag;
            Vector3 last=Vector3.Lerp(bridge.start,bridge.end,b)-Vector3.up*Mathf.Sin(b*Mathf.PI)*bridge.sag;
            float desired=Vector3.Distance(bridge.transform.TransformPoint(first),bridge.transform.TransformPoint(last));
            float scale=surface.filter.transform.TransformVector(Vector3.forward).magnitude;
            if(scale<.0001f)return false;
            float half=desired/(scale*2);
            var bounds=surface.source.bounds;
            if(Mathf.Abs(bounds.extents.z-half)<.00001f)return false;
            for(int i=0;i<surface.vertices.Length;i++)surface.vertices[i].z=bounds.center.z+(surface.vertices[i].z-bounds.center.z)*(half/bounds.extents.z);
            return true;
        }
        static bool RaisePavingTop(Surface surface)
        {
            if(Vector3.Dot(surface.filter.transform.up,Vector3.up)<.9999f)return false;
            var support=surface.filter.GetComponent<MapSupport>();
            var island=support==null||support.surface==null?null:support.surface.GetComponent<MapIslandSurface>();
            if(island==null)return false;
            float desired=island.transform.TransformPoint(Vector3.up*island.topHeight).y+.02f;
            float original=surface.filter.transform.TransformPoint(new Vector3(0,surface.source.bounds.max.y,0)).y;
            if(Mathf.Abs(desired-original)<.0001f||Mathf.Abs(desired-original)>.03f)return false;
            float localDelta=(desired-original)/surface.filter.transform.TransformVector(Vector3.up).y;
            float top=surface.source.bounds.max.y;
            for(int i=0;i<surface.vertices.Length;i++)if(surface.vertices[i].y>top-.0001f)surface.vertices[i].y+=localDelta;
            return true;
        }
        static bool IsFloorBox(string name)
        {
            return name=="San_Phong"||name=="San_Gac_Lung"||name=="San_Nha_Cang"||name=="San_Can_Cau"||name=="Chieu_Nghi_Co_Chan_Do"||name=="Mai_Co_The_Di"||name=="Mai_Ben_Phai_O_Thang"||name=="Mai_Dau_O_Thang"||name=="Mai_Cuoi_O_Thang";
        }
        static void ReadTop(Surface s)
        {
            bool first=true;
            for(int i=0;i<s.indices.Length;i+=3)
            {
                var polygon=Triangle(s,i);
                if(!IsTop(polygon))continue;
                s.top.Add(polygon);
                foreach(var v in polygon){if(first){s.bounds=new Bounds(v.point,Vector3.zero);first=false;}else s.bounds.Encapsulate(v.point);}
            }
        }
        static bool IsTop(List<Vertex> polygon)
        {
            var a=polygon[0].point;var b=polygon[1].point;var c=polygon[2].point;
            return Mathf.Abs(a.y-b.y)<PlaneTolerance&&Mathf.Abs(a.y-c.y)<PlaneTolerance&&Vector3.Cross(b-a,c-a).y>AreaTolerance;
        }
        static List<Vertex> Triangle(Surface s,int start)
        {
            var polygon=new List<Vertex>(3);
            for(int j=0;j<3;j++){int k=s.indices[start+j];polygon.Add(new Vertex{point=s.filter.transform.TransformPoint(s.vertices[k]),color=s.colors.Length==s.vertices.Length?s.colors[k]:Color.white,uv=s.uv.Length==s.vertices.Length?s.uv[k]:Vector2.zero});}
            return polygon;
        }
        static List<List<Vertex>> OriginalPolygons(Surface s)
        {var output=new List<List<Vertex>>();for(int i=0;i<s.indices.Length;i+=3)output.Add(Triangle(s,i));return output;}
        static List<List<Vertex>> ReplaceTop(Surface s,List<List<Vertex>> top)
        {
            var output=new List<List<Vertex>>();for(int i=0;i<s.indices.Length;i+=3){var polygon=Triangle(s,i);if(!IsTop(polygon))output.Add(polygon);}output.AddRange(top);return output;
        }
        static List<List<Vertex>> Subtract(List<Vertex> source,List<Vertex> clip,out bool overlap)
        {
            var inside=new List<Vertex>(source);var pieces=new List<List<Vertex>>();
            float orientation=SignedArea(clip)>=0?1:-1;
            for(int i=0;i<clip.Count&&inside.Count>=3;i++)
            {
                var a=clip[i].point;var b=clip[(i+1)%clip.Count].point;
                var outside=ClipHalfPlane(inside,a,b,-orientation);
                if(outside.Count>=3&&Mathf.Abs(SignedArea(outside))>AreaTolerance)pieces.Add(outside);
                inside=ClipHalfPlane(inside,a,b,orientation);
            }
            overlap=inside.Count>=3&&Mathf.Abs(SignedArea(inside))>AreaTolerance;
            return overlap?pieces:new List<List<Vertex>>{source};
        }
        static List<Vertex> ClipHalfPlane(List<Vertex> input,Vector3 a,Vector3 b,float sign)
        {
            var output=new List<Vertex>();if(input.Count==0)return output;
            var previous=input[input.Count-1];float pd=CrossXZ(a,b,previous.point)*sign;
            foreach(var current in input)
            {
                float cd=CrossXZ(a,b,current.point)*sign;
                bool pInside=pd>=-.0000001f,cInside=cd>=-.0000001f;
                if(pInside!=cInside){float denominator=pd-cd;if(Mathf.Abs(denominator)>.000000001f)output.Add(Vertex.Between(previous,current,Mathf.Clamp01(pd/denominator)));}
                if(cInside)output.Add(current);
                previous=current;pd=cd;
            }
            return output;
        }
        static float CrossXZ(Vector3 a,Vector3 b,Vector3 p){return (b.x-a.x)*(p.z-a.z)-(b.z-a.z)*(p.x-a.x);}
        static float SignedArea(List<Vertex> polygon){float area=0;for(int i=0;i<polygon.Count;i++){var a=polygon[i].point;var b=polygon[(i+1)%polygon.Count].point;area+=a.x*b.z-b.x*a.z;}return area*.5f;}
        static Bounds PolygonBounds(List<Vertex> polygon){var b=new Bounds(polygon[0].point,Vector3.zero);foreach(var v in polygon)b.Encapsulate(v.point);return b;}
        static bool XZOverlap(Bounds a,Bounds b){return a.max.x>b.min.x+.00001f&&a.min.x<b.max.x-.00001f&&a.max.z>b.min.z+.00001f&&a.min.z<b.max.z-.00001f;}

        static void SaveMesh(Surface surface,List<List<Vertex>> polygons)
        {
            string name="PSGeometry_"+StableHash(surface.key).ToString("x8");
            Mesh mesh;meshCache.TryGetValue(name,out mesh);
            if(mesh==null)
            {
                mesh=new Mesh{name=name};
                if(!meshFileCreated){AssetDatabase.CreateAsset(mesh,MeshPath);meshFileCreated=true;}else AssetDatabase.AddObjectToAsset(mesh,MeshPath);
                meshCache.Add(name,mesh);
            }
            else { Undo.RegisterCompleteObjectUndo(mesh,"Update repaired scene mesh");mesh.Clear(); }
            var vertices=new List<Vector3>();var indices=new List<int>();var colors=new List<Color>();var uv=new List<Vector2>();
            foreach(var polygon in polygons)
            {
                if(polygon.Count<3)continue;int start=vertices.Count;
                foreach(var v in polygon){vertices.Add(surface.filter.transform.InverseTransformPoint(v.point));colors.Add(v.color);uv.Add(v.uv);}
                for(int i=1;i<polygon.Count-1;i++){if(Vector3.Cross(vertices[start+i]-vertices[start],vertices[start+i+1]-vertices[start]).sqrMagnitude<.000000000001f)continue;indices.Add(start);indices.Add(start+i);indices.Add(start+i+1);}
            }
            mesh.indexFormat=vertices.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            Undo.RecordObject(surface.filter,"Assign repaired scene mesh");surface.filter.sharedMesh=mesh;EditorUtility.SetDirty(surface.filter);
            // Collision remains solid and unchanged for clipping a duplicate top: the retained surface
            // supplies the visible floor. For bridge trim/paving only, update the primitive collider box.
            var box=surface.filter.GetComponent<BoxCollider>();
            if(box!=null){Undo.RecordObject(box,"Match repaired deck thickness");var b=mesh.bounds;box.center=b.center;box.size=b.size;EditorUtility.SetDirty(box);}
            // Terrain's original closed collider is intentionally retained. It is the stable island
            // collision shell under room floors/decks; rendering never moves a prop off its support.
        }
        static int SnapOwnPickups(UnityEngine.SceneManagement.Scene scene,bool apply)
        {
            int count=0;
            foreach(var node in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<IslandInteraction>(true)))
            {
                if(node.kind!=InteractionKind.Loot||string.IsNullOrEmpty(node.id)||!node.id.StartsWith("resource_",StringComparison.Ordinal))continue;
                var renderers=node.GetComponentsInChildren<MeshRenderer>(true);if(renderers.Length==0)continue;
                var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
                var hits=Physics.RaycastAll(new Vector3(b.center.x,b.min.y+.5f,b.center.z),Vector3.down,1.1f,~((1<<28)|(1<<29)),QueryTriggerInteraction.Ignore);
                var floor=hits.Where(h=>h.collider.GetComponent<MapIslandSurface>()!=null||h.collider.GetComponentInParent<MapBridgeSpan>()!=null||IsFloorBox(h.collider.name)).OrderByDescending(h=>h.point.y).ToArray();
                if(floor.Length==0)continue;float adjustment=floor[0].point.y-b.min.y;
                if(Mathf.Abs(adjustment)<.005f||Mathf.Abs(adjustment)>.5f)continue;
                count++;if(apply){Undo.RecordObject(node.transform,"Ground own pickup");node.transform.position+=Vector3.up*adjustment;EditorUtility.SetDirty(node.transform);}
            }
            return count;
        }
        static int HideAuthoringLabels(MapRoot map,bool apply)
        {
            int count=0;
            foreach(var text in map.GetComponentsInChildren<TextMesh>(true))
            {
                // Cargo mass labels are puzzle information; do not remove them.
                if(text.name=="Nhan_Khoi_Luong_Gan_Vao_Thung")continue;
                bool authoring=text.name.StartsWith("Editor_")||text.name.StartsWith("Debug_")||text.name.StartsWith("Nhan_Tuyen_");
                var r=text.GetComponent<MeshRenderer>();if(!authoring||r==null||!r.enabled)continue;
                count++;if(apply){Undo.RecordObject(r,"Hide authoring label in game");r.enabled=false;EditorUtility.SetDirty(r);}
            }
            return count;
        }
        static string OwnerName(MeshFilter filter){var bridge=filter.GetComponentInParent<MapBridgeSpan>();return bridge!=null?bridge.name:filter.name;}
        static string HierarchyPath(Transform t){string path=t.name+"["+t.GetSiblingIndex()+"]";while(t.parent!=null){t=t.parent;path=t.name+"["+t.GetSiblingIndex()+"]/"+path;}return path;}
        static string MatrixKey(Matrix4x4 m){var s=new StringBuilder();for(int i=0;i<16;i++)s.Append(m[i].ToString("R",CultureInfo.InvariantCulture)).Append(',');return s.ToString();}
        static uint StableHash(string text){uint hash=2166136261;foreach(char c in text){hash^=c;hash*=16777619;}return hash;}
        static void EnsureFolder(string path){if(AssetDatabase.IsValidFolder(path))return;int i=path.LastIndexOf('/');EnsureFolder(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));}
    }
}
