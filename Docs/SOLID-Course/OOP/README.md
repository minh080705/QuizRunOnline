# OOP nền tảng (làm trước bài 00)

Phần này luyện các công cụ OOP mà giáo trình SOLID cần. Bạn viết trong một **Console App riêng**, không dùng Unity.
Khoảng 18 buổi, mỗi buổi chừng 1 giờ.

## Vì sao có phần này

SOLID là các luật để sắp xếp class và interface. Muốn dùng được luật thì phải quen tay với chính các công cụ đó trước.

Ở bài 00 bạn nhận ra được S và một phần O, còn L, I, D thì "chưa rõ". L dựa trên kế thừa; I và D dựa trên interface.
Các bài 01–04 lại cần cùng lúc interface, event, generic, truyền phụ thuộc qua constructor và unit test.

Phần này luyện đúng các công cụ đó:

| Công cụ | Buổi | Dùng cho |
|---|---|---|
| Đóng gói, object luôn hợp lệ | 01–02 | S |
| `static` và instance | 03 | hiểu vì sao Scripts2 bỏ singleton (luật L3, L5) |
| Ghép object qua constructor | 04–05 | D, Composition Root (bài 04) |
| Kế thừa, đa hình | 06–08 | O, L |
| Interface | 09–10 | I, D, O |
| Delegate, event, `IDisposable` | 11–12 | EventBus (bài 04), MVP (bài 18, 21) |
| Generic, collection, `TryGet(out)` | 13 | túi đồ (bài 16), dữ liệu (bài 17, 24) |
| Class giả để test | 14 | mọi mục "Test bắt buộc" |
| Dự án nhỏ | 15–18 | nhận diện SOLID trên code của chính bạn |

## Tự kiểm tra (trước và sau phần này)

Giải thích bằng lời của bạn từng dòng dưới đây, lấy từ các bài của giáo trình SOLID:

1. `public sealed class LivesPresenter : ITickable, IDisposable` (bài 21)
2. `event Action<int> SlotClicked;` (bài 21)
3. `bool TryGet(string characterId, out CharacterEntry entry);` (bài 24)
4. `Func<float> progress01` (bài 10)
5. Vì sao `CameraDirector` nhận `ICameraModeSwitcher` mà không nhận `CameraRig`? (bài 10)

- Giải thích được dưới 3 dòng: làm phần này từ buổi 01.
- Được 3–4 dòng: làm nhanh tuần 1, làm kỹ từ tuần 2.
- Được cả 5: có thể vào thẳng giáo trình SOLID, nhưng vẫn nên làm tuần 4.

## Chuẩn bị một lần

