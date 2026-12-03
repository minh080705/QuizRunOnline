# Bài 13: Lập kế hoạch spawn, phần II

**Nguyên tắc:** O, I · **Thời lượng:** 3 buổi · **Cần xong:** Bài 12

## Vì sao

Bài này thêm toàn bộ phần còn lại của planner cũ: hàng hỗn hợp, chuỗi so le, hàng câu hỏi, coin trong khoảng trống
(thẳng, sóng, zigzag), vòng cung coin trên tường thấp, item buff theo khoảng cách. Mục tiêu đo được: **`SpawnPlanner.cs`
của bài 12 không đổi một dòng nào.** Mọi thứ là class mới, được thêm vào danh sách trong installer.

## Kiến thức cần nắm

- **OCP được chứng minh bằng `git diff`:** sau bài này, `git diff` của commit `Bai 13` không có `SpawnPlanner.cs`.
- **ISP:** chỉ mẫu nào cần "bắt buộc xuất hiện" mới implement `IForcedRowPattern`. Các mẫu thường không phải viết
  `IsDue` trả false.
- Một class có thể implement nhiều vai trò: `StaggeredPattern` vừa là mẫu chọn theo trọng số (bắt đầu chuỗi) vừa là mẫu
  bắt buộc (tiếp tục chuỗi). Cùng một instance được đưa vào cả hai danh sách.

## Thiết kế

```csharp
namespace QuizRun.Core.Spawning
{
    // SpawnRules (bài 12) thêm các property:
    //   MixedUnlock, MixedWeight, StaggeredUnlock, StaggeredWeight, StaggeredMinRows, StaggeredMaxRows,
    //   QuestionEveryMeters (ICurve), QuestionRowLength, QuestionRowClearSeconds,
    //   ItemEveryMeters, CoinChance (ICurve), CoinSpacing, MinFillLength, MaxArcLength,
    //   LineMinCoins, LineMaxCoins, WaveMinCoins, WaveMaxCoins, ZigZagMinCoins, ZigZagMaxCoins,
    //   LineWeight, WaveWeight, ZigZagWeight
}

namespace QuizRun.Core.Spawning.Patterns
{
    public sealed class MixedRowPattern : IRowPattern
    {
        // một làn chặn, một làn tường thấp, còn lại trống (luôn chừa ≥ 1 làn trống)
        public MixedRowPattern(SpawnRules rules);
    }

    public sealed class StaggeredPattern : IForcedRowPattern   // IForcedRowPattern đã kế thừa IRowPattern
    {
        public StaggeredPattern(SpawnRules rules);
        // TryBuild lần đầu (qua trọng số): bắt đầu chuỗi 2–3 hàng; IsDue = còn hàng trong chuỗi.
        // Mỗi hàng chặn đúng làn người chơi có thể đang đứng, buộc đổi làn. Đặt MinGapSecondsAfter cho nhịp nhanh hơn.
    }

    public sealed class QuestionRowPattern : IForcedRowPattern
    {
        public QuestionRowPattern(SpawnRules rules, TrackConfig track);   // ngẫu nhiên dùng IRandom truyền vào TryBuild
        // IsDue khi z ≥ mốc câu hỏi kế tiếp; mốc sau = z + QuestionEveryMeters(progress) × [0.8, 1.2].
        // Thêm MỘT SpawnEntry(Kind = Question, Count = số làn, X = CenterX). Không chặn làn nào.
        // Đặt MinGapSecondsAfter = QuestionRowClearSeconds.
    }

    /// Vòng cung coin phía trên hàng tường thấp (nhảy qua sẽ ăn được).
    public sealed class JumpArcCoinDecorator : IRowDecorator
    {
        public JumpArcCoinDecorator(SpawnRules rules, RunnerSettings runner, LaneLayout lanes);
    }

    /// Item buff đặt theo khoảng cách (trung bình mỗi ItemEveryMeters mét). Thu hẹp FreeMask để coin không đè lên.
    public sealed class ItemGapStep : IGapStep
    {
        public ItemGapStep(SpawnRules rules, SpawnCatalog catalog, LaneLayout lanes);
    }

    /// Chọn một mẫu coin theo trọng số và đặt vào khoảng trống.
    public sealed class CoinGapStep : IGapStep
    {
        public CoinGapStep(SpawnRules rules, IReadOnlyList<ICoinShape> shapes);
    }

    public interface ICoinShape
    {
        float Weight(in GapContext gap);                 // 0 nếu không dùng được (vd. ZigZag cần mọi làn trống)
        bool TryPlace(in GapContext gap, IRandom random, out SpawnEntry entry);
    }
    public sealed class LineCoinShape : ICoinShape   { public LineCoinShape(SpawnRules rules, LaneLayout lanes); }
    public sealed class WaveCoinShape : ICoinShape   { public WaveCoinShape(SpawnRules rules, LaneLayout lanes); }
    public sealed class ZigZagCoinShape : ICoinShape
    {
        public ZigZagCoinShape(SpawnRules rules, LaneLayout lanes, RunnerSettings runner);
    }
}

namespace QuizRun.Core.Spawning
{
    public sealed class CoinShapeSettings
    {
        public CoinShapeSettings(float arcHeight, float waveAmplitude, float waveCycles);
        // arcHeight lấy từ runner.JumpHeight × 0.9 trong installer, không khai báo riêng
    }

    /// "Bung" một entry Coin thành vị trí từng đồng. Hàm xác định: cùng entry cho cùng vị trí.
    public sealed class CoinPatternExpander
    {
        public CoinPatternExpander(LaneLayout lanes, CoinShapeSettings shape);
        // Clear output rồi thêm; Y là độ cao cộng thêm
        public void Expand(in SpawnEntry entry, List<TrackPoint> output);
    }

    /// Chọn prefab câu hỏi cho từng làn của một hàng: mỗi loại xuất hiện ít nhất một lần nếu đủ làn, vị trí xáo trộn.
    public static class QuestionRowLayout
    {
        public static void Assign(int laneCount, int prefabCount, IRandom random, IList<int> output);
    }
}
```

