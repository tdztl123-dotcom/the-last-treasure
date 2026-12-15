using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PirateSurvival.EditorTools
{
    /// <summary>
    /// Đặt toàn bộ vật của luồng câu đố vào scene bằng prefab model có sẵn trong asset (PolygonPirates),
    /// rồi nối chúng vào các script chức năng. Sau khi dựng, mọi vật là object thật trong scene:
    /// kéo, xoay, đổi tỉ lệ tùy ý rồi lưu scene — lúc chơi game dùng đúng vị trí đó, không dựng hay dời lại.
    /// </summary>
    public static class RedesignSceneBaker
    {
        [MenuItem("Pirate Survival/Dựng sẵn vật câu đố vào scene")]
        public static void Bake()
        {
            if (Application.isPlaying) { EditorUtility.DisplayDialog("Pirate Survival", "Hãy thoát chế độ Play trước.", "OK"); return; }
            if (GameObject.Find(IslandRedesign.RootName) != null && !EditorUtility.DisplayDialog("Pirate Survival",
                "Scene đã có nhóm PS_Vat_Cau_Do. Dựng lại sẽ xóa nhóm cũ (kể cả chỉnh tay trong nhóm) và đặt lại các câu đố về vị trí mặc định. Tiếp tục?", "Dựng lại", "Hủy")) return;
            BakeSilently();
            EditorUtility.DisplayDialog("Pirate Survival", "Đã đặt xong. Chỉnh vị trí tùy ý rồi lưu scene (Ctrl+S).", "OK");
        }

        public static void BakeSilently()
        {
            Undo.IncrementCurrentGroup();
            Apply();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        // ---------------- tiện ích prefab ----------------
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        static GameObject Prefab(string name)
        {
            GameObject go; if (prefabs.TryGetValue(name, out go) && go != null) return go;
            foreach (var g in AssetDatabase.FindAssets(name + " t:Prefab"))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == name) { go = AssetDatabase.LoadAssetAtPath<GameObject>(p); break; }
            }
            if (go == null) throw new System.Exception("Không tìm thấy prefab " + name);
            prefabs[name] = go; return go;
        }
        static Transform Place(string prefab, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, string rename = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(prefab), parent);
            var t = go.transform; t.position = pos; t.rotation = rot; t.localScale = scale; if (rename != null) go.name = rename;
            Undo.RegisterCreatedObjectUndo(go, "Dat vat cau do"); return t;
        }
        static Transform Place(string prefab, Transform parent, Vector3 pos, Quaternion rot, float scale = 1, string rename = null) { return Place(prefab, parent, pos, rot, Vector3.one * scale, rename); }
        public const string ModelFbx = "Assets/PirateSurvival/Models/PS_Vat_Cau_Do.fbx";
        /// <summary>Đặt một model trong file PS_Vat_Cau_Do.fbx (mesh + vật liệu của FBX).</summary>
        static Transform Model(string name, Transform parent, Vector3 pos, Quaternion rot, bool collider = false, string rename = null)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFbx); if (fbx == null) throw new System.Exception("Thiếu " + ModelFbx);
            var src = fbx.transform.Find(name); if (src == null) throw new System.Exception("FBX không có model " + name);
            var go = new GameObject(rename ?? name); go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.rotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = src.GetComponent<MeshRenderer>().sharedMaterials;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh;
            Undo.RegisterCreatedObjectUndo(go, "Dat vat cau do"); return go.transform;
        }
        static Transform Empty(string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = pos; t.rotation = rot; return t;
        }
        /// <summary>Khung bao các mesh theo trục của t, đơn vị mét ngoài thế giới.</summary>
        static Bounds LocalBounds(Transform t)
        {
            var b = new Bounds(); bool f = false; var inv = t.worldToLocalMatrix; var s = t.lossyScale;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.GetComponent<TextMesh>() != null || mf.name.StartsWith("Khac_Hinh_")) continue; var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3(i % 2 == 0 ? -1 : 1, (i / 2) % 2 == 0 ? -1 : 1, i / 4 == 0 ? -1 : 1));
                    var p = Vector3.Scale(inv.MultiplyPoint3x4(mf.transform.TransformPoint(c)), s);
                    if (!f) { b = new Bounds(p, Vector3.zero); f = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }
        /// <summary>Đổi tỉ lệ để model có đúng kích thước size (theo trục của nó), rồi đặt tâm khung bao về worldCenter.</summary>
        static void Fit(Transform t, Vector3 size, Vector3 worldCenter)
        {
            t.localScale = Vector3.one; var b = LocalBounds(t);
            t.localScale = new Vector3(size.x / Mathf.Max(b.size.x, .001f), size.y / Mathf.Max(b.size.y, .001f), size.z / Mathf.Max(b.size.z, .001f));
            b = LocalBounds(t); t.position += worldCenter - (t.position + t.rotation * b.center);
        }
        static Bounds WorldBounds(Transform t)
        {
            var b = new Bounds(t.position, Vector3.zero); bool f = false;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if (r.GetComponent<TextMesh>() != null || r.name.StartsWith("Khac_Hinh_")) continue; if (!f) { b = r.bounds; f = true; } else b.Encapsulate(r.bounds); }
            return b;
        }
        static void ClearChildren(Transform t, params string[] prefixes)
        {
            if (t == null) return; var kill = new List<GameObject>();
            foreach (Transform c in t) foreach (var pre in prefixes) if (c.name.StartsWith(pre)) { kill.Add(c.gameObject); break; }
            foreach (var g in kill) Undo.DestroyObjectImmediate(g);
        }
        static void Dirty(Object o) { if (o != null) EditorUtility.SetDirty(o); }

        // ---------------- dựng ----------------
        public static void Apply()
        {
            foreach (var n in new[] { IslandRedesign.RootName, RouteSupplies.MarkerGroup }) { var old = GameObject.Find(n); if (old != null) Undo.DestroyObjectImmediate(old); }
            var root = new GameObject(IslandRedesign.RootName).transform; root.gameObject.AddComponent<IslandSceneMarker>();
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Dat vat cau do");
            foreach (var p in Object.FindObjectsByType<IslandPuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (p.id == null || p.site == null) continue;
                Undo.RecordObject(p, "Dat vat cau do"); p.site.prerequisiteIds = new string[0];
                if (p.id.StartsWith("P01")) { p.reward = "key_bronze"; Warehouse(p, root); }
                else if (p.id.StartsWith("P02")) { p.reward = "anchor_silver"; }
                else if (p.id.StartsWith("P03")) { p.reward = "stone_compass"; Adopt(p, "Pillar"); Stones(p, root); }
                else if (p.id.StartsWith("P04")) { p.reward = "black_flag"; Cannons(p); }
                else if (p.id.StartsWith("P05")) foreach (var m in p.mechanisms) if (m != null) foreach (var r in m.GetComponentsInChildren<Renderer>()) r.enabled = false;
                Dirty(p); Dirty(p.site);
            }
            foreach (var x in Object.FindObjectsByType<IslandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (x.kind == InteractionKind.Clue && x.id != null && x.id.StartsWith("Clue_P05")) x.gameObject.SetActive(false);
            IslandWow.MoveFinalToFort();
            FortDoor(root);
            Supplies();
        }

        /// <summary>Gắn mô hình thật (trụ đá, khẩu pháo) gần nhất vào trục xoay để chúng chuyển động theo.</summary>
        static void Adopt(IslandPuzzle p, string key)
        {
            if (p.mechanisms == null) return;
            foreach (var m in p.mechanisms)
            {
                if (m == null) continue; bool has = false;
                foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.Contains(key)) has = true;
                if (has) continue;
                Renderer best = null; float bd = 2.2f;
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!r.name.Contains(key) || r.transform.IsChildOf(m)) continue; var c = r.bounds.center; float d = new Vector2(c.x - m.position.x, c.z - m.position.z).magnitude;
                    if (d < bd && Mathf.Abs(c.y - m.position.y) < 4) { bd = d; best = r; }
                }
                if (best != null) { Undo.SetTransformParent(best.transform, m, "Dat vat cau do"); foreach (var rr in best.GetComponentsInChildren<Renderer>()) rr.enabled = true; }
            }
        }

        // ---------------- Câu 1: nhà kho gỗ cũ + cân hai cần cẩu ----------------
        static readonly Vector3 ScaleCenter = new Vector3(-27.4f, 0, -50.4f);
        static readonly string[] Crates = { "SM_Prop_Crate_01", "SM_Prop_Crate_02", "SM_Prop_Crate_03", "SM_Prop_Crate_04", "SM_Prop_Crate_05" };

        static Mesh CraneMesh()
        {
            var src = Prefab("SM_Prop_Crane_01").GetComponentInChildren<MeshFilter>().sharedMesh;
            // Bỏ phần lưới, pallet và hàng treo sẵn dưới móc: pallet làm đĩa cân là model riêng để chuyển động.
            var v = src.vertices; var tri = src.triangles; var keep = new List<int>();
            System.Func<Vector3, bool> load = q => q.x > -.45f && q.y < 4.4f && q.y > 2.5f;
            for (int i = 0; i < tri.Length; i += 3) { if (load(v[tri[i]]) && load(v[tri[i + 1]]) && load(v[tri[i + 2]])) continue; keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); }
            var m = Object.Instantiate(src); m.name = "SM_Prop_Crane_Can_Hang"; m.triangles = keep.ToArray(); m.RecalculateBounds();
            return IslandBuild.Persist(m, "Meshes", m.name);
        }

        static void Warehouse(IslandPuzzle p, Transform root)
        {
            var area = Empty("Kho_Hang_Cang", root, Vector3.zero, Quaternion.identity);
            float g = IslandBuild.Ground(ScaleCenter, 1.5f); var C = new Vector3(ScaleCenter.x, g, ScaleCenter.z);
            IslandBuild.HideVegetation(C, 4.2f); IslandBuild.HideVegetation(new Vector3(-30.3f, 0, -48.8f), 1.8f);

            var rig = new GameObject("Can_Hai_Can_Cau").AddComponent<BalanceRig>(); rig.transform.SetParent(area, false); rig.transform.position = C; rig.puzzle = p;
            // Hai cần cẩu giống nhau quay lưng vào nhau: mỗi tay cần là một bên đòn cân.
            var mesh = CraneMesh(); rig.cranes = new Transform[2];
            for (int k = 0; k < 2; k++)
            {
                var rot = Quaternion.Euler(0, k == 0 ? 180 : 0, 0);
                var pos = C - rot * new Vector3(-1.25f * .8f, 0, 0) + new Vector3(0, 0, k == 0 ? .14f : -.14f);
                var cr = Place("SM_Prop_Crane_01", rig.transform, pos, rot, .8f, k == 0 ? "Can_Cau_Trai" : "Can_Cau_Phai");
                cr.GetComponentInChildren<MeshFilter>().sharedMesh = mesh;
                var mc = cr.GetComponentInChildren<MeshCollider>(); if (mc != null) mc.sharedMesh = mesh;
                rig.cranes[k] = cr;
            }
            // Đĩa cân: tấm ván gỗ (SM_Prop_WoodPlank_02) làm pallet treo dưới mỗi móc.
            rig.pans = new Transform[2];
            for (int k = 0; k < 2 && p.mechanisms != null && k < p.mechanisms.Length; k++)
            {
                var m = p.mechanisms[k]; ClearChildren(m, "Pallet_", "Dia_Can", "Vanh_Dia");
                foreach (var r in m.GetComponentsInChildren<Renderer>()) r.enabled = false;
                foreach (var col in m.GetComponentsInChildren<Collider>()) if (!col.isTrigger) col.enabled = false;
                var hook = rig.cranes[k].TransformPoint(rig.hookLocal);
                Undo.RecordObject(m, "Dat vat cau do"); m.position = new Vector3(hook.x, g + .95f, hook.z); m.rotation = Quaternion.identity;
                var pal = Place("SM_Prop_WoodPlank_02", m, m.position, Quaternion.identity, 1, "Pallet_Can");
                Fit(pal, new Vector3(1.7f, .12f, 1.7f), m.position + Vector3.down * .06f);
                rig.pans[k] = m;
            }
            rig.ropes = new LineRenderer[8];
            for (int k = 0; k < 8; k++)
            {
                var l = new GameObject("Day_Treo_" + k).AddComponent<LineRenderer>(); l.transform.SetParent(rig.transform, false);
                l.positionCount = 2; l.useWorldSpace = true; l.widthMultiplier = .04f; l.numCapVertices = 2; l.sharedMaterial = IslandBuild.Mat(new Color(.62f, .52f, .36f));
                rig.ropes[k] = l;
            }
            // Hộp gỗ khóa (SM_Prop_Chest_03) dưới chân cần cẩu: bật nắp khi cân thăng bằng.
            var box = Place("SM_Prop_Chest_03", rig.transform, C + new Vector3(0, 0, -.9f), Quaternion.Euler(0, 180, 0), 1, "Hop_Khoa_Chia");
            foreach (var t in box.GetComponentsInChildren<Transform>()) if (t.name.Contains("Lid")) rig.lid = t;

            // Kiện hàng (SM_Prop_Crate_0x) chất trước nhà kho; số cân khắc chìm trên nắp và mặt trước.
            if (p.cargo != null) foreach (var c in p.cargo) if (c != null && !c.IsChildOf(root)) { if (c.name.StartsWith("Kien_Can_Hang_")) Undo.DestroyObjectImmediate(c.gameObject); else c.gameObject.SetActive(false); }
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t != null && t.name.StartsWith("Kien_Can_Hang_") && !t.IsChildOf(root)) Undo.DestroyObjectImmediate(t.gameObject);
            var spots = new[] { new Vector3(-31.25f, 0, -48.35f), new Vector3(-30.25f, 0, -48.35f), new Vector3(-29.25f, 0, -48.35f), new Vector3(-31.0f, 0, -49.4f), new Vector3(-29.9f, 0, -49.45f) };
            var cargo = new Transform[IslandPuzzle.CargoMass.Length];
            for (int i = 0; i < cargo.Length; i++)
            {
                var sp = spots[Mathf.Min(i, spots.Length - 1)]; float gy = IslandBuild.Ground(sp, g);
                string mass = IslandPuzzle.CargoMass[i] + " kg";
                var t = Place(Crates[i % Crates.Length], area, new Vector3(sp.x, gy, sp.z), Quaternion.Euler(0, i * 7 - 10, 0), 1, "Kien_Can_Hang_" + IslandPuzzle.CargoMass[i] + "kg");
                var lb = LocalBounds(t); float sz = Mathf.Max(lb.size.x, lb.size.y, lb.size.z); t.localScale = Vector3.one * (.85f / Mathf.Max(sz, .01f));
                var b = WorldBounds(t); t.position += new Vector3(sp.x - b.center.x, gy - b.min.y, sp.z - b.center.z); b = WorldBounds(t);
                IslandCarve.Text(t, new Vector3(b.center.x, b.max.y, b.center.z), Vector3.up, t.forward, mass, b.size.x * .24f);
                IslandCarve.Text(t, b.center - t.forward * (b.extents.z * .98f), -t.forward, Vector3.up, mass, b.size.x * .24f);
                cargo[i] = t;
            }
            p.cargo = cargo; p.cargoHome = new Vector3[cargo.Length]; for (int i = 0; i < cargo.Length; i++) p.cargoHome[i] = cargo[i].position;

            // Tờ lời dặn cũ (SM_Item_Map_01) ghim trên vách trước nhà kho.
            var notePos = new Vector3(-25.7f, g + 1.05f, -47.3f); RaycastHit wh;
            if (Physics.Raycast(new Vector3(notePos.x, notePos.y, -51), Vector3.forward, out wh, 6, ~(1 << 28 | 1 << 29), QueryTriggerInteraction.Ignore)) notePos.z = wh.point.z - .05f;
            Place("SM_Item_Map_01", area, notePos, Quaternion.LookRotation(Vector3.up, Vector3.back) * Quaternion.Euler(0, 6, 0), 3f, "To_Loi_Dan_Cu");
            foreach (var x in Object.FindObjectsByType<IslandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (x.kind == InteractionKind.Clue && x.id != null && x.id.StartsWith("Clue_P01"))
                {
                    Undo.RecordObject(x.transform, "Dat vat cau do"); x.transform.position = notePos + Vector3.back * .3f; x.label = "Lời dặn của chủ hàng";
                    foreach (var r in x.GetComponentsInChildren<Renderer>()) r.enabled = false; Dirty(x);
                }
            Dirty(rig);
        }

        // ---------------- Câu 2: bia mộ đá (SM_Prop_Grave_02) dưới chân ba tháp lửa ----------------
        static void Steles(IslandPuzzle p, Transform root)
        {
            if (p.mechanisms == null) return;
            for (int i = 0; i < p.mechanisms.Length && i < 3; i++)
            {
                var m = p.mechanisms[i]; if (m == null) continue;
                var toCenter = -m.position; toCenter.y = 0; toCenter = toCenter.sqrMagnitude < .01f ? Vector3.back : toCenter.normalized;
                var side = Vector3.Cross(Vector3.up, toCenter);
                var pos = m.position + toCenter * 3.4f + side * 1.8f; float g = m.position.y - .5f; RaycastHit gh;
                if (Physics.Raycast(new Vector3(pos.x, m.position.y + 1.2f, pos.z), Vector3.down, out gh, 6, ~(1 << 28 | 1 << 29), QueryTriggerInteraction.Ignore)) g = gh.point.y;
                IslandBuild.HideVegetation(pos, 2.6f);
                var st = Place("SM_Prop_Grave_02", root, new Vector3(pos.x, g - .05f, pos.z), Quaternion.LookRotation(toCenter), 2.2f, "Bia_Da_Thap_" + i);
                var lb = LocalBounds(st); var front = new Vector3(pos.x, g - .05f, pos.z) + toCenter * (lb.max.z + .02f);
                IslandCarve.Icon(st, front + Vector3.up * lb.size.y * .66f, toCenter, Vector3.up, IslandCarve.StoneIcons[IslandRedesign.TowerIcon[i]], .7f);
                IslandCarve.Text(st, front + Vector3.up * lb.size.y * .27f, toCenter, Vector3.up, IslandRedesign.TowerNumeral[i], .34f);
            }
        }

        // ---------------- Câu 3: ba trụ đá chiếu tia sáng (xoay 45°/lần) + bia số I, II, III ----------------
        static void Stones(IslandPuzzle p, Transform root)
        {
            if (p.mechanisms == null) return; var center = IslandRedesign.StoneCenter(p);
            for (int i = 0; i < p.mechanisms.Length; i++)
            {
                var m = p.mechanisms[i]; if (m == null) continue;
                ClearChildren(m, "Khoi_Da_Luc_Giac", "Khac_Tren_Mo_Hinh", "Tia_");
                Undo.RecordObject(m, "Dat vat cau do"); m.rotation = Quaternion.identity;
                Renderer pillar = null; foreach (var r in m.GetComponentsInChildren<MeshRenderer>()) if (r.name.Contains("Pillar")) pillar = r;
                if (pillar == null) pillar = Place("SM_Prop_Pillar_01", m, m.position, Quaternion.identity, 1, "SM_Prop_Pillar_01").GetComponent<Renderer>();
                var b = pillar.bounds; float radius = Mathf.Min(b.extents.x, b.extents.z) * .92f; float gy = b.min.y; // chân trụ (tia dò mặt đất sẽ chạm đỉnh trụ)
                var toC = center - m.position; toC.y = 0; toC = toC.sqrMagnitude < .01f ? Vector3.back : toC.normalized;
                var sp = m.position + toC * (radius + 1.0f); float g = IslandBuild.Ground(sp, gy);
                var st = Place("SM_Prop_Grave_03", root, new Vector3(sp.x, g - .03f, sp.z), Quaternion.LookRotation(toC), 1.1f, "Bia_So_" + (i + 1));
                var lb = LocalBounds(st);
                IslandCarve.Text(st, new Vector3(sp.x, g - .03f + lb.size.y * .5f, sp.z) + toC * (lb.max.z + .02f), toC, Vector3.up, i == 0 ? "I" : i == 1 ? "II" : "III", .3f);
            }
        }

        // ---------------- Câu 4: hai phao cờ đỏ + hai khẩu pháo ở sân pháo đài ----------------
        static void Cannons(IslandPuzzle p)
        {
            Adopt(p, "Cannon");
            EnsureCannonModels(p);
            var t = p.targets;
            if (t != null && t.Length > 1 && t[1] != null) { Undo.RecordObject(t[1], "Dat vat cau do"); t[1].position = new Vector3(25, t[1].position.y, -60); }
            if (t != null) foreach (var b in t)
                {
                    if (b == null) continue; ClearChildren(b, "Phao_", "Vong_Phao");
                    var own = b.GetComponent<Renderer>(); if (own != null) own.enabled = false; // phao trụ cũ → thay bằng thùng gỗ
                    Model("SM_PS_Phao_Tieu", b, b.position + Vector3.down * .2f, Quaternion.identity, false, "Phao_Tieu");
                }
            var spots = new[] { new Vector3(10, 14.02f, -17.5f), new Vector3(16, 14.02f, -14.5f) };
            for (int i = 0; i < p.mechanisms.Length && i < 2; i++)
            {
                var m = p.mechanisms[i]; if (m == null) continue; Vector3 fwd = Vector3.forward;
                foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.Contains("Cannon")) { fwd = m.InverseTransformDirection(r.transform.forward); break; }
                Undo.RecordObject(m, "Dat vat cau do"); m.position = spots[i];
                var f = t != null && i < t.Length && t[i] != null ? t[i].position - spots[i] : Vector3.back; f.y = 0;
                m.rotation = Quaternion.LookRotation(Quaternion.Euler(0, i == 0 ? -35 : 30, 0) * f.normalized) * Quaternion.Inverse(Quaternion.LookRotation(fwd));
            }
        }

        /// <summary>Trục xoay nào chưa có khẩu pháo thì đặt model SM_Prop_Cannon_01 vào (nòng theo trục +z của model).</summary>
        public static void EnsureCannonModels(IslandPuzzle p)
        {
            if (p.mechanisms == null) return;
            for (int i = 0; i < p.mechanisms.Length && i < 2; i++)
            {
                var m = p.mechanisms[i]; if (m == null) continue; bool has = false;
                foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.Contains("Cannon") && !r.name.Contains("Crate")) has = true;
                if (has) continue;
                var f = p.targets != null && i < p.targets.Length && p.targets[i] != null ? p.targets[i].position - m.position : Vector3.back; f.y = 0;
                Undo.RecordObject(m, "Dat vat cau do"); m.rotation = Quaternion.LookRotation(f.sqrMagnitude > .01f ? f.normalized : Vector3.back);
                Place("SM_Prop_Cannon_01", m, m.position, m.rotation, .8f, "SM_Prop_Cannon_01");
            }
        }

        [MenuItem("Pirate Survival/Sửa: đặt khẩu pháo vào câu 4")]
        static void FixCannonsMenu()
        {
            foreach (var p in Object.FindObjectsByType<IslandPuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (p.id != null && p.id.StartsWith("P04")) EnsureCannonModels(p);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        // ---------------- Câu 5: cửa đá "Chuyến hải hành" (model SM_PS_Cua_Da_Hai_Hanh trong PS_Vat_Cau_Do.fbx) ----------------
        static void FortDoor(Transform root)
        {
            var c = new Vector3(0, 24, 12.6f);
            var go = Empty("Cua_Phao_Dai_Hai_Hanh", root, c, Quaternion.identity); var d = go.gameObject.AddComponent<IslandFortDoor>();
            var door = Empty("Canh_Cua_Da", go, c, Quaternion.identity); d.door = door;
            Model("SM_PS_Cua_Da_Hai_Hanh", door, c, Quaternion.identity, false, "Phien_Da_Phu_Dieu");
            var bc = door.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 3.15f, 0); bc.size = new Vector3(5.96f, 6.3f, .45f);
            var lc = door.gameObject.AddComponent<BoxCollider>(); lc.center = new Vector3(-2.15f, 1.63f, -.6f); lc.size = new Vector3(.95f, .16f, .75f);
            // Vị trí 4 ổ trên model (x, y, mặt trước z = -0.225).
            System.Func<float, float, Vector3> F = (x, y) => c + new Vector3(x, y, -.3f);
            var sp = new[] { F(0, 4.25f), F(2.15f, 2.25f), F(-2.15f, 2.25f), F(0, .5f) };
            d.sockets = new Transform[4];
            for (int k = 0; k < 4; k++)
            {
                var o = Empty("O_" + k + "_" + IslandFortDoor.Items[k], door, sp[k] + Vector3.back * .5f, Quaternion.identity); o.gameObject.layer = 28;
                var col = o.gameObject.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = .6f;
                var x = o.gameObject.AddComponent<IslandInteraction>(); x.id = "FortDoor_" + k; x.kind = InteractionKind.Puzzle; x.radius = k == 0 ? 4.4f : 3.2f; x.label = IslandFortDoor.SocketNames[k];
                d.sockets[k] = o;
            }
            // Điểm nhấn E giữa cửa: mở bảng mô tả phù điêu (không khắc chữ lên cửa).
            var rs = Empty("O_Xem_Phu_Dieu", door, c + new Vector3(0, 1.4f, -1.1f), Quaternion.identity); rs.gameObject.layer = 28;
            var rc = rs.gameObject.AddComponent<SphereCollider>(); rc.isTrigger = true; rc.radius = .8f;
            var ri = rs.gameObject.AddComponent<IslandInteraction>(); ri.id = "FortDoor_Read"; ri.kind = InteractionKind.Puzzle; ri.radius = 2.4f; ri.label = "Xem phù điêu trên cửa đá";
            d.readSpot = ri;
            d.wheel = Place("SM_Prop_ShipWheel_01", door, c + new Vector3(2.15f, 2.25f, -.38f), Quaternion.identity, .9f, "Banh_Lai");
            d.keyModel = Model("SM_PS_Chia_Khoa_Dong", door, c + new Vector3(2.15f, 2.25f, -.5f), Quaternion.identity, false, "Chia_Khoa_Dong (hiện khi tra)").gameObject;
            d.compassModel = Model("SM_PS_La_Ban_Da", door, c + new Vector3(-2.15f, 1.71f, -.6f), Quaternion.identity, false, "La_Ban_Da (hiện khi đặt)");
            d.needleModel = Model("SM_PS_Kim_La_Ban", d.compassModel, d.compassModel.position + Vector3.up * .095f, Quaternion.identity, false, "Kim");
            var flag = Empty("Co_Den (hiện khi cắm)", door, sp[0], Quaternion.identity);
            var cot = Place("SM_Prop_Pole_01", flag, sp[0], Quaternion.identity, 1, "Cot_Co"); Fit(cot, new Vector3(.05f, .9f, .05f), sp[0] + new Vector3(0, .25f, -.05f));
            var co = Place("SM_Flag_Pirate_01", flag, sp[0], Quaternion.Euler(0, -90, 0), 1, "Co"); Fit(co, new Vector3(.03f, .42f, .65f), sp[0] + new Vector3(.35f, .48f, -.08f));
            d.flagModel = flag.gameObject;
            d.anchorModel = Place("SM_Prop_Anchor_01", door, sp[3] + new Vector3(0, -.3f, -.1f), Quaternion.identity, .42f, "Neo_Bac (hiện khi thả)").gameObject;
            // Song sắt cổng thành chặn hai cầu thang lên mái, kéo lên khi cửa mở.
            d.grates = new Transform[2];
            for (int k = 0; k < 2; k++)
            {
                var gp = new Vector3(k == 0 ? -10.25f : 10.25f, 24, 17.3f);
                var gr = Empty("Song_Sat_Cau_Thang_" + (k == 0 ? "Trai" : "Phai"), go, gp, Quaternion.identity);
                Model("SM_PS_Song_Sat", gr, gp, Quaternion.identity, false, "Song_Sat");
                var gc = gr.gameObject.AddComponent<BoxCollider>(); gc.center = new Vector3(0, 3.5f, 0); gc.size = new Vector3(3.4f, 7f, .3f);
                d.grates[k] = gr;
            }
            Dirty(d);
        }

        // ---------------- Túi đạn / băng dọc đường ----------------
        static void Supplies()
        {
            var session = Object.FindAnyObjectByType<IslandSession>(); if (session == null || session.puzzles == null) return;
            var group = new GameObject(RouteSupplies.MarkerGroup).transform; Undo.RegisterCreatedObjectUndo(group.gameObject, "Dat vat cau do");
            System.Action<string, Vector3, string> mark = (uid, pos, item) =>
            {
                var t = Empty(uid, group, pos, Quaternion.identity);
                if (session.pickupModels != null) foreach (var e in session.pickupModels)
                        if (e != null && e.id == item && e.prefab != null)
                        {
                            var src = PrefabUtility.IsPartOfPrefabAsset(e.prefab) ? (GameObject)PrefabUtility.InstantiatePrefab(e.prefab, t) : Object.Instantiate(e.prefab, t);
                            src.transform.localPosition = Vector3.zero; src.name = "Xem_Truoc_" + item; break;
                        }
            };
            mark("route_ammo_start", new Vector3(-35, 1.4f, -45), "ammo"); int n = 0;
            foreach (var puzzle in session.puzzles)
            {
                if (puzzle == null || puzzle.site == null || !IslandSession.IsActivePuzzle(puzzle.id)) continue;
                var c = puzzle.site.transform.position;
                mark("route_ammo_" + n, RouteSupplies.Near(c, 5, n * 1.3f), "ammo");
                mark("route_bandage_" + n, RouteSupplies.Near(c, 6, n * 1.3f + 2.5f), "bandage");
                n++;
            }
        }
    }
}
