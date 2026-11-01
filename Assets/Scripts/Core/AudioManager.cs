using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Các hiệu ứng âm thanh của game. Mỗi giá trị ứng với một file trong Resources/Audio (xem ClipNames).</summary>
public enum Sfx
{
    UiClick,
    CountdownTick,
    CountdownGo,
    Jump,
    Slide,
    ObstacleHit,
    CoinPickup,
    ItemPickup,
    BuffActivate,
    AnswerCorrect,
    AnswerWrong,
    TimerTick,
    Eliminated,
    RaceFinish,
    Streak2,
    Streak3,
    Streak4,
    Streak5,
    VoiceGood,
    VoiceGreat,
    VoiceExcellent,
    VoiceAmazing,
    RaceStartCheer,
    PodiumApplause,
    CrowdDisappointed,
}

/// <summary>
/// Phát hiệu ứng âm thanh 2D cho người chơi của máy này. Tự tạo khi game chạy (không cần đặt vào scene) và sống qua
/// mọi scene (DontDestroyOnLoad). Clip nạp từ Resources/Audio theo tên trong ClipNames.
/// Gọi AudioManager.Play(Sfx.X) từ bất kỳ đâu; chưa có Instance hoặc thiếu clip thì bỏ qua, không lỗi.
/// Nút bấm (Button) có sẵn trong scene tự được gắn tiếng click mỗi khi load scene.
/// Chỉ gọi cho sự kiện của nhân vật mình (đã lọc HasStateAuthority), không phát cho proxy của người khác.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string ResourceFolder = "Audio/";
    private const string VolumeKey = "sfx_volume";

    // Thứ tự khớp enum Sfx.
    private static readonly string[] ClipNames =
    {
        "sfx_ui_click",
        "sfx_countdown_tick",
        "sfx_countdown_go",
        "sfx_jump",
        "sfx_slide",
        "sfx_obstacle_hit",
        "sfx_coin_pickup",
        "sfx_item_pickup",
        "sfx_buff_activate",
        "sfx_answer_correct",
        "sfx_answer_wrong",
        "sfx_timer_tick",
        "sfx_eliminated",
        "sfx_race_finish",
        "sfx_streak_2",
        "sfx_streak_3",
        "sfx_streak_4",
        "sfx_streak_5",
        "voice_streak_good",
        "voice_streak_great",
        "voice_streak_excellent",
        "voice_streak_amazing",
        "sfx_race_start_cheer",
        "sfx_podium_applause",
        "sfx_crowd_disappointed",
    };

    // Âm lượng riêng từng clip (nhân với Volume chung), để các file từ nguồn khác nhau nghe đều nhau.
    private static readonly float[] ClipVolumes =
    {
        0.6f, 0.8f, 0.9f, 0.6f, 0.6f, 1f, 0.7f, 0.8f, 0.8f, 0.9f, 0.9f, 0.7f, 0.9f, 1f,
        0.6f, 0.6f, 0.6f, 0.6f,  // nhạc streak: nhỏ hơn giọng đọc phát cùng lúc
        1f, 1f, 1f, 1f,
        0.8f, 0.8f,
        0.8f,
    };

    // Âm hẹn giờ phát (PlayDelayed). Dùng struct + List giữ sẵn sức chứa nên không tạo rác.
    private struct PendingSfx
    {
        public Sfx Sfx;
        public float Time;
    }
    private readonly List<PendingSfx> pending = new List<PendingSfx>(8);

    // Cùng một clip không phát lại trong khoảng này (vd. nhiều collider của nhân vật cùng chạm một lúc).
    private const float MinRepeatInterval = 0.05f;

    private AudioSource source;
    private readonly AudioClip[] clips = new AudioClip[ClipNames.Length];
    private readonly float[] lastPlayTime = new float[ClipNames.Length];
    private readonly HashSet<int> hookedButtons = new HashSet<int>();
    private float volume = 1f;

    /// <summary>Âm lượng hiệu ứng 0..1, lưu vào PlayerPrefs.</summary>
    public static float Volume
    {
        get => Instance != null ? Instance.volume : 1f;
        set
        {
            if (Instance == null) return;
            Instance.volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, Instance.volume);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject(nameof(AudioManager));
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D

        volume = PlayerPrefs.GetFloat(VolumeKey, 1f);

        for (int i = 0; i < ClipNames.Length; i++)
        {
            clips[i] = Resources.Load<AudioClip>(ResourceFolder + ClipNames[i]);
            lastPlayTime[i] = -1f;
            if (clips[i] == null)
                Debug.LogWarning($"[AudioManager] Thiếu clip Resources/{ResourceFolder}{ClipNames[i]}.");
        }
    }

    private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Play(Sfx sfx)
    {
        if (Instance != null) Instance.PlayInternal(sfx);
    }

    /// <summary>Phát sau delay giây (thời gian thực). Đổi scene trước lúc đó thì bỏ.</summary>
    public static void PlayDelayed(Sfx sfx, float delay)
    {
        if (Instance == null) return;
        if (delay <= 0f)
        {
            Instance.PlayInternal(sfx);
            return;
        }
        Instance.pending.Add(new PendingSfx { Sfx = sfx, Time = Time.unscaledTime + delay });
    }

    private void Update()
    {
        if (pending.Count == 0) return;

        float now = Time.unscaledTime;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (now < pending[i].Time) continue;
            Sfx sfx = pending[i].Sfx;
            pending.RemoveAt(i);
            PlayInternal(sfx);
        }
    }

    private void PlayInternal(Sfx sfx)
    {
        int i = (int)sfx;
        if (i < 0 || i >= clips.Length || clips[i] == null || volume <= 0f) return;

        float now = Time.unscaledTime;
        if (now - lastPlayTime[i] < MinRepeatInterval) return;
        lastPlayTime[i] = now;

        source.PlayOneShot(clips[i], ClipVolumes[i] * volume);
    }

    // Gắn tiếng click cho mọi Button của scene vừa load (kể cả đang ẩn).
    // Nút tạo lúc chạy (vd. hàng người chơi trong phòng) gọi AudioManager.HookButton nếu muốn có tiếng.
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        pending.Clear(); // âm hẹn giờ của scene trước (vd. tiếng reo lúc xuất phát) không phát sang scene mới


        foreach (Button button in FindObjectsOfType<Button>(true))
            HookButton(button);
    }

    public static void HookButton(Button button)
    {
        if (Instance == null || button == null) return;
        if (!Instance.hookedButtons.Add(button.GetInstanceID())) return; // nút sống qua scene thì không gắn lại
        button.onClick.AddListener(PlayClick);
    }

    private static void PlayClick() => Play(Sfx.UiClick);
}
