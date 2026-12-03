using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Bộ đếm FPS hiện ở góc dưới trái màn hình để đo thật trên điện thoại. Tự tạo khi vào game (không cần gắn vào scene nào)
/// và CHỈ chạy trong Editor hoặc Development Build (Debug.isDebugBuild), bản phát hành sẽ không có.
///
/// Hiện FPS trung bình trong 0,5 giây gần nhất, thời gian trung bình mỗi frame và frame chậm nhất trong khoảng đó.
/// Lấy mẫu bằng Time.unscaledDeltaTime nên đúng cả khi game bị đổi timeScale.
///
/// Đo cả trận: ghi thời gian từng frame từ lúc đua bắt đầu (RaceStartController.OnRaceStarted, bỏ WarmupSeconds đầu)
/// tới khi CHÍNH mình chạm đích hoặc bị loại (RaceResultManager.OnLocalRaceEnded), hoặc rời RaceScene. Không đo phần xem
/// người khác đua (đổi camera, dựng lại track và map quanh người được xem) vì đó không phải lúc chơi. Kết thúc thì hiện bảng tổng kết trên màn hình
/// (giữ tới trận sau), ghi log "[PerfReport]" (xem bằng: adb logcat -s Unity) và thêm một dòng vào perf_log.csv trong
/// Application.persistentDataPath (Android: /sdcard/Android/data/&lt;package&gt;/files, lấy về bằng adb pull).
///
/// Dùng uGUI (Canvas + Text) thay vì OnGUI: IMGUI tự cấp phát vài trăm byte mỗi frame (GUIUtility.BeginGUI) nên làm nhiễu
/// số đo GC Alloc trong Profiler. Chữ chỉ đổi mỗi 0,5 giây; lúc đang ghi chỉ chép một số float vào mảng có sẵn.
/// </summary>
public class FpsCounter : MonoBehaviour
{
    private const float Interval = 0.5f;
    private const float WarmupSeconds = 1f;   // bỏ giây đầu sau xuất phát (vật cản, map vừa sinh ra dễ giật)
    private const float HitchMs = 50f;        // frame lâu hơn mức này tính là một lần giật
    private const int MaxSamples = 1 << 17;   // ~18 phút ở 120 FPS; quá thì dừng ghi thêm
    private const string CsvName = "perf_log.csv";

    // Công tắc bật/tắt bộ đếm. false: không tạo FpsCounter (kể cả Editor và Development Build). Bật lại khi cần đo hiệu năng.
    // Dùng static readonly thay vì const để trình biên dịch không cảnh báo "unreachable code".
    private static readonly bool Enabled = false;

    private float elapsed;
    private int frames;
    private float worstFrame;

    private Text text;
    private RectTransform textRect;
    private Vector2Int lastScreenSize;

    // Đo cả trận
    private float[] samples;     // thời gian từng frame (ms); cấp một lần khi bắt đầu trận đầu tiên
    private int sampleCount;
    private bool recording;
    private float warmupLeft;
    private string report;       // bảng tổng kết trận gần nhất, hiện dưới dòng FPS

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (!Enabled || !Debug.isDebugBuild) return;
        if (FindObjectOfType<FpsCounter>() != null) return;

