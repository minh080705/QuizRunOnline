using UnityEditor;
using UnityEngine;

/// <summary>
/// Công cụ dùng một lần: cấu hình 4 mức chất lượng "Low" / "Medium" / "High" / "Ultra" trong Project Settings > Quality cho bảng
/// Cài đặt (GraphicsQualitySettings). Menu: Tools > QuizRun > Setup Graphics Quality.
/// - Chỉ 4 mức này được đưa vào bản Android (Very Low / Very High bị loại khỏi Android); Android mặc định Medium.
/// - Editor và bản Windows không đổi gì ngoài thông số của 4 mức này (Editor đang dùng Ultra nên thấy đúng như mức Siêu cao).
/// Ghi bằng SerializedObject vào ProjectSettings/QualitySettings.asset (Unity không có API công khai cho việc này).
/// Chạy lại nhiều lần không sao. Xem kết quả ở Edit > Project Settings > Quality.
/// </summary>
public static class SetupGraphicsQuality
{
    private const string AssetPath = "ProjectSettings/QualitySettings.asset";
    private const string Android = "Android";

    private struct Level
    {
        public string Name;
        public int PixelLights, Shadows, ShadowResolution, ShadowCascades, AntiAliasing, Anisotropic;
        public float ShadowDistance, LodBias;
        public bool RealtimeReflectionProbes;
    }

    // Shadows: 0 tắt, 1 chỉ bóng cứng, 2 bóng mềm. ShadowResolution: 0 thấp .. 3 rất cao.
    // Anisotropic: 0 tắt, 1 theo từng texture, 2 bật cho mọi texture. AntiAliasing: số mẫu MSAA (0/2/4).
    private static readonly Level[] Levels =
    {
        new Level
        {
            Name = "Low", PixelLights = 0, Shadows = 0, ShadowResolution = 0, ShadowCascades = 1, ShadowDistance = 20f,
            AntiAliasing = 0, Anisotropic = 0, LodBias = 0.6f, RealtimeReflectionProbes = false,
        },
        new Level
        {
            // MSAA 2x là thay đổi thấy rõ nhất (hết răng cưa) mà rẻ trên GPU điện thoại.
            Name = "Medium", PixelLights = 1, Shadows = 1, ShadowResolution = 1, ShadowCascades = 1, ShadowDistance = 30f,
            AntiAliasing = 2, Anisotropic = 1, LodBias = 1f, RealtimeReflectionProbes = false,
        },
        new Level
        {
            Name = "High", PixelLights = 2, Shadows = 2, ShadowResolution = 2, ShadowCascades = 2, ShadowDistance = 50f,
            AntiAliasing = 4, Anisotropic = 2, LodBias = 1.5f, RealtimeReflectionProbes = true,
        },
        new Level
        {
            // Dành cho máy mạnh: bóng rất nét và xa. MSAA giữ 4x (8x tốn gấp đôi mà khó thấy khác biệt trên màn hình điện thoại).
            Name = "Ultra", PixelLights = 4, Shadows = 2, ShadowResolution = 3, ShadowCascades = 2, ShadowDistance = 80f,
            AntiAliasing = 4, Anisotropic = 2, LodBias = 2f, RealtimeReflectionProbes = true,
        },
    };

    [MenuItem("Tools/QuizRun/Setup Graphics Quality")]
    private static void Setup()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(AssetPath);
        if (assets == null || assets.Length == 0)
        {
            Debug.LogError($"[SetupGraphicsQuality] Không mở được {AssetPath}.");
            return;
        }

        var so = new SerializedObject(assets[0]);
        SerializedProperty list = so.FindProperty("m_QualitySettings");
        int mediumIndex = -1;
        int found = 0;

        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty el = list.GetArrayElementAtIndex(i);
            string name = el.FindPropertyRelative("name").stringValue;
            int levelIndex = System.Array.FindIndex(Levels, l => l.Name == name);

            SetAndroidExcluded(el.FindPropertyRelative("excludedTargetPlatforms"), excluded: levelIndex < 0);
            if (levelIndex < 0) continue;

            Level l = Levels[levelIndex];
            SetInt(el, "pixelLightCount", l.PixelLights);
            SetInt(el, "shadows", l.Shadows);
            SetInt(el, "shadowResolution", l.ShadowResolution);
            SetInt(el, "shadowCascades", l.ShadowCascades);
            SetFloat(el, "shadowDistance", l.ShadowDistance);
            SetInt(el, "antiAliasing", l.AntiAliasing);
            SetInt(el, "anisotropicTextures", l.Anisotropic);
            SetFloat(el, "lodBias", l.LodBias);
            SetBool(el, "realtimeReflectionProbes", l.RealtimeReflectionProbes);
            SetBool(el, "softParticles", false); // cần depth texture, tốn trên điện thoại
            SetInt(el, "vSyncCount", 0);         // FrameRateSettings tự quản lý FPS
            SetInt(el, "textureQuality", 0);     // texture đầy đủ độ phân giải ở mọi mức

            if (name == "Medium") mediumIndex = i;
            found++;
        }

        if (found < Levels.Length)
            Debug.LogWarning($"[SetupGraphicsQuality] Chỉ tìm thấy {found}/{Levels.Length} mức Low/Medium/High/Ultra trong Quality Settings.");

        if (mediumIndex >= 0) SetAndroidDefault(so.FindProperty("m_PerPlatformDefaultQuality"), mediumIndex);

        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("[SetupGraphicsQuality] Đã cấu hình 4 mức Low / Medium / High / Ultra cho Android. Xem ở Edit > Project Settings > Quality.");
    }

    private static void SetAndroidExcluded(SerializedProperty platforms, bool excluded)
    {
        if (platforms == null) return;
        int at = -1;
        for (int i = 0; i < platforms.arraySize; i++)
            if (platforms.GetArrayElementAtIndex(i).stringValue == Android) at = i;

        if (excluded && at < 0)
        {
            platforms.arraySize++;
            platforms.GetArrayElementAtIndex(platforms.arraySize - 1).stringValue = Android;
        }
        else if (!excluded && at >= 0)
        {
            platforms.DeleteArrayElementAtIndex(at);
        }
    }

    // m_PerPlatformDefaultQuality là map (nền tảng -> chỉ số mức), lưu dưới dạng mảng cặp first/second.
    private static void SetAndroidDefault(SerializedProperty map, int index)
    {
        if (map == null) return;
        for (int i = 0; i < map.arraySize; i++)
        {
            SerializedProperty pair = map.GetArrayElementAtIndex(i);
            if (pair.FindPropertyRelative("first").stringValue == Android)
            {
                pair.FindPropertyRelative("second").intValue = index;
                return;
            }
        }
    }

    private static void SetInt(SerializedProperty el, string field, int value)
    {
        SerializedProperty p = el.FindPropertyRelative(field);
        if (p != null) p.intValue = value;
    }

    private static void SetFloat(SerializedProperty el, string field, float value)
    {
        SerializedProperty p = el.FindPropertyRelative(field);
        if (p != null) p.floatValue = value;
    }

    private static void SetBool(SerializedProperty el, string field, bool value)
    {
        SerializedProperty p = el.FindPropertyRelative(field);
        if (p != null) p.boolValue = value;
    }
}
