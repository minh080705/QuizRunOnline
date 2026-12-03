# Bài 07: Máy trạng thái nhân vật

**Nguyên tắc:** O, L · **Thời lượng:** 2–3 buổi · **Cần xong:** Bài 06

## Vì sao

`PlayerStats` cũ dùng **6 cờ bool** để biểu diễn trạng thái: `canMove`, `isDead`, `hasFinishedRace`,
`isFrozenByQuestion`, `wasLocked`, `IsEliminated`. Các cờ có thể mâu thuẫn nhau, và mỗi nơi phải tự kiểm đủ tổ hợp
(`if (!canMove || isDead || hasFinishedRace || isFrozenByQuestion) return;`). `PlayerJump` và `PlayerSlide` tham chiếu
chéo nhau để chặn lẫn nhau và để làm bộ đệm phím.

Bài này dùng **State pattern**: mỗi trạng thái là một class, tại một thời điểm chỉ có đúng một trạng thái.

## Kiến thức cần nắm

- **OCP:** thêm trạng thái mới (ví dụ "choáng") bằng một class mới và một dòng `Register` trong installer.
- **LSP:** mọi state cùng giữ một hợp đồng: `Enter`/`Exit` luôn được gọi theo cặp; `Handle` trả `true` nghĩa là lệnh đã
  được xử lý xong (kể cả cố ý bỏ qua), `false` nghĩa là "lúc này chưa được, giữ lại thử sau".
- Bộ đệm phím (input buffer): bấm Nhảy trong lúc đang trượt thì nhảy ngay khi trượt xong, nếu chưa quá thời gian đệm.

## Thiết kế

```csharp
// Core/Runner/States
namespace QuizRun.Core.Runner.States
{
    public enum RunnerStateId { WaitingStart, Running, Jumping, Sliding, Frozen, Dead, Finished, Eliminated }

    public interface IRunnerState
    {
        RunnerStateId Id { get; }
        void Enter();
        void Exit();
        void Tick(float deltaTime);
        bool Handle(RunnerCommand command);
    }

    public interface IRunnerStateChanger { void ChangeState(RunnerStateId next); }

    public sealed class RunnerStateMachine : ITickable, IRunnerStateChanger
    {
        public void Register(IRunnerState state);                // trùng Id → InvalidOperationException
        public bool IsStarted { get; }
        public RunnerStateId Current { get; }
        public RunnerStateId Previous { get; }
        public void Start(RunnerStateId initial);                 // gọi Enter của state đầu tiên
        // Exit cũ → Enter mới → bắn StateChanged; cùng state thì bỏ qua; chưa Register → lỗi
        public void ChangeState(RunnerStateId next);
        public bool Handle(RunnerCommand command);                // chuyển cho state hiện tại
        public void Tick(float deltaTime);
        public event Action<RunnerStateId, RunnerStateId> StateChanged;   // (từ, tới)
    }

    public static class JumpArc
    {
        public static float HeightAt(float t01, float maxHeight); // 4·h·t·(1 − t), 0 ở hai đầu, h ở giữa
    }

    // Mỗi state một file. Ví dụ chữ ký:
    public sealed class RunningState : IRunnerState
    {
        public RunningState(RunnerMotion motion, IRunnerStateChanger changer);
    }
    public sealed class JumpingState : IRunnerState
    {
        public JumpingState(RunnerMotion motion, RunnerSettings settings, IRunnerStateChanger changer);
    }
    // SlidingState, WaitingStartState, FrozenState, DeadState, FinishedState, EliminatedState tương tự
}

// Core/Runner
namespace QuizRun.Core.Runner
{
    public sealed class InputBuffer : ITickable
    {
        public InputBuffer(float window);
        public bool HasCommand { get; }
        public void Store(RunnerCommand command);    // giữ lệnh mới nhất, đặt lại thời gian
        public bool TryPeek(out RunnerCommand command);
        public void Clear();
        public void Tick(float deltaTime);           // quá window giây thì tự xóa
    }

    /// Nối nguồn lệnh với máy trạng thái và bộ đệm. Không tự quyết định luật.
    public sealed class RunnerController : ITickable, IDisposable
    {
        public RunnerController(IRunnerCommandSource source, RunnerStateMachine machine, InputBuffer buffer);
        // lệnh tới: machine.Handle; trả false → buffer.Store.
        // Tick: buffer.Tick; nếu còn lệnh chờ và machine.Handle(lệnh) trả true → buffer.Clear.
    }
}
```

**Bảng hành vi** (bạn hiện thực đúng bảng này):

