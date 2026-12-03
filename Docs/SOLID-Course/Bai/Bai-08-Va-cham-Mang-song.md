# Bài 08: Va chạm, khiên và mạng sống

**Nguyên tắc:** S, D · **Thời lượng:** 2 buổi · **Cần xong:** Bài 07

## Vì sao

`PlayerCollisionHandler.HandleObstacleHit` cũ gọi lần lượt: `PlayerStats.Dead`, `PlayerAnimation`, `PlayerNetworkState`,
`FindObjectOfType<CameraShake>`, `SpawnEffect`, `AudioManager` hai lần, `PlayerLives`. `PlayerLives` lại gọi
`UI_Notification`, `AudioManager`, `RaceResultManager`, `RaceSpectatorManager`. Khiên được bật bằng cách buff ghi thẳng
vào field public `isShieldOn`.

Bài này tách thành: **cảm biến** (Unity) → **xử lý sát thương** (Core) → **sự kiện** → ai cần thì nghe. Phần phản hồi
(rung, âm thanh) làm ở bài 09.

## Kiến thức cần nắm

- **SRP:** cảm biến chỉ phát hiện va chạm. `RunnerDamageHandler` chỉ quyết định va chạm có tính không. `RunnerLives` chỉ
  đếm mạng và hẹn giờ hồi sinh. `RunnerRespawnFlow` chỉ chuyển trạng thái khi hồi sinh hoặc bị loại.
- **DIP:** cảm biến phụ thuộc `IObstacleHitReceiver`. Xử lý sát thương phụ thuộc `IShieldState` (chỉ đọc), không phụ
  thuộc buff.
- **ISP:** `IShieldState` cho người hỏi, `IShield` cho người bật/tắt.

## Thiết kế

```csharp
// Core/Common/TrackPoint.cs
namespace QuizRun.Core.Common
{
    public readonly struct TrackPoint
    {
        public TrackPoint(float x, float y, float z);
        public float X { get; }
        public float Y { get; }
        public float Z { get; }
    }
}

// Core/Combat
namespace QuizRun.Core.Combat
{
    public interface IShieldState { bool IsActive { get; } }

    public interface IShield : IShieldState
    {
        void Add(object source);
        bool Remove(object source);
        event Action<bool> ActiveChanged;
    }

    public sealed class Shield : IShield { }          // active khi còn ít nhất một source

    public sealed class LivesSettings
    {
        public LivesSettings(int maxLives, float respawnDelay, float respawnSpeedFactor, float respawnShieldSeconds);
    }

    public sealed class RunnerLives : ITickable
    {
        public RunnerLives(LivesSettings settings);
        public int Max { get; }
        public int Current { get; }
        public int Deaths { get; }
        public bool IsRespawning { get; }
        public float RespawnRemaining { get; }
        public bool IsEliminated { get; }
        public void LoseLife();                       // bỏ qua nếu đang chờ hồi sinh hoặc đã bị loại
        public void CancelRespawn();                  // trận kết thúc trong lúc chờ
        public event Action<int> LifeLost;            // số mạng còn lại
        public event Action Respawned;
        public event Action Eliminated;
        public void Tick(float deltaTime);
    }

    public interface IObstacleHitReceiver { void HandleObstacleHit(TrackPoint point); }

    public sealed class RunnerDamageHandler : IObstacleHitReceiver
    {
        public RunnerDamageHandler(RunnerId runner, RunnerStateMachine machine, RunnerLives lives,
                                   IShieldState shield, IEventBus bus);
        // Bỏ qua nếu khiên đang bật hoặc state là WaitingStart, Frozen, Dead, Finished, Eliminated.
        // Ngược lại theo thứ tự: machine → Dead; bus.Publish(RunnerHitEvent); lives.LoseLife().
    }

    public sealed class RunnerRespawnFlow : IDisposable
    {
        public RunnerRespawnFlow(RunnerId runner, RunnerMotion motion, RunnerStateMachine machine,
                                 RunnerLives lives, LivesSettings settings, IEventBus bus);
        // Respawned → motion.ScaleNaturalSpeed(factor, baseSpeed); machine → Running; Publish(RunnerRespawnedEvent)
        // Eliminated → machine → Eliminated; Publish(RunnerEliminatedEvent(runner, motion.Z))
    }

    /// Tạm thời: bật khiên vài giây sau khi hồi sinh. Bài 15 thay bằng buff khiên mà không sửa class nào ở trên.
    public sealed class TimedShieldGrant : ITickable, IDisposable
    {
        public TimedShieldGrant(RunnerId runner, IShield shield, IEventBus bus, float seconds);
    }

    public readonly struct RunnerHitEvent
    {
        public RunnerHitEvent(RunnerId runner, TrackPoint point);
        public RunnerId Runner { get; }
        public TrackPoint Point { get; }
    }
    public readonly struct RunnerRespawnedEvent
    {
        public RunnerRespawnedEvent(RunnerId runner);
        public RunnerId Runner { get; }
    }
    public readonly struct RunnerEliminatedEvent
    {
        public RunnerEliminatedEvent(RunnerId runner, float z);
        public RunnerId Runner { get; }
        public float Z { get; }
    }
}

// Gameplay/Runner
namespace QuizRun.Gameplay.Runner
{
    /// Gắn lên prefab vật cản, thay cho tag "Obstacle".
    public sealed class ObstacleMarker : MonoBehaviour { }

    public sealed class RunnerHitSensor : MonoBehaviour
    {
        public void Construct(IObstacleHitReceiver receiver);
        private void OnTriggerEnter(Collider other);
        // other.GetComponentInParent<ObstacleMarker>() != null → receiver.HandleObstacleHit(điểm gần nhất, đổi sang
        // TrackPoint)
    }
}
```

