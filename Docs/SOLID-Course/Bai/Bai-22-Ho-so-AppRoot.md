# Bài 22: Hồ sơ, lưu trữ và AppRoot

**Nguyên tắc:** D, L · **Thời lượng:** 2–3 buổi · **Cần xong:** Bài 21

## Vì sao

- `UserProfileService` cũ có nhánh `if (!BackendMode.UseFirebase)` trong gần mọi method, và model `UserProfile` gắn
  `[FirestoreData]`.
- `AuthService`, `UserProfileService`, `LobbyManager` mỗi cái tự `DontDestroyOnLoad` và là singleton riêng.
- Nhân vật, màu da dùng **chỉ số mảng** làm id: sắp xếp lại `CharacterDatabase` là hỏng dữ liệu đã lưu.

Bài này tạo **hồ sơ trên máy** (bản chơi một người không cần đăng nhập) sau một port `IProfileRepository`, và dựng
**AppRoot**: chỗ duy nhất giữ dịch vụ sống qua các scene.

## Kiến thức cần nắm

- **DIP:** `PlayerProfile` không biết mình được lưu ở đâu. Hôm nay là file JSON; sau này có thể là cloud mà không sửa
  model.
- **LSP bằng contract test:** viết **một** bộ test cho `IProfileRepository`, chạy cho **mọi** implementation.
  Implementation nào làm đỏ bộ test là vi phạm hợp đồng.
- **Composition Root cấp ứng dụng:** `AppRoot` tạo dịch vụ một lần; installer của từng scene lấy từ đó. Đây là chỗ
  static duy nhất, và chỉ Bootstrap thấy được.

## Thiết kế

```csharp
// Core/Profile
namespace QuizRun.Core.Profile
{
    public sealed class PlayerProfile
    {
        public static PlayerProfile CreateNew(string defaultName);
        public PlayerProfile(string name, int coins, int bestScore, IEnumerable<string> ownedCharacters,
                             IEnumerable<string> ownedSkinKeys, string selectedCharacterId,
                             IReadOnlyDictionary<string, string> selectedSkins);
        public string Name { get; }
        public int Coins { get; }
        public int BestScore { get; }
        public string SelectedCharacterId { get; }            // null nếu chưa chọn
        public IReadOnlyCollection<string> OwnedCharacters { get; }
        public IReadOnlyCollection<string> OwnedSkinKeys { get; }   // dạng "characterId:skinId"
        public string GetSelectedSkin(string characterId);    // null nếu chưa chọn
        // chỉ xét danh sách đã mua (luật "giá 0 = có sẵn" ở bài 24)
        public bool HasCharacter(string characterId);
        public bool HasSkin(string characterId, string skinId);
        public void Rename(string name);                      // trim, 1–16 ký tự, sai → ArgumentException
        public void AddCoins(int amount);                     // ≥ 0
        public bool TrySpend(int amount);
        public void GrantCharacter(string characterId);
        public void GrantSkin(string characterId, string skinId);
        public void SelectCharacter(string characterId);
        public void SelectSkin(string characterId, string skinId);
        public bool TrySetBestScore(int score);               // true nếu cao hơn kỷ lục cũ
        public event Action Changed;
    }

    public interface IProfileRepository
    {
        PlayerProfile Load();                 // chưa có dữ liệu → hồ sơ mới
        void Save(PlayerProfile profile);
    }

    public sealed class InMemoryProfileRepository : IProfileRepository { }
}

// Core/App
namespace QuizRun.Core.App
{
    public enum GameScene { Menu, Shop, Race }
    public interface ISceneLoader { void Load(GameScene scene); }
}

// Infrastructure
namespace QuizRun.Infrastructure.Profile
{
    public sealed class JsonFileProfileRepository : IProfileRepository
    {
        public JsonFileProfileRepository(string filePath);
        // DTO [Serializable] riêng cho JsonUtility (danh sách thay cho dictionary).
        // Ghi vào file tạm rồi thay file thật (không hỏng file nếu tắt app giữa chừng).
        // File hỏng hoặc sai định dạng → hồ sơ mới + Debug.LogWarning (không ném lỗi ra ngoài)
    }
}
namespace QuizRun.Infrastructure.App
{
    public sealed class UnitySceneLoader : ISceneLoader
    {
        public UnitySceneLoader(IReadOnlyDictionary<GameScene, string> sceneNames);
    }
}

// Bootstrap
namespace QuizRun.Bootstrap
{
    [CreateAssetMenu(menuName = "QuizRun/App Config", fileName = "AppConfig")]
    public sealed class AppConfig : ScriptableObject
    {
        // SfxLibrary, MusicLibrary, tên scene Menu2 / Shop2 / Race2, tên file hồ sơ ("profile.json"), tên mặc định
        // ("Player")
    }

    public sealed class AppServices
    {
        // property get: IAudioService Audio; IMusicService Music; IVolumeChannel SfxVolume; IVolumeChannel MusicVolume;
        // IProfileRepository Profiles; PlayerProfile Profile; ISceneLoader Scenes; RaceSetupSelection RaceSetup
        // (bài 25)
    }

    public sealed class AppRoot : MonoBehaviour
    {
        public static AppRoot GetOrCreate(AppConfig config);
        // lần đầu: LegacyServicesSilencer.Silence(); tạo GameObject DontDestroyOnLoad; AudioSource; dịch vụ; Load hồ
        // sơ.
        // lần sau: trả lại instance cũ (bỏ qua config mới).
        public AppServices Services { get; }
        // Update: tick audio, music (AppRoot có TickRunner riêng)
    }
}
```

