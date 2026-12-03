# Kiến trúc Scripts2

Bản thiết kế đích cho QuizRun bản chơi một người, viết lại trong `Assets/Scripts2`. Các bài thực hành xây dần từng phần
của bản thiết kế này.

## 1. Mục tiêu

- **Logic game là C# thuần**, test được trong vài mili giây, không cần mở scene.
- **Phụ thuộc đi một chiều**, được compiler bảo đảm bằng assembly definition (asmdef).
- **Thêm tính năng bằng cách thêm class**: mẫu vật cản, loại buff, loại câu hỏi, nguồn input, hệ quả của câu trả lời.
- **Không singleton, không tìm object.** Mọi phụ thuộc được truyền vào từ một chỗ (Composition Root).
- **Một nguồn sự thật** cho mỗi thông số (làn đường, độ cao nhảy...).
- **Không cấp phát bộ nhớ mỗi frame** (giữ quy tắc trong CLAUDE.md).

## 2. Ý tưởng chính: ports and adapters

```
                 ┌───────────────────────────────┐
                 │           Bootstrap            │  Composition Root: tạo và nối mọi thứ
                 └──┬──────────┬──────────┬───────┘
                    │          │          │
         ┌──────────▼──┐ ┌─────▼─────┐ ┌──▼──────────────┐
         │  Gameplay   │ │    UI     │ │ Infrastructure  │  Adapter: Unity, file, PlayerPrefs, audio
         │(MonoBehav.) │ │ (MVP)     │ │                 │
         └──────┬──────┘ └─────┬─────┘ └──┬──────────────┘
                │   ┌──────────▼──┐       │
                └──►│    Data     │◄──────┘ (Infrastructure không cần Data)
                    │(ScriptableO)│
                    └──────┬──────┘
                           │
                    ┌──────▼──────┐
                    │    Core     │  Luật game + interface (port). Không biết Unity.
                    └─────────────┘
```

- **Core** định nghĩa luật game và các **port** (interface) mà nó cần từ bên ngoài, ví dụ `IAudioService`,
  `IProfileRepository`, `IQuestionSource`.
- **Infrastructure** viết **adapter** cho các port đó bằng API của Unity: `PlayerPrefs`, `JsonUtility`, `AudioSource`,
  `SceneManager`.
- **Gameplay** và **UI** là phần Unity nhìn thấy được (MonoBehaviour, prefab, scene). Chúng gọi Core qua interface và
  không biết Infrastructure.
- **Bootstrap** là nơi duy nhất biết tất cả: tạo object cụ thể, truyền vào nơi cần, giữ vòng đời.

## 3. Assembly definition

| Assembly | Tham chiếu | Ghi chú |
|---|---|---|
| `QuizRun.Core` | (không gì) | Bật **No Engine References**. Không `using UnityEngine`. |
| `QuizRun.Data` | Core | ScriptableObject cấu hình; chuyển dữ liệu sang kiểu của Core. |
| `QuizRun.Infrastructure` | Core | Adapter: âm thanh, lưu trữ, JSON, scene, chất lượng đồ họa. |
| `QuizRun.Gameplay` | Core, Data | MonoBehaviour của trận: nhân vật, cảm biến, spawn, camera, phản hồi. |
| `QuizRun.UI` | Core, Data, `Unity.TextMeshPro`, `UnityEngine.UI` | View + Presenter. |
| `QuizRun.Bootstrap` | tất cả ở trên | Installer của từng scene và `AppRoot`. |
| `QuizRun.Editor` | Core, Data, Infrastructure | Chỉ platform Editor. Công cụ kiểm tra dữ liệu. |
| `QuizRun.Tests.EditMode` | Core, Data, Infrastructure, Gameplay, UI, test runner | Chỉ platform Editor. |

Mỗi assembly nằm trong thư mục cùng tên, bỏ tiền tố `QuizRun.`: `Scripts2/Core`, `Scripts2/Data`... Riêng test nằm ở
`Scripts2/Tests/EditMode`.

Thiết lập chung cho mọi asmdef trên: **Auto Referenced = tắt**, để code cũ trong `Assembly-CSharp` không thể vô tình
dùng code mới.

