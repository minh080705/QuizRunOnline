# Bài 19: Điểm và streak

**Nguyên tắc:** S, O · **Thời lượng:** 1–2 buổi · **Cần xong:** Bài 18

## Vì sao

Hệ điểm cũ (`PlayerScoreManager` + `IScoreRule` + ScriptableObject luật) là phần **làm tốt** của code cũ. Vẫn còn ba
điểm cần sửa:
- Streak (số câu đúng liên tiếp) nằm chung trong `PlayerScoreManager`.
- Mỗi nguồn điểm mới cần thêm một method `AddXxxScore` trong manager.
- `QuestionManager` phải hỏi `StreakPopupUI.Instance` để biết có phát tiếng "đúng" hay không, vì popup streak đã phát
  tiếng riêng.

Bài này giữ ý tưởng luật điểm, tách streak, và giải quyết chuyện **thứ tự** giữa các người nghe bằng một event "đã chấm
xong".

## Kiến thức cần nắm

- **SRP:** `ScoreBoard` chỉ cộng dồn; `StreakTracker` chỉ đếm chuỗi; luật (`IScoreRule`) chỉ tính.
- **OCP:** nguồn điểm mới = một listener mới gọi `ScoreBoard.Add`. `ScoreBoard` không có method riêng cho từng nguồn.
- **Thứ tự rõ ràng thay vì phụ thuộc thứ tự đăng ký:** nếu B cần kết quả của A, đừng để cả hai cùng nghe một event rồi
  hy vọng A chạy trước. Để A làm xong rồi phát event mới (`QuizScoredEvent`) cho B.
- **OCP không tuyệt đối:** bài này **sửa** `QuizFeedback` của bài 18 vì yêu cầu về âm thanh thay đổi. Sửa một class vì
  chính trách nhiệm của nó thay đổi là bình thường.

## Thiết kế

```csharp
// Core/Scoring
namespace QuizRun.Core.Scoring
{
    public enum ScoreSource { Quiz, Coin, Finish }

    public interface IScoreRule<in TInput> { int Calculate(TInput input); }

    public readonly struct QuizScoreInput
    {
        public QuizScoreInput(AnswerResult result, int streak);
        public AnswerResult Result { get; }  public int Streak { get; }
    }

    public sealed class QuizScoreRule : IScoreRule<QuizScoreInput>
    {
        public QuizScoreRule(int pointsPerLevel, int maxTimeBonus, int streakBonusPerCombo, int maxStreakBonus);
        // sai → 0. Đúng → pointsPerLevel × level + round((1 − timeTaken/timeLimit) × maxTimeBonus) + min(streak ×
        // bonusPerCombo, maxStreakBonus)
    }

    public sealed class CoinScoreRule : IScoreRule<int> { public CoinScoreRule(int pointsPerCoin); }

    public readonly struct ScoreChange
    {
        public ScoreChange(int gained, int total, ScoreSource source);
        public int Gained { get; }  public int Total { get; }  public ScoreSource Source { get; }
    }

    public sealed class ScoreBoard
    {
        public int Total { get; }
        public void Add(int points, ScoreSource source);    // < 0 → lỗi; 0 → không bắn event
        public void Reset();
        public event Action<ScoreChange> Changed;
    }

    public sealed class StreakTracker
    {
        public int Current { get; }
        public int Best { get; }
        public void Record(bool correct);
        public void Reset();
        public event Action<int> Changed;
    }

    /// Chấm một câu trả lời theo đúng thứ tự: cập nhật streak → tính điểm → cộng điểm → phát QuizScoredEvent.
    public sealed class QuizScoring : IDisposable
    {
        public QuizScoring(RunnerId runner, IEventBus bus, StreakTracker streak, IScoreRule<QuizScoreInput> rule,
            ScoreBoard board);
    }

    public readonly struct QuizScoredEvent
    {
        public QuizScoredEvent(RunnerId runner, AnswerResult result, int streak, int points);
        // Runner, Result, Streak (sau khi cập nhật), Points
    }

    public sealed class CoinScoring : IDisposable
    {
        // CoinCollectedEvent → board.Add(..., Coin)
        public CoinScoring(RunnerId runner, IEventBus bus, IScoreRule<int> rule, ScoreBoard board);
    }
}

// Data
namespace QuizRun.Data
{
    [CreateAssetMenu(menuName = "QuizRun/Score Rules", fileName = "ScoreRules")]
    public sealed class ScoreRulesAsset : ScriptableObject
    {
        public QuizScoreRule CreateQuizRule();
        public CoinScoreRule CreateCoinRule();
        // bài 20 thêm CreateFinishRule()
    }

    [CreateAssetMenu(menuName = "QuizRun/Streak Tiers", fileName = "StreakTiers")]
    public sealed class StreakTiersAsset : ScriptableObject
    {
        public const int MinStreak = 2;
        // mỗi mức: string label ("GOOD!", "GREAT!"...), Color color, SfxId jingle, SfxId voice
        // streak < MinStreak → false; cao hơn danh sách → mức cuối
        public bool TryGetTier(int streak, out StreakTier tier);
    }
    // StreakTier: class [Serializable] với property get (Label, Color, Jingle, Voice)
}

// Gameplay/Feedback: sửa QuizFeedback của bài 18
namespace QuizRun.Gameplay.Feedback
{
    public sealed class QuizFeedback : IDisposable
    {
        public QuizFeedback(RunnerId runner, IEventBus bus, QuizSession session, IAudioService audio, IVfxPlayer vfx,
                            Transform runnerRoot, StreakTiersAsset tiers, QuizFeedbackSettings settings);
        // nghe QuizScoredEvent (không nghe QuestionAnsweredEvent nữa):
        //   sai → AnswerWrong; đúng và có tier → jingle + voice của tier; đúng và chưa đủ streak → AnswerCorrect
    }
}
```

