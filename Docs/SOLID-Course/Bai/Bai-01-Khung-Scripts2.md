# Bài 01: Dựng khung Scripts2

**Nguyên tắc:** D (phụ thuộc đi một chiều) · **Thời lượng:** 1 buổi · **Cần xong:** Bài 00

## Vì sao

Trong `Assembly-CSharp` của code cũ, class nào cũng thấy class nào. `RaceStartController` (mạng) gọi được
`UI_CountdownText` (UI), `CoinCalculator` (điểm) gọi được `UserProfileService` (Firebase). Không ai ngăn được vì
compiler cho phép.

Bài này dựng khung để **compiler giữ luật giúp bạn**: mỗi tầng là một assembly, và tầng chỉ thấy những gì nó được tham
chiếu.

## Kiến thức cần nắm

- Assembly Definition (`.asmdef`): Unity biên dịch mỗi asmdef thành một DLL riêng; code chỉ dùng được type của các
  assembly được tham chiếu.
- `No Engine References`: assembly không được dùng `UnityEngine`. Chỉ còn C# thuần.
- `Auto Referenced`: nếu bật, `Assembly-CSharp` (code cũ) tự thấy assembly này. Ta tắt đi.
- Unity Test Framework: EditMode test chạy trong Editor, không cần Play.

## Yêu cầu

1. Tạo branch: `git checkout -b scripts2`.
2. Tạo cây thư mục như mục 4 của [02-Kien-truc-Scripts2.md](../02-Kien-truc-Scripts2.md):
   `Assets/Scripts2/{Core,Data,Infrastructure,Gameplay,UI,Bootstrap,Editor,Tests/EditMode}`, cùng `Assets/Scenes2`,
   `Assets/Prefabs2`, `Assets/Data2`.
3. Tạo 8 asmdef (chuột phải > Create > Assembly Definition) theo bảng ở mục 3 của tài liệu kiến trúc:
   - Tên file và tên assembly trùng nhau, ví dụ `QuizRun.Core.asmdef`.
   - Điền **Root Namespace** (ví dụ `QuizRun.Core`).
   - Tắt **Auto Referenced** cho tất cả.
   - `QuizRun.Core`: bật **No Engine References**.
   - `QuizRun.UI`: tham chiếu thêm `Unity.TextMeshPro` và `UnityEngine.UI`.
   - `QuizRun.Editor` và `QuizRun.Tests.EditMode`: chỉ chọn platform **Editor**.
   - Tạo test assembly bằng Test Runner (Window > General > Test Runner > EditMode > Create EditMode Test Assembly
     Folder) rồi đổi tên và thêm tham chiếu tới Core, Data, Infrastructure, Gameplay, UI.
4. Mỗi assembly chạy (Core, Data, Infrastructure, Gameplay, UI, Bootstrap) có **một class đánh dấu** để assembly không
   rỗng và để test tìm được assembly:
   ```csharp
   namespace QuizRun.Core
   {
       /// Dùng để lấy Assembly trong test kiến trúc. Không chứa logic.
       public static class CoreAssemblyMarker { }
   }
   ```
5. Tạo scene trống `Assets/Scenes2/Sandbox2.unity` (dùng cho các bài 04–19).

## Test bắt buộc: test kiến trúc

Tạo `Tests/EditMode/ArchitectureTests.cs`. Dùng reflection:
`typeof(CoreAssemblyMarker).Assembly.GetReferencedAssemblies()` trả về tên các assembly mà nó tham chiếu.

| Test | Kiểm tra |
|---|---|
| `Core_DoesNotReferenceUnityEngine` | không có tên nào bắt đầu bằng `UnityEngine` |
| `Core_DoesNotReferenceOtherQuizRunAssemblies` | không có tên nào bắt đầu bằng `QuizRun.` |
| `Gameplay_DoesNotReferenceInfrastructureOrUI` | |
| `UI_DoesNotReferenceInfrastructureOrGameplay` | |
| `Infrastructure_DoesNotReferenceGameplayOrUI` | |

Gợi ý: viết một hàm hỗ trợ `static string[] ReferencedNames(Assembly a)` để các test ngắn gọn.

Lưu ý: compiler chỉ ghi tham chiếu vào DLL khi code **thật sự dùng** một type của assembly kia. Test này bắt lỗi khi có
người lỡ thêm tham chiếu và dùng tới, còn asmdef chặn ngay từ đầu.

## Thí nghiệm (làm rồi hoàn tác, ghi kết quả khi nộp)

1. Thêm `using UnityEngine;` và `Debug.Log("x");` vào một file trong Core. Đọc lỗi trong Console, rồi xóa đi.
2. Trong Gameplay, thử dùng một class bạn tạo tạm trong Infrastructure. Đọc lỗi, rồi xóa.

## Kiểm tra trong Unity

- Console không có lỗi.
- Test Runner hiện 5 test xanh.
- `git diff --stat test -- Assets/Scripts` trống.

## Câu hỏi suy ngẫm

1. Nếu không có asmdef, bạn sẽ giữ luật "Gameplay không gọi Infrastructure" bằng cách nào? Cách đó đáng tin đến đâu?
2. Vì sao Core không được tham chiếu UnityEngine, trong khi Unity là engine của game?
3. Vì sao tắt Auto Referenced?

## Nộp bài

`Nộp bài 01` theo mẫu ở [03-Quy-trinh-review.md](../03-Quy-trinh-review.md), kèm kết quả 2 thí nghiệm.
