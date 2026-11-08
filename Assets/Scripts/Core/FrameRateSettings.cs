using UnityEngine;

/// <summary>
/// Tốc độ khung hình mục tiêu do người chơi chọn trong bảng Cài đặt (30/45/60/90/120), lưu vào PlayerPrefs.
/// Tự áp dụng trước scene đầu tiên (không cần gắn vào scene nào).
///
/// Mức chất lượng Medium (mặc định của Android) bật VSync. Khi VSync bật mà frame lâu hơn 16,6 ms thì điện thoại bị ép xuống đúng
/// 30 FPS (frame phải chờ nhịp màn hình kế tiếp), và Application.targetFrameRate bị bỏ qua. Vì vậy luôn tắt VSync để targetFrameRate có tác dụng.
/// Mức cao hơn tần số quét của màn hình (vd. 120 trên máy 60 Hz) không làm hình mượt hơn, chỉ tốn pin.
/// </summary>
public static class FrameRateSettings
{
    /// <summary>Các mức người chơi chọn được, theo thứ tự thanh trượt.</summary>
    public static readonly int[] Options = { 30, 45, 60, 90, 120 };

    private const int DefaultFps = 60;
    private const string FpsKey = "target_fps";

    public static int TargetFps { get; private set; } = DefaultFps;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        TargetFps = Options[IndexOf(PlayerPrefs.GetInt(FpsKey, DefaultFps))];
        ApplyTarget();
    }

    /// <summary>Đặt và lưu mức FPS (làm tròn về mức gần nhất trong Options).</summary>
    public static void SetTargetFps(int fps)
    {
        TargetFps = Options[IndexOf(fps)];
        PlayerPrefs.SetInt(FpsKey, TargetFps);
        ApplyTarget();
    }

    /// <summary>Chỉ số của mức trong Options gần fps nhất.</summary>
    public static int IndexOf(int fps)
    {
        int best = 0;
        for (int i = 1; i < Options.Length; i++)
            if (Mathf.Abs(Options[i] - fps) < Mathf.Abs(Options[best] - fps)) best = i;
        return best;
    }

    /// <summary>Áp lại FPS đang chọn; gọi sau khi đổi mức chất lượng (QualitySettings.SetQualityLevel đặt lại vSyncCount).</summary>
    public static void Reapply() => ApplyTarget();

    private static void ApplyTarget()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFps;
    }
}