1. Tạo project ở một thư mục **ngoài** project Unity, ví dụ `D:\VS Project`. Unity biên dịch mọi file `.cs` nằm
   trong `Assets`, nên đặt sai chỗ sẽ làm game báo lỗi.
   - Visual Studio 2026: Create a new project > Console App (C#) > tên `QuizRunText` > Framework .NET 11, tick
     **Do not use top-level statements** > Create.
   - Hoặc dòng lệnh:
     ```bash
     dotnet new console -n QuizRunText --use-program-main -o "D:/VS Project/QuizRunText"
     ```
2. Mở `QuizRunText.csproj`, sửa các dòng sau trong `<PropertyGroup>` (thêm nếu chưa có):
   ```xml
   <LangVersion>9.0</LangVersion>
   <ImplicitUsings>disable</ImplicitUsings>
   <Nullable>disable</Nullable>
   ```
   Unity 2022.3 dùng C# 9. Đặt như trên thì code bạn quen tay ở đây chép sang Unity vẫn biên dịch được.
3. Sửa `Program.cs`. File mẫu dùng `namespace QuizRunText;` (cú pháp C# 10) nên sẽ báo lỗi CS8773. Đổi sang dạng có
   ngoặc `namespace QuizRunText { ... }` và thêm `using System;` ở đầu file. Mỗi file thêm vào sau này cũng làm vậy.
4. Chạy bằng Ctrl+F5 trong Visual Studio hoặc `dotnet run` trong thư mục project. Thấy `Hello, World!` là xong.
5. Nên làm: chạy `dotnet new gitignore` rồi `git init` trong thư mục đó, mỗi buổi một commit `OOP NN: <tên buổi>`.
6. Tắt gợi ý AI trong editor, như kế hoạch ôn C# 7 ngày của bạn.

Hướng dẫn tạo và chạy Console App:
[Create a .NET console application](https://learn.microsoft.com/dotnet/core/tutorials/with-visual-studio-code).

## Cách làm một buổi

1. Đọc mục **Kiến thức** và link **Đọc thêm** (Microsoft Learn).
2. Làm **Bài tập**. Chữ ký trong bài là phần `public` cần có, chưa phải code chạy được. Thân method bạn tự viết, được
   thêm field và method `private`. `{ get; }` trong chữ ký nghĩa là bên ngoài chỉ đọc được.
3. Trong `Main`, viết đủ các trường hợp ở mục **Xong khi** và in kết quả ra.
4. Trả lời mục **Tự hỏi**, mỗi câu 1–3 dòng.
5. Mỗi class một file, tên file trùng tên class.

Mỗi buổi chỉ nên thêm khoảng 80 dòng code. Dài hơn nhiều thì dừng lại hỏi.

Buổi sau dùng lại và sửa code của buổi trước, trong cùng một project. Đó là chủ ý: bạn sẽ tự thấy chỗ nào sửa dễ, chỗ
nào sửa khó.

## Nộp bài

```
Nộp OOP NN
- Code: <dán các file mới hoặc đã sửa>
- Kết quả chạy: <dán phần Console in ra>
- Tự hỏi: <trả lời ngắn từng câu>
- Chỗ còn vướng: <nếu có>
```

Review chỉ có hai mức, không chấm thang 20 như giáo trình SOLID:
- **Đạt:** đủ mục "Xong khi" và không lỗi biên dịch.
- **Cần sửa:** kèm 1–3 điểm phải sửa, chỉ rõ dòng cần xem.

Claude không viết lời giải, chỉ gợi ý. Nhận xét nằm trong chat; trạng thái ghi vào [TIEN-DO.md](../TIEN-DO.md).

## Lộ trình

| Tuần | Buổi | Nội dung |
|---|---|---|
| 1 | [01–05](Tuan-1-Dong-goi-Ghep-object.md) | Class, object hợp lệ, `static`, ghép object, Composition Root |
| 2 | [06–10](Tuan-2-Ke-thua-Interface.md) | Kế thừa, đa hình, khi kế thừa sai, interface |
| 3 | [11–14](Tuan-3-Event-Generic-Test.md) | Delegate, lambda, event, generic, class giả để test |
| 4 | [15–18](Tuan-4-Du-an-QuizRun-chu.md) | Dự án nhỏ "QuizRun bản chữ" và thử thay đổi yêu cầu |

Không cần đúng một tuần. Buổi nào chưa đạt mục "Xong khi" thì làm tiếp buổi đó, đừng sang buổi mới.

## Khi nào quay lại giáo trình SOLID

Khi làm được tất cả:

- [ ] Viết `Wallet` hoặc `Lives` từ đầu mà không tra cứu, và object không thể rơi vào trạng thái sai.
- [ ] Giải thích interface khác abstract class bằng ví dụ của chính bạn.
- [ ] Đổi phần cài đặt đứng sau một interface mà không sửa class đang dùng nó.
- [ ] Tự viết một event, đăng ký và hủy đăng ký được.
- [ ] Viết class giả để kiểm tra một class khác.
- [ ] Giải thích được cả 5 dòng ở phần "Tự kiểm tra".

Thứ tự quay lại:

1. Đọc lại [01-SOLID-Tom-tat.md](../01-SOLID-Tom-tat.md). Lần này sẽ thấy dễ hơn nhiều.
2. Khởi động: áp 5 câu hỏi S, O, L, I, D của bài 00 lên dự án "QuizRun bản chữ", dùng bảng ghi chép ở buổi 18.
3. Làm [bài 00](../Bai/Bai-00-Nhan-dien-SOLID.md) như đề, rồi sang bài 01.

Trước khi bạn bắt đầu bài 01, Claude sẽ thêm mục "C# cần biết" vào đầu các bài, trỏ về buổi OOP tương ứng.
