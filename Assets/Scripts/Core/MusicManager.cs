using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Nhạc nền. Tự tạo khi game chạy (không cần đặt vào scene) và sống qua mọi scene (DontDestroyOnLoad).
/// - RaceScene: phát ngẫu nhiên một bài trong RaceTracks; hết bài thì chuyển bài khác (không lặp lại liền bài vừa nghe).
/// - Các scene khác: phát lặp MenuTrack. Chuyển giữa các scene menu (Account, Menu, Shop, Lobby) thì nhạc chạy tiếp, không phát lại từ đầu.
/// Đổi bài có làm nhỏ dần rồi to dần. Clip nạp từ Resources/Audio; file nhạc nên để Load Type = Streaming cho đỡ tốn RAM.
/// </summary>
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    private const string ResourceFolder = "Audio/";
    private const string MenuTrack = "music_menu_lofi";
    private static readonly string[] RaceTracks = { "music_race_gaming", "music_race_retro" };

    private const string VolumeKey = "music_volume";
    private const float DefaultVolume = 0.5f;
    private const float FadeOutTime = 0.6f;
    private const float FadeInTime = 1f;

    private AudioSource source;
    private float volume = DefaultVolume;
    private float fadeMultiplier = 1f; // 0..1, nhân với volume khi đổi bài
    private string currentTrack;
    private int lastRaceIndex = -1;
    private bool raceMode;
    private Coroutine switchRoutine;

    /// <summary>Âm lượng nhạc nền 0..1, lưu vào PlayerPrefs.</summary>
    public static float Volume
    {
        get => Instance != null ? Instance.volume : DefaultVolume;
        set
        {
            if (Instance == null) return;
            Instance.volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, Instance.volume);
            Instance.ApplyVolume();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject(nameof(MusicManager));
        DontDestroyOnLoad(go);
        go.AddComponent<MusicManager>();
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
        source.priority = 0;      // nhạc nền không bị các âm hiệu ứng chiếm kênh

        volume = PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
    }

    private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == SceneNames.Race)
        {
            raceMode = true;
            SwitchTo(PickRaceTrack(), loop: false);
        }
        else if (mode == LoadSceneMode.Single)
        {
            raceMode = false;
            if (currentTrack != MenuTrack) SwitchTo(MenuTrack, loop: true);
        }
    }

    // Bài đua hết thì sang bài khác. Bỏ qua khi app mất focus (Unity tạm dừng âm thanh, isPlaying = false nhưng bài chưa hết).
    private void Update()
    {
        if (!raceMode || switchRoutine != null || !Application.isFocused) return;
        if (source.clip != null && !source.isPlaying)
            SwitchTo(PickRaceTrack(), loop: false);
    }

    private string PickRaceTrack()
    {
        int index = Random.Range(0, RaceTracks.Length);
        if (RaceTracks.Length > 1 && index == lastRaceIndex)
            index = (index + 1 + Random.Range(0, RaceTracks.Length - 1)) % RaceTracks.Length;
        lastRaceIndex = index;
        return RaceTracks[index];
    }

    private void SwitchTo(string track, bool loop)
    {
        if (switchRoutine != null) StopCoroutine(switchRoutine);
        switchRoutine = StartCoroutine(SwitchRoutine(track, loop));
    }

    private IEnumerator SwitchRoutine(string track, bool loop)
    {
        if (source.isPlaying)
            yield return Fade(fadeMultiplier, 0f, FadeOutTime);

        AudioClip clip = Resources.Load<AudioClip>(ResourceFolder + track);
        if (clip == null)
        {
            Debug.LogWarning($"[MusicManager] Thiếu nhạc Resources/{ResourceFolder}{track}.");
            source.Stop();
            source.clip = null;
            currentTrack = null;
            switchRoutine = null;
            yield break;
        }

        AudioClip previous = source.clip;
        source.Stop();
        source.clip = clip;
        source.loop = loop;
        currentTrack = track;
        source.Play();
        if (previous != null && previous != clip) Resources.UnloadAsset(previous);

        yield return Fade(0f, 1f, FadeInTime);
        switchRoutine = null;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            fadeMultiplier = Mathf.Lerp(from, to, t / duration);
            ApplyVolume();
            yield return null;
        }
        fadeMultiplier = to;
        ApplyVolume();
    }

    private void ApplyVolume()
    {
        if (source != null) source.volume = volume * fadeMultiplier;
    }
}
