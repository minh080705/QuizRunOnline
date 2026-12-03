# Bài 25: Cài đặt và menu

**Nguyên tắc:** O, D · **Thời lượng:** 2 buổi · **Cần xong:** Bài 24

## Vì sao

- `FrameRateSettings` và `GraphicsQualitySettings` cũ là class static, tự chạy bằng `RuntimeInitializeOnLoadMethod`, và
  phải nhớ gọi nhau theo thứ tự (đổi chất lượng xong phải `FrameRateSettings.Reapply()` vì Unity bật lại VSync).
- `AudioManager.Volume` và `MusicManager.Volume` là property static của singleton.
- `MatchSettings` là class static giữ cấu hình trận (độ dài, độ khó) để truyền từ lobby sang trận.

Bài này gom cài đặt vào một **service** với danh sách **applier** chạy theo thứ tự khai báo, và thay `MatchSettings`
static bằng một object được truyền vào.

## Kiến thức cần nắm

- **OCP:** cài đặt mới (ví dụ rung điện thoại) = một property trong `GameSettings` + một `ISettingsApplier`.
- **DIP:** `SettingsService` không biết `QualitySettings`, `Application`, `PlayerPrefs`.
- Thứ tự là **dữ liệu**: "chất lượng trước, FPS sau" được viết rõ trong danh sách applier, có comment, có test.

## Thiết kế

```csharp
// Core/Settings
namespace QuizRun.Core.Settings
{
    public sealed class GameSettings
    {
        public static IReadOnlyList<int> AllowedFps { get; }       // 30, 45, 60, 90, 120
        public const int GraphicsLevelCount = 4;                    // Thấp, Trung bình, Cao, Siêu cao
        // kẹp và làm tròn FPS về mức gần nhất
        public GameSettings(float sfxVolume, float musicVolume, int targetFps, int graphicsLevel);
        public float SfxVolume { get; }
        public float MusicVolume { get; }
        public int TargetFps { get; }
        public int GraphicsLevel { get; }
        public GameSettings WithSfxVolume(float value);    // trả object mới (bất biến)
        public GameSettings WithMusicVolume(float value);
        public GameSettings WithTargetFps(int value);
        public GameSettings WithGraphicsLevel(int value);
    }

    public interface ISettingsStore { GameSettings Load(); void Save(GameSettings settings); }
    public interface ISettingsApplier { void Apply(GameSettings settings); }

    public sealed class SettingsService
    {
        // Load + Apply ngay khi tạo
        public SettingsService(ISettingsStore store, IReadOnlyList<ISettingsApplier> appliers);
        public GameSettings Current { get; }
        // áp lại mọi applier theo thứ tự, bắn Changed; CHƯA lưu
        public void Change(Func<GameSettings, GameSettings> change);
        public void Save();
        public event Action<GameSettings> Changed;
    }
}

// Core/Race
namespace QuizRun.Core.Race
{
    /// Thay MatchSettings static: cấu hình trận sắp chơi, giữ trong AppServices.
    public sealed class RaceSetupSelection
    {
        public RaceSetupSelection(RaceSetup initial);
        public RaceSetup Current { get; }
        public void Set(RaceSetup setup);
    }
}

// Core/App
namespace QuizRun.Core.App { public interface IApplicationQuitter { void Quit(); } }

// Infrastructure/Settings
namespace QuizRun.Infrastructure.Settings
{
    public sealed class PlayerPrefsSettingsStore : ISettingsStore
    {
        // keyPrefix "qr2." để không đụng khóa của Scripts cũ
        public PlayerPrefsSettingsStore(string keyPrefix, GameSettings defaults);
    }
    public sealed class VolumeApplier : ISettingsApplier
    {
        public VolumeApplier(IVolumeChannel sfx, IVolumeChannel music);
    }
    public sealed class GraphicsQualityApplier : ISettingsApplier
    {
        // "Low", "Medium", "High", "Ultra"
        public GraphicsQualityApplier(IReadOnlyList<string> levelNames, bool applyInEditor);
    }
    public sealed class FrameRateApplier : ISettingsApplier { }   // vSyncCount = 0; targetFrameRate = TargetFps
    // RAM < 3 GB → 0, còn lại 1 (từ GraphicsQualitySettings cũ)
    public static class DeviceDefaults { public static int RecommendedGraphicsLevel(); }
}
namespace QuizRun.Infrastructure.App { public sealed class UnityApplicationQuitter : IApplicationQuitter { } }

// UI
namespace QuizRun.UI.Settings
{
    public interface ISettingsView
    {
        void Show(float sfx, float music, int fpsIndex, string fpsLabel, int graphicsLevel, string graphicsLabel);
        void Hide();
        event Action<float> SfxChanged;  event Action<float> MusicChanged;
        event Action<int> FpsIndexChanged;  event Action<int> GraphicsLevelChanged;
        event Action Closed;
    }
    public sealed class SettingsPresenter : IDisposable
    {
        public SettingsPresenter(SettingsService settings, IAudioService audio, ISettingsView view);
        // kéo SFX → phát thử CoinPickup tối đa mỗi 0,2 s; Closed → settings.Save()
    }
}
namespace QuizRun.UI.Menu
{
    public interface IMenuView
    {
        void SetPlayer(string name, int coins, int bestScore);
        void SetRaceSetup(int raceLength, int trackDifficulty, int questionDifficulty);
        void ShowNameError(string message);
        event Action PlayClicked;  event Action ShopClicked;  event Action SettingsClicked;  event Action QuitClicked;
        event Action<string> NameSubmitted;
        event Action<int> RaceLengthChanged;
        event Action<int> TrackDifficultyChanged;
        event Action<int> QuestionDifficultyChanged;
    }
    public sealed class MenuPresenter : IDisposable
    {
        public MenuPresenter(PlayerProfile profile, IProfileRepository repository, RaceSetupSelection raceSetup,
                             ISceneLoader scenes, IApplicationQuitter quitter, IMenuView view);
    }
}

// Bootstrap: MenuInstaller (scene Menu2). AppRoot tạo SettingsService lúc khởi động với appliers theo thứ tự:
//   VolumeApplier → GraphicsQualityApplier → FrameRateApplier   // chất lượng đặt lại VSync nên FPS phải áp sau cùng
```

