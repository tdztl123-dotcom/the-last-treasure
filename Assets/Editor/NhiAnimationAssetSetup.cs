#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor utility for keeping the attach animation from contributing root
/// translation to the Rigidbody-driven player.
/// </summary>
public static class NhiAnimationAssetSetup
{
    private const string AttachAnimationPath = "Assets/Nhi_animation/attach.fbx";

    [MenuItem("Window/Nhi Tools/Animation/Fix Attach Root Motion")]
    public static void FixAttachRootMotion()
    {
        ModelImporter importer = AssetImporter.GetAtPath(AttachAnimationPath) as ModelImporter;
        if (!importer)
        {
            Debug.LogError($"Không tìm thấy ModelImporter của animation attach tại {AttachAnimationPath}");
            return;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
            clips = importer.defaultClipAnimations;

        bool changed = false;
        for (int i = 0; i < clips.Length; i++)
        {
            if (!string.Equals(clips[i].name, "mixamo.com", System.StringComparison.OrdinalIgnoreCase))
                continue;

            clips[i].keepOriginalPositionXZ = false;
            clips[i].keepOriginalPositionY = false;
            clips[i].keepOriginalOrientation = true;
            clips[i].loopTime = false;
            changed = true;
        }

        if (!changed)
        {
            Debug.LogWarning($"Không tìm thấy clip mixamo.com trong {AttachAnimationPath}");
            return;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        Debug.Log("Đã cấu hình root motion của attach cho Player Rigidbody.");
    }
}
#endif
