# Bài 02: Làn đường và đường đua

**Nguyên tắc:** S, Humble Object · **Thời lượng:** 1 buổi · **Cần xong:** Bài 01

## Vì sao

Code cũ khai báo X của 3 làn ở **ba** nơi: `PlayerLaneSwitcher.laneXPositions`, `SpawnProfile.laneX`,
`SpawnEffect.laneX`. Đổi độ rộng làn phải nhớ sửa cả ba. Hàm tìm làn gần nhất cũng được viết hai lần
(`PlayerLaneSwitcher.GetClosestLaneIndex`, `CoinPatternBuilder.NearestLane`).

Bài này tạo **một** class lo hình học của làn và đường đua, test được hoàn toàn bằng C#. Phần Unity (ScriptableObject,
Gizmo) chỉ là vỏ mỏng.

## Kiến thức cần nắm

- **SRP:** `LaneLayout` chỉ có một lý do để thay đổi: cách tính vị trí làn.
- **Humble Object:** MonoBehaviour không chứa phép tính. Nó lấy số từ class thuần rồi vẽ.
- **Bất biến (invariant):** constructor kiểm tra dữ liệu, sau đó object luôn hợp lệ.

## Thiết kế (chữ ký, bạn tự viết thân)

```csharp
// Core/Track/LaneLayout.cs
namespace QuizRun.Core.Track
{
    public sealed class LaneLayout
    {
        // ít nhất 1 làn, tăng dần nghiêm ngặt; sao chép dữ liệu vào mảng riêng
        public LaneLayout(IReadOnlyList<float> laneX);
        public int Count { get; }
        public float CenterX { get; }                     // (X nhỏ nhất + X lớn nhất) / 2
        public float MinLaneSpacing { get; }              // khoảng cách nhỏ nhất giữa 2 làn liền kề; 0 nếu chỉ có 1 làn
        public bool IsValidLane(int lane);
        public float XOf(int lane);                       // lane sai → ArgumentOutOfRangeException
        public int NearestLane(float x);                  // cách đều 2 làn → chọn làn có chỉ số nhỏ hơn
        public int ClampLane(int lane);
    }
}

// Core/Track/TrackConfig.cs
namespace QuizRun.Core.Track
{
    public sealed class TrackConfig
    {
        public TrackConfig(float startZ, float length);  // length > 0
        public float StartZ { get; }
        public float Length { get; }
        public float FinishZ { get; }
        public float Progress01(float z);                 // 0 ở vạch xuất phát, 1 ở vạch đích, kẹp [0, 1]
    }
}

// Data/TrackLayoutAsset.cs
namespace QuizRun.Data
{
    [CreateAssetMenu(menuName = "QuizRun/Track Layout", fileName = "TrackLayout")]
    public sealed class TrackLayoutAsset : ScriptableObject
    {
        [SerializeField] private float[] laneX = { -2.5f, 0f, 2.5f };
        [SerializeField] private float startZ;
        public LaneLayout CreateLaneLayout();
        public TrackConfig CreateTrackConfig(float raceLength);
        private void OnValidate();   // Debug.LogWarning nếu laneX rỗng hoặc không tăng dần
    }
}

// Gameplay/World/LaneGizmos.cs
namespace QuizRun.Gameplay.World
{
    /// Vẽ các làn trong Scene view để căn prefab cho đúng.
    public sealed class LaneGizmos : MonoBehaviour
    {
        [SerializeField] private TrackLayoutAsset layout;
        [SerializeField] private float drawLength = 100f;
        private void OnDrawGizmos();   // tạo LaneLayout rồi vẽ một đường dọc Z cho mỗi làn
    }
}
```

## Ràng buộc

- `LaneLayout`, `TrackConfig` nằm trong Core: không `using UnityEngine`. Dùng `System.Math`/`MathF` thay cho `Mathf`.
- Không có field public. Chỉ property `get`.
- `TrackLayoutAsset` không tự tính toán; chỉ chuyển dữ liệu sang `LaneLayout`.

## Test bắt buộc (`Tests/EditMode/Track/LaneLayoutTests.cs`, `TrackConfigTests.cs`)

- Constructor ném lỗi khi danh sách null, rỗng, hoặc không tăng dần (dùng `[TestCase]`).
- Constructor sao chép dữ liệu: sửa mảng gốc sau khi tạo không làm đổi `XOf`.
- `XOf` đúng với từng làn; ném lỗi với -1 và `Count`.
- `NearestLane` với các điểm: đúng tâm làn, giữa hai làn, ngoài mép trái, ngoài mép phải.
- `ClampLane`, `IsValidLane`, `CenterX`, `MinLaneSpacing` (cả trường hợp 1 làn).
- `TrackConfig`: `FinishZ`, `Progress01` tại StartZ, FinishZ, giữa đường, trước vạch xuất phát, sau vạch đích; length ≤
  0 ném lỗi.

## Kiểm tra trong Unity

1. Tạo asset `Assets/Data2/TrackLayout.asset`.
2. Trong `Sandbox2`, tạo object `Lanes` gắn `LaneGizmos`, kéo asset vào. Scene view hiện 3 đường song song.
3. Đổi `laneX` thành giá trị giảm dần: Console có cảnh báo.

## Câu hỏi suy ngẫm

1. Liệt kê "lý do để thay đổi" của `LaneLayout`. Có lý do nào thuộc về người khác (nghệ sĩ, người thiết kế màn) không?
2. Vì sao `LaneLayout` không cần interface?
3. Nếu sau này muốn làn cong theo đường, bạn sẽ sửa ở đâu? Có phải sửa class nào ở Gameplay không?

## Nộp bài

`Nộp bài 02`.
