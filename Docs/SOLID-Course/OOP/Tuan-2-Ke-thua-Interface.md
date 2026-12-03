# Tuần 2: Kế thừa, đa hình, interface

Buổi 06–10. Mục tiêu: thêm loại mới mà không sửa code cũ, và để class quan trọng chỉ biết "hợp đồng" chứ không biết
class cụ thể.

## Buổi 06: Kế thừa và abstract class

**Kiến thức**
- Kế thừa là quan hệ "là một": tường **là một** vật cản.
- `abstract class` không tạo trực tiếp bằng `new` được. Method `abstract` bắt class con phải viết.
- `virtual` cho phép class con viết lại bằng `override`; `base.Method()` gọi bản của lớp cha.
- `protected`: chỉ class đó và các class con thấy được.

**Bài tập**

```csharp
public abstract class Obstacle
{
    protected Obstacle(string name);
    public string Name { get; }
    public abstract void Hit(Runner runner);
    public virtual string Describe();      // "Vật cản: {Name}"
}
// Wall: mất 1 mạng.
// Spike: mất 1 mạng và mất 2 xu nếu đủ (dùng TrySpend). Describe thêm " (có gai)" sau bản của lớp cha.
```

**Xong khi**
- Viết thử `new Obstacle("x")` trong `Main` → lỗi biên dịch. Ghi lại thông báo rồi xóa.
 constructor của Obstacle là protected nên không dùng được trong Main 
- `Spike.Describe()` dùng `base.Describe()` và in ra "Vật cản: Gai (có gai)".
 
- `Wall` và `Spike` mỗi class một file.

**Tự hỏi**
- `protected` khác `private` ở chỗ nào? Vì sao constructor của `Obstacle` nên là `protected`?
 protected khác private ở chỗ nó cho phép các class con của nó dùng được, còn private thì không. 

