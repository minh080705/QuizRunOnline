# Bài 15: Hệ thống buff

**Nguyên tắc:** O, L, I · **Thời lượng:** 2–3 buổi · **Cần xong:** Bài 14

## Vì sao

Hệ buff cũ có ý tưởng tốt (ScriptableObject trừu tượng, lớp con cho từng loại) nhưng:
- `SpeedBuff` và `SlowDebuff` giống hệt nhau, chỉ khác con số.
- Tốc độ đổi làn bị chụp và trả lại thủ công, gây lỗi kẹt giá trị (bài 00, bài 03).
- Buff tự `GetComponent` thứ mình cần trên nhân vật, và `ShieldBuff` ghi thẳng vào field public của
  `PlayerCollisionHandler`.
- Có cả một hệ cũ chạy song song (`BuffImmediately`) vẫn gắn trên prefab nhân vật.

## Kiến thức cần nắm

- **OCP:** loại buff mới = một class `BuffDefinition` con mới (Data) + một effect (Core) nếu cần hành vi mới.
- **LSP:** mọi effect giữ cùng hợp đồng: nhận `OnStacksChanged(n)` với n ≥ 1, cuối cùng nhận `OnRemoved()` đúng một lần,
  và sau `OnRemoved` mục tiêu trở về như trước khi áp.
- **ISP:** `IBuffTarget` chỉ đưa ra các **khả năng** nhỏ (`IModifiableStat`, `IShield`, `IMagnet`). Mỗi effect chỉ giữ
  đúng khả năng nó dùng.
- **Composite:** buff tốc độ tác động cả tốc độ chạy lẫn tốc độ đổi làn bằng cách gộp hai effect.
- ScriptableObject là **bản thiết kế** dùng chung, không giữ trạng thái. Mỗi lần kích hoạt, `CreateEffect` tạo một
  effect mới giữ trạng thái riêng.

## Thiết kế

```csharp
// Core/Economy (dùng ở bài 16, khai báo ở đây vì buff nam châm cần)
namespace QuizRun.Core.Economy
{
    public interface IMagnetState { bool IsActive { get; } float Radius { get; } float FlySpeed { get; } }
    public interface IMagnet : IMagnetState
    {
        void Set(object source, float radius, float flySpeed);
        bool Clear(object source);
    }
    public sealed class MagnetState : IMagnet { }   // nhiều nguồn: lấy bán kính lớn nhất
}

// Core/Buffs
namespace QuizRun.Core.Buffs
{
    public interface IBuffTarget
    {
        IModifiableStat ForwardSpeed { get; }
        IModifiableStat LaneChangeSpeed { get; }
        IModifiableStat CoinMultiplier { get; }   // ví xu dùng ở bài 16
        IShield Shield { get; }
        IMagnet Magnet { get; }
    }

    public sealed class RunnerBuffTarget : IBuffTarget
    {
        public RunnerBuffTarget(RunnerMotion motion, IShield shield, IMagnet magnet, IModifiableStat coinMultiplier);
    }

    public interface IBuffEffect
    {
        void OnStacksChanged(int stacks);   // ≥ 1
        void OnRemoved();                   // đúng một lần, trả mục tiêu về như cũ
    }

    public interface IBuffBlueprint
    {
        string Id { get; }
        float Duration { get; }             // mỗi stack có hạn riêng
        int MaxStacks { get; }
        IBuffEffect CreateEffect(IBuffTarget target);
    }

    public sealed class BuffController : ITickable
    {
        public BuffController(IBuffTarget target);
        public void Apply(IBuffBlueprint blueprint);
        // chưa có: CreateEffect, stack 1, BuffStarted. Còn chỗ: thêm stack có hạn riêng.
        // Đã đủ MaxStacks: làm mới hạn của stack sắp hết nhất (không thêm stack).
        public int GetStacks(IBuffBlueprint blueprint);
        public float GetRemaining(IBuffBlueprint blueprint);   // hạn của stack còn lâu nhất (cho UI)
        public void ClearAll();                                 // khi về đích
        public event Action<IBuffBlueprint> BuffStarted;
        public event Action<IBuffBlueprint, int> StacksChanged;
        public event Action<IBuffBlueprint> BuffEnded;
        public void Tick(float deltaTime);
    }
}

namespace QuizRun.Core.Buffs.Effects
{
    public sealed class StatMultiplierEffect : IBuffEffect
    {
        // modifier = Multiply(multiplier^stacks), khóa là chính effect
        public StatMultiplierEffect(IModifiableStat stat, float multiplierPerStack);
    }
    public sealed class CompositeBuffEffect : IBuffEffect
    {
        public CompositeBuffEffect(IReadOnlyList<IBuffEffect> effects);
    }
    public sealed class ShieldEffect : IBuffEffect { public ShieldEffect(IShield shield); }
    public sealed class MagnetEffect : IBuffEffect
    {
        public MagnetEffect(IMagnet magnet, float baseRadius, float radiusPerExtraStack, float flySpeed);
    }
}

// Data/Buffs
namespace QuizRun.Data.Buffs
{
    public abstract class BuffDefinition : ScriptableObject, IBuffBlueprint
    {
        // [SerializeField] private: string id; float duration = 5; int maxStacks = 3; Sprite icon; ParticleSystem
        // activeVfx;
        public abstract IBuffEffect CreateEffect(IBuffTarget target);
        public Sprite Icon { get; }
        public ParticleSystem ActiveVfx { get; }
        // OnValidate: id không rỗng
    }

    public enum SpeedTarget { Forward, LaneChange, Both }

    [CreateAssetMenu(menuName = "QuizRun/Buffs/Stat Buff")]
    // dùng cho CẢ tăng tốc lẫn làm chậm
    public sealed class StatBuffDefinition : BuffDefinition { /* SpeedTarget target; float multiplierPerStack */ }
    [CreateAssetMenu(menuName = "QuizRun/Buffs/Shield Buff")]
    public sealed class ShieldBuffDefinition : BuffDefinition { }
    [CreateAssetMenu(menuName = "QuizRun/Buffs/Magnet Buff")]
    public sealed class MagnetBuffDefinition : BuffDefinition { /* baseRadius, radiusPerExtraStack, flySpeed */ }

    public interface IBuffVisuals
    {
        Sprite GetIcon(string buffId);
        ParticleSystem GetActiveVfx(string buffId);
    }

    [CreateAssetMenu(menuName = "QuizRun/Buffs/Buff Library")]
    public sealed class BuffLibrary : ScriptableObject, IBuffVisuals
    {
        // [SerializeField] private BuffDefinition[] buffs;  OnValidate: id không trùng
    }
}

// Core/Combat
namespace QuizRun.Core.Combat
{
    /// Thay TimedShieldGrant của bài 08: hồi sinh thì áp buff khiên.
    public sealed class RespawnShieldGranter : IDisposable
    {
        public RespawnShieldGranter(RunnerId runner, IEventBus bus, BuffController buffs, IBuffBlueprint shield);
    }
}

// Gameplay/Feedback
namespace QuizRun.Gameplay.Feedback
{
    /// Bật hiệu ứng hạt theo buff khi buff bắt đầu, tắt khi hết.
    public sealed class BuffVisualFeedback : IDisposable
    {
        public BuffVisualFeedback(BuffController buffs, IBuffVisuals visuals, Transform runnerRoot);
    }
}
```