**Luật phụ thuộc** (vi phạm thì compiler báo lỗi vì asmdef không tham chiếu):
- Core không phụ thuộc gì.
- Gameplay và UI **không** tham chiếu nhau và **không** tham chiếu Infrastructure.
- Không ai tham chiếu Bootstrap.

Vì sao điều này giải quyết vấn đề của code cũ: trong `Assembly-CSharp`, class nào cũng thấy class nào, nên
`RaceStartController` gọi được UI, `CoinCalculator` gọi được Firebase. Ở đây, nếu Gameplay muốn gọi `UnityAudioService`
thì code **không biên dịch được**; cách duy nhất là xin một `IAudioService` qua constructor.

## 4. Cây thư mục

```
Assets/Scripts2/
  Core/                     QuizRun.Core
    Common/                 ITickable, IRandom, SystemRandom, Timer, IEventBus, EventBus, DisposableBag,
                            TrackPoint, Difficulty
    Track/                  LaneLayout, TrackConfig, IFocusProvider, BlockWindow
    Stats/                  Stat, StatModifier, IReadOnlyStat, IModifiableStat
    Input/                  RunnerCommand, IRunnerCommandSource, SwipeDetector, CompositeCommandSource
    Runner/                 RunnerId, RunnerSettings, SpeedModel, RunnerMotion, RunnerController, InputBuffer
    Runner/States/          IRunnerState, RunnerStateMachine, các state
    Combat/                 Shield, RunnerLives, RunnerDamageHandler, RunnerRespawnFlow, RespawnShieldGranter,
                            event va chạm
    Audio/                  SfxId, IAudioService, IMusicService, IVolumeChannel, NullAudioService
    Spawning/               SpawnEntry, SpawnCatalog, SpawnRules, SpawnPlanner, IRowPattern, IGapStep,
                            CoinPatternExpander, SpawnTimeline
    Spawning/Patterns/      các mẫu hàng vật cản, decorator, bước lấp khoảng trống, hình coin
    Buffs/                  IBuffBlueprint, IBuffEffect, IBuffTarget, BuffController, các effect
    Inventory/              Inventory<T>, IItemUser, BuffItemUser
    Economy/                CoinWallet, IMagnet, MagnetState, IPickupEffect, các pickup effect
    Quiz/                   Question, IQuestionSource, ShuffleBag<T>, QuestionPicker, QuizSession,
                            QuizCoordinator, QuestionRow
    Quiz/Consequences/      FreezeDuringQuiz, QuizBuffReward
    Scoring/                IScoreRule<T>, ScoreBoard, StreakTracker, QuizScoring, CoinScoring, FinishBonusStep
    Race/                   RaceSetup, RaceSetupSelection, RaceSession, RaceReferee, RaceEndPipeline, RaceResult
    Profile/                PlayerProfile, IProfileRepository, ICharacterCatalog, OwnershipPolicy, ShopService,
                            các bước cuối trận
    Settings/               GameSettings, ISettingsStore, ISettingsApplier, SettingsService
    App/                    ISceneLoader, GameScene, IApplicationQuitter
    Bots/                   BotCommandSource (bài bonus)
  Data/                     QuizRun.Data: *Asset (ScriptableObject) + adapter như AnimationCurveAdapter
  Infrastructure/           QuizRun.Infrastructure: UnityAudioService, SfxLibrary, JsonQuestionSource,
                            JsonFileProfileRepository, PlayerPrefsSettingsStore, các applier, UnitySceneLoader
  Gameplay/                 QuizRun.Gameplay
    Loop/                   TickRunner
    Runner/                 RunnerView, RunnerBody, RunnerAnimatorView, RunnerHitboxShaper, các sensor
    Input/                  KeyboardCommandSource, TouchSwipeCommandSource
    World/                  BlockStreamer (dùng cho cả map và đường ray), WorldCurvature
    Spawning/               SpawnStreamer, ISpawnHandler, các handler, view của vật cản/pickup/câu hỏi
    CameraRig/              CameraRig, ICameraMode, các mode, CameraShaker, CameraDirector
    Feedback/               HitFeedback, QuizFeedback, VfxPlayer
  UI/                       QuizRun.UI: View (MonoBehaviour) + Presenter (C# thuần) cho HUD, quiz, kết quả, menu, shop
  Bootstrap/                QuizRun.Bootstrap: AppRoot, AppConfig, SandboxInstaller, RaceInstaller,
                            MenuInstaller, ShopInstaller
  Editor/                   QuizRun.Editor
  Tests/EditMode/           QuizRun.Tests.EditMode
Assets/Scenes2/             Sandbox2, Race2, Menu2, Shop2
Assets/Prefabs2/            prefab mới (dùng lại model, material, animation có sẵn)
Assets/Data2/               asset ScriptableObject mới
```

