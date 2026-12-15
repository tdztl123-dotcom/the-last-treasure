using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class TestFortFraming
{
    public static void FrameAndCapture()
    {
        EditorSceneManager.OpenScene("Assets/PolygonPirates/Scenes/Demo_Main.unity");

        GameObject fort = GameObject.Find("Fort");
        Renderer[] rends = fort.GetComponentsInChildren<Renderer>();
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++)
            b.Encapsulate(rends[i].bounds);

        Debug.Log($"Fort precise bounds: center={b.center}, size={b.size}");

        // Disable other root islands
        string[] toHide = new string[] { "Clouds", "Shanty", "BackgroundIslands", "Shipwreck", "Mangrove", "Havana", "SmallIslands", "Mansion", "Boats" };
        foreach (string name in toHide)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null) obj.SetActive(false);
        }

        GameObject camGo = new GameObject("ShowcaseCamera");
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.38f, 0.65f, 0.88f);
        cam.fieldOfView = 30f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 2000f;

        RenderTexture rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;

        // Test 8 angles evenly spaced around b.center at distance 1.6 * size.magnitude
        float dist = b.size.magnitude * 0.9f;
        float height = b.size.y * 1.0f + 25f;

        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f * Mathf.Deg2Rad;
            Vector3 camPos = b.center + new Vector3(Mathf.Cos(angle) * dist, height, Mathf.Sin(angle) * dist);
            camGo.transform.position = camPos;
            camGo.transform.LookAt(b.center);

            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();

            byte[] bytes = tex.EncodeToPNG();
            string fname = $"fort_circle_{i}.png";
            File.WriteAllBytes(fname, bytes);

            Object.DestroyImmediate(tex);
        }

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(camGo);
    }
}