Data: thêm `LivesSettingsAsset` (3 mạng, hồi sinh sau 5 s, giữ 100% tốc độ, khiên 3 s) với `CreateSettings()`.

## Ràng buộc

- Không dùng tag chuỗi để nhận diện vật cản.
- `RunnerDamageHandler` không biết camera, âm thanh, UI. Không có `RunnerLives.Current` nào bị đọc ở Gameplay trong bài
  này.
- Nhớ: va chạm trigger cần Rigidbody ở một bên. Đặt Rigidbody **kinematic** ở gốc nhân vật.

## Test bắt buộc

- `Shield`: chưa có source thì tắt; thêm hai source, gỡ một vẫn bật, gỡ cả hai thì tắt; `ActiveChanged` chỉ bắn khi đổi.
- `RunnerLives`: mất một mạng → `LifeLost(2)`, `IsRespawning`; sau `RespawnDelay` → `Respawned`; mất mạng thứ ba →
  `Eliminated`, không hồi sinh; `LoseLife` khi đang chờ hồi sinh bị bỏ qua; `CancelRespawn` thì không hồi sinh; `Deaths`
  đúng.
- `RunnerDamageHandler` (dùng `EventBus` thật và đếm event nhận được):
  - Khiên bật: không có gì xảy ra.
  - Va chạm khi Running: state → Dead, đúng một `RunnerHitEvent`, `Current` giảm 1.
  - Va chạm lần hai khi đang Dead: bị bỏ qua.
  - Va chạm khi WaitingStart hoặc Frozen: bị bỏ qua.
- `RunnerRespawnFlow`: sau thời gian hồi sinh → state Running, tốc độ tự nhiên được giữ, có `RunnerRespawnedEvent`; hết
  mạng → Eliminated và `RunnerEliminatedEvent` có đúng Z.
- `TimedShieldGrant`: sau `RunnerRespawnedEvent` khiên bật, sau `seconds` thì tắt; event của runner khác không ảnh
  hưởng.

## Kiểm tra trong Unity

Đặt vài khối có `ObstacleMarker` + collider trigger trong `Sandbox2`. Play: đâm vào thì nhân vật dừng (animation chết),
5 giây sau chạy tiếp, xuyên qua vật cản trong 3 giây đầu nhờ khiên; lần thứ ba thì dừng hẳn. Tạm `Debug.Log` trong
installer khi nhận các event để quan sát.

## Câu hỏi suy ngẫm

1. Vì sao publish `RunnerHitEvent` **trước** khi gọi `lives.LoseLife()`?
2. Bài 15 sẽ thay `TimedShieldGrant` bằng buff khiên. Những class nào của bài này sẽ không phải sửa một dòng nào? Điều
   đó chứng minh nguyên tắc gì?
3. Nếu sau này có vật cản chỉ làm chậm (không mất mạng), bạn đặt logic đó ở đâu?

## Nộp bài

`Nộp bài 08`.
