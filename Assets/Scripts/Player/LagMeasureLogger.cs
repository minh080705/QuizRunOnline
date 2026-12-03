using System;
using System.Globalization;
using System.IO;
using Fusion;
using UnityEngine;

/// <summary>
/// TẠM THỜI, chỉ để đo định lượng hiệu quả bộ bù độ trễ proxy cho báo cáo. XÓA FILE NÀY (và file .meta) sau khi đo xong.
///
/// Cách dùng:
///   1. Đặt Enabled = true, build bản Windows. Chạy bản build và Unity Editor CÙNG MỘT MÁY (dùng chung đồng hồ).
///   2. Mỗi lượt đo: đặt proxyLeadEnabled (trong prefab character) tắt hoặc bật, khởi động lại trận, hai nhân vật chạy thẳng
///      (không đổi làn) khoảng 30 đến 40 giây.
///   3. File CSV nằm ở: Application.persistentDataPath/lag_logs (đường dẫn in ra Console khi bắt đầu).
///   4. Chạy script _nguon/analyze_lag.py trên thư mục chứa CSV của một lượt đo.
///
/// Mỗi 0,1 s, với mỗi nhân vật đang chạy (Speed lớn hơn 1) ghi một dòng:
///   utc_ms, kind (own = nhân vật do máy này điều khiển; proxy = nhân vật của người khác), id (NetworkId), z, speed,
///   myRttMs, theirRttMs (PingMs do họ đăng), leadOn (1/0 cho proxy; -1 cho own), master (1 nếu máy này là Master Client), fps.
/// Với proxy, z là vị trí HIỂN THỊ (sau khi bù), vì script chạy sau ProxyLagCompensator.
/// </summary>
[DefaultExecutionOrder(100)]
public class LagMeasureLogger : MonoBehaviour
{
    // Bật khi cần đo. Mặc định tắt để không ảnh hưởng bản chạy thật.
    private const bool Enabled = false;

    private const float SampleInterval = 0.1f;
    private const float MinSpeed = 1f;

    private StreamWriter writer;
    private float nextSample;
    private float nextFlush;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (!Enabled) return;
        var go = new GameObject("LagMeasureLogger");
        DontDestroyOnLoad(go);
        go.AddComponent<LagMeasureLogger>();
    }

    private void Awake()
    {
        string dir = Path.Combine(Application.persistentDataPath, "lag_logs");
        Directory.CreateDirectory(dir);
        string role = Application.isEditor ? "editor" : "build";
        string name = string.Format("lag_{0}_{1}_{2}.csv", role, System.Diagnostics.Process.GetCurrentProcess().Id,
            DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        string path = Path.Combine(dir, name);
        writer = new StreamWriter(path, false);
        writer.WriteLine("utc_ms,kind,id,z,speed,myRttMs,theirRttMs,leadOn,master,fps");
        Debug.Log("[LagMeasure] Ghi log tại: " + path);
    }

    private void LateUpdate()
    {
        if (writer == null || Time.unscaledTime < nextSample) return;
        nextSample = Time.unscaledTime + SampleInterval;

        long utcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var states = FindObjectsOfType<PlayerNetworkState>();
        for (int i = 0; i < states.Length; i++)
        {
            PlayerNetworkState s = states[i];
            if (s == null || s.Object == null || !s.Object.IsValid) continue;
            if (s.Speed < MinSpeed) continue;

            bool own = s.Object.HasStateAuthority;
            NetworkRunner runner = s.Runner;
            int myRtt = runner != null ? Mathf.RoundToInt((float)runner.GetPlayerRtt(runner.LocalPlayer) * 1000f) : -1;
            int master = runner != null && runner.IsSharedModeMasterClient ? 1 : 0;
            float fps = Time.smoothDeltaTime > 0f ? 1f / Time.smoothDeltaTime : 0f;
            int leadOn = -1;
            if (!own)
            {
                var comp = s.GetComponent<ProxyLagCompensator>();
                leadOn = comp != null && comp.enabled ? 1 : 0;
            }

            writer.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3:F3},{4:F2},{5},{6},{7},{8},{9:F0}",
                utcMs, own ? "own" : "proxy", s.Object.Id.Raw, s.transform.position.z, s.Speed, myRtt, s.PingMs, leadOn, master, fps));
        }

        if (Time.unscaledTime >= nextFlush)
        {
            nextFlush = Time.unscaledTime + 1f;
            writer.Flush();
        }
    }

    private void OnDestroy() { Close(); }
    private void OnApplicationQuit() { Close(); }

    private void Close()
    {
        if (writer == null) return;
        writer.Flush();
        writer.Close();
        writer = null;
    }
}
