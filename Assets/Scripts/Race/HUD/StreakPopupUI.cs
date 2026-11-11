using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Popup "x2 GOOD!", "x3 GREAT!"... hiện giữa màn hình khi người chơi local trả lời đúng liên tiếp từ MinStreak câu trở lên,
/// kèm nhạc và giọng đọc của mức đó. Chỉ hiển thị, không đổi cách tính điểm (streak do PlayerScoreManager đếm).
/// Khi popup có mặt, QuestionManager không phát tiếng "trả lời đúng" cho streak từ MinStreak trở lên để không chồng âm.
/// Đặt trong Canvas HUD của RaceScene.
/// </summary>
public class StreakPopupUI : MonoBehaviour
{
    public const int MinStreak = 2;

    public static StreakPopupUI Instance { get; private set; }

    [Serializable]
    public class Tier
    {
        public string label = "GOOD!";
        public Color color = Color.white;
        public Sfx jingle = Sfx.Streak2;
        public Sfx voice = Sfx.VoiceGood;
    }

    [Header("Tham chiếu")]
    [SerializeField] private RectTransform popupRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text labelText;

    [Header("Các mức: [0] = streak 2, [1] = streak 3...; streak cao hơn dùng mức cuối")]
    [SerializeField] private Tier[] tiers =
    {
        new Tier { label = "GOOD!",      color = new Color(0.30f, 0.85f, 0.45f), jingle = Sfx.Streak2, voice = Sfx.VoiceGood },
        new Tier { label = "GREAT!",     color = new Color(0.30f, 0.65f, 1.00f), jingle = Sfx.Streak3, voice = Sfx.VoiceGreat },
        new Tier { label = "EXCELLENT!", color = new Color(0.75f, 0.45f, 1.00f), jingle = Sfx.Streak4, voice = Sfx.VoiceExcellent },
        new Tier { label = "AMAZING!",   color = new Color(1.00f, 0.70f, 0.15f), jingle = Sfx.Streak5, voice = Sfx.VoiceAmazing },
    };

    [Header("Chuyển động (giây, dùng thời gian thực)")]
    [SerializeField] private float popDuration = 0.3f;
    [SerializeField] private float holdDuration = 0.8f;
    [SerializeField] private float fadeDuration = 0.35f;
    [Tooltip("Bay lên chừng này đơn vị UI trong lúc mờ dần.")]
    [SerializeField] private float riseDistance = 80f;

    // Chuỗi "x2".."x20" tạo sẵn để không ghép chuỗi lúc chạy.
    private const int CachedCountMax = 20;
    private readonly string[] countStrings = new string[CachedCountMax + 1];

    private PlayerScoreManager scoreManager;
    private Vector2 basePosition;
    private float elapsed = -1f; // < 0: không hiện

    private void Awake()
    {
        Instance = this;

        for (int i = MinStreak; i <= CachedCountMax; i++)
            countStrings[i] = "x" + i;

        if (popupRoot != null) basePosition = popupRoot.anchoredPosition;
        Hide();
    }

    private void OnDestroy()
    {
        if (scoreManager != null) scoreManager.OnStreakChanged -= HandleStreakChanged;
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // PlayerScoreManager nằm trong scene nhưng có thể Awake sau popup: đăng ký khi đã có.
        if (scoreManager == null && PlayerScoreManager.Instance != null)
        {
            scoreManager = PlayerScoreManager.Instance;
            scoreManager.OnStreakChanged += HandleStreakChanged;
        }

        if (elapsed >= 0f) Animate(Time.unscaledDeltaTime);
    }

    private void HandleStreakChanged(int streak)
    {
        if (streak < MinStreak) return;

        Tier tier = GetTier(streak);
        if (tier == null) return;

        if (countText != null)
        {
            countText.text = streak <= CachedCountMax ? countStrings[streak] : "x" + streak;
            countText.color = tier.color;
        }
        if (labelText != null)
        {
            labelText.text = tier.label;
            labelText.color = tier.color;
        }

        AudioManager.Play(tier.jingle);
        AudioManager.Play(tier.voice);

        // Streak mới khi popup cũ còn hiện: chạy lại từ đầu.
        elapsed = 0f;
        if (popupRoot != null) popupRoot.gameObject.SetActive(true);
        Animate(0f);
    }

    private Tier GetTier(int streak)
    {
        if (tiers == null || tiers.Length == 0) return null;
        int index = Mathf.Clamp(streak - MinStreak, 0, tiers.Length - 1);
        return tiers[index];
    }

    private void Animate(float deltaTime)
    {
        elapsed += deltaTime;

        float scale = 1f;
        float alpha = 1f;
        float rise = 0f;

        if (elapsed < popDuration)
        {
            scale = EaseOutBack(elapsed / popDuration);
        }
        else if (elapsed >= popDuration + holdDuration)
        {
            float t = (elapsed - popDuration - holdDuration) / Mathf.Max(0.01f, fadeDuration);
            if (t >= 1f)
            {
                Hide();
                return;
            }
            alpha = 1f - t;
            rise = riseDistance * t;
        }

        if (popupRoot != null)
        {
            popupRoot.localScale = new Vector3(scale, scale, 1f);
            popupRoot.anchoredPosition = basePosition + new Vector2(0f, rise);
        }
        if (canvasGroup != null) canvasGroup.alpha = alpha;
    }

    private void Hide()
    {
        elapsed = -1f;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (popupRoot != null)
        {
            popupRoot.anchoredPosition = basePosition;
            popupRoot.gameObject.SetActive(false);
        }
    }

    // Phóng to vượt cỡ một chút rồi thu về 1.
    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float p = x - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }
}