Namespace theo thư mục: `QuizRun.Core.Runner`, `QuizRun.Gameplay.World`, `QuizRun.UI.Hud`...

## 5. Các module của Core

| Module | Trách nhiệm | Kiểu chính | Bài |
|---|---|---|---|
| Common | Hạ tầng nhỏ dùng chung | `ITickable`, `IRandom`, `Timer`, `IEventBus` | 04 |
| Track | Hình học đường đua | `LaneLayout`, `TrackConfig`, `IFocusProvider`, `BlockWindow` | 02, 11 |
| Stats | Giá trị có modifier | `Stat`, `IReadOnlyStat`, `IModifiableStat` | 03 |
| Input | Lệnh điều khiển | `RunnerCommand`, `IRunnerCommandSource`, `SwipeDetector` | 05 |
| Runner | Chuyển động, trạng thái | `RunnerMotion`, `RunnerStateMachine`, `InputBuffer` | 06, 07 |
| Combat | Va chạm, khiên, mạng sống | `Shield`, `RunnerLives`, `RunnerDamageHandler` | 08 |
| Audio | Port âm thanh | `SfxId`, `IAudioService`, `NullAudioService` | 09 |
| Spawning | Kế hoạch và dòng thời gian spawn | `SpawnPlanner`, `IRowPattern`, `IGapStep`, `SpawnTimeline` | 12–14 |
| Buffs | Buff có stack và thời hạn | `IBuffBlueprint`, `IBuffEffect`, `BuffController` | 15 |
| Inventory, Economy | Túi đồ, xu, nam châm, pickup | `Inventory<T>`, `CoinWallet`, `IPickupEffect` | 16 |
| Quiz | Câu hỏi, phiên hỏi đáp | `Question`, `QuestionPicker`, `QuizSession`, `QuizCoordinator` | 17, 18 |
| Scoring | Điểm, chuỗi trả lời đúng | `IScoreRule<T>`, `ScoreBoard`, `StreakTracker` | 19 |
| Race | Đếm ngược, xếp hạng, cuối trận | `RaceSession`, `RaceReferee`, `RaceEndPipeline` | 20, 23 |
| Profile | Hồ sơ, nhân vật, mua bán | `PlayerProfile`, `IProfileRepository`, `ShopService` | 22, 24 |
| Settings, App | Cài đặt, chuyển scene | `SettingsService`, `ISettingsApplier`, `ISceneLoader` | 25 |

## 6. Composition Root và vòng đời

**Installer.** Mỗi scene có một installer (`RaceInstaller`, `MenuInstaller`...) là MonoBehaviour với
`[DefaultExecutionOrder(-1000)]`. Trong `Awake` nó:
1. Lấy dịch vụ cấp ứng dụng từ `AppRoot` (từ bài 22).
2. Đọc các asset cấu hình được kéo vào Inspector.
3. `new` các object Core theo đúng thứ tự phụ thuộc.
4. Gọi `Construct(...)` trên các MonoBehaviour trong scene (được kéo vào bằng `[SerializeField]`).
5. Đăng ký các `ITickable` vào `TickRunner`.
6. Giữ mọi subscription trong một `DisposableBag` và `Dispose()` ở `OnDestroy`.

**MonoBehaviour nhận phụ thuộc** bằng một method `Construct(...)` công khai, không tự tìm:

```csharp
public sealed class RunnerView : MonoBehaviour
{
    private RunnerMotion _motion;
    public void Construct(RunnerMotion motion) => _motion = motion;
}
```

**Prefab sinh lúc chạy** (vật cản, coin, câu hỏi) không giữ tham chiếu tới object trong scene. Chúng được tạo bởi một
handler hoặc factory, và handler gọi `Init(...)` ngay sau khi lấy từ pool. Nhờ vậy vấn đề `{fileID: 0}` của code cũ biến
mất hẳn.

