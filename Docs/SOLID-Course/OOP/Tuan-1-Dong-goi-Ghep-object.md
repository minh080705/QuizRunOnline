# Tuần 1: Đóng gói và ghép object

Buổi 01–05. Mục tiêu: viết class nhỏ tự giữ luật của nó, rồi ghép các class nhỏ lại ở một chỗ duy nhất.

## Buổi 01: Class, property, constructor

**Kiến thức**
- Class là bản thiết kế; object là một bản cụ thể tạo bằng `new`. Hai object cùng class có dữ liệu riêng.
- Field để `private`. Bên ngoài đọc qua property, thay đổi qua method.
- Đóng gói: bên ngoài không chạm thẳng vào dữ liệu, nên class tự giữ được luật của nó ("xu không bao giờ âm").

**Bài tập:** `Wallet` (ví xu)

```csharp
public class Wallet
{
    public Wallet(int startCoins);
    public int Coins { get; }            // bên ngoài chỉ đọc
    public void Add(int amount);
    public bool TrySpend(int amount);    // đủ xu: trừ, trả true. Thiếu: giữ nguyên, trả false
}
```

**Xong khi** (in kết quả trong `Main`)
- `new Wallet(10)`, rồi `TrySpend(4)` → `true`, còn 6 xu.
- `TrySpend(100)` → `false`, vẫn 6 xu.
- `Add(5)` → 11 xu.
- Viết thử `wallet.Coins = -5;` trong `Main` → lỗi biên dịch. Ghi lại thông báo lỗi rồi xóa dòng đó.

**Tự hỏi**
- Nếu `Coins` là field `public int Coins;` thì ai có thể làm hỏng ví, và bằng cách nào?

**Đọc thêm**
- [Classes](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/classes)
- [Properties](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/properties)

## Buổi 02: Object luôn hợp lệ

**Kiến thức**
- Bất biến (invariant) là điều luôn đúng với object, ví dụ "xu ≥ 0", "0 ≤ mạng ≤ mạng tối đa".
- Constructor và method kiểm tra đầu vào. Sai thì ném lỗi, ví dụ
  `throw new ArgumentOutOfRangeException(nameof(amount));`
- Hai loại "không làm được":
  - Người gọi dùng sai (truyền số âm): ném lỗi, vì đó là bug cần sửa.
  - Tình huống bình thường của game (thiếu xu): trả `false`, vì người gọi cần xử lý tiếp.

**Bài tập**
1. Thêm kiểm tra cho `Wallet`: `startCoins < 0`, hoặc `amount <= 0` trong `Add` và `TrySpend` → ném lỗi.
2. Viết `Lives` (mạng sống):

```csharp
public class Lives
{
    public Lives(int max);           // max <= 0 → ném lỗi
    public int Max { get; }
    public int Current { get; }      // bắt đầu bằng Max
    public bool IsOut { get; }       // Current == 0
    public void LoseOne();           // đã hết mạng thì làm gì? Bạn tự chọn và ghi lý do
    public void RestoreAll();        // về lại Max
}
```

**Xong khi**
- Dùng `try/catch` trong `Main` bắt lỗi khi tạo `new Lives(0)` và khi gọi `wallet.Add(-5)`, in thông báo lỗi ra.
- `new Lives(3)`, gọi `LoseOne()` 3 lần → `IsOut` là `true`, `Current` là 0. Gọi thêm lần nữa → `Current` không âm.
- Từ `Main` không có cách nào làm `Current` lớn hơn `Max`.

**Tự hỏi**
- Vì sao `TrySpend` khi thiếu xu trả `false`, còn `Add(-5)` lại ném lỗi?