**Trong installer** (tạm là `SandboxInstaller`, vẫn chưa dựng object): thêm các mẫu mới vào danh sách trọng số;
`StaggeredPattern` (đứng trước) và `QuestionRowPattern` vào danh sách bắt buộc; `JumpArcCoinDecorator` vào decorator;
`ItemGapStep` rồi `CoinGapStep` vào gap step (thứ tự quan trọng: item trước để coin tránh làn của item).

## Ràng buộc

- Không sửa `SpawnPlanner.cs`. Nếu thấy bắt buộc phải sửa, dừng lại và ghi lý do khi nộp: đó là dấu hiệu interface của
  bài 12 còn thiếu, và review sẽ bàn cách sửa interface.
- Hàng câu hỏi không chen vào giữa chuỗi so le (thứ tự trong danh sách bắt buộc quyết định điều này).
- Không cấp phát trong `Fill`, `Decorate`, `TryPlace` (dùng lại buffer làn).

## Test bắt buộc

- Bất biến bài 12 vẫn đúng khi bật mọi mẫu mới (20 seed × 150 hàng).
- **Coin dưới đất không nằm trong vật cản:** với mỗi entry Coin, `Expand` ra vị trí; đồng nào có Y < 0,8 thì không được
  nằm trong khoảng Z (± 0,5 m) của vật cản cùng làn. Đây là phép kiểm của `Simulate` cũ, giờ là test.
- `StaggeredPattern`: chuỗi dài 2–3 hàng; mỗi hàng trong chuỗi chặn ít nhất một làn qua được của hàng trước.
- `QuestionRowPattern`: khoảng cách giữa hai hàng câu hỏi nằm trong [0,8; 1,2] × giá trị đường cong; không có hàng câu
  hỏi nằm giữa chuỗi so le.
- `ZigZagCoinShape.Weight` = 0 khi không phải mọi làn đều trống.
- `ItemGapStep`: coin không đặt trên làn của item cùng khoảng trống.
- `CoinPatternExpander`: số vị trí = `Count`; `Line` cách đều; `JumpArc` cao nhất ở giữa và bằng `arcHeight`; `ZigZag`
  không ra ngoài làn; gọi hai lần cho cùng kết quả.
- `QuestionRowLayout.Assign`: 3 làn, 2 loại → mỗi loại xuất hiện ít nhất một lần; mọi giá trị trong [0, prefabCount).

## Kiểm tra trong Unity

Chạy lại `[ContextMenu("Simulate")]` của bài 12: báo cáo có đủ loại mẫu, có coin, có hàng câu hỏi, 0 vi phạm.

## Câu hỏi suy ngẫm

1. Gửi kèm kết quả `git diff --stat` của commit bài này. `SpawnPlanner.cs` có trong đó không?
2. Nếu `IRowPattern` có thêm `bool IsDue(...)` cho mọi mẫu thay vì tách `IForcedRowPattern`, điều gì xấu xảy ra?
3. `arcHeight` lấy từ đâu? Nếu đổi độ cao nhảy của nhân vật, vòng cung coin có tự đúng theo không?

## Nộp bài

`Nộp bài 13`.
