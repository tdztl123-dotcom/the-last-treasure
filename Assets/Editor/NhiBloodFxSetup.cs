#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tu tao material hieu ung mau (Resources/Nhi_FX/Nhi_BloodDrop.mat, Nhi_BloodSplat.mat)
/// tu texture Blood_Drop.png / Blood_Splat.png neu chua co. Material la asset nen
/// shader URP Particles/Unlit duoc dua vao ban build.
/// </summary>
public static class NhiBloodFxSetup
{
    private const string Folder = "Assets/Resources/" + Nhi_BloodFx.Folder;

    [InitializeOnLoadMethod]
    private static void AutoSetup() => EditorApplication.delayCall += () =>
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
            Setup(false);
    };

    [MenuItem("Window/Nhi Tools/Tao lai hieu ung mau")]
    private static void Rebuild() => Setup(true);

    private static void Setup(bool force)
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            return;

        Make(Nhi_BloodFx.DropTextureName, Nhi_BloodFx.DropMaterialName, force);
        Make(Nhi_BloodFx.SplatTextureName, Nhi_BloodFx.SplatMaterialName, force);
    }

    private static void Make(string textureName, string materialName, bool force)
    {
        string texturePath = $"{Folder}/{textureName}.png";
        string materialPath = $"{Folder}/{materialName}.mat";
        if (!force && File.Exists(materialPath))
            return;

        if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        Material material = Nhi_BloodFx.CreateMaterial(texture, materialName);
        if (!material)
        {
            Debug.LogWarning("NhiBloodFxSetup: khong tim thay shader URP Particles/Unlit.");
            return;
        }

        if (File.Exists(materialPath))
            AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CreateAsset(material, materialPath);
        AssetDatabase.SaveAssets();
        Debug.Log($"NhiBloodFxSetup: da tao {materialPath}");
    }
}
#endif