Tạo asset: `SpeedBuff` (Both, ×1,5), `SpeedBuffByQuestion` (Both, ×1,3, 10 s), `SlowDebuff` (Both, ×0,8, 3 s),
`ShieldBuff` (8 s, 5 stack), `RespawnShield` (3 s, 1 stack), `MagnetBuff`.

**Trong installer:** xóa `TimedShieldGrant` (và file của nó), thêm `RespawnShieldGranter`. Thêm tạm
`DebugBuffKeys : MonoBehaviour` (Gameplay) với `Construct(BuffController, IReadOnlyList<IBuffBlueprint>)`: phím 1/2/3 áp
buff, để thử trong scene.

## Ràng buộc

- Không effect nào chụp giá trị cũ để trả lại. Thay đổi chỉ bằng modifier hoặc nguồn (`source`).
- `BuffController.Tick` không cấp phát; danh sách stack của từng buff dùng lại.
- Gỡ `RespawnShieldGranter` hay thêm buff mới không cần sửa `RunnerDamageHandler`, `Shield`, `RunnerMotion`.

## Test bắt buộc

Viết `FakeBuffBlueprint` và `RecordingEffect` (ghi lại các lần gọi) trong thư mục test.

- `BuffController`: áp lần đầu gọi `CreateEffect` một lần, `OnStacksChanged(1)`, `BuffStarted`; áp tiếp tới `MaxStacks`;
  quá `MaxStacks` không thêm stack nhưng làm mới hạn; mỗi stack hết hạn riêng (`StacksChanged` giảm dần); stack cuối hết
  → `OnRemoved` một lần + `BuffEnded`; áp lại sau khi hết → `CreateEffect` được gọi **lần nữa** (effect mới); `ClearAll`
  gỡ hết.
- **Chồng buff theo mọi thứ tự** (dùng `Stat` thật): Speed (×1,5, 4 s) rồi Slow (×0,8, 3 s) áp cách nhau 1 s, rồi ngược
  lại; sau khi cả hai hết, `ForwardSpeed` và `LaneChangeSpeed` đúng bằng giá trị gốc.
- `StatMultiplierEffect`: 2 stack → `multiplier²`; `OnRemoved` gỡ modifier.
- `CompositeBuffEffect` chuyển tiếp cho mọi effect con.
- `ShieldEffect`: khiên bật khi có stack, tắt sau `OnRemoved`, không đụng các nguồn khiên khác.
- `MagnetState`: nhiều nguồn lấy bán kính lớn nhất; gỡ hết thì tắt.
- `RespawnShieldGranter`: `RunnerRespawnedEvent` của đúng runner → buff khiên có 1 stack.

## Kiểm tra trong Unity

Play: phím 1 tăng tốc (nhanh hơn, đổi làn nhanh hơn, có hiệu ứng), phím 2 làm chậm, bấm xen kẽ nhiều lần; khi hết hết
buff, Speedometer tạm (Debug.Log `ForwardSpeed`) quay đúng về tốc độ tự nhiên. Hồi sinh có khiên và hiệu ứng khiên.

## Câu hỏi suy ngẫm

1. Buff "nhân đôi xu" cần những file nào? Cần sửa `BuffController` không?
2. Vì sao `CreateEffect` phải tạo object mới mỗi lần kích hoạt, thay vì để chính ScriptableObject giữ trạng thái?
3. `IBuffTarget` có 5 thuộc tính. Đó có phải vi phạm ISP không? So sánh với việc truyền cả `RunnerMotion` vào buff.

## Nộp bài

`Nộp bài 15`.
