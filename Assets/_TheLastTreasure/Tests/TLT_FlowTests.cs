using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// Kiểm tra luồng chung của 5 map: HAScenes (UI chung) -> mở từng đảo -> nút về bản đồ -> HAScenes ở trang Bản đồ.
/// Test nằm trong assembly riêng nên truy cập code game qua reflection.
/// </summary>
public class TLT_FlowTests
{
    static Type T(string name) => Type.GetType(name + ", Assembly-CSharp", true);

    readonly List<string> problems = new List<string>();

    void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            problems.Add("[" + SceneManager.GetActiveScene().name + "] " + type + ": " + message);
    }

    [UnityTest]
    public IEnumerator HubOpensEveryIslandAndReturnsToMap()
    {
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived += OnLog;
        try
        {
            var hub = T("TLT_MapHub");
            var flowType = T("HAAdventureFlow");
            string hubPath = (string)hub.GetField("HubScenePath").GetValue(null);

            SceneManager.LoadScene(hubPath);
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(hubPath, SceneManager.GetActiveScene().path, "Không vào được scene UI chung");
            var flow = Object.FindFirstObjectByType(flowType);
            Assert.NotNull(flow, "HAAdventureFlow không được tạo trong HAScenes");
            Debug.Log("[TLT-TEST] Hub page lúc khởi động: " + flowType.GetProperty("Current").GetValue(flow));

            foreach (int island in new[] { 1, 2, 3, 5 })
            {
                hub.GetMethod("LoadIsland").Invoke(null, new object[] { island });
                yield return new WaitForSecondsRealtime(5f);
                var info = hub.GetMethod("Find").Invoke(null, new object[] { island });
                string expected = (string)info.GetType().GetField("ScenePath").GetValue(info);
                Assert.AreEqual(expected, SceneManager.GetActiveScene().path, "Đảo " + island + " không mở đúng scene");
                Assert.NotNull(Object.FindFirstObjectByType(T("TLT_MapReturn")), "Thiếu nút về bản đồ ở đảo " + island);
                Debug.Log($"[TLT-TEST] Đảo {island} OK: {expected}, timeScale={Time.timeScale}");

                hub.GetMethod("ReturnToMap").Invoke(null, null);
                yield return new WaitForSecondsRealtime(3f);
                Assert.AreEqual(hubPath, SceneManager.GetActiveScene().path, "Không quay về HAScenes từ đảo " + island);
                flow = Object.FindFirstObjectByType(flowType);
                Assert.NotNull(flow);
                Assert.AreEqual("Map", flowType.GetProperty("Current").GetValue(flow).ToString(),
                    "Về từ đảo " + island + " nhưng không mở trang Bản đồ");
                Debug.Log($"[TLT-TEST] Về bản đồ từ đảo {island} OK");
            }
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
            foreach (var p in problems) Debug.Log("[TLT-TEST] LOG " + p);
            Debug.Log("[TLT-TEST] Tổng số lỗi/exception trong lúc chạy: " + problems.Count);
        }
    }
}
