using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

/// <summary>
/// Week 16 (SA6 / AS3): measurement tool for controlled before-and-after comparisons.
///  - Overlay: FPS, average / worst frame time, GC allocation per frame, memory.
///  - Capture: records every frame for N seconds to a CSV file in Application.persistentDataPath
///    (Android: /storage/emulated/0/Android/data/&lt;package&gt;/files/).
/// Use together with the Unity Profiler connected to the phone; the CSV gives raw numbers
/// for the report's before/after table.
/// </summary>
public class PerformanceMonitor : MonoBehaviour
{
    public static PerformanceMonitor Instance { get; private set; }

    public bool IsCapturing { get; private set; }
    public float CaptureSecondsLeft { get; private set; }
    public string LastCapturePath { get; private set; }

    private const int Window = 120;
    private readonly float[] frameMs = new float[Window];
    private int index, count;

    private ProfilerRecorder gcAllocRecorder, totalMemRecorder, drawCallsRecorder;
    private StringBuilder capture;
    private int captureFrames;
    private float overlayRefresh;
    private string overlayText = "";
    private GUIStyle style;

    private void Awake() => Instance = this;

    private void OnEnable()
    {
        gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        totalMemRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
        drawCallsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
    }

    private void OnDisable()
    {
        gcAllocRecorder.Dispose();
        totalMemRecorder.Dispose();
        drawCallsRecorder.Dispose();
        if (Instance == this) Instance = null;
    }

    public void StartCapture(float seconds)
    {
        capture = new StringBuilder(64 * 1024);
        capture.AppendLine("frame,time_s,frame_ms,gc_alloc_bytes,total_used_memory_bytes,draw_calls,game_state,target_fps,optimized_hud");
        captureFrames = 0;
        CaptureSecondsLeft = seconds;
        IsCapturing = true;
        LastCapturePath = null;
    }

    private void Update()
    {
        float ms = Time.unscaledDeltaTime * 1000f;
        frameMs[index] = ms;
        index = (index + 1) % Window;
        if (count < Window) count++;

        if (IsCapturing) RecordFrame(ms);

        var s = GameServices.Settings;
        if (s.showPerfOverlay && Time.unscaledTime >= overlayRefresh)
        {
            overlayRefresh = Time.unscaledTime + 0.5f; // refresh text twice a second only
            BuildOverlayText();
        }
    }

    private void RecordFrame(float ms)
    {
        var s = GameServices.Settings;
        var gm = GameManager.Instance;
        captureFrames++;
        capture.Append(captureFrames).Append(',')
               .Append(Time.unscaledTime.ToString("0.000", CultureInfo.InvariantCulture)).Append(',')
               .Append(ms.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
               .Append(Valid(gcAllocRecorder)).Append(',')
               .Append(Valid(totalMemRecorder)).Append(',')
               .Append(Valid(drawCallsRecorder)).Append(',')
               .Append(gm != null ? gm.state.ToString() : "none").Append(',')
               .Append(s.targetFps).Append(',')
               .Append(s.optimizedHud ? 1 : 0).AppendLine();

        CaptureSecondsLeft -= Time.unscaledDeltaTime;
        if (CaptureSecondsLeft <= 0f) FinishCapture();
    }

    private static string Valid(ProfilerRecorder r) => r.Valid ? r.LastValue.ToString(CultureInfo.InvariantCulture) : "";

    private void FinishCapture()
    {
        IsCapturing = false;
        string file = $"perf_{System.DateTime.Now:yyyyMMdd_HHmmss}_{SystemInfo.deviceModel.Replace(',', ' ')}.csv";
        string path = Path.Combine(Application.persistentDataPath, file);
        try
        {
            File.WriteAllText(path, capture.ToString());
            LastCapturePath = path;
            Debug.Log("PerformanceMonitor: capture saved to " + path);
        }
        catch (IOException e)
        {
            LastCapturePath = "FAILED: " + e.Message;
        }
        capture = null;
    }

    private void BuildOverlayText()
    {
        float sum = 0f, worst = 0f;
        for (int i = 0; i < count; i++) { sum += frameMs[i]; if (frameMs[i] > worst) worst = frameMs[i]; }
        float avg = count > 0 ? sum / count : 0f;
        float fps = avg > 0 ? 1000f / avg : 0f;
        string gc = gcAllocRecorder.Valid ? $"{gcAllocRecorder.LastValue / 1024f:0.0} KB" : "n/a";
        string mem = totalMemRecorder.Valid ? $"{totalMemRecorder.LastValue / (1024f * 1024f):0} MB" : "n/a";
        string dc = drawCallsRecorder.Valid ? drawCallsRecorder.LastValue.ToString() : "n/a";
        overlayText = $"{fps:0} FPS  avg {avg:0.0} ms  worst {worst:0.0} ms\nGC/frame {gc}  mem {mem}  draws {dc}";
    }

    private void OnGUI()
    {
        if (!GameServices.Settings.showPerfOverlay && !IsCapturing) return;
        if (style == null) style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft };
        style.fontSize = Mathf.Max(10, Screen.height / 45);
        string text = IsCapturing ? $"REC {CaptureSecondsLeft:0}s\n{overlayText}" : overlayText;
        GUI.Box(new Rect(Screen.safeArea.x + 8, Screen.height - style.fontSize * 4f - 8, style.fontSize * 26, style.fontSize * 3.5f), text, style);
    }
}
