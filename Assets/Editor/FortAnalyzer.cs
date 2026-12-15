using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class FortAnalyzer
{
    public static void Analyze()
    {
        EditorSceneManager.OpenScene("Assets/PolygonPirates/Scenes/Demo_Main.unity");
        GameObject fort = GameObject.Find("Fort");

        using (StreamWriter sw = new StreamWriter("fort_analysis.txt"))
        {
            sw.WriteLine($"Fort Root: worldPos={fort.transform.position}, rot={fort.transform.eulerAngles}");

            foreach (Transform t in fort.transform)
            {
                string name = t.name;
                if (name.Contains("Door") || name.Contains("Gate") || name.Contains("Tower") || name.Contains("Dock") || name.Contains("Rock_Huge") || name.Contains("Arch") || name.Contains("Stair"))
                {
                    sw.WriteLine($"{name}: localPos={t.localPosition}, worldPos={t.position}");
                }
            }
        }
        Debug.Log("Analysis complete!");
    }
}
