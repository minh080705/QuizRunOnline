# Bài 04: Tick, Random, Timer, EventBus và Composition Root

**Nguyên tắc:** D · **Thời lượng:** 2 buổi · **Cần xong:** Bài 03

## Vì sao

Ba thói quen của code cũ làm logic không test được:
- **Thời gian:** logic tự đọc `Time.deltaTime`, `Time.time` và dùng coroutine (`PlayerLives.RespawnRoutine`,
  `PlayerBuffManager.Timeout`). Muốn test "hồi sinh sau 5 giây" phải chờ thật 5 giây.
- **Ngẫu nhiên:** `SpawnPlanner` gọi `UnityEngine.Random` toàn cục. Không lặp lại được một ván để tìm lỗi.
- **Sự kiện static và singleton:** `RaceStartController.OnRaceStarted`, `PlayerContext.OnLocalPlayerReady`,
  `XxxManager.Instance`. Ai cũng nghe được, ai cũng gọi được, và trạng thái còn sót lại sau khi đổi scene.

Bài này tạo các "port" nhỏ để logic **xin** thời gian, số ngẫu nhiên và kênh sự kiện từ bên ngoài, cùng với
**Composition Root** đầu tiên để nối chúng.

## Kiến thức cần nắm

- **DIP:** logic phụ thuộc `IRandom`, không phụ thuộc `UnityEngine.Random`. Ai tạo `IRandom` cụ thể là việc của
  installer.
- **Composition Root:** một chỗ duy nhất dùng `new` cho dịch vụ và nối mọi thứ. Ở Unity, đó là MonoBehaviour installer
  chạy đầu tiên trong scene.
- **Pure DI:** không dùng framework DI (Zenject, VContainer). Tự `new` và truyền qua constructor, để nhìn rõ mọi phụ
  thuộc.

## Thiết kế

```csharp
// Core/Common
namespace QuizRun.Core.Common
{
    public interface ITickable { void Tick(float deltaTime); }

    public interface IRandom
    {
        int Range(int minInclusive, int maxExclusive);
        float Range(float minInclusive, float maxInclusive);
        float Value { get; }                               // [0, 1)
    }

    public sealed class SystemRandom : IRandom             // bọc System.Random
    {
        public SystemRandom(int seed);
    }

    public sealed class Timer : ITickable
    {
        public Timer(float duration);                      // duration > 0
        public float Duration { get; }
        public float Remaining { get; }
        public bool IsRunning { get; }
        public void Start();                               // chạy lại từ đầu
        public void Start(float duration);
        public void Stop();                                // dừng, không bắn Completed
        public event Action Completed;                     // bắn đúng một lần khi hết giờ
        public void Tick(float deltaTime);
    }

    public interface IEventBus
    {
        void Publish<T>(in T evt) where T : struct;
        IDisposable Subscribe<T>(Action<T> handler) where T : struct;   // Dispose() để hủy đăng ký
    }

    public sealed class EventBus : IEventBus { }

    public sealed class DisposableBag : IDisposable
    {
        public void Add(IDisposable item);
        public void Dispose();                             // dispose theo thứ tự ngược; gọi lần hai không làm gì
    }
}

// Gameplay/Loop/TickRunner.cs
namespace QuizRun.Gameplay.Loop
{
    /// MonoBehaviour duy nhất gọi Tick cho logic Core.
    public sealed class TickRunner : MonoBehaviour
    {
        public void Add(ITickable tickable);
        public void Remove(ITickable tickable);
        private void Update();          // vòng for, Time.deltaTime; Add/Remove trong lúc đang tick phải an toàn
    }
}

// Gameplay/Debug/PingFlashView.cs: đổi màu một cube trong 0,2 giây khi được gọi
namespace QuizRun.Gameplay.DebugTools
{
    public sealed class PingFlashView : MonoBehaviour { public void Flash(); }
}

// Bootstrap/Sandbox/SandboxInstaller.cs
namespace QuizRun.Bootstrap
{
    [DefaultExecutionOrder(-1000)]
    public sealed class SandboxInstaller : MonoBehaviour
    {
        [SerializeField] private TickRunner tickRunner;
        [SerializeField] private PingFlashView pingView;
        private readonly DisposableBag _disposables = new DisposableBag();
        private void Awake();       // tạo EventBus, Timer(2s); Completed → Publish(new SandboxPing(...)) → Start lại;
                                    // Subscribe<SandboxPing> → pingView.Flash(); đăng ký Timer vào tickRunner
        private void OnDestroy();   // _disposables.Dispose()
    }

    public readonly struct SandboxPing { public SandboxPing(int count); public int Count { get; } }
}
```

## Ràng buộc

- `EventBus.Publish` không cấp phát bộ nhớ. Hủy đăng ký trong lúc đang publish (handler tự Dispose chính nó) phải an
  toàn.
- `Timer.Tick` với `deltaTime` lớn hơn `Remaining` vẫn chỉ bắn `Completed` một lần.
- `TickRunner` không cấp phát trong `Update`.
- Không có class nào ngoài installer gọi `new EventBus()` hay `new SystemRandom()`.

## Test bắt buộc

**SystemRandomTests:** cùng seed cho cùng dãy số; `Range(int)` không bao giờ trả `maxExclusive` (lặp 10.000 lần);
`Range(float)` nằm trong khoảng; `Value` trong [0, 1).

**TimerTests:** chưa Start thì Tick không làm gì; hết giờ bắn `Completed` đúng một lần; `Remaining` giảm đúng; `Stop`
không bắn; `Start()` chạy lại từ đầu; deltaTime quá lớn vẫn một lần; `duration ≤ 0` ném lỗi.

**EventBusTests:** publish khi chưa có ai nghe không lỗi; một người nghe nhận đúng dữ liệu; hai người nghe đều nhận;
Dispose rồi thì không nhận nữa; hai loại event khác nhau không lẫn; handler tự Dispose trong lúc publish thì handler còn
lại vẫn nhận; Dispose hai lần không lỗi.

**DisposableBagTests:** dispose theo thứ tự ngược; Dispose hai lần không gọi lại.

## Kiểm tra trong Unity

Trong `Sandbox2`: tạo object `Installer` (SandboxInstaller), `Loop` (TickRunner), một cube có `PingFlashView`. Bấm Play:
cube nháy mỗi 2 giây. Thoát Play không có lỗi.

## Câu hỏi suy ngẫm

1. `SandboxInstaller` biết những class cụ thể nào? `PingFlashView` biết những class cụ thể nào? Vì sao chênh lệch đó là
   điều mong muốn?
2. EventBus ở đây khác gì `static event` của code cũ? (gợi ý: ai giữ nó, nó sống bao lâu, ai thấy được nó)
3. Khi nào bạn **không** nên dùng EventBus mà nên gọi method qua interface?

## Nộp bài

`Nộp bài 04`.
