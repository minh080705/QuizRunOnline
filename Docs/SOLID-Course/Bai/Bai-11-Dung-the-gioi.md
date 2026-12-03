# Bài 11: Dựng đường ray, map và pooling

**Nguyên tắc:** S, DRY, D · **Thời lượng:** 1–2 buổi · **Cần xong:** Bài 10

## Vì sao

Code cũ có `MapSpawner` và `TracksSpawner` làm cùng một việc (dựng khối theo Z quanh một tâm, tái sử dụng khối cũ) bằng
hai cách viết khác nhau. Cả hai cùng nghe `WorldFocus`, mà `WorldFocus` lại dò `RaceSpectatorManager.Instance` mỗi frame
và `FindObjectOfType` mỗi giây để biết tâm thế giới là ai.

Bài này tách phần **tính toán khối nào cần có** (C# thuần, test được) khỏi phần **đặt object**, và dùng **một** streamer
cho cả map lẫn đường ray.

## Kiến thức cần nắm

- **SRP:** `BlockWindow` biết khối nào cần tồn tại; `BlockVariantAssigner` biết khối nào dùng prefab nào;
  `BlockStreamer` chỉ lấy và trả object.
- **DIP:** streamer phụ thuộc `IFocusProvider` (bài 06). Tâm là nhân vật, sau này có thể là thứ khác, streamer không cần
  biết.
- `UnityEngine.Pool.ObjectPool<T>` có sẵn trong Unity 2022, không cần tự viết pool.

## Thiết kế

```csharp
// Core/Track
namespace QuizRun.Core.Track
{
    public readonly struct BlockRange
    {
        public BlockRange(int first, int last);
        public int First { get; }
        public int Last { get; }
        public bool Contains(int block);
    }

    public sealed class BlockWindow
    {
        public BlockWindow(float originZ, float blockLength, int blocksBehind, int blocksAhead);
        public int BlockAt(float z);                  // floor((z − originZ) / blockLength)
        // [BlockAt(focusZ) − behind, BlockAt(focusZ) + ahead], không nhỏ hơn 0
        public BlockRange RangeFor(float focusZ);
    }

    public sealed class BlockVariantAssigner
    {
        public BlockVariantAssigner(int variantCount, IRandom random);
        public int VariantOf(int block);              // chọn một lần rồi nhớ: quay lại khối cũ thấy đúng map cũ
    }
}

// Gameplay/World
namespace QuizRun.Gameplay.World
{
    /// Dùng cho cả map (nhiều prefab, khối dài) và đường ray (1 prefab, khối ngắn).
    public sealed class BlockStreamer : MonoBehaviour
    {
        [SerializeField] private GameObject[] variants;
        [SerializeField] private float blockLength = 500f;
        [SerializeField] private int blocksBehind = 1;
        [SerializeField] private int blocksAhead = 1;
        [SerializeField] private float originX = -2.5f;      // map cũ cần lệch -2.5; đường ray là 0

        public void Construct(IFocusProvider focus, float originZ, IRandom random);
        private void Update();   // chỉ làm việc khi RangeFor(FocusZ) đổi: trả khối ra ngoài, lấy khối mới từ pool
    }

    /// Đẩy giá trị cong thế giới lên shader. Chuyển từ Race/World/WorldCurvature.cs cũ, đổi namespace.
    [ExecuteAlways]
    public sealed class WorldCurvature : MonoBehaviour { }
}
```

**Trong `SandboxInstaller`:** hai `BlockStreamer` (một cho map với 5 prefab map cũ, `blockLength` 500, ahead 1; một cho
đường ray với prefab track cũ, `blockLength` bằng chiều dài một đoạn ray, behind 5, ahead 10). Cả hai nhận
`RunnerMotion` làm `IFocusProvider`.

## Ràng buộc

- Dùng lại model/prefab map và track có sẵn trong `Assets/Prefabs`, nhưng chỉ nếu prefab đó **không chứa script cũ**.
  Nếu có, tạo prefab mới trong `Prefabs2`.
- `BlockStreamer.Update` không cấp phát (dùng lại `List` và `Dictionary` đã tạo sẵn).
- Không dùng `FindObjectOfType` để tìm tâm thế giới.

## Test bắt buộc

- `BlockWindow`: `BlockAt` tại 0, tại giữa khối, tại ranh giới, giá trị âm; `RangeFor` đầu đường (không âm), giữa đường;
  tham số ≤ 0 ném lỗi.
- `BlockRange.Contains`.
- `BlockVariantAssigner`: kết quả luôn trong [0, variantCount); gọi lại cùng block trả cùng giá trị; cùng seed cho cùng
  dãy; `variantCount = 1` luôn 0.

## Kiểm tra trong Unity

Play: chạy mãi vẫn có đường ray và map phía trước, phía sau được dọn. Mở Hierarchy: số object không tăng dần theo thời
gian (pool hoạt động). Profiler (CPU Usage → Hierarchy) không có GC Alloc từ `BlockStreamer.Update`.

## Câu hỏi suy ngẫm

1. Gộp `MapSpawner` và `TracksSpawner` thành một class có làm class đó ôm hai trách nhiệm không? Vì sao không?
2. Nếu sau này tâm thế giới là "người đang được xem" (spectator), cần sửa gì ở `BlockStreamer`?
3. Vì sao `BlockVariantAssigner` phải nhớ lựa chọn?

## Nộp bài

`Nộp bài 11`.
