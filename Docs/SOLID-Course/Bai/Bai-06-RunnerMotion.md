# Bài 06: Chuyển động nhân vật và view

**Nguyên tắc:** S, Humble Object · **Thời lượng:** 2 buổi · **Cần xong:** Bài 05

## Vì sao

`PlayerStats` cũ vừa là cấu hình, vừa tính gia tốc, vừa giữ trạng thái khóa/chết/về đích, vừa tự đăng ký vào registry.
`PlayerLaneSwitcher` thì vừa đổi làn vừa cho nhân vật chạy thẳng về phía trước. Mọi thứ trộn với `transform` nên không
test được chuyển động nếu không có scene.

Bài này tách: **luật chuyển động** (C# thuần) và **hiển thị** (MonoBehaviour chỉ đặt `transform.position`).

## Kiến thức cần nắm

- **SRP:** `SpeedModel` chỉ biết công thức tốc độ. `RunnerMotion` chỉ biết vị trí, làn, tốc độ. `RunnerView` chỉ biết
  chép vị trí ra `transform`.
- **Humble Object:** phần khó test (MonoBehaviour) càng mỏng càng tốt.
- Dùng `Stat` của bài 03 cho tốc độ chạy và tốc độ đổi làn: buff sau này chỉ cần thêm modifier.

## Thiết kế

```csharp
// Core/Common/Difficulty.cs
namespace QuizRun.Core.Common { public enum Difficulty { Easy = 0, Medium = 1, Hard = 2 } }

// Core/Track/IFocusProvider.cs: "tâm thế giới" để dựng map, spawn quanh đó (dùng từ bài 11)
namespace QuizRun.Core.Track { public interface IFocusProvider { float FocusZ { get; } } }

// Core/Runner
namespace QuizRun.Core.Runner
{
    public readonly struct RunnerId : IEquatable<RunnerId>
    {
        public RunnerId(int value);
        public int Value { get; }
        // Equals, GetHashCode, ==, !=, ToString
    }

    public sealed class RunnerSettings
    {
        public RunnerSettings(float baseSpeed, float acceleration, float maxSpeed, float laneChangeSpeed,
                              float jumpHeight, float jumpDuration, float slideDuration, float inputBufferTime);
        // property get cho từng số; constructor kiểm tra > 0 và baseSpeed ≤ maxSpeed
    }

    public sealed class SpeedModel
    {
        public SpeedModel(float baseSpeed, float acceleration, float maxSpeed);
        public float BaseSpeed { get; }
        public float MaxSpeed { get; }
        public float Accelerate(float currentSpeed, float deltaTime);   // cộng gia tốc, kẹp MaxSpeed
        // v sau khi đi distance mét từ vạch xuất phát (v = v0 + a·t, chặn vMax)
        public float SpeedAtDistance(float distance);
    }

    public sealed class RunnerMotion : ITickable, IFocusProvider
    {
        public RunnerMotion(RunnerSettings settings, LaneLayout lanes, SpeedModel speed, int startLane, float startZ);

        public IModifiableStat ForwardSpeed { get; }      // BaseValue = tốc độ tự nhiên, tăng dần theo gia tốc
        public IModifiableStat LaneChangeSpeed { get; }   // BaseValue = settings.LaneChangeSpeed
        public float X { get; }
        public float Z { get; }
        public float Height { get; }                      // do state nhảy đặt (bài 07)
        public int CurrentLane { get; }                   // làn đích nếu đang đổi
        public bool IsChangingLane { get; }
        public bool IsMoving { get; }

        public void Resume();                             // chạy tiếp, giữ tốc độ tự nhiên
        public void Stop();                               // dừng tiến và đổi làn, KHÔNG mất tốc độ tự nhiên
        public bool TryChangeLane(int direction);         // -1 trái, +1 phải; false nếu đang đổi, ở mép, hoặc đang dừng
        public void SetHeight(float height);
        public void ScaleNaturalSpeed(float factor, float minimum);   // dùng khi hồi sinh (bài 08)

        public event Action<int, int> LaneChangeStarted;  // (từ làn, tới làn)
        // tăng tốc, tiến theo Z, trượt dần sang làn đích rồi khớp đúng X
        public void Tick(float deltaTime);
    }
}

// Data/RunnerSettingsAsset.cs
namespace QuizRun.Data
{
    [CreateAssetMenu(menuName = "QuizRun/Runner Settings", fileName = "RunnerSettings")]
    public sealed class RunnerSettingsAsset : ScriptableObject
    {
        [SerializeField] private float baseSpeed = 10f;
        [SerializeField] private float[] accelerationByDifficulty = { 0.12f, 0.2f, 0.3f };   // [Easy, Medium, Hard]
        [SerializeField] private float maxSpeed = 60f;
        [SerializeField] private float laneChangeSpeed = 15f;
        [SerializeField] private float jumpHeight = 2f;
        [SerializeField] private float jumpDuration = 0.6f;
        [SerializeField] private float slideDuration = 1f;
        [SerializeField] private float inputBufferTime = 0.2f;
        public RunnerSettings CreateSettings(Difficulty trackDifficulty);
        public SpeedModel CreateSpeedModel(Difficulty trackDifficulty);
    }
}

// Gameplay/Runner/RunnerView.cs
namespace QuizRun.Gameplay.Runner
{
    public sealed class RunnerView : MonoBehaviour
    {
        [SerializeField] private float groundY;
        public void Construct(RunnerMotion motion);
        private void LateUpdate();   // transform.position = (X, groundY + Height, Z)
    }
}
```

**Nối tạm trong `SandboxInstaller`:** tạo `RunnerMotion`, gọi `Resume()`, đăng ký vào `TickRunner`, `Construct` cho
`RunnerView`. Đăng ký `CommandIssued`: `MoveLeft` → `TryChangeLane(-1)`, `MoveRight` → `TryChangeLane(+1)`. Phần nối tạm
này sẽ được thay ở bài 07, ghi chú `// tạm, thay ở bài 07`.

## Ràng buộc

- `RunnerMotion` không có `Transform`, không có `Vector3`.
- `RunnerView` không tính tốc độ, không đổi làn.
- `RunnerSettingsAsset` là nơi **duy nhất** khai báo độ cao và thời gian nhảy, thời gian trượt. Spawn planner (bài 12)
  sẽ đọc lại từ đây.

## Test bắt buộc

**SpeedModelTests:** `Accelerate` cộng đúng và không vượt `MaxSpeed`; `SpeedAtDistance(0) == BaseSpeed`; khoảng cách rất
lớn cho `MaxSpeed`; gia tốc 0 thì luôn `BaseSpeed`; so với cách tính số (cộng dồn từng bước 0,01 s) sai lệch dưới 1%.

**RunnerMotionTests:**
- Chưa `Resume` thì `Tick` không đổi Z.
- `Resume` rồi `Tick(1)` thì Z tăng đúng tốc độ; tốc độ tự nhiên tăng theo gia tốc.
- Modifier `Multiply(2)` trên `ForwardSpeed` làm Z tăng gấp đôi.
- `TryChangeLane(+1)`: X tiến dần tới làn mới, cuối cùng **khớp đúng** X của làn, `IsChangingLane` thành false,
  `LaneChangeStarted` bắn một lần.
- Ở làn ngoài cùng: `TryChangeLane` ra ngoài trả false.
- Đang đổi làn: lệnh đổi tiếp trả false.
- `Stop` rồi `Resume`: tốc độ tự nhiên được giữ nguyên.
- `ScaleNaturalSpeed(0.5, minimum)` không xuống dưới `minimum`.
- `startLane` sai ném lỗi.

## Kiểm tra trong Unity

Tạo prefab tạm `Prefabs2/RunnerSandbox` (capsule + `RunnerView`). Play: capsule chạy dọc Z và nhanh dần; A/D đổi làn
mượt, dừng đúng trên đường gizmo của bài 02.

## Câu hỏi suy ngẫm

1. Vì sao `Stop()` không đặt tốc độ về 0 như `PlayerStats.LockMoveMent()` cũ?
2. `RunnerMotion` implement `IFocusProvider`. Đó có phải vi phạm SRP không? Vì sao chấp nhận được?
3. Trong code cũ, độ cao nhảy được khai báo ở đâu? Ở Scripts2 thì ở đâu? Lợi ích cụ thể là gì?

## Nộp bài

`Nộp bài 06`.
