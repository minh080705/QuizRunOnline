# Bài 16: Pickup, túi đồ, ví xu và nam châm

**Nguyên tắc:** S, I, D · **Thời lượng:** 2 buổi · **Cần xong:** Bài 15

## Vì sao

- `SpeedBuffItem`, `ShieldBuffItem`, `CoinBuffItem` gần như giống hệt nhau; mỗi cái `FindObjectOfType<RewardFlyDemo>()`
  trong `Start`.
- `CoinItem.CollectBy` gọi cả `CoinCalculator` (đếm xu) lẫn `PlayerScoreManager` (cộng điểm); `CoinItem` giữ danh sách
  static `Active` cho nam châm.
- `CoinCalculator` vừa đếm xu vừa ghi Firestore, và có field public `multiplier` để hệ buff cũ ghi vào.
- `InventoryUI.OnSlotClicked` tự áp buff: logic gameplay nằm trong UI.

## Kiến thức cần nắm

- **SRP:** view của pickup chỉ phát hiện va chạm; **effect** quyết định nhặt được gì; ví xu chỉ đếm; túi đồ chỉ giữ món.
- **ISP:** UI chỉ thấy `IItemUser.UseSlot(int)`, không thấy `BuffController`.
- **DIP:** pickup phát event (`CoinCollectedEvent`), điểm và âm thanh tự nghe (điểm làm ở bài 19).
- Effect không có trạng thái riêng của từng đồng xu, nên **một** instance effect dùng chung cho mọi đồng cùng giá trị
  (không cấp phát mỗi lần spawn).

## Thiết kế

```csharp
// Core/Inventory
namespace QuizRun.Core.Inventory
{
    public sealed class Inventory<T> where T : class
    {
        public Inventory(int capacity);
        public int Capacity { get; }
        public int Count { get; }
        public T GetAt(int index);           // null nếu ô trống; index sai → lỗi
        // món mới vào ô 0, các món dịch sang phải; trả về món bị đẩy ra (hoặc null)
        public T Add(T item);
        public bool TryTakeAt(int index, out T item);   // lấy ra, các món sau dịch sang trái
        public event Action Changed;
    }

    public interface IItemUser { bool UseSlot(int index); }

    public sealed class BuffItemUser : IItemUser
    {
        public BuffItemUser(RunnerId runner, Inventory<IBuffBlueprint> inventory, BuffController buffs,
                            RunnerStateMachine machine, IEventBus bus);
        // ô trống, hoặc runner đang Dead/Finished/Eliminated → false. Ngược lại: lấy món, buffs.Apply,
        // Publish(ItemUsedEvent)
    }
}

// Core/Economy
namespace QuizRun.Core.Economy
{
    public sealed class CoinWallet
    {
        public CoinWallet(IReadOnlyStat multiplier);     // CoinMultiplier của IBuffTarget (base 1)
        public int Coins { get; }
        public int Add(int baseValue);                   // cộng round(baseValue × multiplier), trả số thực cộng
        public event Action<int, int> Changed;           // (vừa cộng, tổng)
    }

    public interface IPickupEffect { void Apply(); }

    public sealed class CoinPickupEffect : IPickupEffect
    {
        // Publish(CoinCollectedEvent(runner, gained))
        public CoinPickupEffect(RunnerId runner, CoinWallet wallet, int value, IEventBus bus);
    }
    public sealed class ItemPickupEffect : IPickupEffect
    {
        // Publish(ItemCollectedEvent)
        public ItemPickupEffect(RunnerId runner, Inventory<IBuffBlueprint> inventory, IBuffBlueprint item,
            IEventBus bus);
    }

    public readonly struct CoinCollectedEvent { /* RunnerId Runner; int Gained */ }
    public readonly struct ItemCollectedEvent { /* RunnerId Runner; IBuffBlueprint Item */ }
    public readonly struct ItemUsedEvent      { /* RunnerId Runner; IBuffBlueprint Item */ }
}

// Gameplay
namespace QuizRun.Gameplay.Runner
{
    /// Trên gốc prefab nhân vật: cho trigger biết ai chạm vào.
    public sealed class RunnerBody : MonoBehaviour
    {
        public void Construct(RunnerId id, bool collectsPickups);
        public RunnerId Id { get; }
        public bool CollectsPickups { get; }   // bot (bài 26) không nhặt đồ
    }
}

namespace QuizRun.Gameplay.Spawning
{
    public sealed class PickupView : MonoBehaviour, ISpawnedObject
    {
        public void Init(IPickupEffect effect, ActivePickupRegistry registry, Action<PickupView> release);
        public bool IsAttracted { get; }
        public void AttractTo(Transform target, float speed);
        private void OnTriggerEnter(Collider other);   // RunnerBody có CollectsPickups → Collect()
        // Collect: effect.Apply() đúng một lần, rời registry, release về pool
    }

    /// Thay danh sách static CoinItem.Active cũ. Một instance cho mỗi trận.
    public sealed class ActivePickupRegistry
    {
        public IReadOnlyList<PickupView> Coins { get; }
        public void Add(PickupView coin);
        public void Remove(PickupView coin);
    }

    public sealed class ItemSpawnHandler : ISpawnHandler
    {
        public ItemSpawnHandler(SpawnProfileAsset profile, IReadOnlyList<IPickupEffect> effectsByVariant,
            ActivePickupRegistry registry, Transform parent);
    }
    // CoinSpawnHandler (bài 14) nhận thêm IPickupEffect coinEffect và ActivePickupRegistry;
    // prefab coin đổi từ PooledView sang PickupView (PickupView tự implement ISpawnedObject)
}

namespace QuizRun.Gameplay.Runner
{
    public sealed class MagnetAttractor : MonoBehaviour
    {
        [SerializeField] private float scanInterval = 0.1f;
        public void Construct(IMagnetState magnet, Transform runner, ActivePickupRegistry registry,
            IReadOnlyStat forwardSpeed);
        // mỗi scanInterval: coin trong bán kính → AttractTo; model nam châm sau lưng bật/tắt theo IsActive
    }
}

namespace QuizRun.Gameplay.Feedback
{
    public sealed class PickupFeedback : IDisposable
    {
        public PickupFeedback(RunnerId runner, IEventBus bus, IAudioService audio, IVfxPlayer vfx, Transform runnerRoot,
            PickupFeedbackSettings settings);
        // CoinCollected → CoinPickup + vfx đi theo; ItemCollected → ItemPickup; ItemUsed → BuffActivate
    }
}
```

