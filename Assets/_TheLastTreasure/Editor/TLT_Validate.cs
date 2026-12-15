using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Kiểm tra project sau khi ghép: shader lỗi, script missing, vật liệu không hợp URP, ảnh chụp từng scene.</summary>
public static class TLT_Validate
{
    static readonly ShaderTagId LightMode = new ShaderTagId("LightMode");
    static readonly System.Collections.Generic.HashSet<string> UrpModes = new System.Collections.Generic.HashSet<string>
        { "", "UniversalForward", "UniversalForwardOnly", "SRPDefaultUnlit", "Universal2D", "UniversalGBuffer" };

    static bool HasUrpPass(Shader shader)
    {
        for (int i = 0; i < shader.passCount; i++)
            if (UrpModes.Contains(shader.FindPassTagValue(i, LightMode).name)) return true;
        return false;
    }

    static void Shot(UnityEngine.SceneManagement.Scene s, string file)
    {
        var b = new Bounds(); bool init = false;
        foreach (var root in s.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.bounds.size.magnitude > 5000) continue;
                if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
            }
        if (!init) return;
        var go = new GameObject("TLT Overview Cam");
        var cam = go.AddComponent<Camera>();
        cam.farClipPlane = 20000;
        float radius = b.extents.magnitude;
        go.transform.position = b.center + new Vector3(0, .8f, -1f).normalized * radius * 1.3f;
        go.transform.LookAt(b.center);
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null;
        Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
    }

    [MenuItem("The Last Treasure/Validate Merged Project")]
    public static void Run()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader != null && ShaderUtil.ShaderHasError(shader))
                Debug.LogWarning("[TLT-VALIDATE] Shader lỗi: " + path);
        }

        string shots = Path.GetFullPath("Logs/TLT_Shots");
        Directory.CreateDirectory(shots);
        foreach (var scene in EditorBuildSettings.scenes)
        {
            var s = EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
            int missing = 0, badMats = 0;
            var badNames = new System.Collections.Generic.HashSet<string>();
            foreach (var root in s.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || m.shader == null) continue;
                        string n = m.shader.name;
                        bool bad = !m.shader.isSupported || n == "Hidden/InternalErrorShader" || !HasUrpPass(m.shader);
                        if (bad) { badMats++; badNames.Add(m.name + " [" + n + "]"); }
                    }
            }
            Debug.Log($"[TLT-VALIDATE] {scene.path}: missing scripts={missing}, materials không hợp URP={badMats} {string.Join(", ", badNames.Take(15))}");

            Shot(s, Path.Combine(shots, Path.GetFileNameWithoutExtension(scene.path) + "_overview.png"));
            var cam = Camera.main != null ? Camera.main : Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault(c => c.enabled);
            if (cam == null) { Debug.LogWarning("[TLT-VALIDATE] Không có camera: " + scene.path); continue; }
            var rt = new RenderTexture(1280, 720, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(shots, Path.GetFileNameWithoutExtension(scene.path) + ".png"), tex.EncodeToPNG());
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
        }
        Debug.Log("[TLT-VALIDATE] Done. Ảnh: " + shots);
    }
}
