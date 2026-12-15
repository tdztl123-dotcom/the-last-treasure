#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

/// <summary>
/// Menu "Window > Nhi Tools > Quay video demo (tu choi)": vao Play, bat che do tu choi
/// (Nhi_AutoPlayDemo) va quay Game view ra MP4 bang Unity Recorder.
/// Tu dung quay va thoat Play sau khi chien thang.
/// File: &lt;thu muc project&gt;/Recordings/Nhi_Gameplay.mp4
/// </summary>
[InitializeOnLoad]
public static class NhiDemoRecorder
{
    private const string PendingKey = "Nhi_DemoRecorder_Pending";
    private const float MaxSeconds = 2400f; // may cham thi van du thoi gian

    private static RecorderController recorder;
    private static double startTime;
    private static double finishedAt = -1;

    static NhiDemoRecorder()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Window/Nhi Tools/Quay video demo (tu choi)")]
    public static void StartDemo()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Hay thoat Play mode truoc khi quay demo.");
            return;
        }

        SessionState.SetBool(PendingKey, true);
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
        {
            SessionState.SetBool(PendingKey, false);
            BeginRecording();
            Nhi_AutoPlayDemo.Begin();
            startTime = EditorApplication.timeSinceStartup;
            finishedAt = -1;
            EditorApplication.update += Watch;
        }
        else if (state == PlayModeStateChange.ExitingPlayMode)
        {
            StopRecording();
        }
    }

    private static void BeginRecording()
    {
        string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Recordings");
        Directory.CreateDirectory(folder);

        var controllerSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = "Nhi Gameplay";
        movie.Enabled = true;
        movie.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
        };
        movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1280, OutputHeight = 720 };
        movie.AudioInputSettings.PreserveAudio = false;
        movie.OutputFile = Path.Combine(folder, "Nhi_Gameplay");

        controllerSettings.AddRecorderSettings(movie);
        controllerSettings.SetRecordModeToManual();
        controllerSettings.FrameRate = 30f;

        recorder = new RecorderController(controllerSettings);
        recorder.PrepareRecording();
        recorder.StartRecording();
        Debug.Log("NhiDemoRecorder: bat dau quay -> " + movie.OutputFile + ".mp4");
    }

    private static void Watch()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.update -= Watch;
            return;
        }

        double now = EditorApplication.timeSinceStartup;
        if (Nhi_AutoPlayDemo.Finished && finishedAt < 0)
            finishedAt = now;

        bool done = finishedAt >= 0 && now - finishedAt > 1.0;
        bool timeout = now - startTime > MaxSeconds;
        if (!done && !timeout)
            return;

        if (timeout)
            Debug.LogWarning("NhiDemoRecorder: qua thoi gian, dung quay.");

        EditorApplication.update -= Watch;
        StopRecording();
        EditorApplication.isPlaying = false;
    }

    private static void StopRecording()
    {
        if (recorder == null)
            return;

        if (recorder.IsRecording())
            recorder.StopRecording();
        recorder = null;
        Debug.Log("NhiDemoRecorder: da luu video vao thu muc Recordings cua project.");
    }
}
#endif
