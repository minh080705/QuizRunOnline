# Tuần 3: Delegate, event, generic, class giả

Buổi 11–14. Mục tiêu: để các class báo tin cho nhau mà không cần biết nhau, và tự kiểm tra code của mình bằng class
giả.

## Buổi 11: Delegate, `Action`, `Func`, lambda

**Kiến thức**
- Delegate là một biến chứa method. C# có sẵn:
  - `Action`: method không nhận gì, không trả gì. `Action<int>`: nhận một `int`.
  - `Func<float>`: method không nhận gì, trả về `float`. `Func<int, bool>`: nhận `int`, trả về `bool`.
- Lambda là cách viết method ngắn ngay tại chỗ: `() => Console.WriteLine("Hết giờ!")`, `x => x * 2`.
- Lambda "nhớ" biến bên ngoài nó (closure): đổi biến đó thì lần gọi sau thấy giá trị mới.

**Bài tập**

```csharp
public class Timer
{
    public Timer(float seconds, Action onDone);   // seconds <= 0 hoặc onDone null → ném lỗi
    public float Remaining { get; }                // không bao giờ âm
    public bool IsDone { get; }
    public void Tick(float deltaTime);             // chạm 0 thì gọi onDone ĐÚNG MỘT LẦN
}

public class SpeedDisplay
{
    public SpeedDisplay(Func<float> getSpeed);
    public string Render();                        // "Tốc độ: 12 km/h" (làm tròn)
}
```

**Xong khi**
- Timer 1 giây, gọi `Tick(0.25f)` 6 lần → "Hết giờ!" in đúng một lần, `Remaining` là 0.
- Trong `Main`, tạo `SpeedDisplay` với lambda đọc một biến `speed`. Đổi `speed` rồi gọi `Render()` lần nữa → thấy giá
  trị mới mà không tạo lại `SpeedDisplay`.

**Tự hỏi**
- `Timer` không biết hết giờ thì ai sẽ làm gì. Lợi ích của việc đó là gì?
- Bài 10 của giáo trình có tham số `Func<float> progress01`. Giờ bạn đoán nó dùng để làm gì?

