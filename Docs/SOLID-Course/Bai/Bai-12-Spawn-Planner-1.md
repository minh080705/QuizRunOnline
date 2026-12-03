# Bài 12: Lập kế hoạch spawn, phần I

**Nguyên tắc:** O, D · **Thời lượng:** 3 buổi · **Cần xong:** Bài 11

## Vì sao

`Spawning/SpawnPlanner.cs` cũ là một trong những phần **tốt nhất** của code cũ: logic thuần, có `Simulate` để kiểm tra
bất biến. Nhưng:
- Dùng `UnityEngine.Random` toàn cục, nên `Simulate` phải lưu và trả lại `Random.state`.
- Mọi mẫu hàng nằm trong một `switch (pattern)` và một hàm `PickPattern` với trọng số viết tay. Thêm mẫu mới phải sửa cả
  hai chỗ.
- Thông số nhảy/trượt được khai báo lại trong `SpawnProfile`, và đã lệch so với prefab nhân vật.
- Phụ thuộc `AnimationCurve` (UnityEngine) nên không tách được khỏi Unity hoàn toàn.

Bài này viết lại planner với **mỗi mẫu hàng là một class** (Strategy), ngẫu nhiên đi qua `IRandom`, đường cong đi qua
`ICurve`, và đọc thông số nhân vật từ `RunnerSettings`.

## Kiến thức cần nắm

- **OCP:** planner không biết có những mẫu nào. Nó nhận một danh sách `IRowPattern` và chọn theo trọng số mỗi mẫu tự
  báo.
- **DIP và Adapter:** Core định nghĩa `ICurve`; Data bọc `AnimationCurve` thành `AnimationCurveAdapter : ICurve`.
- **Bất biến kiểm bằng test:** "luôn có đường đi giữa hai hàng" được chạy với nhiều seed.

## Thiết kế