**Thay thế:** `DebugBuffKeys` của bài 15 → `DebugItemKeys : MonoBehaviour` với `Construct(IItemUser)` (phím 1/2/3 = dùng
ô 1/2/3). Bài 21 sẽ thay bằng giao diện túi đồ thật mà không cần sửa `BuffItemUser`.

## Ràng buộc

- `PickupView` không biết loại pickup. Không còn class item riêng cho từng loại buff.
- Không có danh sách static.
- `CoinWallet` không lưu hồ sơ (việc đó ở bài 23).

## Test bắt buộc

- `Inventory`: thêm 4 món vào túi 3 ô → món đầu tiên bị đẩy ra, thứ tự đúng; `TryTakeAt` dịch trái; ô trống trả false;
  index sai ném lỗi; `Changed` bắn đúng số lần.
- `CoinWallet`: không buff cộng đúng; `CoinMultiplier` ×2 cộng gấp đôi; `Changed` có (vừa cộng, tổng).
- `CoinPickupEffect`: tăng ví và publish đúng event.
- `ItemPickupEffect`: món vào ô 0 và publish event.
- `BuffItemUser`: dùng ô có món → buff có 1 stack, ô trống ra, `ItemUsedEvent`; ô trống → false; runner Dead → false,
  món vẫn còn.
- `ActivePickupRegistry`: thêm, gỡ, gỡ món không có không lỗi.

## Kiểm tra trong Unity

Play: chạm coin thì có tiếng và hiệu ứng, chạm item thì vào túi (Debug.Log nội dung túi), phím 1 dùng item; buff nam
châm hút coin xung quanh, hiện model nam châm sau lưng.

## Câu hỏi suy ngẫm

1. Thêm item mới "tim hồi một mạng" cần những file nào?
2. Vì sao một `CoinPickupEffect` dùng chung được cho mọi đồng xu?
3. Ở code cũ, ai biết số xu lúc kết thúc trận để cộng vào hồ sơ? Ở Scripts2 thì ai sẽ biết (bài 23)?

## Nộp bài

`Nộp bài 16`.