**Tick.** Logic Core không có `Update`. Class nào cần chạy theo thời gian thì implement
`ITickable.Tick(float deltaTime)`. `TickRunner` (MonoBehaviour duy nhất có vòng lặp) gọi lần lượt theo thứ tự đăng ký.
Test chỉ cần gọi `Tick(0.1f)`.

**AppRoot** (bài 22) là object duy nhất `DontDestroyOnLoad`, giữ dịch vụ sống qua các scene: âm thanh, nhạc, cài đặt, hồ
sơ, danh mục nhân vật, chuyển scene, cấu hình trận sắp chơi. Installer lấy nó bằng `AppRoot.GetOrCreate(appConfig)`. Đây
là **chỗ static duy nhất** được phép, và chỉ installer thấy được vì nằm trong assembly Bootstrap mà không ai tham chiếu.

## 7. Giao tiếp giữa các hệ thống

| Cách | Khi nào dùng | Ví dụ |
|---|---|---|
| Gọi method qua interface | A cần B làm việc hoặc trả lời ngay | `RunnerController` gọi `IRunnerState.Handle(cmd)` |
| C# event trên object | Người nghe biết rõ nguồn và nguồn sống lâu | `RunnerLives.LifeLost`, `Stat.ValueChanged` |
| `IEventBus` của trận | Nhiều module cùng nghe; phía phát không cần biết ai | `RunnerHitEvent`, `CoinCollectedEvent` |

`IEventBus` là **một instance** tạo bởi `RaceInstaller` cho mỗi trận, không phải static. Event là `readonly struct` để
không cấp phát.

Các event của trận (định nghĩa dần qua các bài):

| Event | Phát bởi | Ai nghe |
|---|---|---|
| `RunnerHitEvent` | `RunnerDamageHandler` | phản hồi va chạm (`HitFeedback`) |
| `RunnerRespawnedEvent` | `RunnerRespawnFlow` | khiên hồi sinh (`RespawnShieldGranter`) |
| `RunnerEliminatedEvent` | `RunnerRespawnFlow` | trọng tài (`EliminationReporter`), phản hồi |
| `CoinCollectedEvent` | `CoinPickupEffect` | điểm coin (`CoinScoring`), âm thanh |
| `ItemCollectedEvent`, `ItemUsedEvent` | `ItemPickupEffect`, `BuffItemUser` | âm thanh, hiệu ứng |
| `QuizStartedEvent`, `QuestionAnsweredEvent` | `QuizCoordinator` | dừng nhân vật, buff thưởng/phạt, `QuizScoring` |
| `QuizScoredEvent` | `QuizScoring` (sau khi đã cập nhật streak và điểm) | âm thanh đúng/sai/streak, popup streak |
| `RunnerFinishedEvent` | `RunnerFinishFlow` | phản hồi về đích |

Thông báo trên HUD (mất mạng, hết mạng) nghe thẳng event C# của `RunnerLives`, vì chúng gắn với đúng một nhân vật.

Việc cuối trận cần **thứ tự** (thưởng hạng → cộng xu → so kỷ lục → lưu hồ sơ) không dùng event mà dùng
`RaceEndPipeline`: một danh sách `IRaceEndStep` chạy tuần tự, khai báo ở installer (bài 20, 23).

## 8. Cấu hình và một nguồn sự thật

ScriptableObject trong `QuizRun.Data` giữ số liệu do người thiết kế chỉnh. Lúc chạy, installer gọi `CreateXxx()` để
chuyển sang kiểu thuần của Core. ScriptableObject **không giữ trạng thái chạy** (đây là lý do buff cũ phải cẩn thận với
`this` làm khóa).

| Thông số | Nguồn duy nhất | Ai dùng |
|---|---|---|
| X của các làn | `TrackLayoutAsset` → `LaneLayout` | chuyển động, spawn, hiệu ứng, bot |
| Tốc độ, gia tốc, tốc độ đổi làn | `RunnerSettingsAsset` → `RunnerSettings` | chuyển động, spawn planner |
| Độ cao/thời gian nhảy, thời gian trượt | `RunnerSettingsAsset` | state nhảy/trượt, spawn planner, mẫu coin vòng cung |
| Độ dài đường đua, độ khó | `RaceSetup` chọn ở menu, lưu trong `AppRoot` | `TrackConfig`, gia tốc, thời gian trả lời |