**Đọc thêm**
- [Exceptions](https://learn.microsoft.com/dotnet/csharp/fundamentals/exceptions/)

## Buổi 03: `static` và instance

**Kiến thức**
- Member thường thuộc **từng object**. Member `static` thuộc **cả class**, chỉ có một bản dùng chung.
- `static` an toàn khi không giữ trạng thái, ví dụ hàm tính toán thuần: cùng đầu vào luôn ra cùng kết quả.
- Singleton (`public static X Instance`) giống một biến toàn cục: ai cũng gọi được, ai cũng sửa được, chỉ có một bản.

**Bài tập**
1. Trong `Main`, tạo 2 ví cho 2 người chơi An và Bình. Cộng, trừ khác nhau, rồi in số xu của từng người.
2. Thí nghiệm: tạm đổi field (hoặc property) giữ số xu trong `Wallet` thành `static`. Chạy lại và ghi lại kết quả. Sau
   đó đổi lại như cũ.
3. Viết class tĩnh tính điểm:

```csharp
public static class Scoring
{
    // đúng: 100 + 10 × secondsLeft. Sai: 0. secondsLeft < 0 → ném lỗi
    public static int QuizPoints(bool isCorrect, int secondsLeft);
}
```

**Xong khi**
- Ghi được chuyện gì xảy ra với ví của An và Bình khi số xu là `static`.
- `Scoring.QuizPoints(true, 3)` → 130; `Scoring.QuizPoints(false, 3)` → 0.

**Tự hỏi**
- Vì sao `Scoring` để `static` thì ổn, còn số xu thì không?
- Mở `Assets/Scripts/PlayerScore/PlayerScoreManager.cs` (code game cũ), xem dòng 18 khai báo `Instance`. Nếu hai người
  chơi trên cùng một máy thì điều gì xảy ra?

**Đọc thêm**
- [Từ khóa static](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/static)

## Buổi 04: Ghép object

**Kiến thức**
- Ghép object (composition) là quan hệ "có một": `Runner` **có một** ví và **có một** bộ mạng.
- Nhận object qua constructor thay vì tự `new` bên trong. Người tạo `Runner` quyết định dùng ví và bộ mạng nào.
- Class nhỏ làm một việc; class lớn hơn ghép các class nhỏ lại.

**Bài tập:** `Runner` (người chạy)

```csharp
public class Runner
{
    public Runner(string name, Wallet wallet, Lives lives);   // null → ArgumentNullException
    public string Name { get; }
    public Wallet Wallet { get; }
    public Lives Lives { get; }
    public bool IsAlive { get; }           // còn mạng
    public void HitObstacle();             // mất 1 mạng
    public void PickCoin(int value);       // cộng xu
}
```

**Xong khi**
- 2 runner, mỗi người ví và bộ mạng riêng. In trạng thái sau vài lần va chạm và nhặt xu.
- File `Runner.cs` không có `new Wallet` hay `new Lives`.
- Truyền `null` cho `wallet` → lỗi có ghi rõ tên tham số.

**Tự hỏi**
- Muốn một runner bắt đầu với 5 mạng, runner kia 3 mạng, bạn sửa ở đâu? Nếu `Runner` tự `new Lives(3)` bên trong thì
  sao?

**Đọc thêm**
- [Constructors](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/constructors)

## Buổi 05: Nối mọi thứ ở một chỗ

**Kiến thức**
- Chỗ duy nhất tạo và nối các object gọi là **Composition Root**. Trong console đó là `Main`; trong Scripts2 là các
  installer (bài 04).
- Các class khác chỉ nhận những gì cần qua constructor, không tự đi tìm và không tự tạo.
- Truyền cả `Random` vào. Cùng seed (`new Random(42)`) thì ra cùng chuỗi số, nên chạy lại cho đúng kết quả cũ. Điều này
  rất có ích khi test.

**Bài tập:** `Race` (một lượt chơi đơn giản)

```csharp
public class Race
{
    public Race(Runner runner, Random random);
    public int Turn { get; }       // số lượt đã chơi
    public bool IsOver { get; }    // runner hết mạng
    public void PlayTurn();        // 50%: va chạm vật cản. 50%: nhặt 1 xu. Đã IsOver thì không làm gì
}
```

`Main`: tạo `Wallet`, `Lives`, `Runner`, `Random(42)`, `Race`; lặp `PlayTurn()` tới khi `IsOver`; in số lượt và số xu.

**Xong khi**
- Chạy 2 lần với seed 42 → kết quả giống hệt. Đổi seed → kết quả khác.
- Chỉ `Main` dùng `new` để tạo `Wallet`, `Lives`, `Runner`, `Race`, `Random`.

**Tự hỏi**
- Vì sao truyền `Random` vào thay vì để `Race` tự `new Random()`?
- `Race` biết những class nào? Có class nào nó biết mà không thật sự cần không?

**Liên hệ SOLID:** truyền phụ thuộc qua constructor là chữ D ở mức nhỏ nhất. Bài 04 của giáo trình làm đúng việc này với
`IRandom` và installer.
