using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class FinalMasterpieceIsland
{
    private static GameObject LoadPrefab(string relativePath)
    {
        string fullPath = "Assets/PolygonPirates/Prefabs/" + relativePath;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
        if (prefab == null)
        {
            Debug.LogWarning("Could not load prefab: " + fullPath);
            return null;
        }
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    }

    public static void Build()
    {
        EditorSceneManager.OpenScene("Assets/PolygonPirates/Scenes/Demo_Main.unity");

        GameObject fortGo = GameObject.Find("Fort");
        if (fortGo == null)
        {
            Debug.LogError("Fort not found!");
            return;
        }

        // Clean out distant clutter
        string[] toDelete = new string[] { "Clouds", "Shanty", "BackgroundIslands", "Shipwreck", "Mangrove", "Havana", "SmallIslands", "Mansion", "Boats", "SeaFloor" };
        foreach (string name in toDelete)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null) Object.DestroyImmediate(obj);
        }

        fortGo.name = "[Map] Đảo Hải Tặc Kỳ Bí_Concept";

        // Add MapRoot if available
        System.Type mapRootType = System.Type.GetType("MapStudio.Core.MapRoot, Assembly-CSharp");
        if (mapRootType != null && fortGo.GetComponent(mapRootType) == null)
        {
            fortGo.AddComponent(mapRootType);
        }

        // Parent folder for our iconic promo additions
        GameObject additions = new GameObject("00_Promo_Art_Additions");
        additions.transform.SetParent(fortGo.transform, false);

        // === 1. SUSPENSION ROPE BRIDGES ===
        GameObject bridgeFolder = new GameObject("Suspension_Bridges");
        bridgeFolder.transform.SetParent(additions.transform, false);

        // Left Bridge: connecting upper terrace wall (-155, 17, -150) to left high peak (-132, 21, -175)
        Vector3 leftStart = new Vector3(-155f, 17.5f, -150f);
        Vector3 leftEnd = new Vector3(-132f, 21.0f, -175f);
        int segs = 4;
        for (int i = 0; i < segs; i++)
        {
            float t = (i + 0.5f) / segs;
            Vector3 p = Vector3.Lerp(leftStart, leftEnd, t);
            p.y -= Mathf.Sin(t * Mathf.PI) * 1.0f; // catenary sag

            GameObject br = LoadPrefab("Buildings/SM_Bld_Dock_Bridge_01.prefab");
            if (br != null)
            {
                br.transform.SetParent(bridgeFolder.transform, false);
                br.transform.localPosition = p;
                br.transform.localRotation = Quaternion.LookRotation(leftEnd - leftStart);
            }
        }

        // Left Peak Watchtower Shack
        GameObject leftOutpost = LoadPrefab("Buildings/SM_Bld_Rickety_Tower_03.prefab");
        if (leftOutpost != null)
        {
            leftOutpost.transform.SetParent(bridgeFolder.transform, false);
            leftOutpost.transform.localPosition = leftEnd + new Vector3(0, -1.0f, 0);
            leftOutpost.transform.localRotation = Quaternion.Euler(0, 45, 0);
        }

        // Right Bridge: connecting fortress battlement (-180, 18, -135) to right high peak (-200, 22, -105)
        Vector3 rightStart = new Vector3(-178f, 17.5f, -135f);
        Vector3 rightEnd = new Vector3(-198f, 21.5f, -108f);
        for (int i = 0; i < segs; i++)
        {
            float t = (i + 0.5f) / segs;
            Vector3 p = Vector3.Lerp(rightStart, rightEnd, t);
            p.y -= Mathf.Sin(t * Mathf.PI) * 1.0f;

            GameObject br = LoadPrefab("Buildings/SM_Bld_Dock_Bridge_01.prefab");
            if (br != null)
            {
                br.transform.SetParent(bridgeFolder.transform, false);
                br.transform.localPosition = p;
                br.transform.localRotation = Quaternion.LookRotation(rightEnd - rightStart);
            }
        }

        // Right Peak Outpost Shack
        GameObject rightOutpost = LoadPrefab("Buildings/SM_Bld_Shanty_Preset_01.prefab");
        if (rightOutpost != null)
        {
            rightOutpost.transform.SetParent(bridgeFolder.transform, false);
            rightOutpost.transform.localPosition = rightEnd + new Vector3(0, -0.8f, 0);
            rightOutpost.transform.localRotation = Quaternion.Euler(0, -50, 0);
            rightOutpost.transform.localScale = Vector3.one * 0.85f;
        }

        // === 2. STONEHENGE RUINS ON RIGHT CLIFF ===
        GameObject hengeFolder = new GameObject("Stonehenge_Ruins");
        hengeFolder.transform.SetParent(additions.transform, false);

        Vector3 hengeCenter = new Vector3(-185f, 16.5f, -85f);
        float radius = 7.0f;
        int stoneCount = 10;
        for (int i = 0; i < stoneCount; i++)
        {
            float ang = (i * 360f / stoneCount) * Mathf.Deg2Rad;
            Vector3 pos = hengeCenter + new Vector3(Mathf.Cos(ang) * radius, 0, Mathf.Sin(ang) * radius);

            GameObject upright = LoadPrefab("Props/SM_Prop_Pillar_01.prefab");
            if (upright != null)
            {
                upright.transform.SetParent(hengeFolder.transform, false);
                upright.transform.localPosition = pos;
                upright.transform.localRotation = Quaternion.Euler(0, i * 36f, 0);
                upright.transform.localScale = new Vector3(1.1f, 1.3f, 1.1f);
            }

            if (i % 2 == 0)
            {
                float nextAng = ((i + 1) * 360f / stoneCount) * Mathf.Deg2Rad;
                Vector3 nextPos = hengeCenter + new Vector3(Mathf.Cos(nextAng) * radius, 0, Mathf.Sin(nextAng) * radius);
                Vector3 lintelPos = (pos + nextPos) * 0.5f + new Vector3(0, 3.5f, 0);

                GameObject lintel = LoadPrefab("Props/SM_Prop_Pillar_01.prefab");
                if (lintel != null)
                {
                    lintel.transform.SetParent(hengeFolder.transform, false);
                    lintel.transform.localPosition = lintelPos;
                    lintel.transform.localRotation = Quaternion.LookRotation(nextPos - pos) * Quaternion.Euler(90, 0, 0);
                    lintel.transform.localScale = new Vector3(0.9f, 1.1f, 0.9f);
                }
            }
        }

        // Wooden path descending from Stonehenge down to the beach
        Vector3 pathStart = hengeCenter + new Vector3(3f, -1f, 3f);
        Vector3 pathEnd = new Vector3(-168f, 1.5f, -75f);
        for (int i = 0; i < 4; i++)
        {
            float t = (i + 0.5f) / 4f;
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
        wreckFolder.transform.SetParent(additions.transform, false);

        GameObject wreck = LoadPrefab("Props/SM_Prop_Shipwreck_02.prefab");
        if (wreck == null) wreck = LoadPrefab("Props/SM_Prop_Shipwreck_01.prefab");
        if (wreck != null)
        {
            wreck.transform.SetParent(wreckFolder.transform, false);
            wreck.transform.localPosition = new Vector3(-155f, -1.2f, -65f);
            wreck.transform.localRotation = Quaternion.Euler(20f, -45f, 18f); // half-submerged tilt
            wreck.transform.localScale = Vector3.one * 1.25f;
        }

        // === 4. EXTENDED HARBOR & LIGHTHOUSE ON LEFT PIER ===
        GameObject harborFolder = new GameObject("Harbor_Expansion_Lighthouse");
        harborFolder.transform.SetParent(additions.transform, false);

        Vector3 dockTip = new Vector3(-100f, -4.5f, -165f);
        for (int i = 0; i < 4; i++)
        {
            GameObject d = LoadPrefab("Buildings/SM_Bld_Dock_02.prefab");
            if (d != null)
            {
                d.transform.SetParent(harborFolder.transform, false);
                d.transform.localPosition = dockTip + new Vector3(6f * (i + 1), 0, -6f * (i + 1));
                d.transform.localRotation = Quaternion.Euler(0, -45f, 0);
            }
        }

        // Slender Stone Lighthouse Tower at harbor outer point
        Vector3 lhPos = dockTip + new Vector3(28f, -2.5f, -28f);
        GameObject lh1 = LoadPrefab("Buildings/SM_Bld_Fort_Base_Circle_01.prefab");
        if (lh1 != null)
        {
            lh1.transform.SetParent(harborFolder.transform, false);
            lh1.transform.localPosition = lhPos;
            lh1.transform.localScale = new Vector3(0.38f, 1.2f, 0.38f); // slender tower base
        }

        GameObject lh2 = LoadPrefab("Buildings/SM_Bld_Fort_Base_Circle_02.prefab");
        if (lh2 != null)
        {
            lh2.transform.SetParent(harborFolder.transform, false);
            lh2.transform.localPosition = lhPos + new Vector3(0, 5.0f, 0);
            lh2.transform.localScale = new Vector3(0.35f, 1.1f, 0.35f);

            GameObject lhRoof = LoadPrefab("Buildings/SM_Bld_Cuba_Roof_01.prefab");
            if (lhRoof != null)
            {
                lhRoof.transform.SetParent(lh2.transform, false);
                lhRoof.transform.localPosition = new Vector3(0, 4.0f, 0);
                lhRoof.transform.localScale = Vector3.one * 0.45f;
            }

            GameObject flag = LoadPrefab("Vehicles/SM_Flag_Pirate_01.prefab");
            if (flag != null)
            {
                flag.transform.SetParent(lh2.transform, false);
                flag.transform.localPosition = new Vector3(0, 5.5f, 0);
                flag.transform.localScale = Vector3.one * 1.0f;
            }
        }

        // Shanty tavern on the dock
        GameObject tavern = LoadPrefab("Buildings/SM_Bld_Shanty_Preset_Bar_01.prefab");
        if (tavern != null)
        {
            tavern.transform.SetParent(harborFolder.transform, false);
            tavern.transform.localPosition = dockTip + new Vector3(14f, 0.2f, -14f);
            tavern.transform.localRotation = Quaternion.Euler(0, -45f, 0);
            tavern.transform.localScale = Vector3.one * 0.9f;
        }

        // === 5. FOREGROUND WATCHTOWER ISLETS ===
        GameObject isletsFolder = new GameObject("Foreground_Islets");
        isletsFolder.transform.SetParent(additions.transform, false);

        // Center-front islet with watchtower & burning brazier
        Vector3 islet1Pos = new Vector3(-138f, -0.6f, -95f);
        GameObject b1 = LoadPrefab("Environments/SM_Env_Beach_06.prefab");
        if (b1 != null)
        {
            b1.transform.SetParent(isletsFolder.transform, false);
            b1.transform.localPosition = islet1Pos;
            b1.transform.localScale = new Vector3(1.3f, 1f, 1.3f);
        }

        GameObject twr1 = LoadPrefab("Buildings/SM_Bld_Rickety_Tower_03.prefab");
        if (twr1 != null)
        {
            twr1.transform.SetParent(isletsFolder.transform, false);
            twr1.transform.localPosition = islet1Pos + new Vector3(0, 0.5f, 0);
            twr1.transform.localRotation = Quaternion.Euler(0, 20f, 0);
        }

        // Palm trees on islet
        GameObject p1 = LoadPrefab("Environments/SM_Env_PalmTree_02.prefab");
        if (p1 != null)
        {
            p1.transform.SetParent(isletsFolder.transform, false);
            p1.transform.localPosition = islet1Pos + new Vector3(-3f, 0.5f, 2f);
        }

        // Right-front islet in the turquoise water
        Vector3 islet2Pos = new Vector3(-175f, -0.6f, -48f);
        GameObject b2 = LoadPrefab("Environments/SM_Env_Beach_06.prefab");
        if (b2 != null)
        {
            b2.transform.SetParent(isletsFolder.transform, false);
            b2.transform.localPosition = islet2Pos;
            b2.transform.localScale = new Vector3(1.2f, 1f, 1.2f);
        }

        GameObject twr2 = LoadPrefab("Buildings/SM_Bld_Rickety_Tower_03.prefab");
        if (twr2 != null)
        {
            twr2.transform.SetParent(isletsFolder.transform, false);
            twr2.transform.localPosition = islet2Pos + new Vector3(0, 0.5f, 0);
            twr2.transform.localRotation = Quaternion.Euler(0, -35f, 0);
        }

        // === 6. PIRATE SKULL FLAGS ON FORTRESS KEEP TOWERS ===
        GameObject flag1 = LoadPrefab("Vehicles/SM_Flag_Pirate_01.prefab");
        if (flag1 != null)
        {
            flag1.transform.SetParent(additions.transform, false);
            flag1.transform.localPosition = new Vector3(-172f, 38f, -156f);
            flag1.transform.localScale = Vector3.one * 1.3f;
        }

        GameObject flag2 = LoadPrefab("Vehicles/SM_Flag_Pirate_01.prefab");
        if (flag2 != null)
        {
            flag2.transform.SetParent(additions.transform, false);
            flag2.transform.localPosition = new Vector3(-184f, 38f, -106f);
            flag2.transform.localScale = Vector3.one * 1.3f;
        }

        // === 7. LIGHTING & ENVIRONMENT ===
        GameObject sunGo = GameObject.Find("Directional Light");
        if (sunGo != null)
        {
            Light sun = sunGo.GetComponent<Light>();
            sun.color = new Color(1f, 0.97f, 0.90f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            // Warm golden sunlight illuminating the front facade
            sunGo.transform.rotation = Quaternion.Euler(46f, 145f, 0f);
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.50f, 0.70f, 0.92f);
        RenderSettings.ambientEquatorColor = new Color(0.38f, 0.55f, 0.72f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.30f, 0.40f);
        RenderSettings.fog = false;

        // === 8. SHOWCASE CAMERA ===
        GameObject camGo = GameObject.Find("Main Camera");
        if (camGo == null)
        {
            camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
        }
        Camera cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.40f, 0.68f, 0.90f);
        cam.fieldOfView = 35f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 2000f;

        Vector3 target = new Vector3(-172f, 10f, -112f);
        Vector3 camPos = target + new Vector3(98f, 95f, 180f);
        camGo.transform.position = camPos;
        camGo.transform.LookAt(target);

        // Render verification snapshot
        RenderTexture rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();

        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes("capture_final_masterpiece.png", bytes);
        Debug.Log("Masterpiece snapshot written to capture_final_masterpiece.png!");

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);

        // === 9. SAVE SCENE TO SampleScene.unity ===
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Project/Scenes/SampleScene.unity");
        Debug.Log("Saved scene to Assets/Project/Scenes/SampleScene.unity successfully!");
    }
}
