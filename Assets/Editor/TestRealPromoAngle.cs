using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class TestRealPromoAngle
{
    public static void Test()
    {
        EditorSceneManager.OpenScene("Assets/PolygonPirates/Scenes/Demo_Main.unity");

        // Hide other islands
        string[] toHide = new string[] { "Clouds", "Shanty", "BackgroundIslands", "Shipwreck", "Mangrove", "Havana", "SmallIslands", "Mansion", "Boats" };
        foreach (string name in toHide)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null) obj.SetActive(false);
        }

        GameObject camGo = GameObject.Find("TestPromoCam");
        if (camGo == null) camGo = new GameObject("TestPromoCam");
        Camera cam = camGo.GetComponent<Camera>();
        if (cam == null) cam = camGo.AddComponent<Camera>();

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.38f, 0.66f, 0.90f);
        cam.fieldOfView = 36f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 2000f;

        // Warm tropical sun shining from front-left
        GameObject sunGo = GameObject.Find("Directional Light");
        if (sunGo != null)
        {
            Light sun = sunGo.GetComponent<Light>();
            sun.intensity = 1.30f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, 25f, 0f); // Warm sun from front
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.48f, 0.68f, 0.88f);
        RenderSettings.ambientEquatorColor = new Color(0.35f, 0.52f, 0.70f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.28f, 0.38f);
        RenderSettings.fog = false;

        Vector3 target = new Vector3(-180f, 8f, -120f);
        // Pull back along (+55, +53, +100) by 1.8x
        Vector3 camPos = target + new Vector3(95f, 92f, 175f);
        camGo.transform.position = camPos;
        camGo.transform.LookAt(target);

        RenderTexture rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();

        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes("capture_real_promo_angle_pulled_back.png", bytes);
        Debug.Log("Rendered capture_real_promo_angle_pulled_back.png!");

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
