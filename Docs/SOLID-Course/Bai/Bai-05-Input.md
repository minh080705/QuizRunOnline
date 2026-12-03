# Bài 05: Input bàn phím và vuốt

**Nguyên tắc:** D, L, I · **Thời lượng:** 1–2 buổi · **Cần xong:** Bài 04

## Vì sao

Trong code cũ, `PlayerJump`, `PlayerSlide`, `PlayerLaneSwitcher` đều giữ `[SerializeField] PlayerInput inputHandler`,
tức là phụ thuộc **class cụ thể**. Muốn thêm bot, phát lại ván đã chơi, hay đổi sang Input System mới thì phải sửa cả
ba. Logic nhận diện cú vuốt nằm lẫn trong MonoBehaviour nên không test được.

## Kiến thức cần nắm

- **DIP:** người dùng lệnh phụ thuộc `IRunnerCommandSource`, không phụ thuộc bàn phím hay màn hình cảm ứng.
- **LSP:** bàn phím, vuốt, bot, bản gộp, bản giả trong test: thay cái nào vào cũng chạy như nhau.
- **ISP:** interface chỉ có đúng một event. Người dùng không cần biết phím nào, ngưỡng vuốt bao nhiêu.
- **Composite pattern:** gộp nhiều nguồn thành một nguồn.

## Thiết kế

```csharp
// Core/Input
namespace QuizRun.Core.Input
{
    public enum RunnerCommand { MoveLeft, MoveRight, Jump, Slide }

    public interface IRunnerCommandSource
    {
        event Action<RunnerCommand> CommandIssued;
    }

    /// Logic nhận diện cú vuốt, không biết gì về Touch hay chuột.
    public sealed class SwipeDetector
    {
        public SwipeDetector(float minDistance);                  // minDistance > 0 (pixel)
        public bool IsTracking { get; }
        public void Press(float x, float y);
        public bool TryDrag(float x, float y, out RunnerCommand command);
        // true đúng một lần mỗi lần chạm, ngay khi quãng vuốt ≥ minDistance (không chờ nhấc tay).
        // Trục ngang lớn hơn: MoveLeft/MoveRight. Trục dọc lớn hơn: Jump (lên) / Slide (xuống).
        public void Release();
    }

    public sealed class CompositeCommandSource : IRunnerCommandSource, IDisposable
    {
        public CompositeCommandSource(IReadOnlyList<IRunnerCommandSource> sources);
        public event Action<RunnerCommand> CommandIssued;
        public void Dispose();                                    // gỡ đăng ký khỏi các nguồn con
    }
}

// Gameplay/Input
namespace QuizRun.Gameplay.Input
{
    public sealed class KeyboardCommandSource : MonoBehaviour, IRunnerCommandSource
    {
        [SerializeField] private KeyCode jumpKey = KeyCode.W;
        [SerializeField] private KeyCode slideKey = KeyCode.S;
        [SerializeField] private KeyCode leftKey = KeyCode.A;
        [SerializeField] private KeyCode rightKey = KeyCode.D;
    }

    public sealed class TouchSwipeCommandSource : MonoBehaviour, IRunnerCommandSource
    {
        [SerializeField] private float minSwipeDistance = 60f;
        // Update: chuyển Touch (và chuột trong Editor) thành Press / TryDrag / Release của SwipeDetector
    }
}
```

Trong `SandboxInstaller`: tạo `CompositeCommandSource` từ hai nguồn, đăng ký `CommandIssued` để `Debug.Log` lệnh (chỉ
log trong handler, không log mỗi frame), thêm vào `DisposableBag`.

## Ràng buộc

- `SwipeDetector` và `CompositeCommandSource` nằm trong Core.
- Hai MonoBehaviour nguồn input không chứa logic quyết định hướng vuốt; chỉ chuyển dữ liệu.
- Không cấp phát trong `Update` của hai nguồn input.

## Test bắt buộc

Viết một `FakeCommandSource : IRunnerCommandSource` trong thư mục test, có method `Raise(RunnerCommand)`.

**SwipeDetectorTests:**
- Kéo chưa đủ xa: `false`.
- Kéo phải, trái, lên, xuống đủ xa: đúng lệnh (`[TestCase]`).
- Đường chéo: trục lớn hơn thắng.
- Sau khi đã ra lệnh, kéo tiếp trong cùng lần chạm: `false`.
- `Release` rồi `Press` mới: ra lệnh được tiếp.
- `TryDrag` khi chưa `Press`: `false`.

**CompositeCommandSourceTests:** lệnh từ nguồn thứ nhất và thứ hai đều được chuyển tiếp; sau `Dispose` không chuyển nữa;
danh sách null ném lỗi.

## Kiểm tra trong Unity

Play trong `Sandbox2`: bấm W/A/S/D và kéo chuột đều in đúng lệnh trong Console.

## Câu hỏi suy ngẫm

1. Một nguồn input mới phải giữ những "lời hứa" gì để không phá LSP? (gợi ý: phát lệnh trên luồng nào, có được phát
   trong lúc đang Dispose không)
2. Ai quyết định game dùng nguồn input nào? Nếu muốn tắt vuốt trên PC thì sửa ở đâu?
3. Nếu interface có thêm `KeyCode JumpKey { get; }` thì điều gì xấu xảy ra với `TouchSwipeCommandSource`?

## Nộp bài

`Nộp bài 05`.