```csharp
// Core/Spawning
namespace QuizRun.Core.Spawning
{
    public enum ObstacleKind { BlockLane, Low, Overhead }        // đổi làn, nhảy qua, trượt dưới
    public enum LaneSpan { SingleLane, FullWidth }
    public enum SpawnKind { Obstacle, Coin, Item, Question }
    public enum CoinPattern { None, Line, JumpArc, AirWave, ZigZag }

    public readonly struct SpawnEntry
    {
        public SpawnEntry(int id, SpawnKind kind, int variant, CoinPattern pattern, int count, float x, float z,
            float length);
        public int Id { get; }
        public SpawnKind Kind { get; }
        public int Variant { get; }
        public CoinPattern Pattern { get; }
        public int Count { get; }  public float X { get; }  public float Z { get; }  public float Length { get; }
        public SpawnEntry WithId(int id);
    }

    public sealed class ObstacleInfo
    {
        public ObstacleInfo(ObstacleKind kind, LaneSpan span, float length);
        public ObstacleKind Kind { get; }  public LaneSpan Span { get; }  public float Length { get; }
    }

    public sealed class SpawnCatalog
    {
        public SpawnCatalog(IReadOnlyList<ObstacleInfo> obstacles, int itemVariants, int questionVariants,
            bool hasCoins);
        public IReadOnlyList<ObstacleInfo> Obstacles { get; }     // chỉ số = variant
        public int ItemVariants { get; }  public int QuestionVariants { get; }  public bool HasCoins { get; }
        public bool Has(ObstacleKind kind, LaneSpan span);         // BlockLane + FullWidth luôn false (không qua được)
        public int PickObstacle(ObstacleKind kind, LaneSpan span, IRandom random);   // -1 nếu không có; không cấp phát
        public float LengthOf(int variant);
    }

    public interface ICurve { float Evaluate(float t); }
    public sealed class LinearCurve : ICurve { public LinearCurve(float start, float end); }   // dùng trong test

    /// Số liệu chỉnh tay. Class dữ liệu: property { get; set; }, Data asset điền vào, Validate() kiểm tra.
    public sealed class SpawnRules
    {
        public ICurve RowGapSeconds { get; set; }       // theo tiến độ 0..1
        public ICurve DoubleLaneChance { get; set; }
        public float FirstRowOffset { get; set; }
        public float MinRowGap { get; set; }
        public float ReactionMargin { get; set; }
        public float CoinPadding { get; set; }
        public float DoubleUnlock { get; set; }
        public float LowWallUnlock { get; set; }
        public float OverheadUnlock { get; set; }
        public float LowWallWeight { get; set; }  public float OverheadWeight { get; set; }
        public float FullWidthChance { get; set; }
        // bài 13 thêm phần coin, câu hỏi, item, chuỗi so le
        public void Validate();                          // ném lỗi nếu thiếu đường cong hoặc số âm
    }

    public static class Reachability
    {
        /// Từ MỌI làn qua được của hàng trước phải tới được ít nhất một làn qua được của hàng sau trong maxShift lần
        /// đổi làn.
        public static bool IsReachable(int prevPassableMask, int nextPassableMask, int maxShift, int laneCount);
    }

    public readonly struct RowContext
    {
        // Z, Progress (0..1), Speed (m/s dự kiến), TimeGapSeconds, MaxShift, PrevPassableMask,
        // LaneCount, AllLanesMask, HasPrevRow, ActionAllowed (đủ thời gian hồi sau hàng phải nhảy/trượt)
    }

    /// Gom vật cản của một hàng và tự tính mặt nạ làn. Tái sử dụng: Reset mỗi hàng.
    public sealed class RowBuilder
    {
        public RowBuilder(SpawnCatalog catalog, LaneLayout lanes);
        public float Z { get; }
        public int FreeMask { get; }          // làn trống hoàn toàn
        public int PassableMask { get; }      // làn đi qua được (trống, hoặc nhảy/trượt qua)
        public float Length { get; }          // vật dài nhất theo Z
        public bool RequiresAction { get; }
        public float MinGapSecondsAfter { get; set; }   // mẫu đặc biệt muốn chừa thêm thời gian sau hàng
        public IReadOnlyList<SpawnEntry> Entries { get; }
        public void Reset(float z, int allLanesMask);
        public void BlockLane(int lane, int variant);             // BlockLane: không trống, không qua được
        public void PlaceActionObstacle(int lane, int variant);   // Low/Overhead một làn: không trống, qua được
        public void PlaceFullWidth(int variant);                  // Low/Overhead phủ cả đường
        public void AddEntry(in SpawnEntry entry);                // coin, item, câu hỏi gắn với hàng
    }

    public interface IRowPattern
    {
        string Name { get; }
        // 0 = không dùng lúc này (chưa mở khóa, không có prefab...)
        float Weight(in RowContext context);
        bool TryBuild(in RowContext context, RowBuilder row, IRandom random);   // false nếu không dựng được hàng hợp lệ
    }

    /// Bài 13 dùng: mẫu bắt buộc (hàng câu hỏi, chuỗi so le) được hỏi trước khi chọn theo trọng số.
    public interface IForcedRowPattern : IRowPattern { bool IsDue(in RowContext context); }

    /// Bài 13 dùng: thêm coin/item vào khoảng trống giữa hai hàng.
    public struct GapContext
    {
        /* StartZ, EndZ, RowZ, Progress, Speed, FreeMask (có thể bị bước trước thu hẹp), AllLanesMask */
    }
    public interface IGapStep { void Fill(ref GapContext gap, List<SpawnEntry> output, IRandom random); }

    /// Bài 13 dùng: thêm thứ gắn với chính hàng vừa dựng (vd. vòng cung coin trên tường thấp).
    public interface IRowDecorator { void Decorate(in RowContext context, RowBuilder row, IRandom random); }

    public static class WeightedPicker
    {
        public static int Pick(IReadOnlyList<float> weights, IRandom random);   // -1 nếu tổng ≤ 0
    }

    public sealed class SpawnPlanner
    {
        public SpawnPlanner(SpawnCatalog catalog, SpawnRules rules, LaneLayout lanes, RunnerSettings runner,
                            SpeedModel speed, TrackConfig track, IRandom random,
                            IReadOnlyList<IRowPattern> weightedPatterns,
                            IReadOnlyList<IForcedRowPattern> forcedPatterns,
                            IReadOnlyList<IRowDecorator> rowDecorators,
                            IReadOnlyList<IGapStep> gapSteps);
        public float NextRowZ { get; }
        // thêm entry của đúng một hàng (có thể rỗng) + khoảng trống phía trước nó; gán Id tăng dần
        public void PlanNextRow(List<SpawnEntry> output);
    }

    // Mẫu của bài này
    public sealed class BlockLanesPattern : IRowPattern
    {
        public BlockLanesPattern(int blockCount, Func<float, float> weightByProgress);   // 1 làn hoặc 2 làn
    }
    public sealed class ActionRowPattern : IRowPattern
    {
        // Low = tường thấp, Overhead = vật trên cao
        public ActionRowPattern(ObstacleKind kind, float unlockProgress, float weight, float fullWidthChance);
    }
}

// Data
namespace QuizRun.Data
{
    public sealed class AnimationCurveAdapter : ICurve { public AnimationCurveAdapter(AnimationCurve curve); }

    [CreateAssetMenu(menuName = "QuizRun/Spawn Profile", fileName = "SpawnProfile")]
    public sealed class SpawnProfileAsset : ScriptableObject
    {
        // prefab + ObstacleKind + LaneSpan + length cho từng vật cản; prefab coin; prefab item; prefab câu hỏi; các số
        // và AnimationCurve
        public SpawnCatalog CreateCatalog();
        public SpawnRules CreateRules();
        public GameObject GetObstaclePrefab(int variant);       // Gameplay dùng ở bài 14
    }
}
```