**Đọc thêm**
- [Delegates](https://learn.microsoft.com/dotnet/csharp/delegates-overview)
- [Lambda expressions](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/lambda-expressions)

## Buổi 12: Event và `IDisposable`

**Kiến thức**
- `event` là delegate mà bên ngoài chỉ được đăng ký (`+=`) và hủy (`-=`). Chỉ class khai báo event mới gọi được nó.
- Bên phát tin không biết ai nghe. Thêm người nghe mới thì không phải sửa bên phát.
- Gọi an toàn khi chưa ai đăng ký: `LifeLost?.Invoke(Current);`
- Quên hủy đăng ký thì object cũ vẫn bị gọi, gây lỗi khó tìm. `IDisposable.Dispose()` là chỗ quen thuộc để hủy.

**Bài tập**
1. Thêm event:
   - `Lives`: `event Action<int> LifeLost` (số mạng còn lại) và `event Action OutOfLives`.
   - `Wallet`: `event Action<int> Changed` (số xu mới).
   - `Race`: `event Action<ITrackItem> ItemTouched`.
2. `ConsoleHud`:

```csharp
public class ConsoleHud : IDisposable
{
    public ConsoleHud(Lives lives, Wallet wallet);   // đăng ký event, in "Còn 2 mạng", "Xu: 15"
    public void Dispose();                           // hủy mọi đăng ký
}
```

3. `SoundStub`: nghe `LifeLost`, in "[âm thanh] bụp". Đây là người nghe thứ hai, và bạn không phải sửa `Lives`.
4. Xóa mọi `Console.WriteLine` trong `Race`. `Main` đăng ký `ItemTouched` để in `item.Describe()`.

**Xong khi**
- Sau `hud.Dispose()`, mất mạng không còn in dòng của HUD, nhưng `SoundStub` vẫn in.
- Viết thử `lives.LifeLost(1);` trong `Main` → lỗi biên dịch. Ghi lại rồi xóa.
- `Lives.cs`, `Wallet.cs`, `Race.cs` không có chữ `Console`.

**Tự hỏi**
- So với buổi 05, `Race` giờ bớt phải lo những việc gì? Đây là chữ nào trong SOLID?
- Bài 21 có `event Action<int> SlotClicked`. Bạn đoán ai phát event đó, ai nghe?

**Đọc thêm**
- [Events](https://learn.microsoft.com/dotnet/csharp/events-overview)
- [Implement a Dispose method](https://learn.microsoft.com/dotnet/standard/garbage-collection/implementing-dispose)

## Buổi 13: Generic và collection

**Kiến thức**
- Generic `<T>`: viết một lần, dùng cho nhiều kiểu. `List<T>` và `Dictionary<TKey, TValue>` là generic có sẵn.
- `IReadOnlyList<T>`: cho bên ngoài đọc danh sách nhưng không thêm, xóa được.
- Mẫu `bool TryGet(key, out value)`: không tìm thấy thì trả `false` thay vì ném lỗi. Tham số `out` là chỗ method gửi
  kết quả ra ngoài.

**Bài tập**

```csharp
public class Inventory<T>
{
    public Inventory(int slotCount);              // slotCount <= 0 → ném lỗi
    public int SlotCount { get; }
    public IReadOnlyList<T> Items { get; }        // các món đang có
    public bool TryAdd(T item);                   // đầy → false
    public bool TryTake(int index, out T item);   // index không hợp lệ → false
}

public class QuestionBank
{
    public void Add(string category, Question question);
    public bool TryGetCategory(string category, out IReadOnlyList<Question> questions);
}
```

`QuestionBank` dùng `Dictionary<string, List<Question>>` ở bên trong.

**Xong khi**
- `Inventory<string>` 3 ô: thêm 4 món → món thứ 4 trả `false`. `TryTake(9, out _)` → `false`.
- Dùng chính class đó cho `Inventory<Question>`.
- Viết thử `inventory.Items.Add("x");` → lỗi biên dịch. Ghi lại rồi xóa.
- Thêm được category `"science"` vào `QuestionBank` mà không sửa file `QuestionBank.cs`.

**Tự hỏi**
- So sánh `QuestionBank` với đoạn `switch` `"math"`/`"english"` trong `QuestionManager` cũ (dòng 142–143). Thêm môn mới
  thì mỗi bên phải sửa gì?

**Đọc thêm**
- [Generics](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/generics)
- [Method parameters (`out`)](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/method-parameters)

## Buổi 14: Class giả để test

**Kiến thức**
- Test: chạy code với đầu vào biết trước, rồi so kết quả với điều mong đợi.
- Class giả (fake) implement cùng interface với class thật, nhưng trả dữ liệu cố định và ghi lại các lần bị gọi. Làm
  được việc này là nhờ `QuizGame` phụ thuộc interface (buổi 10).
- Bài 01 của giáo trình dùng NUnit (`Assert.AreEqual(expected, actual)`). Ở đây bạn tự viết một bản nhỏ để hiểu bản
  chất.

**Bài tập**

```csharp
public class Check
{
    public int FailCount { get; }
    public void Equal(int expected, int actual, string testName);   // in "PASS <tên>" hoặc "FAIL <tên>: ..."
    public void True(bool condition, string testName);
}

public class FakeQuestionSource : IQuestionSource
{
    public FakeQuestionSource(Question question);   // Next() luôn trả đúng câu này
    public int NextCalls { get; }                    // số lần Next() bị gọi
}
```

Viết các test trong một class riêng, ví dụ `Tests` với method `Run(Check check)`. Gõ `dotnet run -- test` thì chạy
test (đọc `args` trong `Main`); không có chữ `test` thì chơi như bình thường.

Các test tối thiểu:
1. `Wallet`: thiếu xu → `TrySpend` trả `false`, số xu giữ nguyên.
2. `Lives`: mất hết mạng → `IsOut`; `OutOfLives` bắn đúng một lần (đếm bằng lambda `() => count++`).
3. `Timer`: Tick vượt quá thời gian nhiều lần → `onDone` được gọi đúng một lần.
4. `QuizGame`: trả lời đúng → `Score` tăng, số mạng giữ nguyên.
5. `QuizGame`: trả lời sai → mất 1 mạng.
6. `QuizGame`: `NextQuestion()` gọi `source.Next()` đúng một lần.
7. `Inventory`: đầy → `TryAdd` trả `false`.
8. `Race` với danh sách chỉ có một `Wall` và runner 3 mạng: sau 3 lượt thì `IsOver`.

**Xong khi**
- Có ít nhất 8 test, tất cả PASS.
- Cố tình làm sai một dòng trong `QuizGame` → có ít nhất một test FAIL. Sau đó sửa lại.
- Test không đọc file và không chờ người gõ phím.

**Tự hỏi**
- Nếu `QuizGame` tự `new FileQuestionSource("questions.txt")` ở bên trong thì test 4 sẽ khó hơn thế nào?
- Vì sao `Check` là class thường mà không phải `static class`? (Nhớ lại buổi 03.)