**Trong installer:** tạo `ScoreBoard`, `StreakTracker`, `QuizScoring`, `CoinScoring`. Tạm `Debug.Log` khi
`ScoreBoard.Changed` (HUD điểm ở bài 21).

## Ràng buộc

- `ScoreBoard` không biết nguồn điểm nào tồn tại ngoài enum để hiển thị.
- Không có class nào dựa vào việc "mình đăng ký trước nên chạy trước".

## Test bắt buộc

- `QuizScoreRule`: sai → 0; level 3, trả lời tức thì, streak 0 → `3 × points + maxTimeBonus`; hết sạch thời gian → không
  thưởng tốc độ; streak lớn bị chặn ở `maxStreakBonus`.
- `ScoreBoard`: cộng dồn; `Changed` có đúng `Gained`, `Total`, `Source`; cộng 0 không bắn; số âm ném lỗi; `Reset`.
- `StreakTracker`: đúng liên tiếp tăng; sai về 0; `Best` giữ giá trị lớn nhất.
- `QuizScoring`: ba câu đúng liên tiếp → câu thứ ba có thưởng streak 3; `QuizScoredEvent` có streak **sau** khi cập
  nhật; câu sai → streak 0, điểm 0.
- `CoinScoring`: một `CoinCollectedEvent` cộng đúng điểm, nguồn `Coin`.
- `QuizFeedback` với `RecordingAudioService`: streak 1 → `AnswerCorrect`; streak 2 → `Streak2` + `VoiceGood`, **không**
  có `AnswerCorrect`; sai → `AnswerWrong`; streak vượt danh sách → mức cuối.

## Kiểm tra trong Unity

Play: trả lời đúng liên tiếp nghe tiếng streak tăng dần; Console in điểm cộng đúng với luật; nhặt coin cộng điểm.

## Câu hỏi suy ngẫm

1. Thêm nguồn điểm "né vật cản sát nút" cần những file nào? `ScoreBoard` có phải sửa không?
2. Vì sao `QuizScoredEvent` tốt hơn việc cho `QuizFeedback` đọc `StreakTracker.Current` trong lúc nghe
   `QuestionAnsweredEvent`?
3. Bài này sửa `QuizFeedback`. Đó có phải vi phạm OCP không? Khi nào sửa class cũ là đúng?

## Nộp bài

`Nộp bài 19`.