Spawn planner tự tính thời gian đổi làn = khoảng cách làn / tốc độ đổi làn, không khai báo con số riêng.

Code cũ có `jumpHeight` ở hai nơi và hai nơi đã lệch nhau (`SpawnProfile.asset` là 3.5, `PlayerJump` trên
`character.prefab` là 2). Trong Scripts2 điều đó không xảy ra được vì chỉ có một chỗ khai báo.

## 9. Luật kiến trúc

Luật cứng L1–L7 (vi phạm là trượt bài) nằm trong [03-Quy-trinh-review.md](03-Quy-trinh-review.md). Các luật nên theo:

1. Field của MonoBehaviour là `[SerializeField] private`. Không có field public ghi được; trạng thái đổi qua method.
2. Class C# thuần mặc định `sealed`. Chỉ bỏ `sealed` khi thật sự thiết kế để kế thừa.
3. Constructor kiểm tra tham số (`ArgumentNullException`, `ArgumentOutOfRangeException`). Object luôn ở trạng thái hợp
   lệ.
4. Mọi thời gian đi qua `Tick(deltaTime)`; mọi ngẫu nhiên đi qua `IRandom`. Không gọi `UnityEngine.Random` hay `Time`
   trong logic.
5. Ai `Subscribe` thì người đó (hoặc installer) `Dispose`. Không để event treo sau khi đổi scene.
6. Trong `Update`, `LateUpdate`, `Tick`: không `new` class, không ghép chuỗi, không LINQ, không `foreach` trên
   interface. Cập nhật chữ bằng `TMP_Text.SetText("{0}", value)`.
7. Không dùng `?.` hay `??` với object của Unity (MonoBehaviour, GameObject, Component). Dùng `if (x != null)`.
8. Một file một kiểu public, tên file trùng tên kiểu.
9. Comment tiếng Việt thoải mái; tên kiểu, method, biến bằng tiếng Anh.
10. Unity 2022.3 dùng C# 9: không dùng `record` và `init` (cần thêm cấu hình); dùng `readonly struct` và `sealed class`.

## 10. Ánh xạ từ Scripts cũ sang Scripts2

Mỗi mục: file cũ, vấn đề, rồi phần thay thế trong Scripts2 và bài thực hành.

- `PlayerStats`: 30 file phụ thuộc, field public, 6 cờ bool.
  → `RunnerMotion` + `Stat` + `RunnerStateMachine` (bài 03, 06, 07).
- `PlayerJump`, `PlayerSlide`, `PlayerLaneSwitcher`: tham chiếu chéo, lặp `IsAuthority`.
  → state `Jumping`, `Sliding` + `RunnerMotion` + `InputBuffer` (bài 06, 07).
- `PlayerInput`: người dùng phụ thuộc class cụ thể.
  → `IRunnerCommandSource` + nguồn bàn phím / vuốt / gộp (bài 05).
- `PlayerCollisionHandler`: gọi 7 hệ thống, `FindObjectOfType`.
  → `RunnerHitSensor` → `RunnerDamageHandler` → event → phản hồi (bài 08, 09).
- `PlayerLives`: điều phối cả UI, âm thanh, camera.
  → `RunnerLives` + `RunnerRespawnFlow` + presenter (bài 08, 21).
- `AudioManager`, `MusicManager`: mảng song song, singleton.
  → `IAudioService` + `SfxLibrary` (bài 09).
- `CameraFollow`: 4 chế độ trong một class.
  → `CameraRig` + `ICameraMode` + `CameraDirector` (bài 10).
- `MapSpawner`, `TracksSpawner`, `WorldFocus`: dò singleton mỗi frame.
  → `IFocusProvider` + `BlockWindow` + `BlockStreamer` (bài 11).
- `SpawnPlanner`, `SpawnProfile`, `CoinPatternBuilder`: tốt, nhưng dùng `UnityEngine.Random` toàn cục và `switch`.
  → `SpawnPlanner` + `IRowPattern` + `IGapStep` + `IRandom` + `ICurve` (bài 12, 13).
- `ObstacleSpawnPointGenerator`, `LocalObstacleSpawner`: `switch` theo loại spawn.
  → `SpawnTimeline` + `SpawnStreamer` + `ISpawnHandler` (bài 14).