        var go = new GameObject("FpsCounter");
        DontDestroyOnLoad(go);
        go.AddComponent<FpsCounter>();
    }

    private void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue; // luôn nằm trên cùng

        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(transform, false);
        textRect = (RectTransform)textGo.transform;

        text = textGo.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontStyle = FontStyle.Bold;
        text.color = Color.yellow;
        text.alignment = TextAnchor.LowerLeft; // nhiều dòng thì mọc lên trên
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false; // không chặn chạm vào game
        text.text = "FPS ...";

        var outline = textGo.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2f, -2f);

        Layout();
    }

    private void OnEnable()
    {
        RaceStartController.OnRaceStarted += StartRecording;
        RaceResultManager.OnLocalRaceEnded += OnLocalRaceEnded;
        RaceResultManager.OnRaceFinish += OnRaceFinish;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private void OnDisable()
    {
        RaceStartController.OnRaceStarted -= StartRecording;
        RaceResultManager.OnLocalRaceEnded -= OnLocalRaceEnded;
        RaceResultManager.OnRaceFinish -= OnRaceFinish;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        elapsed += dt;
        frames++;
        if (dt > worstFrame) worstFrame = dt;

        if (recording)
        {
            if (warmupLeft > 0f) warmupLeft -= dt;
            else if (sampleCount < MaxSamples) samples[sampleCount++] = dt * 1000f;
        }

        if (elapsed < Interval) return;

        float fps = frames / elapsed;
        float avgMs = elapsed / frames * 1000f;
        string line = string.Format("{0:0} FPS | {1:0.0} ms | worst {2:0} ms{3}", fps, avgMs, worstFrame * 1000f,
            recording ? (warmupLeft > 0f ? "  ○ chờ đo" : "  ● REC") : "");
        text.text = report != null ? report + "\n" + line : line;

        elapsed = 0f;
        frames = 0;
        worstFrame = 0f;

        // Xoay màn hình / đổi độ phân giải thì sắp xếp lại (kiểm tra thưa, mỗi 0,5 giây).
        if (Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
            Layout();
    }

    private void StartRecording()
    {
        if (samples == null) samples = new float[MaxSamples];
        sampleCount = 0;
        warmupLeft = WarmupSeconds;
        recording = true;
        report = null;
    }

    private void OnLocalRaceEnded(bool reachedFinish) => FinishRecording(reachedFinish ? "về đích" : "bị loại", reachedFinish);

    // Dự phòng: trận đã chốt mà máy này chưa báo về đích/bị loại.
    private void OnRaceFinish() => FinishRecording("trận kết thúc", complete: false);

    // Rời RaceScene giữa trận (nút thoát, mất kết nối): vẫn tổng kết phần đã đo.
    private void OnActiveSceneChanged(Scene from, Scene to) => FinishRecording("chưa hết trận", complete: false);

    // complete = true chỉ khi chạm đích (cột complete trong CSV).
    private void FinishRecording(string reason, bool complete)
    {
        if (!recording) return;
        recording = false;

        if (sampleCount == 0)
        {
            report = "[Đo trận] Chưa đủ dữ liệu (trận ngắn hơn thời gian chờ đo).";
            return;
        }

        int n = sampleCount;
        double totalMs = 0;
        int hitches = 0;
        for (int i = 0; i < n; i++)
        {
            totalMs += samples[i];
            if (samples[i] > HitchMs) hitches++;
        }

        // Sắp xếp tăng dần (chỉ một lần cuối trận): lấy trung vị, frame chậm nhất và 1% frame chậm nhất.
        Array.Sort(samples, 0, n);
        float medianMs = samples[n / 2];
        float worstMs = samples[n - 1];
        int lowCount = Mathf.Max(1, n / 100);
        double lowTotal = 0;
        for (int i = n - lowCount; i < n; i++) lowTotal += samples[i];

        double avgMs = totalMs / n;
        double avgFps = 1000.0 / avgMs;
        double low1Fps = 1000.0 / (lowTotal / lowCount); // "1% low": FPS trung bình của 1% frame chậm nhất
        double seconds = totalMs / 1000.0;

        string quality = QualitySettings.names[QualitySettings.GetQualityLevel()];
        string resolution = $"{Screen.width}x{Screen.height}";
        CultureInfo inv = CultureInfo.InvariantCulture;

        report = string.Format(inv,
            "[Đo trận - {0}] {1} | {2} | mục tiêu {3} FPS | {4}\n" +
            "{5:0.0} s, {6} frame | TB {7:0.0} FPS ({8:0.00} ms) | trung vị {9:0.00} ms\n" +
            "chậm nhất {10:0.0} ms | 1% low {11:0.0} FPS | giật (>{12:0} ms): {13}",
            reason, SystemInfo.deviceModel, quality, FrameRateSettings.TargetFps, resolution,
            seconds, n, avgFps, avgMs, medianMs, worstMs, low1Fps, HitchMs, hitches);
        Debug.Log("[PerfReport] " + report.Replace('\n', ' '));

        string row = string.Format(inv, "{0},{1},{2},{3},{4},{5},{6:0.0},{7},{8:0.0},{9:0.00},{10:0.00},{11:0.0},{12:0.0},{13}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", inv), SystemInfo.deviceModel.Replace(',', ' '), quality,
            FrameRateSettings.TargetFps, resolution, complete ? 1 : 0, seconds, n, avgFps, avgMs, medianMs, worstMs, low1Fps, hitches);
        AppendCsv(row);
    }

    private static void AppendCsv(string row)
    {
        try
        {
            string path = Path.Combine(Application.persistentDataPath, CsvName);
            if (!File.Exists(path))
                File.WriteAllText(path, "time,device,quality,target_fps,resolution,complete,duration_s,frames," +
                                        "avg_fps,avg_ms,median_ms,worst_ms,low1_fps,hitches\n");
            File.AppendAllText(path, row + "\n");
            Debug.Log("[PerfReport] Đã ghi " + path);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[PerfReport] Không ghi được file CSV: " + e.Message);
        }
    }

    // Đặt nhãn ở góc DƯỚI trái trong vùng an toàn: góc trên là chỗ của tiêu đề và nút quay lại nên dễ bị đè chữ.
    // Cỡ chữ nhỏ theo chiều cao màn hình (chỉ để đọc số khi đo).
    private void Layout()
    {
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        text.fontSize = Mathf.Max(12, Mathf.RoundToInt(Screen.height * 0.016f));

        Rect safe = Screen.safeArea;
        textRect.pivot = Vector2.zero;
        textRect.anchorMin = textRect.anchorMax = Vector2.zero;
        textRect.anchoredPosition = new Vector2(safe.x + 12f, safe.y + 8f);
        textRect.sizeDelta = new Vector2(Screen.width * 0.9f, text.fontSize * 1.8f);
    }
}
