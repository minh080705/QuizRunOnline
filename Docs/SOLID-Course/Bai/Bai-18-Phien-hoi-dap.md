# Bài 18: Phiên hỏi đáp và MVP đầu tiên

**Nguyên tắc:** S, O, D, MVP · **Thời lượng:** 3 buổi · **Cần xong:** Bài 17

## Vì sao

Phần còn lại của `QuestionManager` cũ: hiện UI (2 nút cố định), đếm giờ trong `Update`, chấm, dừng/thả nhân vật, áp buff
tốc độ hay làm chậm, phát VFX và âm thanh, cộng điểm. `QuestionTrigger` thì giữ danh sách static để tìm câu cùng hàng và
mỗi trigger tự chạy `Update` để ép trả lời khi người chơi vượt qua.

Bài này tách:
- **Phiên hỏi** (`QuizSession`): đếm giờ và chấm. Không biết UI, nhân vật, buff.
- **Điều phối** (`QuizCoordinator`): chọn câu, mở phiên, phát event.
- **Hệ quả**, mỗi cái một class nghe event: dừng nhân vật, buff thưởng/phạt. (Điểm và âm thanh ở bài 19.)
- **Hàng câu hỏi** (`QuestionRow`): luật "chạm một câu thì câu khác biến mất; vượt qua mà không chạm thì ép câu gần
  nhất".
- **Giao diện** theo MVP: View chỉ hiển thị, Presenter nối phiên hỏi với View.

## Kiến thức cần nắm

- **MVP (Model-View-Presenter):** View là MonoBehaviour không có logic, nói chuyện bằng kiểu đơn giản (chuỗi, số) và
  event. Presenter là class C# thuần, test được bằng View giả.
- **OCP:** thêm hệ quả mới của câu trả lời (ví dụ hồi một mạng khi đúng 5 câu liền) = một listener mới.

## Thiết kế

```csharp
// Core/Quiz
namespace QuizRun.Core.Quiz
{
    public readonly struct AnswerResult
    {
        public AnswerResult(Question question, int selectedIndex, float timeTaken, float timeLimit);
        public Question Question { get; }  public int SelectedIndex { get; }
        public bool IsCorrect { get; }     public bool TimedOut { get; }      // SelectedIndex < 0
        public float TimeTaken { get; }    public float TimeLimit { get; }
    }

    public sealed class QuizSession : ITickable
    {
        public bool IsActive { get; }
        public Question Current { get; }
        public float TimeLimit { get; }
        public float TimeRemaining { get; }
        public bool TryStart(Question question, float timeLimit);   // false nếu đang có câu
        public void Answer(int optionIndex);                         // không active → bỏ qua; index sai → lỗi
        public event Action<Question, float> Started;
        public event Action<int> SecondsLeftChanged;                 // giá trị làm tròn lên, bắn khi đổi
        public event Action<AnswerResult> Answered;                  // hết giờ → SelectedIndex = -1
        public void Tick(float deltaTime);
    }

    public interface IQuizRequester { bool RequestQuestion(string category); }

    public sealed class QuizCoordinator : IQuizRequester, IDisposable
    {
        public QuizCoordinator(RunnerId runner, QuestionPicker picker, QuizSession session, DifficultyBand band,
            IEventBus bus);
        // RequestQuestion: phiên đang bận hoặc không chọn được câu → false; ngược lại TryStart +
        // Publish(QuizStartedEvent)
        // session.Answered → Publish(QuestionAnsweredEvent)
    }

    public readonly struct QuizStartedEvent      { /* RunnerId Runner; Question Question; float TimeLimit */ }
    public readonly struct QuestionAnsweredEvent { /* RunnerId Runner; AnswerResult Result */ }

    public sealed class QuestionRow
    {
        public QuestionRow(float z, IReadOnlyList<float> gateX, float passMargin, float maxForceDistance);
        public bool IsResolved { get; }
        public int ChosenGate { get; }                    // -1 nếu chưa
        public bool TryChoose(int gateIndex);             // gate đầu tiên thắng
        public bool ShouldForce(float runnerX, float runnerZ, out int nearestGate);
        // true khi chưa chọn, runner đã qua z + passMargin và chưa quá z + passMargin + maxForceDistance
        public event Action<int> Chosen;
    }
}

// Core/Quiz/Consequences
namespace QuizRun.Core.Quiz.Consequences
{
    public sealed class FreezeDuringQuiz : IDisposable
    {
        public FreezeDuringQuiz(RunnerId runner, RunnerStateMachine machine, IEventBus bus);
        // QuizStarted: đang Running/Jumping/Sliding → Frozen. QuestionAnswered: đang Frozen → Running (nếu đã Dead thì
        // giữ nguyên)
    }

    public sealed class QuizBuffReward : IDisposable
    {
        public QuizBuffReward(RunnerId runner, BuffController buffs, RunnerStateMachine machine,
                              IBuffBlueprint onCorrect, IBuffBlueprint onWrong, IEventBus bus);
        // không áp nếu runner đang Dead, Finished, Eliminated
    }
}

// Gameplay/Spawning
namespace QuizRun.Gameplay.Spawning
{
    public sealed class QuestionGateView : MonoBehaviour
    {
        [SerializeField] private string category = "math";   // khớp chuỗi category trong JSON
        public string Category { get; }
        public void Init(int gateIndex, QuestionRowView row);
        // RunnerBody (CollectsPickups) chạm → row.OnGateTouched(gateIndex)
    }

    public sealed class QuestionRowView : MonoBehaviour, ISpawnedObject
    {
        public void Init(QuestionRow row, IReadOnlyList<QuestionGateView> gates, IQuizRequester requester,
                         IFocusProvider runnerZ, Func<float> runnerX, IEventBus bus, Action<QuestionRowView> release);
        // !IsResolved && requester.RequestQuestion(category) → row.TryChoose
        public void OnGateTouched(int gateIndex);
        // Update: row.ShouldForce → làm như chạm gate gần nhất. Chosen → ẩn gate khác. QuestionAnswered → ẩn gate đã
        // chọn.
    }

    public sealed class QuestionRowSpawnHandler : ISpawnHandler
    {
        public QuestionRowSpawnHandler(QuestionRowView rowPrefab, IReadOnlyList<QuestionGateView> gatePrefabs,
            LaneLayout lanes, IQuizRequester requester, IRandom random, /* runner, bus... */ Transform parent);
        // dùng QuestionRowLayout.Assign (bài 13) để chọn prefab cho từng làn
    }
}

// UI/Quiz
namespace QuizRun.UI.Quiz
{
    public interface IQuizPanelView
    {
        void Show(string question, IReadOnlyList<string> options);   // số nút theo số đáp án; nút thừa ẩn đi
        void SetSecondsLeft(int seconds);
        void SetCollapsed(bool collapsed);                             // nút ẩn/hiện tạm của code cũ
        void Hide();
        event Action<int> OptionSelected;
        event Action CollapseToggled;
    }

    public sealed class QuizPanelView : MonoBehaviour, IQuizPanelView
    {
        // [SerializeField] private: TMP_Text questionText, timerText; Button[] answerButtons; Button collapseButton;
        // GameObject panelRoot
    }

    public sealed class QuizPanelPresenter : IDisposable
    {
        public QuizPanelPresenter(QuizSession session, IQuizPanelView view);
        // Started → Show; SecondsLeftChanged → SetSecondsLeft; OptionSelected → session.Answer; Answered → Hide;
        // CollapseToggled → đảo SetCollapsed
    }
}

// Gameplay/Feedback
namespace QuizRun.Gameplay.Feedback
{
    /// Bài này: hiệu ứng hạt đúng/sai trước mặt nhân vật và tiếng tích tắc 3 giây cuối. Bài 19 thêm tiếng đúng/sai theo
    /// streak.
    public sealed class QuizFeedback : IDisposable
    {
        public QuizFeedback(RunnerId runner, IEventBus bus, QuizSession session, IAudioService audio, IVfxPlayer vfx,
                            Transform runnerRoot, QuizFeedbackSettings settings);
    }
}
```