**Đọc thêm**
- [Inheritance](https://learn.microsoft.com/dotnet/csharp/fundamentals/object-oriented/inheritance)
- [Từ khóa abstract](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/abstract)

## Buổi 07: Đa hình thay cho `switch`

**Kiến thức**
- Biến kiểu lớp cha (`Obstacle o`) giữ được object kiểu con (`new Wall()`). Gọi `o.Hit(...)` thì chạy bản của class
  con. Đó là đa hình.
- `switch` theo loại phải sửa mỗi lần thêm loại mới. Đa hình thì chỉ cần thêm một class.

**Bài tập**
1. Viết trước bản "xấu" để so sánh: `enum ObstacleKind { Wall, Spike }` và
   `static void HitByKind(ObstacleKind kind, Runner runner)` dùng `switch`.
2. Bản đa hình: `List<Obstacle>` chứa vài `Wall` và `Spike`; duyệt danh sách, gọi `Hit` cho từng cái.
3. Thêm loại mới `Hole` (mất 2 mạng) vào **cả hai** bản.
4. Sửa `Race`: nhận thêm `List<Obstacle> obstacles` qua constructor. Lượt va chạm chọn ngẫu nhiên một vật cản trong
   danh sách và gọi `Hit`.

**Xong khi**
- Ghi lại: thêm `Hole` thì bản `switch` phải sửa những chỗ nào, bản đa hình phải sửa những chỗ nào.
bản switch phải tạo thêm đối tượng Hole, thêm case của Hole. Bản đa hình: nếu coi việc thêm phần tử vào list obstacles là bên ngoài
thì bản đa hình không phải sửa gì
- `Race.cs` không có `if` hay `switch` theo loại vật cản, và không có chữ `Wall`, `Spike`, `Hole`.

**Tự hỏi**
- Đây là ví dụ cho chữ nào trong SOLID?
 là chữ O: mở rộng thêm obstacle mới không cần sửa Race.cs.
- Có trường hợp nào dùng `switch` vẫn hợp lý không?
 trường hợp số lượng lựa chọn là cố định, tương lai ít tăng thêm lựa chọn thì dùng switch luôn đỡ phức tạp.
 

**Đọc thêm**
- [Polymorphism](https://learn.microsoft.com/dotnet/csharp/fundamentals/object-oriented/polymorphism)

## Buổi 08: Khi kế thừa sai

**Kiến thức**
- Class con phải dùng được ở **mọi chỗ** dùng lớp cha mà không gây bất ngờ. Đây là mầm của chữ L.
- Dấu hiệu kế thừa sai:
  - `override` để trống, hoặc chỉ để ném `NotSupportedException`;
  - người gọi phải kiểm tra `if (x is Coin)` trước khi dùng;
  - đọc to câu "A là một B" thấy sai.
- Kế thừa không phải cách duy nhất để dùng chung code. Thường ghép object (buổi 04) là đủ.

**Bài tập** (cố tình làm sai, rồi sửa)
1. Thêm vào `Obstacle` property `int Damage` (số mạng mất). `Race` in "Cẩn thận! Mất {Damage} mạng" mỗi lần va chạm.
2. Cho xu vào chung danh sách cho tiện: viết `Coin : Obstacle` với `Damage = 0`, `Hit` thì cộng xu. Chạy và xem `Race`
   in gì khi gặp xu. Sửa cho đúng bằng cách thêm `if (obstacle is Coin)` vào `Race`.
Coin có  damage = 0 đang vi phạm cách định nghĩa damage phải lớn hơn 0, tuy nhiên nếu sửa điều kiện thành damage >= 0. 
Thì race vẫn chạy được và in ra "cẩn thận! mất 0 mạng" khi gặp coin. 
3. Ghi lại các chỗ thấy gượng.
4. Sửa lại: gỡ `Coin` khỏi cây kế thừa, cho nó là class riêng có `int Value` và `void Collect(Runner runner)`. `Race`
   nhận thêm một `Coin` qua constructor và gọi `Collect` ở lượt nhặt xu.

**Xong khi**
- Bản sai có ít nhất một chỗ `is Coin`, và bạn chỉ ra được nó.
- Bản sửa: `Coin` không kế thừa `Obstacle`, `Race` không còn `is`.

**Tự hỏi**
- "Xu là một vật cản" nghe có đúng không?
- Nếu vẫn muốn **một** danh sách chứa cả vật cản lẫn xu thì cần thêm gì? Buổi 09 sẽ trả lời.

## Buổi 09: Interface

**Kiến thức**
- Interface là hợp đồng: chỉ nói "làm được gì", không nói "làm thế nào". Interface không có field, không có
  constructor.
- Một class chỉ kế thừa được **một** class, nhưng implement được **nhiều** interface.
- Chọn abstract class khi các class con dùng chung code hoặc dữ liệu. Chọn interface khi chúng chỉ chung một khả năng.

**Bài tập 1:** câu hỏi và nguồn câu hỏi

Mục tiêu: có **hai cách** lấy câu hỏi (viết sẵn trong code, hoặc đọc từ file), nhưng chỗ dùng câu hỏi gọi **giống hệt
nhau** và không cần biết câu hỏi đến từ đâu. Ở buổi 10, `QuizGame` sẽ là "chỗ dùng" đó.

Làm theo 4 bước. Xong bước nào thì thử ngay bước đó trong `Main`.

*Bước 1: `Question`, một câu hỏi trắc nghiệm*

```csharp
public class Question
{
    public Question(string text, string[] options, int correctIndex);
    public string Text { get; }                 // nội dung câu hỏi
    public int OptionCount { get; }             // có bao nhiêu đáp án
    public string GetOption(int index);         // đáp án ở vị trí index (đếm từ 0)
    public bool IsCorrect(int optionIndex);     // vị trí này có phải đáp án đúng không
}
```

Ví dụ: `new Question("2 + 3 = ?", new[] { "4", "5" }, 1)` là câu có 2 đáp án. Đáp án đúng là `"5"`, ở vị trí 1 vì
đếm từ 0.

| Gọi | Kết quả |
|---|---|
| `Text` | `"2 + 3 = ?"` |
| `OptionCount` | `2` |
| `GetOption(0)` / `GetOption(1)` | `"4"` / `"5"` |
| `IsCorrect(1)` / `IsCorrect(0)` | `true` / `false` |

Ném lỗi khi:
- `text` là `null` hoặc rỗng; `options` là `null` hoặc ít hơn 2 đáp án.
- `correctIndex`, hoặc vị trí truyền vào `GetOption`/`IsCorrect`, nằm ngoài khoảng `0` đến `OptionCount - 1`.

*Bước 2: `IQuestionSource`, "nguồn câu hỏi"*

```csharp
public interface IQuestionSource
{
    Question Next();
}
```

Interface này chỉ hứa một việc: mỗi lần gọi `Next()` thì đưa ra câu tiếp theo, hết câu thì quay lại câu đầu. Nó không
nói câu hỏi lấy từ đâu. Ví dụ nguồn có 2 câu A và B: gọi `Next()` 3 lần được A, B, A.

*Bước 3: `FixedQuestionSource`, nguồn viết sẵn trong code*

- Khai báo: `public class FixedQuestionSource : IQuestionSource`.
- Constructor nhận `Question[] questions`. Mảng `null` hoặc rỗng → ném lỗi.
- Cần một field nhớ "đang ở câu thứ mấy". `Next()` trả câu ở vị trí đó rồi tăng vị trí lên; qua cuối mảng thì về 0.

Thử trong `Main`: tạo 2 câu `q1`, `q2`, rồi

```csharp
IQuestionSource source = new FixedQuestionSource(new[] { q1, q2 });
```

Gọi `source.Next()` 3 lần và in `Text` mỗi lần: phải thấy câu 1, câu 2, câu 1.

*Bước 4: `FileQuestionSource`, nguồn đọc từ file*

Mỗi dòng trong file là một câu, các phần cách nhau bằng dấu `|`:

```
câu hỏi|đáp án 1|đáp án 2|...|vị trí đáp án đúng
```

Ví dụ file `questions.txt`:

```
2 + 3 = ?|4|5|1
"Cat" nghĩa là gì?|Con chó|Con mèo|Con gà|1
```

Dòng 1: câu hỏi `"2 + 3 = ?"`, hai đáp án `"4"` và `"5"`, đúng là vị trí 1 (`"5"`). Dòng 2 có 3 đáp án, đúng là
`"Con mèo"`. Số đáp án mỗi dòng có thể khác nhau.   

- Khai báo: `public class FileQuestionSource : IQuestionSource`, constructor nhận `string path`.
- Constructor đọc **cả file một lần** và tạo sẵn mọi `Question`. Sau đó `Next()` làm giống `FixedQuestionSource`.
- Cách xử lý một dòng, ví dụ `2 + 3 = ?|4|5|1`:
  1. `line.Split('|')` cho mảng `["2 + 3 = ?", "4", "5", "1"]`.
  2. Phần tử đầu là câu hỏi. Phần tử cuối là vị trí đáp án đúng, đổi sang `int`.
  3. Các phần tử ở giữa là đáp án. Gợi ý: tạo mảng mới dài `parts.Length - 2`, chép từ vị trí 1 sang.
- Dòng trống thì bỏ qua.
- Dòng có ít hơn 4 phần, hoặc phần cuối không phải số (dùng `int.TryParse`) → ném lỗi có số thứ tự dòng, ví dụ
  `"Dòng 3 sai định dạng: ..."`.
- `File.ReadAllLines(path)` trả về mảng `string`, mỗi phần tử là một dòng. Cần `using System.IO;`.

**Đặt file ở đâu:** đường dẫn `"questions.txt"` được tìm trong *thư mục làm việc* lúc chạy. Chạy từ Visual Studio thì
đó là `bin\Debug\net11.0`.
1. Chuột phải project > Add > New Item > Text File, đặt tên `questions.txt`.
2. Chọn file đó trong Solution Explorer. Ở cửa sổ Properties, đặt **Copy to Output Directory** là **Copy if newer**.
3. Muốn chạy ở đâu cũng tìm thấy file, trong `Main` dùng `Path.Combine(AppContext.BaseDirectory, "questions.txt")`:
   đường dẫn tới thư mục chứa file `.exe`.

**Chữ tiếng Việt:** nếu Console hiện dấu `?` thay cho chữ có dấu, thêm
`Console.OutputEncoding = System.Text.Encoding.UTF8;` ở đầu `Main`.

**Làm thêm (không bắt buộc):** `Next()` của hai class giống hệt nhau. Có cách nào để không phải chép đoạn đó hai lần
không? Gợi ý: buổi 04.

**Bài tập 2:** gộp vật cản và xu (trả lời câu hỏi của buổi 08)

```csharp
public interface ITrackItem
{
    string Describe();
    void Touch(Runner runner);
}
```

`Obstacle` và `Coin` đều implement `ITrackItem`. `Race` nhận `List<ITrackItem>`, mỗi lượt chọn ngẫu nhiên một món, in
`item.Describe()` và gọi `Touch`.

**Xong khi**
- Một biến `IQuestionSource source` gán được cả hai class. Với mỗi nguồn, gọi `Next()` 3 lần và in `Text`: câu thứ 3
  là câu đầu tiên quay lại (khi nguồn có 2 câu).
- File có dòng thiếu cột → ném lỗi, thông báo có số thứ tự dòng bị sai.
- `Race` dùng một `List<ITrackItem>` chứa cả vật cản và xu, không có `is`, không có chữ `Coin` hay `Obstacle`.

**Tự hỏi**
- Khi nào chọn abstract class, khi nào chọn interface? Trả lời bằng chính `Obstacle` và `IQuestionSource`.
- Vì sao `Question` có `GetOption(int)` mà không trả thẳng mảng đáp án ra ngoài?

**Đọc thêm**
- [Interfaces](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/interfaces)

## Buổi 10: Phụ thuộc vào interface

**Kiến thức**
- Class quan trọng nên phụ thuộc vào interface, không phụ thuộc class cụ thể. Muốn đổi cách làm thì chỉ đổi chỗ nối
  (`Main`).
- Thêm nguồn câu hỏi mới mà không sửa `QuizGame`: đó là chữ O. `QuizGame` chỉ biết `IQuestionSource`: đó là chữ D.
- Class logic không in ra màn hình. `Main` hỏi kết quả rồi tự in, nên đổi giao diện (console sang Unity) không đụng tới
  logic.

**Bài tập:** `QuizGame`

```csharp
public class QuizGame
{
    public QuizGame(IQuestionSource source, Runner runner);
    public Question Current { get; }      // null trước lần NextQuestion đầu tiên
    public int Score { get; }
    public int CorrectCount { get; }
    public void NextQuestion();
    // Đúng: cộng Scoring.QuizPoints. Sai: runner mất 1 mạng. Trả về đúng hay sai.
    // Chưa có câu, hoặc câu này đã được trả lời → InvalidOperationException
    public bool Answer(int optionIndex, int secondsLeft);
}
```

`Main`: in câu hỏi và các đáp án, đọc số người chơi gõ bằng `Console.ReadLine()` và `int.TryParse`, truyền
`secondsLeft` là 5. Chạy tới khi hết mạng hoặc đúng 5 câu.

**Xong khi**
- Đổi `FixedQuestionSource` sang `FileQuestionSource` chỉ sửa **một dòng** trong `Main`.
- `QuizGame.cs` không có chữ `FixedQuestionSource`, `FileQuestionSource` hay `Console`.
- Gõ chữ thay vì số → chương trình không bị dừng.

**Tự hỏi**
- Thêm nguồn `RandomMathSource` (tự tạo phép cộng ngẫu nhiên) thì sửa file nào, thêm file nào? Làm thêm nếu muốn: viết
  nó, nhớ truyền `Random` vào.
- Vì sao `QuizGame` không nên tự `Console.WriteLine`?