**Tái cấu trúc `RaceInstaller`:** bỏ phần tự tạo `UnityAudioService`, `UnityMusicService`, `LegacyServicesSilencer`;
thay bằng `AppRoot.GetOrCreate(appConfig).Services`. Gameplay và UI **không đổi một dòng**: đây là bằng chứng DIP hoạt
động.

## Ràng buộc

- `PlayerProfile` không có attribute serialize, không biết JSON.
- Ngoài `AppRoot.GetOrCreate`, không có static nào giữ trạng thái.
- Gameplay và UI không thấy `AppRoot` (asmdef không tham chiếu Bootstrap).
- Tên file và thư mục lưu: `Application.persistentDataPath`, chỉ dùng ở Bootstrap/Infrastructure.

## Test bắt buộc

- `PlayerProfile`: đổi tên hợp lệ/không hợp lệ; `TrySpend` đủ và thiếu xu; `AddCoins` âm ném lỗi; `TrySetBestScore`;
  `Changed` bắn khi có thay đổi.
- **Contract test:**
  ```csharp
  public abstract class ProfileRepositoryContract
  {
      protected abstract IProfileRepository CreateRepository();
      // [Test] Load_WhenNothingSaved_ReturnsNewProfile
      // [Test] Save_ThenLoad_KeepsEveryField
      // [Test] SaveTwice_LoadReturnsLatest
      // [Test] Load_ReturnsIndependentObject (sửa object đã load không làm đổi dữ liệu đã lưu cho tới khi Save)
  }
  public sealed class InMemoryProfileRepositoryTests : ProfileRepositoryContract { }
  // file trong Path.GetTempPath(), xóa ở TearDown
  public sealed class JsonFileProfileRepositoryTests : ProfileRepositoryContract { }
  ```
- Riêng `JsonFileProfileRepository`: file hỏng → hồ sơ mới, không ném lỗi.

## Kiểm tra trong Unity

Play `Race2` hai lần liên tiếp: âm thanh vẫn chạy; chỉ có một object `AppRoot` trong `DontDestroyOnLoad`. File
`profile.json` xuất hiện trong `persistentDataPath` (in đường dẫn bằng `Debug.Log` một lần).

## Câu hỏi suy ngẫm

1. Nếu `InMemoryProfileRepository.Load` trả về **cùng một object** mỗi lần, test nào trong contract sẽ đỏ? Vì sao đó là
   vi phạm LSP?
2. `AppRoot` là static. Vì sao nó không gây ra các vấn đề của 27 singleton cũ?
3. Đổi sang lưu trên cloud thì những file nào thay đổi?

## Nộp bài

`Nộp bài 22`.