**Trong installer:** thay `NullSpawnHandler(Question)` bằng `QuestionRowSpawnHandler`. Tạo `QuizSession`,
`QuizCoordinator`, `FreezeDuringQuiz`, `QuizBuffReward` (đúng → `SpeedBuffByQuestion`, sai → `SlowDebuff`),
`QuizPanelPresenter`, `QuizFeedback`. Thêm Canvas có `QuizPanelView` vào `Sandbox2`.

## Ràng buộc

- `QuizSession` không biết nhân vật, buff, UI.
- `QuizPanelView` không có `if` nào về đúng/sai hay thời gian; chỉ hiển thị.
- Không có danh sách static các câu hỏi đang tồn tại.

## Test bắt buộc

- `QuizSession`: `TryStart` lần hai khi đang hỏi trả false; trả lời đúng/sai cho `AnswerResult` đúng; hết giờ bắn
  `Answered` đúng một lần với `TimedOut`; `SecondsLeftChanged` bắn dãy 8, 7, … 1 với giới hạn 8 s và Tick 0,1 s; trả lời
  sau khi đã xong bị bỏ qua.
- `QuizCoordinator`: publish `QuizStartedEvent` và `QuestionAnsweredEvent` đúng runner; phiên bận trả false.
- `QuestionRow`: gate đầu thắng, gate sau bị từ chối; `ShouldForce` false trước mốc, true trong cửa sổ, false sau cửa
  sổ; chọn gate gần nhất theo X.
- `FreezeDuringQuiz`: Running → Frozen → Running; nếu Dead trong lúc hỏi thì vẫn Dead sau khi trả lời.
- `QuizBuffReward`: đúng → buff thưởng 1 stack; sai → buff phạt; Dead → không áp.
- `QuizPanelPresenter` với `FakeQuizPanelView`: Show nhận đúng câu và đáp án; chọn đáp án gọi `session.Answer`; trả lời
  xong thì Hide; 4 đáp án thì Show nhận 4.

## Kiểm tra trong Unity

Play: hàng câu hỏi xuất hiện phủ 3 làn; chạm một ô → nhân vật dừng, bảng câu hỏi hiện, đếm giờ; trả lời đúng thì chạy
tiếp và tăng tốc, sai thì chậm lại; hai ô còn lại biến mất. Nhảy qua hàng mà không chạm → câu gần nhất tự hiện.

## Câu hỏi suy ngẫm

1. Thêm hệ quả "trả lời sai 3 câu liền thì mất một mạng" cần những file nào?
2. Vì sao `QuizPanelView` nhận `IReadOnlyList<string>` thay vì `Question`?
3. Nếu đổi giao diện câu hỏi sang 4 nút dạng lưới, class nào phải sửa?

## Nộp bài

`Nộp bài 18`.
