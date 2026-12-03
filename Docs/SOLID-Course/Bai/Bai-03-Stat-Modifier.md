# Bài 03: Stat và modifier

**Nguyên tắc:** O, L, I · **Thời lượng:** 1–2 buổi · **Cần xong:** Bài 02

## Vì sao

Trong code cũ, tốc độ chạy và tốc độ đổi làn được xử lý theo **hai cách khác nhau**:
- `moveSpeed` dùng bảng hệ số theo nguồn (`PlayerStats.SetSpeedMultiplier(this, x)`). An toàn: buff nào hết thì gỡ đúng
  hệ số của nó.
- `sideSpeed` được mỗi buff tự **chụp** giá trị lúc áp rồi **trả lại** lúc hết (`SpeedBuff.OnFirstApplied`). Khi hai
  buff chồng nhau và hết hạn không theo thứ tự ngược lại, giá trị bị kẹt sai mãi mãi (bạn đã tìm ra ở bài 00).

Bài này tạo một kiểu `Stat` dùng chung cho **mọi** giá trị có thể bị buff, để lỗi kiểu đó không thể xảy ra nữa.

## Kiến thức cần nắm

- **OCP:** thêm nguồn ảnh hưởng mới (buff mới, độ khó, vật phẩm) không cần sửa `Stat`.
- **ISP:** HUD chỉ cần **đọc** tốc độ; buff cần **thêm/bớt** modifier. Hai nhu cầu, hai interface.
- **LSP:** mọi implementation của `IModifiableStat` phải giữ lời hứa: gỡ hết modifier thì `Value` quay về giá trị gốc.

## Thiết kế

```csharp
// Core/Stats/StatModifierType.cs, StatModifier.cs
namespace QuizRun.Core.Stats
{
    public enum StatModifierType { Add, Multiply }

    public readonly struct StatModifier
    {
        public StatModifier(StatModifierType type, float amount);
        public StatModifierType Type { get; }
        public float Amount { get; }
        public static StatModifier Add(float amount);
        public static StatModifier Multiply(float factor);
    }

    // Core/Stats/IReadOnlyStat.cs
    public interface IReadOnlyStat
    {
        float Value { get; }
        event Action<float> ValueChanged;   // chỉ bắn khi Value thật sự đổi
    }

    // Core/Stats/IModifiableStat.cs
    public interface IModifiableStat : IReadOnlyStat
    {
        // cùng source thì thay thế; source null → ArgumentNullException
        void SetModifier(object source, StatModifier modifier);
        bool RemoveModifier(object source);                       // false nếu source chưa có
    }

    // Core/Stats/Stat.cs
    public sealed class Stat : IModifiableStat
    {
        public Stat(float baseValue);
        public float BaseValue { get; set; }   // đổi base vẫn giữ nguyên các modifier
        // (BaseValue + tổng các Add) × tích các Multiply; tính lại khi có thay đổi, không tính mỗi lần đọc
        public float Value { get; }
        public int ModifierCount { get; }
        public void ClearModifiers();
        // + các thành viên của IModifiableStat
    }
}
```

## Ràng buộc

- Lưu modifier theo `source` (ví dụ `Dictionary<object, StatModifier>`). Không dùng bộ đếm hay giá trị chụp.
- Đọc `Value` không cấp phát và không tính lại. Chỉ tính lại khi `BaseValue` hoặc modifier đổi.
- `ValueChanged` không bắn nếu giá trị mới bằng giá trị cũ.

## Test bắt buộc (`Tests/EditMode/Stats/StatTests.cs`)

- Không có modifier: `Value == BaseValue`.
- Một `Multiply(1.5)`: đúng. Một `Add(2)`: đúng. Cả `Add` và `Multiply`: đúng thứ tự (cộng trước, nhân sau).
- Cùng source gọi `SetModifier` hai lần: chỉ tính lần sau.
- `RemoveModifier` trả `false` với source lạ; `true` và trả về giá trị đúng với source có thật.
- Đổi `BaseValue` khi đang có modifier: `Value` cập nhật, modifier vẫn còn.
- `ValueChanged` bắn đúng một lần mỗi lần đổi, không bắn khi đặt lại cùng modifier.
- **Test chống lỗi cũ:** hai nguồn A (×1.5) và B (×0.8). Áp theo thứ tự A rồi B, gỡ theo **cả hai thứ tự** (A trước, B
  trước). Cả hai trường hợp đều quay về đúng `BaseValue`. Dùng `[TestCase]` để chạy nhiều thứ tự.
- `SetModifier(null, ...)` ném `ArgumentNullException`.

## Kiểm tra trong Unity

Bài này chỉ có Core. Không cần scene.

## Câu hỏi suy ngẫm

1. Vì sao dùng `object source` làm khóa thay vì để mỗi buff tự nhớ "giá trị trước khi tôi áp"?
2. Có người viết `ClampedStat : IModifiableStat` luôn kẹp `Value` trong [1, 20]. Lời hứa "gỡ hết modifier thì quay về
   giá trị gốc" có còn đúng không? Đó có phải vi phạm LSP không, và bạn sẽ ghi rõ lời hứa của interface ở đâu?
3. Khi nào bạn sẽ cần thêm loại modifier thứ ba (ví dụ `Override`)? Khi đó phải sửa những gì? Có vi phạm OCP không?

## Nộp bài

`Nộp bài 03`.