| State | Enter | Lệnh đổi làn | Jump | Slide |
|---|---|---|---|---|
| WaitingStart | `motion.Stop()` | bỏ qua (true) | bỏ qua | bỏ qua |
| Running | `motion.Resume()` | `TryChangeLane` (true) | → Jumping (true) | → Sliding (true) |
| Jumping | `Resume`, bắt đầu đếm | `TryChangeLane` (true) | bỏ qua (true) | **false** (để đệm) |
| Sliding | `Resume`, bắt đầu đếm | `TryChangeLane` (true) | **false** (để đệm) | bỏ qua (true) |
| Frozen | `motion.Stop()` | bỏ qua (true) | bỏ qua | bỏ qua |
| Dead, Finished, Eliminated | `motion.Stop()`, `SetHeight(0)` | bỏ qua (true) | bỏ qua | bỏ qua |

Khi nào rời state:
- WaitingStart: installer chuyển sang Running khi xuất phát.
- Jumping: hết `JumpDuration` → `SetHeight(0)` → Running.
- Sliding: hết `SlideDuration` → Running.
- Frozen: bên ngoài chuyển (bài 18). Dead, Finished, Eliminated: bên ngoài chuyển (bài 08, 20).

Trong lúc nhảy, `Tick` đặt `motion.SetHeight(JumpArc.HeightAt(t, settings.JumpHeight))`.

**Phần Gameplay:**

```csharp
namespace QuizRun.Gameplay.Runner
{
    /// Chuyển trạng thái sang tham số Animator. Không chứa luật game.
    public sealed class RunnerAnimatorView : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private string runStateName = "Cat_RunLong";   // ép về khi hồi sinh
        public void Construct(RunnerStateMachine machine, IReadOnlyStat forwardSpeed);
        // StateChanged: Jumping → trigger "Jump"; Sliding → "Slide"; Dead → bool "IsDead" = true;
        // Dead → Running: xóa trigger tồn đọng + CrossFade về runStateName. Speed: cập nhật khi ValueChanged.
    }

    /// Đổi hình dạng hitbox theo trạng thái (đứng, nhảy, nằm trượt). Dựa trên PlayerCollisionController cũ.
    public sealed class RunnerHitboxShaper : MonoBehaviour
    {
        public void Construct(RunnerStateMachine machine);
    }
}
```

Trong `SandboxInstaller`: bỏ phần nối tạm của bài 06. Tạo `RunnerStateMachine`, đăng ký 8 state, `Start(Running)`, tạo
`InputBuffer` và `RunnerController`, đăng ký Tick theo thứ tự: controller → máy trạng thái → motion.

## Ràng buộc

- Không còn cờ bool trạng thái nào. Muốn biết "đang chết không" thì hỏi `machine.Current == RunnerStateId.Dead`.
- `JumpingState` và `SlidingState` không biết nhau. Bộ đệm nằm ở `RunnerController`.
- State không phát âm thanh, không gọi Animator. Những việc đó nghe `StateChanged` từ bên ngoài (bài 09).

## Test bắt buộc

Dùng `RunnerMotion` thật và `FakeCommandSource` của bài 05.

- Máy trạng thái: `Register` trùng Id ném lỗi; `ChangeState` sang Id chưa đăng ký ném lỗi; `Enter`/`Exit` gọi đúng thứ
  tự (dùng state giả ghi lại log); `StateChanged` có đúng (từ, tới); đổi sang chính nó không gọi `Enter` lại.
- `JumpArc.HeightAt`: 0 tại t = 0 và 1, bằng maxHeight tại 0,5.
- Running + Jump → Jumping; sau `JumpDuration` → Running và `Height == 0`.
- Đang nhảy vẫn đổi làn được.
- Đang trượt bấm Jump, trượt xong trong thời gian đệm → Jumping.
- Đang trượt bấm Jump, trượt xong **sau** thời gian đệm → vẫn Running.
- Dead: mọi lệnh bị bỏ qua và **không** bị đệm (sau khi chuyển về Running không tự nhảy).
- WaitingStart, Frozen: `motion.IsMoving == false`.

## Kiểm tra trong Unity

Đổi capsule thành prefab nhân vật mèo mới trong `Prefabs2` (model + Animator có sẵn, **không** kéo theo script cũ).
Play: chạy, nhảy (W), trượt (S), đổi làn; animation khớp; hitbox (xem Gizmo) đổi dáng khi trượt.

## Câu hỏi suy ngẫm

1. Muốn thêm trạng thái "Stunned" (choáng 1 giây, không đổi làn được) thì phải sửa những file nào? So với code cũ thì
   sao?
2. Vì sao `Handle` trả về bool thay vì `void`? Một state trả sai `true`/`false` thì hỏng điều gì (LSP)?
3. `RunnerAnimatorView` nghe `StateChanged` thay vì để state gọi Animator. Lợi ích là gì?

## Nộp bài

`Nộp bài 07`.
