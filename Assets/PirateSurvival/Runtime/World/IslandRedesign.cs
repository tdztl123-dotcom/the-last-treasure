using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PirateSurvival
{
    /// <summary>
    /// Công cụ dựng hình dùng chung cho Editor (dựng sẵn vào scene) và lúc chạy game (khi scene chưa dựng sẵn).
    /// Trong Editor, vật liệu / lưới / ảnh được lưu thành asset trong Assets/PirateSurvival/Generated để scene giữ được.
    /// </summary>
    public static class IslandBuild
    {
        public static readonly Color Wood = new Color(.56f, .37f, .21f), WoodDark = new Color(.36f, .22f, .12f), Stone = new Color(.6f, .56f, .5f), StoneDark = new Color(.42f, .39f, .35f), Iron = new Color(.22f, .23f, .25f);
        public static bool EditMode { get { return !Application.isPlaying; } }
        public const string GenFolder = "Assets/PirateSurvival/Generated";
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static void Kill(Object o) { if (o == null) return; if (EditMode) Object.DestroyImmediate(o); else Object.Destroy(o); }

#if UNITY_EDITOR
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int k = path.LastIndexOf('/'); EnsureFolder(path.Substring(0, k)); AssetDatabase.CreateFolder(path.Substring(0, k), path.Substring(k + 1));
        }
#endif
        /// <summary>Lưu object thành asset (chỉ trong Editor, ngoài chế độ chơi); có sẵn thì dùng lại bản đã lưu.</summary>
        public static T Persist<T>(T obj, string sub, string name) where T : Object
        {
#if UNITY_EDITOR
            if (EditMode)
            {
                string folder = GenFolder + "/" + sub; EnsureFolder(folder);
                string ext = obj is Material ? ".mat" : ".asset"; string path = folder + "/" + name + ext;
                var existing = AssetDatabase.LoadAssetAtPath<T>(path);
                if (existing != null) { EditorUtility.CopySerialized(obj, existing); EditorUtility.SetDirty(existing); return existing; }
                AssetDatabase.CreateAsset(obj, path); return obj;
            }
#endif
            return obj;
        }
        public static Texture2D PersistTexture(Texture2D tex, string name)
        {
#if UNITY_EDITOR
            if (EditMode)
            {
                string folder = GenFolder + "/Textures"; EnsureFolder(folder); string path = folder + "/" + name + ".png";
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG()); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Clamp; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.anisoLevel = 4; imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
#endif
            return tex;
        }

        public static Material Mat(Color c, float gloss = .12f)
        {
            string key = "Mat_" + ColorUtility.ToHtmlStringRGB(c) + "_" + Mathf.RoundToInt(gloss * 100);
            Material m; if (mats.TryGetValue(key, out m) && m != null) return m;
#if UNITY_EDITOR
            if (EditMode) { m = AssetDatabase.LoadAssetAtPath<Material>(GenFolder + "/Materials/" + key + ".mat"); if (m != null) { mats[key] = m; return m; } }
#endif
            m = new Material(LitShader); m.color = c; m.SetFloat("_Glossiness", gloss); m.SetFloat("_Smoothness", gloss); m.name = key;
            m = Persist(m, "Materials", key); mats[key] = m; return m;
        }
        // URP project: prefer URP/Lit, fall back to Built-in Standard if the pipeline is missing.
        public static Shader LitShader { get { var s = Shader.Find("Universal Render Pipeline/Lit"); return s != null ? s : Shader.Find("Standard"); } }
        public static Material Glow(Color c, Color emission)
        {
            string key = "Glow_" + ColorUtility.ToHtmlStringRGB(c) + "_" + ColorUtility.ToHtmlStringRGB(emission);
            Material m; if (mats.TryGetValue(key, out m) && m != null) return m;
            m = new Material(LitShader); m.color = c; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); m.name = key;
            m = Persist(m, "Materials", key); mats[key] = m; return m;
        }
        public static Material Sprite(string key)
        {
            Material m; if (mats.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Shader.Find("Sprites/Default")); m.name = key; m = Persist(m, "Materials", key); mats[key] = m; return m;
        }

        public static float Ground(Vector3 p, float fallback)
        {
            RaycastHit h; if (Physics.Raycast(new Vector3(p.x, p.y + 30, p.z), Vector3.down, out h, 60, ~(1 << 28 | 1 << 29), QueryTriggerInteraction.Ignore)) return h.point.y; return fallback;
        }
        public static void HideVegetation(Vector3 center, float radius)
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var n = r.name; if (!(n.Contains("Grass") || n.Contains("Plant") || n.Contains("Fern") || n.Contains("Bush"))) continue;
                var bc = r.bounds.center; if (new Vector2(bc.x - center.x, bc.z - center.z).magnitude < radius) r.enabled = false;
            }
        }
    }

    /// <summary>
    /// Thông tin dùng chung lúc chạy cho các câu đố đã đặt sẵn trong scene.
    /// Việc đặt model vào scene nằm ở Editor: menu "Pirate Survival/Dựng sẵn vật câu đố vào scene".
    /// </summary>
    public static class IslandRedesign
    {
        public const string RootName = "PS_Vat_Cau_Do";
        // Bia đá ba tháp (câu 2) là manh mối của câu 3: tháp Đông ↔ cây dừa I, Tiền tiêu ↔ mỏ neo II, tháp Tây ↔ hải đăng III.
        public static readonly int[] TowerIcon = { 4, 2, 0 };
        public static readonly string[] TowerNumeral = { "II", "III", "I" };

        public static Vector3 StoneCenter(IslandPuzzle p)
        {
            var c = Vector3.zero; int n = 0; foreach (var m in p.mechanisms) if (m != null) { c += m.position; n++; }
            return n > 0 ? c / n : p.transform.position;
        }
        /// <summary>Hướng (độ) từ khối đá về tâm vòng: mặt k được tính khi quay về hướng này.</summary>
        public static float YawToCenter(IslandPuzzle p, int i)
        {
            var d = StoneCenter(p) - p.mechanisms[i].position; d.y = 0; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
    }
}
