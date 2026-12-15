using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Thiết lập sau khi ghép 5 map: tag/layer, chuyển vật liệu Built-in còn sót sang URP Lit, Build Settings.
/// Chạy lại được nhiều lần: menu The Last Treasure/Setup Merged Project.
/// </summary>
public static class TLT_ProjectSetup
{
    [MenuItem("The Last Treasure/Setup Merged Project")]
    public static void Run()
    {
        AddTagsAndLayers();
        int converted = ConvertBuiltInMaterials();
        SetBuildScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[TLT] Setup xong. Vật liệu đã chuyển sang URP: " + converted);
    }

    // Tự chuyển vật liệu Built-in mới thêm vào (ví dụ khi chép thêm asset từ project cũ) sau mỗi lần biên dịch.
    [InitializeOnLoadMethod]
    static void AutoConvertNewMaterials()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            int n = ConvertBuiltInMaterials();
            if (n > 0) { AssetDatabase.SaveAssets(); Debug.Log("[TLT] Tự chuyển " + n + " vật liệu Built-in sang URP."); }
        };
    }

    // ---------------------------------------------------------------- tags / layers
    static void AddTagsAndLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tagManager.FindProperty("tags");
        foreach (var tag in new[] { "MovingWood", "Machine" })
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == tag) exists = true;
            if (exists) continue;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        }
        var layers = tagManager.FindProperty("layers");
        var names = new Dictionary<int, string> { { 30, "HarborGeometry" } };
        foreach (var pair in names)
            if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(pair.Key).stringValue))
                layers.GetArrayElementAtIndex(pair.Key).stringValue = pair.Value;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- materials
    static readonly HashSet<string> LitSources = new HashSet<string>
    {
        "Standard", "Standard (Specular setup)", "Legacy Shaders/Diffuse", "Legacy Shaders/Bumped Diffuse",
        "Legacy Shaders/Specular", "Legacy Shaders/Bumped Specular", "Mobile/Diffuse", "Mobile/Bumped Diffuse",
        "Legacy Shaders/VertexLit", "Autodesk Interactive",
    };

    static int ConvertBuiltInMaterials()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        int count = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".mat")) continue;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader == null) continue;
            string name = m.shader.name;
            if (LitSources.Contains(name)) { ToLit(m, lit, name.Contains("Specular")); count++; }
            else if (name == "Particles/Standard Unlit" || name == "Particles/Standard Surface") { ToParticles(m, particles); count++; }
            else continue;
            EditorUtility.SetDirty(m);
            Debug.Log("[TLT] URP: " + path + " (" + name + ")");
        }
        return count;
    }

    static void ToLit(Material m, Shader lit, bool specularSetup)
    {
        var mainTex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
        var st = m.HasProperty("_MainTex") ? new Vector4(m.mainTextureScale.x, m.mainTextureScale.y, m.mainTextureOffset.x, m.mainTextureOffset.y) : new Vector4(1, 1, 0, 0);
        var color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
        var bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
        float bumpScale = m.HasProperty("_BumpScale") ? m.GetFloat("_BumpScale") : 1;
        var metalMap = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;
        float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0;
        float smooth = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : (m.HasProperty("_Shininess") ? m.GetFloat("_Shininess") : .5f);
        if (metalMap != null && m.HasProperty("_GlossMapScale")) smooth = m.GetFloat("_GlossMapScale");
        var occlusion = m.HasProperty("_OcclusionMap") ? m.GetTexture("_OcclusionMap") : null;
        float occStrength = m.HasProperty("_OcclusionStrength") ? m.GetFloat("_OcclusionStrength") : 1;
        var emissionMap = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
        var emission = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
        bool emissive = m.IsKeywordEnabled("_EMISSION") && (emission.maxColorComponent > 0.001f || emissionMap != null);
        float mode = m.HasProperty("_Mode") ? m.GetFloat("_Mode") : 0;
        float cutoff = m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : .5f;
        int queue = m.renderQueue;

        m.shader = lit;
        m.shaderKeywords = new string[0];
        m.SetTexture("_BaseMap", mainTex); m.SetTextureScale("_BaseMap", new Vector2(st.x, st.y)); m.SetTextureOffset("_BaseMap", new Vector2(st.z, st.w));
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BumpMap", bump); m.SetFloat("_BumpScale", bumpScale);
        if (bump != null) m.EnableKeyword("_NORMALMAP");
        if (!specularSetup)
        {
            m.SetTexture("_MetallicGlossMap", metalMap);
            if (metalMap != null) m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        m.SetFloat("_Metallic", specularSetup ? 0 : metallic);
        m.SetFloat("_Smoothness", smooth);
        m.SetTexture("_OcclusionMap", occlusion); m.SetFloat("_OcclusionStrength", occStrength);
        if (occlusion != null) m.EnableKeyword("_OCCLUSIONMAP");
        m.SetTexture("_EmissionMap", emissionMap); m.SetColor("_EmissionColor", emissive ? emission : Color.black);
        if (emissive) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }

        if (mode == 1) // Cutout
        {
            m.SetFloat("_Surface", 0); m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", cutoff);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }
        else if (mode >= 2) // Fade / Transparent
        {
            bool premul = mode == 3;
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", premul ? 1 : 0); m.SetFloat("_AlphaClip", 0);
            m.SetFloat("_SrcBlend", (float)(premul ? BlendMode.One : BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (premul) m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = queue >= 2501 ? queue : (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
        }
        else
        {
            m.SetFloat("_Surface", 0); m.SetFloat("_AlphaClip", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", 1);
            m.SetOverrideTag("RenderType", "Opaque");
            m.renderQueue = -1;
        }
    }

    static void ToParticles(Material m, Shader particles)
    {
        var tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
        var color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
        m.shader = particles;
        m.shaderKeywords = new string[0];
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    // ---------------------------------------------------------------- build settings
    static void SetBuildScenes()
    {
        // Scene 4 (UI chung) đứng đầu để game khởi động vào menu + bản đồ hành trình.
        var order = new List<string> { TLT_MapHub.HubScenePath };
        order.AddRange(TLT_MapHub.Islands.Where(i => i.ScenePath != TLT_MapHub.HubScenePath).Select(i => i.ScenePath));
        var scenes = new List<EditorBuildSettingsScene>();
        foreach (var path in order)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) { Debug.LogError("[TLT] Không thấy scene " + path); continue; }
            scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