**Thuật toán `PlanNextRow`** (giữ ý của planner cũ):
1. `z = NextRowZ`; `progress = track.Progress01(z)`; `v = max(1, speed.SpeedAtDistance(z − StartZ))`.
2. `laneChangeTime = lanes.MinLaneSpacing / runner.LaneChangeSpeed` (lấy từ **một nguồn**, không khai báo lại).
3. `timeGap = (z − lastRowZ) / v`;
   `maxShift = clamp(floor((timeGap − ReactionMargin) / laneChangeTime), 0, laneCount − 1)`.
4. `actionLock = max(runner.JumpDuration, runner.SlideDuration) + ReactionMargin`; `ActionAllowed` nếu hàng trước không
   bắt hành động hoặc `timeGap ≥ actionLock`.
5. Mẫu bắt buộc nào `IsDue` thì dùng; nếu không, chọn theo trọng số. Dựng hỏng thì hàng trống.
6. Chạy `rowDecorators`, rồi các `gapSteps` cho khoảng trống giữa hàng trước và hàng này (chỉ trên các làn trống ở **cả
   hai** hàng).
7. Khoảng tới hàng sau: `max(MinRowGap, RowGapSeconds(progress) · v)`; có hành động thì ≥ `actionLock · v`; ≥
   `MinGapSecondsAfter · v`; ≥ `Length + 2·CoinPadding`.

Bài này truyền danh sách **rỗng** cho `forcedPatterns`, `rowDecorators`, `gapSteps`. Bài 13 thêm vào mà không sửa
`SpawnPlanner`.

## Ràng buộc

- Không còn `switch` theo loại mẫu trong planner.
- `PlanNextRow` không cấp phát (tái sử dụng `RowBuilder`, mảng trọng số dựng sẵn).
- Không khai báo lại độ cao/thời gian nhảy, thời gian trượt, tốc độ đổi làn trong `SpawnProfileAsset`.

## Test bắt buộc

- `Reachability`: bảng chân trị với 3 làn (`[TestCase]`), ví dụ trước = giữa, sau = trái, maxShift 0 → false; maxShift 1
  → true; trước rỗng.
- `WeightedPicker`: tổng 0 trả -1; một trọng số dương luôn được chọn; với seed cố định, 10.000 lần chọn có tỉ lệ gần
  đúng trọng số (sai số 3%).
- `SpawnCatalog`: `Has` với BlockLane + FullWidth luôn false; `PickObstacle` chỉ trả variant đúng loại.
- `RowBuilder`: các mặt nạ sau `BlockLane`, `PlaceActionObstacle`, `PlaceFullWidth`; `Reset` xóa sạch.
- `BlockLanesPattern`, `ActionRowPattern`: hàng dựng được luôn reachable từ `PrevPassableMask` của context; `Weight` = 0
  trước mốc mở khóa.
- `SpawnPlanner`:
  - Cùng seed cho đúng cùng dãy entry.
  - **Bất biến:** 20 seed × 100 hàng, mọi cặp hàng liền nhau đều reachable (tự tính lại maxShift như thuật toán).
  - Id tăng dần, không trùng.
  - Khoảng cách giữa hai hàng không nhỏ hơn `MinRowGap`.

## Kiểm tra trong Unity

Chưa có gì để xem trong scene (bài 14 mới dựng object). Thêm vào `SpawnProfileAsset` một `[ContextMenu("Simulate")]`
chạy planner 80 hàng với seed 1..5 và log số hàng, số vật cản, có vi phạm hay không.

## Câu hỏi suy ngẫm

1. Thêm mẫu "chặn 2 làn ngoài, giữa là tường thấp" cần sửa những file nào?
2. Vì sao `SpawnRules` dùng `ICurve` thay vì `AnimationCurve`? Nếu để `AnimationCurve`, assembly nào bị ảnh hưởng?
3. Planner cũ lưu `Random.state` trong `Simulate`. Vì sao bản mới không cần?

## Nộp bài

`Nộp bài 12`.