- `Buff`, `SpeedBuff`, `SlowDebuff`, `ShieldBuff`, `CoinBuff`, `BuffImmediately`: lỗi chụp `sideSpeed`, trùng code,
  hệ cũ còn sót.
  → `IBuffBlueprint` + `IBuffEffect` + `BuffController` + modifier của `Stat` (bài 15).
- `SpeedBuffItem`, `ShieldBuffItem`, `CoinBuffItem`, `CoinItem`: 3 class trùng nhau, danh sách static.
  → `PickupView` + `IPickupEffect` + handler (bài 16).
- `InventoryManager`, `InventoryUI`: UI tự áp buff.
  → `Inventory<T>` + `IItemUser` + presenter (bài 16, 21).
- `QuestionManager`, `QuestionTrigger`: god class, chuỗi "math"/"english" cố định, 2 nút.
  → nguồn câu hỏi, `ShuffleBag`, `QuestionPicker`, `QuizSession`, `QuestionRow`, các hệ quả, MVP (bài 17, 18).
- `PlayerScoreManager`, `QuizScoreRule`, `RankBonusRule`: khá tốt; streak nằm chung.
  → `ScoreBoard` + `IScoreRule` + `QuizScoring` + `StreakTracker` (bài 19).
- `RaceStartController`, `RaceResultManager`, `FinishLine`: gọi thẳng UI và điểm.
  → `RaceSession` + `RaceReferee` + `FinishLineView` (bài 20).
- Các script HUD: dò mỗi frame, singleton.
  → presenter + view (bài 21).
- `UserProfileService`, `AuthService`, `BackendMode`: nhánh `if` theo backend.
  → `PlayerProfile` + `IProfileRepository` (file JSON / bộ nhớ) (bài 22).
- `CoinCalculator`: vừa đếm vừa lưu, field public.
  → `CoinWallet` + `CoinDepositStep` (bài 16, 23).
- `ShopUI`, `CharacterDatabase`, `CharacterCatalog`: dùng chỉ số mảng làm id.
  → `ICharacterCatalog` (id dạng chuỗi) + `ShopService` + presenter (bài 24).
- `FrameRateSettings`, `GraphicsQualitySettings`, `SettingsPanelUI`, `MatchSettings`: static toàn cục.
  → `SettingsService` + `ISettingsApplier`; `RaceSetup` trong AppRoot (bài 25).
- Lobby, Network, Room, Leaderboard, Spectator, Auth: phần multiplayer, ngoài phạm vi.

## 11. Sống chung với Scripts cũ trong cùng project

- **Trùng tên class** (`PlayerStats`, `CoinItem`...): code cũ nằm ở namespace toàn cục.
  Cách xử lý: code mới có namespace `QuizRun.*` và asmdef riêng nên không đụng nhau.
- **`AudioManager`, `MusicManager` cũ tự tạo trong mọi scene** (`RuntimeInitializeOnLoadMethod`): nhạc cũ phát cả
  trong scene mới, tiếng click cũ gắn vào nút mới.
  Cách xử lý: `LegacyServicesSilencer` trong Bootstrap tắt hai GameObject đó khi scene Scripts2 mở (bài 09). Đây là
  ngoại lệ duy nhất được dùng `GameObject.Find`, có ghi chú rõ.
- **`FrameRateSettings`, `GraphicsQualitySettings` cũ cũng tự chạy**: đặt FPS/chất lượng theo khóa PlayerPrefs cũ.
  Cách xử lý: vô hại, vì `SettingsService` mới áp lại sau. Dùng khóa PlayerPrefs riêng, tiền tố `qr2.`.
- **`FpsCounter` cũ hiện trong Development Build**: tự tạo.
  Cách xử lý: giữ lại, có ích khi đo hiệu năng.
- **Prefab cũ chứa script cũ**: nhân bản prefab cũ là kéo theo `PlayerStats`, `BuffImmediately`...
  Cách xử lý: tạo prefab mới trong `Assets/Prefabs2` từ model gốc. Nếu nhân bản thì xóa hết component cũ.
- **Scene cũ** dùng script cũ.
  Cách xử lý: tạo scene mới trong `Assets/Scenes2`. Không mở scene cũ ra sửa.
- **Build Settings** cần scene mới.
  Cách xử lý: thêm scene mới vào cuối danh sách, không xóa scene cũ.
