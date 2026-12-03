# Bài 14: Đưa spawn vào scene

**Nguyên tắc:** O, D, Factory, Null Object · **Thời lượng:** 2 buổi · **Cần xong:** Bài 13

## Vì sao

- `LocalObstacleSpawner` cũ dựng object bằng `switch ((SpawnKind)entry.Kind)`. Thêm loại spawn mới phải sửa `switch`.
- Prefab sinh lúc chạy không giữ được tham chiếu tới object trong scene (CLAUDE.md đã ghi lại lỗi `{fileID: 0}`), nên
  item cũ phải `FindObjectOfType<RewardFlyDemo>()` trong `Start`.
- Không dùng pool, vì prefab coin cũ có script tự chụp vị trí ở `Start` rồi ghi đè vị trí mỗi frame.

Bài này dùng **một handler cho mỗi loại spawn** (đăng ký theo `SpawnKind`), dùng pool, và **truyền phụ thuộc vào object
lúc lấy ra từ pool** (handler đóng vai factory).

## Kiến thức cần nắm

- **OCP:** loại spawn mới = một `ISpawnHandler` mới + một dòng đăng ký trong installer.
- **Factory:** object sinh lúc chạy được handler gọi `Init(...)` ngay khi lấy ra, nên mọi phụ thuộc có sẵn mà không cần
  tìm.
- **Null Object:** loại nào chưa làm (Item ở bài 16, Question ở bài 18) thì đăng ký `NullSpawnHandler`, không để `null`.

## Thiết kế

```csharp
// Core/Spawning
namespace QuizRun.Core.Spawning
{
    /// Giữ các entry trong cửa sổ [focus − behind, focus + ahead]. Không lập hàng quá vạch đích − clearZone.
    public sealed class SpawnTimeline
    {
        public SpawnTimeline(SpawnPlanner planner, TrackConfig track, float aheadDistance, float behindDistance,
            float finishClearZone);
        public IReadOnlyList<SpawnEntry> Active { get; }
        public void Advance(float focusZ);
        public event Action<SpawnEntry> EntryAdded;
        public event Action<SpawnEntry> EntryRemoved;      // entry dài (hàng coin) tính theo Z + Length
    }
}

// Gameplay/Spawning
namespace QuizRun.Gameplay.Spawning
{
    public interface ISpawnedObject { void Despawn(); }

    public interface ISpawnHandler
    {
        SpawnKind Kind { get; }
        void Spawn(in SpawnEntry entry, List<ISpawnedObject> spawned);   // thêm 1 hoặc nhiều object (hàng coin)
    }

    public sealed class NullSpawnHandler : ISpawnHandler { public NullSpawnHandler(SpawnKind kind); }

    /// Bọc UnityEngine.Pool.ObjectPool<T> cho một prefab.
    public sealed class PrefabPool<T> where T : Component
    {
        public PrefabPool(T prefab, Transform parent, int defaultCapacity);
        public T Get(Vector3 position, Quaternion rotation);
        public void Release(T instance);
    }

    /// Đặt trên prefab vật cản/coin mới (cùng với ObstacleMarker cho vật cản).
    public sealed class PooledView : MonoBehaviour, ISpawnedObject
    {
        public void Init(Action<PooledView> release);
        public void Despawn();   // gọi release đúng một lần
    }

    public sealed class ObstacleSpawnHandler : ISpawnHandler
    {
        public ObstacleSpawnHandler(SpawnProfileAsset profile, Transform parent);   // một PrefabPool cho mỗi variant
    }

    public sealed class CoinSpawnHandler : ISpawnHandler
    {
        public CoinSpawnHandler(PooledView coinPrefab, CoinPatternExpander expander, Transform parent);
        // bài này chỉ hiển thị coin; bài 16 thêm hiệu ứng khi nhặt
    }

    public sealed class SpawnStreamer : MonoBehaviour
    {
        [SerializeField] private int maxSpawnsPerFrame = 12;
        public void Construct(SpawnTimeline timeline, IFocusProvider focus, IReadOnlyList<ISpawnHandler> handlers);
        // Update: timeline.Advance(focus.FocusZ). EntryAdded → đưa vào hàng đợi; mỗi frame dựng tối đa
        // maxSpawnsPerFrame.
        // EntryRemoved → Despawn mọi object của entry (kể cả entry còn trong hàng đợi chưa dựng).
        // Kind không có handler → LogError một lần cho mỗi Kind.
    }
}
```

**Prefab mới** trong `Prefabs2`: tạo từ model vật cản và coin có sẵn. Prefab coin **không** được chứa script chụp vị trí
ở `Start` (`SimpleGemsAnim` của asset pack). Nếu muốn coin xoay/nhấp nhô, viết `Bobbing` riêng chỉ đổi
`localPosition`/`localRotation` của **object con** (model), reset ở `OnEnable`.

**Trong installer:** tạo `SpawnPlanner` (bài 12–13), `SpawnTimeline`, ba handler (`ObstacleSpawnHandler`,
`CoinSpawnHandler`, `NullSpawnHandler(Item)`, `NullSpawnHandler(Question)`), `Construct` cho `SpawnStreamer`. Vật cản đã
có `ObstacleMarker` nên va chạm của bài 08 hoạt động ngay.

## Ràng buộc

- `SpawnStreamer` không có `switch` theo `SpawnKind`; tra handler bằng `Dictionary<SpawnKind, ISpawnHandler>` dựng một
  lần trong `Construct`.
- Không `Instantiate`/`Destroy` mỗi entry: mọi object qua pool. Danh sách `List<ISpawnedObject>` của entry cũng lấy từ
  một pool danh sách.
- Delegate `release` truyền vào `PooledView.Init` được tạo **một lần** cho mỗi pool (lưu thành field), không tạo lambda
  mới mỗi lần spawn.
- Không prefab nào tìm object trong scene.

## Test bắt buộc

- `SpawnTimeline` (planner thật, seed cố định):
  - Sau `Advance(0)`, mọi entry nằm trong `[0, ahead]`; không có entry nào sau `FinishZ − clearZone`.
  - `Advance` tăng dần: entry ra sau `focus − behind` thì bị bỏ và có `EntryRemoved`.
  - Gọi `Advance` hai lần cùng Z không thêm gì.
  - Tổng `EntryAdded` − tổng `EntryRemoved` = `Active.Count`.
  - Id trong `Active` không trùng.
- `NullSpawnHandler`: `Spawn` không thêm gì và không lỗi.

## Kiểm tra trong Unity

Play: vật cản và coin xuất hiện phía trước theo đúng mẫu, độ khó tăng dần, biến mất phía sau. Đâm vật cản thì mất mạng
như bài 08. Hierarchy không tăng số object mãi. Profiler: không GC Alloc lặp lại mỗi frame từ `SpawnStreamer`.

## Câu hỏi suy ngẫm

1. Thêm loại spawn "bẫy di chuyển" cần những file nào? `SpawnStreamer` có phải sửa không?
2. Vì sao handler, chứ không phải prefab, là nơi truyền phụ thuộc cho object vừa sinh?
3. `NullSpawnHandler` khác gì so với việc không đăng ký và để `SpawnStreamer` bỏ qua Kind lạ?

## Nộp bài

`Nộp bài 14`.