**Tiếng click cho nút:** không để từng view tự phát tiếng. Installer duyệt các `Button` **dưới root của view**
(`GetComponentsInChildren<Button>(true)` trên object được kéo vào, không phải `FindObjectsOfType`) và gắn listener phát
`UiClick`. Gom việc này vào một helper `ButtonClickSounds.Hook(IAudioService, Transform root)` trong UI.

Thay `RaceSetup.CreateDefault()` trong `RaceInstaller` bằng `services.RaceSetup.Current`. Đưa `Menu2`, `Shop2`, `Race2`
vào Build Settings (thêm vào cuối, không xóa scene cũ).

## Ràng buộc

- Không còn class static giữ cài đặt hay cấu hình trận.
- `SettingsService` không có `if` theo loại cài đặt khi áp dụng; chỉ lặp danh sách applier.

## Test bắt buộc

- `GameSettings`: âm lượng kẹp [0, 1]; FPS 50 → 45 hoặc 60 (mức gần nhất, ghi rõ quy tắc khi bằng nhau); `With...` không
  đổi object cũ.
- `SettingsService` với `RecordingApplier` (ghi tên và thứ tự): tạo xong đã Apply một lần; `Change` áp mọi applier đúng
  thứ tự; `Save` gọi store đúng một lần; `Change` không tự lưu.
- `PlayerPrefsSettingsStore` (Infrastructure): lưu rồi đọc lại đúng; dùng prefix riêng cho test và
  `PlayerPrefs.DeleteKey` ở TearDown.
- `RaceSetupSelection`.
- `MenuPresenter` với view giả: Play → lưu cấu hình trận vào `RaceSetupSelection` và `Load(Race)`; tên rỗng →
  `ShowNameError`, không lưu; tên hợp lệ → hồ sơ đổi tên và lưu.
- `SettingsPresenter`: đóng bảng thì lưu.

## Kiểm tra trong Unity

Mở `Menu2`: thấy tên, xu, kỷ lục; đổi tên; chỉnh độ dài và độ khó rồi Play: trận dùng đúng cấu hình. Mở cài đặt: chỉnh
âm lượng nghe thay đổi ngay; thoát game rồi mở lại vẫn giữ. Không có nhạc menu cũ phát chồng.

## Câu hỏi suy ngẫm

1. Thêm cài đặt "bật/tắt rung điện thoại" cần những file nào?
2. `GameSettings` bất biến (mỗi lần đổi tạo object mới). Lợi ích là gì so với có setter?
3. `RaceSetupSelection` cũng là trạng thái dùng chung giữa các scene, giống `MatchSettings` cũ. Khác nhau ở đâu?

## Nộp bài

`Nộp bài 25`.
