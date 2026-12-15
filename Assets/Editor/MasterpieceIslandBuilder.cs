using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;

public class MasterpieceIslandBuilder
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

    public static void BuildAndCapture()
    {
        // 1. Open or create a clean scene
        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene("Assets/Project/Scenes/SampleScene.unity");

        // Clear all existing root objects in SampleScene
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject r in roots)
        {
            Object.DestroyImmediate(r);
        }

        // Master Root GameObject
        GameObject islandRoot = new GameObject("[Map] Đảo Hải Tặc Kỳ Bí_Concept");
        islandRoot.transform.position = Vector3.zero;

        // 2. Setup Lighting & Environment
        GameObject sunGo = new GameObject("Directional Light");
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.96f, 0.88f); // Warm tropical sunlight
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sunGo.transform.rotation = Quaternion.Euler(42f, -48f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.48f, 0.65f, 0.85f);
        RenderSettings.ambientEquatorColor = new Color(0.35f, 0.50f, 0.65f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.28f, 0.35f);
        RenderSettings.fog = false;

        // 3. Central Mountain & Rock Base
        GameObject mountainFolder = new GameObject("01_Mountain_Terrain");
        mountainFolder.transform.SetParent(islandRoot.transform);

        // Core rock massif
        Vector3[] hugeRockPositions = new Vector3[]
        {
            new Vector3(0, -2, 0),
            new Vector3(8, 4, -4),
            new Vector3(-8, 3, -6),
            new Vector3(-6, 2, 8),
            new Vector3(10, 2, 6),
            new Vector3(0, 10, 0),
            new Vector3(4, 14, 2),
            new Vector3(-4, 13, -2),
            // High Left Spire Peak
            new Vector3(-48, 0, 5),
            new Vector3(-48, 12, 5),
            // High Right Spire Peak
            new Vector3(46, 0, 8),
            new Vector3(46, 12, 8),
            // Right Stonehenge Cliff Massif
            new Vector3(80, -2, 25),
            new Vector3(85, 8, 25),
            new Vector3(92, 14, 22),
            new Vector3(75, 4, 30)
        };

        Vector3[] hugeRockRotations = new Vector3[]
        {
            new Vector3(0, 0, 0),
            new Vector3(-5, 45, 10),
            new Vector3(5, -60, -5),
            new Vector3(-10, 120, 5),
            new Vector3(5, -135, -5),
            new Vector3(0, 30, 0),
            new Vector3(-5, -45, 5),
            new Vector3(5, 75, -5),
            // Left Spire
            new Vector3(0, 20, 5),
            new Vector3(5, 80, -5),
            // Right Spire
            new Vector3(0, -35, -5),
            new Vector3(-5, 60, 5),
            // Stonehenge Cliff
            new Vector3(0, 45, 0),
            new Vector3(-5, 15, 5),
            new Vector3(0, -30, 0),
            new Vector3(5, 60, -5)
        };

        Vector3[] hugeRockScales = new Vector3[]
        {
            new Vector3(2.5f, 2.5f, 2.5f),
            new Vector3(2.0f, 2.2f, 2.0f),
            new Vector3(2.2f, 2.0f, 2.2f),
            new Vector3(2.0f, 2.2f, 2.0f),
            new Vector3(2.2f, 2.0f, 2.2f),
            new Vector3(2.0f, 2.0f, 2.0f),
            new Vector3(1.8f, 2.2f, 1.8f),
            new Vector3(1.8f, 2.0f, 1.8f),
            // Left Spire (tall and steep)
            new Vector3(1.5f, 2.8f, 1.5f),
            new Vector3(1.2f, 2.5f, 1.2f),
            // Right Spire
            new Vector3(1.5f, 2.8f, 1.5f),
            new Vector3(1.2f, 2.5f, 1.2f),
            // Stonehenge Cliff
            new Vector3(2.5f, 2.2f, 2.5f),
            new Vector3(2.2f, 2.2f, 2.2f),
            new Vector3(2.0f, 2.0f, 2.0f),
            new Vector3(2.0f, 2.0f, 2.0f)
        };

        for (int i = 0; i < hugeRockPositions.Length; i++)
        {
            GameObject r = LoadPrefab("Environments/SM_Env_Rock_Huge_01.prefab");
            if (r != null)
            {
                r.transform.SetParent(mountainFolder.transform);
                r.transform.position = hugeRockPositions[i];
                r.transform.rotation = Quaternion.Euler(hugeRockRotations[i]);
                r.transform.localScale = hugeRockScales[i];
            }
        }

        // Beach rim along the central mountain
        GameObject beachFolder = new GameObject("02_Beaches");
        beachFolder.transform.SetParent(islandRoot.transform);

        Vector3[] beachPos = new Vector3[]
        {
            new Vector3(-25, 0, -22),
            new Vector3(0, 0, -28),
            new Vector3(25, 0, -24),
            new Vector3(-45, 0, -15),
            new Vector3(-65, 0, -5),
            new Vector3(50, 0, -10),
            new Vector3(70, 0, 5),
            new Vector3(35, 0, 35),
            new Vector3(-20, 0, 32),
            // Lagoon Beach
            new Vector3(55, 0, 10),
            new Vector3(65, 0, 15)
        };

        for (int i = 0; i < beachPos.Length; i++)
        {
            string bType = (i % 2 == 0) ? "Environments/SM_Env_Beach_06.prefab" : "Environments/SM_Env_Beach_03.prefab";
            GameObject b = LoadPrefab(bType);
            if (b != null)
            {
                b.transform.SetParent(beachFolder.transform);
                b.transform.position = beachPos[i];
                b.transform.rotation = Quaternion.Euler(0, i * 35f, 0);
                b.transform.localScale = new Vector3(1.3f, 1f, 1.3f);
            }
        }

        // 4. Pirate Fortress Crown (Center Summit)
        GameObject fortressFolder = new GameObject("03_Pirate_Fortress");
        fortressFolder.transform.SetParent(islandRoot.transform);

        float fortBaseY = 20f;
        Vector3 fortCenter = new Vector3(0, fortBaseY, 0);

        // Main Entrance Gate & Facade
        GameObject gate = LoadPrefab("Buildings/SM_Bld_Fort_Door_04.prefab");
        if (gate != null)
        {
            gate.transform.SetParent(fortressFolder.transform);
            gate.transform.position = fortCenter + new Vector3(0, 0, -10);
            gate.transform.rotation = Quaternion.Euler(0, 0, 0);
        }

        // Front Grand Stone Stairs descending to the terrace
        GameObject stairs = LoadPrefab("Buildings/SM_Bld_Fort_Stairs_01.prefab");
        if (stairs != null)
        {
            stairs.transform.SetParent(fortressFolder.transform);
            stairs.transform.position = fortCenter + new Vector3(0, -3.5f, -15);
            stairs.transform.rotation = Quaternion.Euler(0, 0, 0);
            stairs.transform.localScale = new Vector3(1.3f, 1.3f, 1.3f);
        }

        // Fortress Corner Towers
        Vector3[] towerOffsets = new Vector3[]
        {
            new Vector3(-12, 0, -10),
            new Vector3(12, 0, -10),
            new Vector3(-12, 2, 10),
            new Vector3(12, 2, 10),
            // High Center Keep Towers
            new Vector3(-5, 6, 4),
            new Vector3(5, 6, 4)
        };

        for (int i = 0; i < towerOffsets.Length; i++)
        {
            GameObject twr = LoadPrefab("Buildings/SM_Bld_Fort_Tower_01.prefab");
            if (twr != null)
            {
                twr.transform.SetParent(fortressFolder.transform);
                twr.transform.position = fortCenter + towerOffsets[i];
                twr.transform.rotation = Quaternion.Euler(0, i * 45f, 0);

                // Add Room / Top battlements
                GameObject room = LoadPrefab("Buildings/SM_Bld_Fort_Tower_Room_01.prefab");
                if (room != null)
                {
                    room.transform.SetParent(twr.transform);
                    room.transform.localPosition = new Vector3(0, 6f, 0);
                    room.transform.localRotation = Quaternion.identity;
                }

                // Add Pirate Skull Flag on high towers
                if (i >= 4)
                {
                    GameObject flag = LoadPrefab("Vehicles/SM_Flag_Pirate_01.prefab");
                    if (flag != null)
                    {
                        flag.transform.SetParent(twr.transform);
                        flag.transform.localPosition = new Vector3(0, 11f, 0);
                        flag.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
                    }
                }
            }
        }

        // Fortress Walls connecting towers
        Vector3[] wallOffsets = new Vector3[]
        {
            new Vector3(-12, 0, 0),
            new Vector3(12, 0, 0),
            new Vector3(0, 2, 10),
            new Vector3(-6, 0, -10),
            new Vector3(6, 0, -10)
        };

        Vector3[] wallRots = new Vector3[]
        {
            new Vector3(0, 90, 0),
            new Vector3(0, 90, 0),
            new Vector3(0, 0, 0),
            new Vector3(0, 0, 0),
            new Vector3(0, 0, 0)
        };

        for (int i = 0; i < wallOffsets.Length; i++)
        {
            GameObject wall = LoadPrefab("Buildings/SM_Bld_Fort_Wall_01.prefab");
            if (wall != null)
            {
                wall.transform.SetParent(fortressFolder.transform);
                wall.transform.position = fortCenter + wallOffsets[i];
                wall.transform.rotation = Quaternion.Euler(wallRots[i]);
            }
        }

        // Cannons along the front fortress battlement
        Vector3[] cannonOffsets = new Vector3[]
        {
            new Vector3(-8, 1f, -10),
            new Vector3(8, 1f, -10),
            new Vector3(-13, 1f, -6),
            new Vector3(13, 1f, -6)
        };

        for (int i = 0; i < cannonOffsets.Length; i++)
        {
            GameObject c = LoadPrefab("Props/SM_Prop_Cannon_01.prefab");
            if (c != null)
            {
                c.transform.SetParent(fortressFolder.transform);
                c.transform.position = fortCenter + cannonOffsets[i];
                c.transform.rotation = Quaternion.Euler(0, 180 + (i < 2 ? 0 : (i == 2 ? -45 : 45)), 0);
            }
        }

        // 5. Left & Right Suspension Bridges & High Spire Outposts
        GameObject bridgeFolder = new GameObject("04_Suspension_Bridges");
        bridgeFolder.transform.SetParent(islandRoot.transform);

        // Left Suspension Bridge (spans from fort (-14, 21, 0) to left spire (-46, 24, 5))
        Vector3 leftBridgeStart = fortCenter + new Vector3(-13, 0.5f, 0);
        Vector3 leftBridgeEnd = new Vector3(-46, 24, 5);
        int bridgeSegs = 4;
        for (int i = 0; i < bridgeSegs; i++)
        {
            float t = (i + 0.5f) / bridgeSegs;
            Vector3 pos = Vector3.Lerp(leftBridgeStart, leftBridgeEnd, t);
            // subtle catenary sag
            pos.y -= Mathf.Sin(t * Mathf.PI) * 1.5f;

            GameObject br = LoadPrefab("Buildings/SM_Bld_Dock_Bridge_01.prefab");
            if (br != null)
            {
                br.transform.SetParent(bridgeFolder.transform);
                br.transform.position = pos;
                br.transform.rotation = Quaternion.LookRotation(leftBridgeEnd - leftBridgeStart);
            }
        }

        // Left Spire Wooden Lookout Platform / Tower
        GameObject leftTower = LoadPrefab("Buildings/SM_Bld_Rickety_Tower_03.prefab");
        if (leftTower != null)
        {
            leftTower.transform.SetParent(bridgeFolder.transform);
            leftTower.transform.position = leftBridgeEnd + new Vector3(0, -1f, 0);
            leftTower.transform.rotation = Quaternion.Euler(0, 30, 0);
        }

        // Right Suspension Bridge (spans from fort (13, 21, 0) to right spire (46, 24, 8))
        Vector3 rightBridgeStart = fortCenter + new Vector3(13, 0.5f, 0);
        Vector3 rightBridgeEnd = new Vector3(45, 24, 7);
        for (int i = 0; i < bridgeSegs; i++)
        {
            float t = (i + 0.5f) / bridgeSegs;
            Vector3 pos = Vector3.Lerp(rightBridgeStart, rightBridgeEnd, t);
            pos.y -= Mathf.Sin(t * Mathf.PI) * 1.5f;

            GameObject br = LoadPrefab("Buildings/SM_Bld_Dock_Bridge_01.prefab");
            if (br != null)
            {
                br.transform.SetParent(bridgeFolder.transform);
                br.transform.position = pos;
                br.transform.rotation = Quaternion.LookRotation(rightBridgeEnd - rightBridgeStart);
            }
        }

        // Right Spire Wooden Outpost Shack with roof
        GameObject rightOutpost = LoadPrefab("Buildings/SM_Bld_Shanty_Preset_01.prefab");
        if (rightOutpost != null)
        {
            rightOutpost.transform.SetParent(bridgeFolder.transform);
            rightOutpost.transform.position = rightBridgeEnd + new Vector3(0, -0.5f, 0);
            rightOutpost.transform.rotation = Quaternion.Euler(0, -60, 0);
            rightOutpost.transform.localScale = new Vector3(0.85f, 0.85f, 0.85f);
        }

        // 6. Right Cliff Megalithic Stonehenge Ruins & Descending Path
        GameObject stonehengeFolder = new GameObject("05_Stonehenge_Ruins");
        stonehengeFolder.transform.SetParent(islandRoot.transform);

        Vector3 hengeCenter = new Vector3(88, 22, 24);
        float hengeRadius = 9f;
        int stoneCount = 10;
        for (int i = 0; i < stoneCount; i++)
        {
            float angle = (i * 360f / stoneCount) * Mathf.Deg2Rad;
            Vector3 stonePos = hengeCenter + new Vector3(Mathf.Cos(angle) * hengeRadius, 0, Mathf.Sin(angle) * hengeRadius);

            GameObject upright = LoadPrefab("Props/SM_Prop_Pillar_01.prefab");
            if (upright != null)
            {
                upright.transform.SetParent(stonehengeFolder.transform);
                upright.transform.position = stonePos;
                upright.transform.rotation = Quaternion.Euler(0, i * 36f, 0);
                upright.transform.localScale = new Vector3(1.3f, 1.4f, 1.3f);
            }

            // Top lintel stone spanning pairs of pillars
            if (i % 2 == 0)
            {
                float nextAngle = ((i + 1) * 360f / stoneCount) * Mathf.Deg2Rad;
                Vector3 nextPos = hengeCenter + new Vector3(Mathf.Cos(nextAngle) * hengeRadius, 0, Mathf.Sin(nextAngle) * hengeRadius);
                Vector3 lintelPos = (stonePos + nextPos) * 0.5f + new Vector3(0, 3.8f, 0);

                GameObject lintel = LoadPrefab("Props/SM_Prop_Pillar_01.prefab");
                if (lintel != null)
                {
                    lintel.transform.SetParent(stonehengeFolder.transform);
                    lintel.transform.position = lintelPos;
                    lintel.transform.rotation = Quaternion.LookRotation(nextPos - stonePos) * Quaternion.Euler(90, 0, 0);
                    lintel.transform.localScale = new Vector3(1.0f, 1.2f, 1.0f);
                }
            }
        }

        // Descending wooden walkway from Stonehenge down to the beach
        Vector3 pathStart = hengeCenter + new Vector3(-6, -1, -5);
        Vector3 pathEnd = new Vector3(65, 3, 5);
        int pathSteps = 5;
        for (int i = 0; i < pathSteps; i++)
        {
            float t = (i + 0.5f) / pathSteps;
            Vector3 p = Vector3.Lerp(pathStart, pathEnd, t);
            GameObject bridge = LoadPrefab("Buildings/SM_Bld_Dock_Bridge_01.prefab");
            if (bridge != null)
            {
                bridge.transform.SetParent(stonehengeFolder.transform);
                bridge.transform.position = p;
                bridge.transform.rotation = Quaternion.LookRotation(pathEnd - pathStart);
            }
        }

        // 7. Sunken Shipwreck in the Lagoon & Natural Rock Arch
        GameObject lagoonFolder = new GameObject("06_Lagoon_Shipwreck");
        lagoonFolder.transform.SetParent(islandRoot.transform);

        // Half-submerged tilted pirate shipwreck
        GameObject wreck = LoadPrefab("Vehicles/SM_Veh_Boat_Medium_01_Hull_Attachments.prefab");
        if (wreck != null)
        {
            wreck.transform.SetParent(lagoonFolder.transform);
            wreck.transform.position = new Vector3(56, -1.8f, -2);
            wreck.transform.rotation = Quaternion.Euler(22f, -40f, 18f); // tilted sinking angle
            wreck.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
        }

        // Natural Sea Rock Arch (far right)
        GameObject arch = LoadPrefab("Environments/SM_Env_Rock_Arch_01.prefab");
        if (arch != null)
        {
            arch.transform.SetParent(lagoonFolder.transform);
            arch.transform.position = new Vector3(88, -2f, -14);
            arch.transform.rotation = Quaternion.Euler(0, 35f, 0);
            arch.transform.localScale = new Vector3(1.4f, 1.4f, 1.4f);
        }

        // 8. Left Waterfront: Pirate Shanty Harbor, Docks & Lighthouse
        GameObject harborFolder = new GameObject("07_Pirate_Harbor_Docks");
        harborFolder.transform.SetParent(islandRoot.transform);

        // Main stilt dock spine extending out from the beach
        Vector3 dockRootPos = new Vector3(-35, 1.2f, -18);
        Vector3[] dockSpineOffsets = new Vector3[]
        {
            new Vector3(0, 0, 0),
            new Vector3(-12, 0, 2),
            new Vector3(-24, 0, 4),
            new Vector3(-36, 0, 6),
            new Vector3(-48, 0, 8),
            new Vector3(-60, 0, 10),
            new Vector3(-72, 0, 12),
            // branch piers
            new Vector3(-20, 0, -8),
            new Vector3(-32, 0, -10),
            new Vector3(-44, 0, -12),
            new Vector3(-16, 0, 14),
            new Vector3(-28, 0, 16)
        };

        for (int i = 0; i < dockSpineOffsets.Length; i++)
        {
            GameObject d = LoadPrefab("Buildings/SM_Bld_Dock_02.prefab");
            if (d != null)
            {
                d.transform.SetParent(harborFolder.transform);
                d.transform.position = dockRootPos + dockSpineOffsets[i];
                d.transform.rotation = Quaternion.Euler(0, (i < 7 ? -10f : (i < 10 ? 80f : -90f)), 0);
            }
        }

        // Shanties and Tavern on the docks
        Vector3[] shantyPos = new Vector3[]
        {
            dockRootPos + new Vector3(-15, 0, -4),
            dockRootPos + new Vector3(-28, 0, -5),
            dockRootPos + new Vector3(-42, 0, -6),
            dockRootPos + new Vector3(-18, 0, 8),
            dockRootPos + new Vector3(-32, 0, 9)
        };

        string[] shantyPrefabs = new string[]
        {
            "Buildings/SM_Bld_Shanty_Preset_Bar_01.prefab",
            "Buildings/SM_Bld_Shanty_Preset_07.prefab",
            "Buildings/SM_Bld_Shanty_Preset_02.prefab",
            "Buildings/SM_Bld_Shop_01.prefab",
            "Buildings/SM_Bld_Shanty_Preset_05.prefab"
        };

        for (int i = 0; i < shantyPos.Length; i++)
        {
            GameObject s = LoadPrefab(shantyPrefabs[i]);
            if (s != null)
            {
                s.transform.SetParent(harborFolder.transform);
                s.transform.position = shantyPos[i];
                s.transform.rotation = Quaternion.Euler(0, -15f + i * 10f, 0);
            }
        }

        // Round Stone Lighthouse / Watchtower at the end of the docks
        Vector3 lighthousePos = dockRootPos + new Vector3(-78, -1f, 14);
        GameObject lhBase1 = LoadPrefab("Buildings/SM_Bld_Fort_Base_Circle_01.prefab");
        if (lhBase1 != null)
        {
            lhBase1.transform.SetParent(harborFolder.transform);
            lhBase1.transform.position = lighthousePos;
            lhBase1.transform.localScale = new Vector3(1.3f, 1.5f, 1.3f);
        }

        GameObject lhBase2 = LoadPrefab("Buildings/SM_Bld_Fort_Base_Circle_02.prefab");
        if (lhBase2 != null)
        {
            lhBase2.transform.SetParent(harborFolder.transform);
            lhBase2.transform.position = lighthousePos + new Vector3(0, 6f, 0);
            lhBase2.transform.localScale = new Vector3(1.2f, 1.4f, 1.2f);

            // Shanty Roof on top
            GameObject lhRoof = LoadPrefab("Buildings/SM_Bld_Cuba_Roof_01.prefab");
            if (lhRoof != null)
            {
                lhRoof.transform.SetParent(lhBase2.transform);
                lhRoof.transform.localPosition = new Vector3(0, 4.5f, 0);
                lhRoof.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
            }

            // Pirate Flag
            GameObject flag = LoadPrefab("Vehicles/SM_Flag_Pirate_01.prefab");
            if (flag != null)
            {
                flag.transform.SetParent(lhBase2.transform);
                flag.transform.localPosition = new Vector3(0, 6f, 0);
            }
        }

        // Harbor props: Cranes, Barrels, Crates
        GameObject crane = LoadPrefab("Props/SM_Prop_Crane_01.prefab");
        if (crane != null)
        {
            crane.transform.SetParent(harborFolder.transform);
            crane.transform.position = dockRootPos + new Vector3(-55, 0, 8);
            crane.transform.rotation = Quaternion.Euler(0, 45, 0);
        }

        // 9. Foreground Watchtower Sand Islets
        GameObject isletsFolder = new GameObject("08_Foreground_Islets");
        isletsFolder.transform.SetParent(islandRoot.transform);

        // Center-Front Islet with Watchtower & Palm Trees
        Vector3 islet1Pos = new Vector3(5, -0.5f, -50);
        GameObject b1 = LoadPrefab("Environments/SM_Env_Beach_06.prefab");
        if (b1 != null)
        {
            b1.transform.SetParent(isletsFolder.transform);
            b1.transform.position = islet1Pos;
            b1.transform.localScale = new Vector3(1.4f, 1f, 1.4f);
        }

        GameObject tower1 = LoadPrefab("Buildings/SM_Bld_Rickety_Tower_03.prefab");
        if (tower1 != null)
        {
            tower1.transform.SetParent(isletsFolder.transform);
            tower1.transform.position = islet1Pos + new Vector3(0, 0.5f, 0);
            tower1.transform.rotation = Quaternion.Euler(0, 15, 0);
        }

        // Left-Front Islet with Watchtower & Pier
        Vector3 islet2Pos = new Vector3(-45, -0.5f, -45);
        GameObject b2 = LoadPrefab("Environments/SM_Env_Beach_06.prefab");
        if (b2 != null)
        {
            b2.transform.SetParent(isletsFolder.transform);
            b2.transform.position = islet2Pos;
            b2.transform.localScale = new Vector3(1.3f, 1f, 1.3f);
        }

        GameObject tower2 = LoadPrefab("Buildings/SM_Bld_Rickety_Tower_03.prefab");
        if (tower2 != null)
        {
            tower2.transform.SetParent(isletsFolder.transform);
            tower2.transform.position = islet2Pos + new Vector3(0, 0.5f, 0);
            tower2.transform.rotation = Quaternion.Euler(0, -35, 0);
        }

        // Small rowing boat docked
        GameObject rowboat = LoadPrefab("Vehicles/SM_Veh_Boat_Rowing_01_Hull_Pirate.prefab");
        if (rowboat != null)
        {
            rowboat.transform.SetParent(isletsFolder.transform);
            rowboat.transform.position = islet2Pos + new Vector3(-6, 0.2f, -5);
            rowboat.transform.rotation = Quaternion.Euler(0, 45, 0);
        }

        // 10. Palm Trees & Vegetation Across the Island
        GameObject vegFolder = new GameObject("09_Palm_Trees_Vegetation");
        vegFolder.transform.SetParent(islandRoot.transform);

        Vector3[] palmPositions = new Vector3[]
        {
            // Center island beaches
            new Vector3(-15, 0.5f, -20),
            new Vector3(-8, 0.5f, -22),
            new Vector3(12, 0.5f, -22),
            new Vector3(20, 0.5f, -18),
            new Vector3(32, 0.5f, -12),
            // High fortress terrace greenery
            new Vector3(-6, 20.5f, -6),
            new Vector3(6, 20.5f, -6),
            new Vector3(-8, 20.5f, 4),
            new Vector3(8, 20.5f, 4),
            // Left spire base & summit
            new Vector3(-42, 2.0f, 2),
            new Vector3(-50, 24.5f, 6),
            // Right cliff & stonehenge ridge
            new Vector3(72, 8.0f, 18),
            new Vector3(82, 22.5f, 32),
            new Vector3(95, 22.5f, 16),
            // Foreground islets
            islet1Pos + new Vector3(-4, 0.5f, 2),
            islet1Pos + new Vector3(5, 0.5f, -2),
            islet2Pos + new Vector3(4, 0.5f, 3),
            islet2Pos + new Vector3(-3, 0.5f, -2)
        };

        for (int i = 0; i < palmPositions.Length; i++)
        {
            string pPrefab = "Environments/SM_Env_PalmTree_0" + ((i % 3) + 1) + ".prefab";
            GameObject palm = LoadPrefab(pPrefab);
            if (palm != null)
            {
                palm.transform.SetParent(vegFolder.transform);
                palm.transform.position = palmPositions[i];
                palm.transform.rotation = Quaternion.Euler(0, i * 47f, 0);
                palm.transform.localScale = Vector3.one * Random.Range(0.9f, 1.25f);
            }
        }

        // 11. Turquoise Low-Poly Ocean Tile Floor
        GameObject oceanFolder = new GameObject("10_Ocean_Tiles");
        oceanFolder.transform.SetParent(islandRoot.transform);

        // Generate seamless grid of ocean tiles around the island
        int oceanGrid = 6;
        float tileSize = 40f;
        float halfGrid = (oceanGrid - 1) * 0.5f;

        for (int ox = 0; ox < oceanGrid; ox++)
        {
            for (int oz = 0; oz < oceanGrid; oz++)
            {
                Vector3 tilePos = new Vector3((ox - halfGrid) * tileSize, 0f, (oz - halfGrid) * tileSize);
                GameObject tile = LoadPrefab("Environments/SM_Env_Ocean_Tile_01.prefab");
                if (tile != null)
                {
                    tile.transform.SetParent(oceanFolder.transform);
                    tile.transform.position = tilePos;
                }
            }
        }

        // 12. Showcase Camera at the Exact Concept Angle
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.42f, 0.68f, 0.88f); // Clear tropical azure sky
        cam.fieldOfView = 33f; // Isometric telephoto feel
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 1500f;

        // Position camera looking from southwest towards center of fortress
        Vector3 targetFocus = new Vector3(2f, 13f, -2f);
        camGo.transform.position = targetFocus + new Vector3(-135f, 98f, -145f);
        camGo.transform.LookAt(targetFocus);

        // 13. Render Capture
        RenderTexture rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();

        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes("capture_masterpiece.png", bytes);
        Debug.Log("Masterpiece snapshot written to capture_masterpiece.png!");

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);

        // 14. Save Scene
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Saved SampleScene.unity successfully!");
    }
}
