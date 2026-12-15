using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class SceneRenderer
{
    public static void RenderAllIslands()
    {
        EditorSceneManager.OpenScene("Assets/PolygonPirates/Scenes/Demo_Main.unity");

        string[] targets = new string[] { "Fort", "Shanty", "Havana", "Mansion", "Shipwreck", "Mangrove" };

        GameObject camGo = new GameObject("CaptureCam");
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 2000f;

        RenderTexture rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;

        foreach (string targetName in targets)
        {
            GameObject target = GameObject.Find(targetName);
            if (target == null) continue;

            Renderer[] rends = target.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) continue;

            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
                b.Encapsulate(rends[i].bounds);

            Debug.Log($"Target '{targetName}': center={b.center}, size={b.size}");

            // Four cardinal/diagonal angles
            Vector3[] offsets = new Vector3[]
            {
                new Vector3(-b.size.magnitude * 0.7f, b.size.y * 1.2f + 30f, -b.size.magnitude * 0.7f),
                new Vector3(b.size.magnitude * 0.7f, b.size.y * 1.2f + 30f, -b.size.magnitude * 0.7f),
                new Vector3(-b.size.magnitude * 0.7f, b.size.y * 1.2f + 30f, b.size.magnitude * 0.7f),
                new Vector3(b.size.magnitude * 0.7f, b.size.y * 1.2f + 30f, b.size.magnitude * 0.7f)
            };

            for (int a = 0; a < 2; a++)
            {
                camGo.transform.position = b.center + offsets[a];
                camGo.transform.LookAt(b.center);

                cam.Render();

                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();

                byte[] bytes = tex.EncodeToPNG();
                string filename = $"capture_{targetName}_ang{a}.png";
                File.WriteAllBytes(filename, bytes);
                Debug.Log($"Wrote {filename}");

                Object.DestroyImmediate(tex);
            }
        }

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(camGo);
    }
}
