using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class BuildAuthenticPromoIsland
{
    private static GameObject LoadPrefab(string relativePath)
    {
        string fullPath = "Assets/PolygonPirates/Prefabs/" + relativePath;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
        if (prefab == null)
        {
            Debug.LogWarning("Could not load prefab at: " + fullPath);
            return null;
        }
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        return instance;
    }

    public static void Execute()
    {
        // 1. Open Demo_Main to grab authentic Fort and assets
        EditorSceneManager.OpenScene("Assets/PolygonPirates/Scenes/Demo_Main.unity");

        GameObject fortGo = GameObject.Find("Fort");
        if (fortGo == null)
        {
            Debug.LogError("Fort not found in Demo_Main!");
            return;
        }

        // Clean up other islands in Demo_Main to leave only Fort
        string[] toDelete = new string[] { "Clouds", "Shanty", "BackgroundIslands", "Shipwreck", "Mangrove", "Havana", "SmallIslands", "Mansion", "Boats", "SeaFloor" };
        foreach (string name in toDelete)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null) Object.DestroyImmediate(obj);
        }

        // Rename Fort to our Masterpiece Root
        fortGo.name = "[Map] Đảo Hải Tặc Kỳ Bí_Concept";

        // Let's create sub-folders under Fort for the new landmarks
        GameObject landmarksFolder = new GameObject("00_Showcase_Landmarks");
        landmarksFolder.transform.SetParent(fortGo.transform, false);

        // Fort is rotated Y = -45 deg, local pos = (-171, 0, 98)
        // Everything inside Fort is in Fort's local space!

        // === 1. SUSPENSION ROPE BRIDGES & SPIRES ===
        GameObject bridgeFolder = new GameObject("Suspension_Bridges");
        bridgeFolder.transform.SetParent(landmarksFolder.transform, false);

        // Left Suspension Bridge (from upper fortress wall to left rock peak)
        // In Fort's local coordinates, let's span between local points
        Vector3 leftWallStart = new Vector3(2f, 21f, 15f);
        Vector3 leftPeakTarget = new Vector3(-35f, 24f, 25f);
        int segs = 4;
        for (int i = 0; i < segs; i++)
        {
            float t = (i + 0.5f) / segs;
            Vector3 p = Vector3.Lerp(leftWallStart, leftPeakTarget, t);
            p.y -= Mathf.Sin(t * Mathf.PI) * 1.5f; // sag

            GameObject br = LoadPrefab("Buildings/SM_Bld_Dock_Bridge_01.prefab");
            if (br != null)
            {
                br.transform.SetParent(bridgeFolder.transform, false);
                br.transform.localPosition = p;
                br.transform.localRotation = Quaternion.LookRotation(leftPeakTarget - leftWallStart);
            }
        }

        // Lookout outpost on left peak
        GameObject leftOutpost = LoadPrefab("Buildings/SM_Bld_Rickety_Tower_03.prefab");
        if (leftOutpost != null)
        {
            leftOutpost.transform.SetParent(bridgeFolder.transform, false);
            leftOutpost.transform.localPosition = leftPeakTarget + new Vector3(0, -1.5f, 0);
            leftOutpost.transform.localRotation = Quaternion.Euler(0, 45f, 0);
        }

        // Right Suspension Bridge (from fortress wall to right peak)
        Vector3 rightWallStart = new Vector3(25f, 20f, -8f);
        Vector3 rightPeakTarget = new Vector3(55f, 23f, -12f);
        for (int i = 0; i < segs; i++)
        {
            float t = (i + 0.5f) / segs;
            Vector3 p = Vector3.Lerp(rightWallStart, rightPeakTarget, t);
            p.y -= Mathf.Sin(t * Mathf.PI) * 1.5f;

            GameObject br = LoadPrefab("Buildings/SM_Bld_Dock_Bridge_01.prefab");
            if (br != null)
            {
                br.transform.SetParent(bridgeFolder.transform, false);
                br.transform.localPosition = p;
                br.transform.localRotation = Quaternion.LookRotation(rightPeakTarget - rightWallStart);
            }
        }

        // Right Outpost Shack with red roof
        GameObject rightOutpost = LoadPrefab("Buildings/SM_Bld_Shanty_Preset_01.prefab");
        if (rightOutpost != null)
        {
            rightOutpost.transform.SetParent(bridgeFolder.transform, false);
            rightOutpost.transform.localPosition = rightPeakTarget + new Vector3(0, -0.5f, 0);
            rightOutpost.transform.localRotation = Quaternion.Euler(0, -30f, 0);
            rightOutpost.transform.localScale = Vector3.one * 0.9f;
        }

        // === 2. STONEHENGE MEGALITHIC RUINS ON RIGHT CLIFF ===
        GameObject hengeFolder = new GameObject("Stonehenge_Ruins");
        hengeFolder.transform.SetParent(landmarksFolder.transform, false);

        Vector3 hengeCenter = new Vector3(68f, 22f, -25f);
        float hengeRadius = 8.5f;
        int stoneCount = 10;
        for (int i = 0; i < stoneCount; i++)
        {
            float angle = (i * 360f / stoneCount) * Mathf.Deg2Rad;
            Vector3 stonePos = hengeCenter + new Vector3(Mathf.Cos(angle) * hengeRadius, 0, Mathf.Sin(angle) * hengeRadius);

            GameObject upright = LoadPrefab("Props/SM_Prop_Pillar_01.prefab");
            if (upright != null)
            {
                upright.transform.SetParent(hengeFolder.transform, false);
                upright.transform.localPosition = stonePos;
                upright.transform.localRotation = Quaternion.Euler(0, i * 36f, 0);
                upright.transform.localScale = new Vector3(1.3f, 1.4f, 1.3f);
            }

            if (i % 2 == 0)
            {
                float nextAngle = ((i + 1) * 360f / stoneCount) * Mathf.Deg2Rad;
                Vector3 nextPos = hengeCenter + new Vector3(Mathf.Cos(nextAngle) * hengeRadius, 0, Mathf.Sin(nextAngle) * hengeRadius);
                Vector3 lintelPos = (stonePos + nextPos) * 0.5f + new Vector3(0, 3.8f, 0);

                GameObject lintel = LoadPrefab("Props/SM_Prop_Pillar_01.prefab");
                if (lintel != null)
                {
                    lintel.transform.SetParent(hengeFolder.transform, false);
                    lintel.transform.localPosition = lintelPos;
                    lintel.transform.localRotation = Quaternion.LookRotation(nextPos - stonePos) * Quaternion.Euler(90, 0, 0);
                    lintel.transform.localScale = new Vector3(1.0f, 1.2f, 1.0f);
                }
            }
        }

        // Descending wooden walkway path from Stonehenge to the lagoon
        Vector3 pathStart = hengeCenter + new Vector3(-5f, -1f, -4f);
        Vector3 pathEnd = new Vector3(50f, 2f, -38f);
        int pathSteps = 5;
        for (int i = 0; i < pathSteps; i++)
        {
            float t = (i + 0.5f) / pathSteps;
            Vector3 p = Vector3.Lerp(pathStart, pathEnd, t);
            GameObject bridge = LoadPrefab("Buildings/SM_Bld_Dock_Bridge_01.prefab");
            if (bridge != null)
            {
                bridge.transform.SetParent(hengeFolder.transform, false);
                bridge.transform.localPosition = p;
                bridge.transform.localRotation = Quaternion.LookRotation(pathEnd - pathStart);
            }
        }

        // === 3. SUNKEN SHIPWRECK IN TURQUOISE LAGOON ===
        GameObject wreckFolder = new GameObject("Lagoon_Shipwreck");
        wreckFolder.transform.SetParent(landmarksFolder.transform, false);

        GameObject wreck = LoadPrefab("Vehicles/SM_Veh_Boat_Medium_01_Hull_Attachments.prefab");
        if (wreck != null)
        {
            wreck.transform.SetParent(wreckFolder.transform, false);
            wreck.transform.localPosition = new Vector3(45f, -1.8f, -48f);
            wreck.transform.localRotation = Quaternion.Euler(22f, -55f, 20f); // tilted half-sunken
            wreck.transform.localScale = Vector3.one * 1.15f;
        }

        // === 4. PIRATE HARBOR EXPANSION & LIGHTHOUSE ON LEFT DOCKS ===
        GameObject harborFolder = new GameObject("Harbor_Expansion_Lighthouse");
        harborFolder.transform.SetParent(landmarksFolder.transform, false);

        // Extended stilt docks reaching outwards to the left
        Vector3 dockBase = new Vector3(-25f, 1.2f, -15f);
        for (int i = 0; i < 5; i++)
        {
            GameObject d = LoadPrefab("Buildings/SM_Bld_Dock_02.prefab");
            if (d != null)
            {
                d.transform.SetParent(harborFolder.transform, false);
                d.transform.localPosition = dockBase + new Vector3(-12f * (i + 1), 0, -4f * (i + 1));
                d.transform.localRotation = Quaternion.Euler(0, -20f, 0);
            }
        }

        // Shanty Tavern & Shop along the extended pier
        GameObject shanty1 = LoadPrefab("Buildings/SM_Bld_Shanty_Preset_Bar_01.prefab");
        if (shanty1 != null)
        {
            shanty1.transform.SetParent(harborFolder.transform, false);
            shanty1.transform.localPosition = dockBase + new Vector3(-35f, 0, -6f);
            shanty1.transform.localRotation = Quaternion.Euler(0, -15f, 0);
        }

        GameObject shanty2 = LoadPrefab("Buildings/SM_Bld_Shanty_Preset_07.prefab");
        if (shanty2 != null)
        {
            shanty2.transform.SetParent(harborFolder.transform, false);
            shanty2.transform.localPosition = dockBase + new Vector3(-55f, 0, -12f);
            shanty2.transform.localRotation = Quaternion.Euler(0, 10f, 0);
        }

        // Iconic Round Stone Lighthouse / Watchtower at the outer harbor tip
        Vector3 lhPos = dockBase + new Vector3(-75f, -0.8f, -18f);
        GameObject lh1 = LoadPrefab("Buildings/SM_Bld_Fort_Base_Circle_01.prefab");
        if (lh1 != null)
        {
            lh1.transform.SetParent(harborFolder.transform, false);
            lh1.transform.localPosition = lhPos;
            lh1.transform.localScale = new Vector3(1.3f, 1.5f, 1.3f);
        }

        GameObject lh2 = LoadPrefab("Buildings/SM_Bld_Fort_Base_Circle_02.prefab");
        if (lh2 != null)
        {
            lh2.transform.SetParent(harborFolder.transform, false);
            lh2.transform.localPosition = lhPos + new Vector3(0, 6f, 0);
            lh2.transform.localScale = new Vector3(1.2f, 1.4f, 1.2f);

            // Shanty Roof on lighthouse
            GameObject lhRoof = LoadPrefab("Buildings/SM_Bld_Cuba_Roof_01.prefab");
            if (lhRoof != null)
            {
                lhRoof.transform.SetParent(lh2.transform, false);
                lhRoof.transform.localPosition = new Vector3(0, 4.5f, 0);
                lhRoof.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
            }

            // Pirate Skull Flag hanging
            GameObject flag = LoadPrefab("Vehicles/SM_Flag_Pirate_01.prefab");
            if (flag != null)
            {
                flag.transform.SetParent(lh2.transform, false);
                flag.transform.localPosition = new Vector3(0, 6f, 0);
                flag.transform.localScale = Vector3.one * 1.2f;
            }
        }

        // === 5. FOREGROUND WATCHTOWER SAND ISLETS ===
        GameObject isletsFolder = new GameObject("Foreground_Watchtower_Islets");
        isletsFolder.transform.SetParent(landmarksFolder.transform, false);

        // Center-Front Islet with Watchtower
        Vector3 islet1Pos = new Vector3(10f, -0.5f, -65f);
        GameObject b1 = LoadPrefab("Environments/SM_Env_Beach_06.prefab");
        if (b1 != null)
        {
            b1.transform.SetParent(isletsFolder.transform, false);
            b1.transform.localPosition = islet1Pos;
            b1.transform.localScale = new Vector3(1.5f, 1f, 1.5f);
        }

        GameObject twr1 = LoadPrefab("Buildings/SM_Bld_Rickety_Tower_03.prefab");
        if (twr1 != null)
        {
            twr1.transform.SetParent(isletsFolder.transform, false);
            twr1.transform.localPosition = islet1Pos + new Vector3(0, 0.5f, 0);
            twr1.transform.localRotation = Quaternion.Euler(0, 20f, 0);
        }

        // Palm trees on islet
        GameObject p1 = LoadPrefab("Environments/SM_Env_PalmTree_01.prefab");
        if (p1 != null)
        {
            p1.transform.SetParent(isletsFolder.transform, false);
            p1.transform.localPosition = islet1Pos + new Vector3(-3f, 0.5f, 2f);
        }

        // Left-Front Islet with Watchtower & Pier
        Vector3 islet2Pos = new Vector3(-35f, -0.5f, -60f);
        GameObject b2 = LoadPrefab("Environments/SM_Env_Beach_06.prefab");
        if (b2 != null)
        {
            b2.transform.SetParent(isletsFolder.transform, false);
            b2.transform.localPosition = islet2Pos;
            b2.transform.localScale = new Vector3(1.4f, 1f, 1.4f);
        }

        GameObject twr2 = LoadPrefab("Buildings/SM_Bld_Rickety_Tower_03.prefab");
        if (twr2 != null)
        {
            twr2.transform.SetParent(isletsFolder.transform, false);
            twr2.transform.localPosition = islet2Pos + new Vector3(0, 0.5f, 0);
            twr2.transform.localRotation = Quaternion.Euler(0, -35f, 0);
        }

        // === 6. TROPICAL LIGHTING & ATMOSPHERE ===
        GameObject sunGo = GameObject.Find("Directional Light");
        if (sunGo != null)
        {
            Light sun = sunGo.GetComponent<Light>();
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, 35f, 0f); // Warm sun shining down from front-left
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.48f, 0.68f, 0.88f);
        RenderSettings.ambientEquatorColor = new Color(0.35f, 0.52f, 0.70f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.28f, 0.38f);
        RenderSettings.fog = false;

        // === 7. SHOWCASE CAMERA (Aligned to Promo Angle 2) ===
        Renderer[] allRends = fortGo.GetComponentsInChildren<Renderer>();
        Bounds b = allRends[0].bounds;
        for (int i = 1; i < allRends.Length; i++)
            b.Encapsulate(allRends[i].bounds);

        Debug.Log($"Masterpiece Island bounds: center={b.center}, size={b.size}");

        // Angle 2: angle = 2 * 45 deg = 90 deg = (Mathf.Cos(PI/2)*dist, height, Mathf.Sin(PI/2)*dist)
        float dist = b.size.magnitude * 0.82f;
        float height = b.size.y * 0.95f + 18f;
        float angleRad = 90f * Mathf.Deg2Rad;

        Vector3 camPos = b.center + new Vector3(Mathf.Cos(angleRad) * dist, height, Mathf.Sin(angleRad) * dist);

        GameObject camGo = GameObject.Find("Main Camera");
        if (camGo == null)
        {
            camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
        }
        Camera cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.38f, 0.66f, 0.90f); // Vibrant tropical sky
        cam.fieldOfView = 29f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 2000f;

        camGo.transform.position = camPos;
        camGo.transform.LookAt(b.center + new Vector3(0, 2f, 0));

        // === 8. RENDER SCREENSHOT ===
        RenderTexture rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();

        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes("capture_authentic_promo.png", bytes);
        Debug.Log("Rendered capture_authentic_promo.png successfully!");

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);

        // === 9. SAVE TO SampleScene.unity ===
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Project/Scenes/SampleScene.unity");
        Debug.Log("Saved to Assets/Project/Scenes/SampleScene.unity!");
    }
}
