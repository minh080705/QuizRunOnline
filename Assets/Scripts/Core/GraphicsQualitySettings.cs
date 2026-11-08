using UnityEngine;

/// <summary>
/// Mức đồ họa do người chơi chọn trong bảng Cài đặt: Thấp / Trung bình / Cao / Siêu cao, ứng với 4 mức chất lượng
/// "Low" / "Medium" / "High" / "Ultra"
/// trong Project Settings > Quality (cấu hình bằng Tools > QuizRun > Setup Graphics Quality). Lưu vào PlayerPrefs.
/// Tự áp dụng trước scene đầu tiên (không cần gắn vào scene nào).
///
/// Lần đầu mở game chưa chọn gì: máy RAM dưới 3 GB lấy mức Thấp, còn lại Trung bình.
/// Đổi mức chất lượng làm Unity đặt lại VSync theo mức đó, nên sau mỗi lần đổi phải áp lại FPS (FrameRateSettings.Reapply).
/// Trong Editor không tự đổi mức lúc vào Play (đổi trong Play mode sẽ đổi luôn mức đang chọn của Editor); chỉ đổi khi chọn trong bảng Cài đặt.
/// </summary>
public static class GraphicsQualitySettings
{
    /// <summary>Tên hiển thị, theo thứ tự thanh trượt.</summary>
    public static readonly string[] Labels = { "Thấp", "Trung bình", "Cao", "Siêu cao" };

    // Tên mức trong QualitySettings, cùng thứ tự với Labels.
    private static readonly string[] LevelNames = { "Low", "Medium", "High", "Ultra" };

    private const string Key = "graphics_quality";
    private const int LowMemoryMB = 3072;

    public static int Current { get; private set; } = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        int fallback = SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < LowMemoryMB ? 0 : 1;
        Current = Mathf.Clamp(PlayerPrefs.GetInt(Key, fallback), 0, Labels.Length - 1);

#if !UNITY_EDITOR
        ApplyLevel();
#endif
    }

    /// <summary>Đặt và lưu mức đồ họa (0 = Thấp, 1 = Trung bình, 2 = Cao, 3 = Siêu cao).</summary>
    public static void SetLevel(int index)
    {
        Current = Mathf.Clamp(index, 0, Labels.Length - 1);
        PlayerPrefs.SetInt(Key, Current);
        ApplyLevel();
    }

    private static void ApplyLevel()
    {
        int level = System.Array.IndexOf(QualitySettings.names, LevelNames[Current]);
        if (level < 0)
        {
            Debug.LogWarning($"[GraphicsQuality] Không có mức chất lượng \"{LevelNames[Current]}\" trong Project Settings > Quality.");
            return;
        }

        QualitySettings.SetQualityLevel(level, applyExpensiveChanges: true);
        FrameRateSettings.Reapply(); // mức chất lượng mới có thể đã bật lại VSync
    }
}
