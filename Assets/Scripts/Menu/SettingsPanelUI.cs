using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng Cài đặt ở MenuScene: âm lượng hiệu ứng (AudioManager), âm lượng nhạc nền (MusicManager), mức FPS (FrameRateSettings)
/// và mức đồ họa Thấp/Trung bình/Cao (GraphicsQualitySettings).
/// Giá trị đổi ngay khi kéo thanh trượt và được lưu vào PlayerPrefs, nên áp dụng cho mọi scene và lần mở game sau.
/// Bảng (panel) ẩn sẵn; openButton mở, closeButton hoặc bấm ra nền tối thì đóng.
/// </summary>
public class SettingsPanelUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button openButton;
    [Tooltip("Nút Đóng và nền tối phía sau bảng (bấm ra ngoài thì đóng). Bỏ trống cái nào thì bỏ qua.")]
    [SerializeField] private Button[] closeButtons;

    [Header("Âm lượng (thanh trượt 0..1)")]
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text sfxValueText;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TMP_Text musicValueText;

    [Header("FPS (thanh trượt theo nấc, mỗi nấc là một mức trong FrameRateSettings.Options)")]
    [SerializeField] private Slider fpsSlider;
    [SerializeField] private TMP_Text fpsValueText;

    [Header("Đồ họa (thanh trượt 3 nấc: Thấp / Trung bình / Cao)")]
    [SerializeField] private Slider graphicsSlider;
    [SerializeField] private TMP_Text graphicsValueText;

    // Kéo thanh hiệu ứng thì phát thử một tiếng, nhưng không quá dày.
    private const float PreviewInterval = 0.2f;
    private float lastPreviewTime = -1f;

    private void Awake()
    {
        if (openButton != null) openButton.onClick.AddListener(Open);
        if (closeButtons != null)
            foreach (Button button in closeButtons)
                if (button != null) button.onClick.AddListener(Close);

        SetupSlider(sfxSlider, 0f, 1f, false, OnSfxChanged);
        SetupSlider(musicSlider, 0f, 1f, false, OnMusicChanged);
        SetupSlider(fpsSlider, 0f, FrameRateSettings.Options.Length - 1, true, OnFpsChanged);
        SetupSlider(graphicsSlider, 0f, GraphicsQualitySettings.Labels.Length - 1, true, OnGraphicsChanged);

        if (panel != null) panel.SetActive(false);
    }

    private static void SetupSlider(Slider slider, float min, float max, bool whole, UnityEngine.Events.UnityAction<float> onChanged)
    {
        if (slider == null) return;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = whole;
        slider.onValueChanged.AddListener(onChanged);
    }

    public void Open()
    {
        // Đọc lại giá trị hiện tại; SetValueWithoutNotify để không phát tiếng thử hay ghi PlayerPrefs lúc mở.
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.Volume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(MusicManager.Volume);
        if (fpsSlider != null) fpsSlider.SetValueWithoutNotify(FrameRateSettings.IndexOf(FrameRateSettings.TargetFps));

        SetPercent(sfxValueText, AudioManager.Volume);
        SetPercent(musicValueText, MusicManager.Volume);
        if (fpsValueText != null) fpsValueText.text = $"{FrameRateSettings.TargetFps} FPS";
        if (graphicsSlider != null) graphicsSlider.SetValueWithoutNotify(GraphicsQualitySettings.Current);
        if (graphicsValueText != null) graphicsValueText.text = GraphicsQualitySettings.Labels[GraphicsQualitySettings.Current];

        if (panel != null) panel.SetActive(true);
    }

    public void Close()
    {
        PlayerPrefs.Save(); // ghi xuống đĩa ngay, phòng trường hợp app bị tắt đột ngột
        if (panel != null) panel.SetActive(false);
    }

    private void OnSfxChanged(float value)
    {
        AudioManager.Volume = value;
        SetPercent(sfxValueText, value);

        if (Time.unscaledTime - lastPreviewTime >= PreviewInterval)
        {
            lastPreviewTime = Time.unscaledTime;
            AudioManager.Play(Sfx.CoinPickup);
        }
    }

    private void OnMusicChanged(float value)
    {
        MusicManager.Volume = value;
        SetPercent(musicValueText, value);
    }

    private void OnFpsChanged(float value)
    {
        int fps = FrameRateSettings.Options[Mathf.Clamp(Mathf.RoundToInt(value), 0, FrameRateSettings.Options.Length - 1)];
        FrameRateSettings.SetTargetFps(fps);
        if (fpsValueText != null) fpsValueText.text = $"{fps} FPS";
    }

    private void OnGraphicsChanged(float value)
    {
        GraphicsQualitySettings.SetLevel(Mathf.RoundToInt(value));
        if (graphicsValueText != null) graphicsValueText.text = GraphicsQualitySettings.Labels[GraphicsQualitySettings.Current];
    }

    private static void SetPercent(TMP_Text text, float value)
    {
        if (text != null) text.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }
}
