# Bài 23: Màn kết quả và phần thưởng

**Nguyên tắc:** S, O · **Thời lượng:** 2 buổi · **Cần xong:** Bài 22

## Vì sao

Code cũ cộng xu vào hồ sơ ở `CoinCalculator.OnRaceFinished` (nghe `RaceResultManager.OnRaceFinish`), cộng điểm thưởng
hạng ở RPC của `RaceResultManager`, xếp bục ở `HandlePodiumPosArrange` (chờ cứng 1,5 giây "để điểm kịp đồng bộ"), rồi
`RaceSummaryUI` đọc bảng điểm. Thứ tự giữa các bước dựa vào thời gian chờ và thứ tự đăng ký.

Ở Scripts2, mọi việc cuối trận đã có chỗ: **pipeline** của bài 20. Bài này thêm các bước còn thiếu và một màn kết quả
theo MVP.

## Kiến thức cần nắm

- **OCP:** mỗi việc cuối trận là một `IRaceEndStep`. Pipeline không đổi.
- **SRP:** `RaceResultBuilder` chỉ gom số liệu thành một `RaceResult`; presenter chỉ hiển thị; việc chuyển scene đi qua
  `ISceneLoader`.

## Thiết kế

```csharp
// Core/Race
namespace QuizRun.Core.Race
{
    public readonly struct RaceResult
    {
        // Rank, ParticipantCount, Finished, Time, Score, Coins, Deaths, BestScore, IsNewBest
    }

    public sealed class RaceResultBuilder
    {
        public RaceResultBuilder(ScoreBoard score, CoinWallet wallet, RunnerLives lives, PlayerProfile profile);
        public RaceResult Build(RaceEndContext context);
    }
}

// Core/Profile
namespace QuizRun.Core.Profile
{
    public sealed class CoinDepositStep : IRaceEndStep
    {
        public CoinDepositStep(CoinWallet wallet, PlayerProfile profile);
    }
    // đặt context.IsNewBest
    public sealed class BestScoreStep : IRaceEndStep { public BestScoreStep(ScoreBoard score, PlayerProfile profile); }
    public sealed class SaveProfileStep : IRaceEndStep
    {
        public SaveProfileStep(PlayerProfile profile, IProfileRepository repository);
    }
}

// UI/Results
namespace QuizRun.UI.Results
{
    public interface IResultsView
    {
        void Show(int rank, int participants, bool finished, string time, int score, int coins, int deaths,
            bool isNewBest);
        event Action RetryClicked;
        event Action MenuClicked;
    }
    public sealed class ResultsView : MonoBehaviour, IResultsView { }   // panel ẩn sẵn; hiện dần bằng CanvasGroup

    public sealed class ResultsPresenter : IDisposable
    {
        public ResultsPresenter(RaceEndPipeline pipeline, RaceResultBuilder builder, IResultsView view,
            ISceneLoader scenes);
        // Completed → Build → view.Show (thời gian định dạng mm:ss). Retry → Load(Race). Menu → Load(Menu). Chặn bấm
        // hai lần.
    }
}

// Gameplay
namespace QuizRun.Gameplay.CameraRig
{
    public sealed class ResultsOrbitCameraMode : ICameraMode { }   // quay chậm quanh nhân vật sau khi trận kết thúc
}
namespace QuizRun.Gameplay.Feedback
{
    // Completed → ResultsApplause (về đích) hoặc CrowdDisappointed (bị loại)
    public sealed class ResultsFeedback : IDisposable { }
}
```

**Thứ tự pipeline trong `RaceInstaller`:** `FinishBonusStep` → `CoinDepositStep` → `BestScoreStep` → `SaveProfileStep`.
Viết thứ tự này thành **một** danh sách, có comment lý do (thưởng hạng phải cộng trước khi so kỷ lục; lưu sau cùng).

`CameraDirector` thêm chế độ kết quả: khi pipeline `Completed` thì chuyển sang `ResultsOrbitCameraMode`. Ghi lại khi
nộp: bạn đã sửa `CameraDirector` thế nào, và có cách nào để không phải sửa không.

## Ràng buộc

- Không bước nào tự gọi bước khác. Không có `WaitForSeconds` để "đợi số liệu".
- Hồ sơ được lưu đúng **một** lần mỗi trận.
- `ResultsView` không biết `RaceResult`; nhận kiểu đơn giản.

## Test bắt buộc

- `CoinDepositStep`: xu trong ví được cộng vào hồ sơ.
- `BestScoreStep`: điểm cao hơn kỷ lục → `IsNewBest = true` và kỷ lục mới; thấp hơn → giữ nguyên.
- `SaveProfileStep` với `CountingProfileRepository` (đếm số lần `Save`): đúng một lần.
- Toàn bộ pipeline với các bước thật: thứ tự trên cho đúng `IsNewBest` khi điểm thưởng hạng là thứ đẩy điểm vượt kỷ lục.
- `RaceResultBuilder`: số liệu đúng cho trường hợp về đích và bị loại.
- `ResultsPresenter` với view và scene loader giả: hiện đúng số liệu; Retry gọi `Load(Race)` một lần dù bấm hai lần.

## Kiểm tra trong Unity

Play `Race2` đến hết: màn kết quả hiện hạng, thời gian, điểm, xu, số lần chết, dòng "Kỷ lục mới!" nếu có; camera quay
quanh nhân vật; Retry chơi lại, xu đã cộng vào hồ sơ (xem `profile.json`).

## Câu hỏi suy ngẫm

1. Thêm bước "tặng 50 xu nếu không chết lần nào" cần những file nào?
2. Nếu đổi chỗ `BestScoreStep` lên trước `FinishBonusStep` thì lỗi gì xảy ra? Test nào bắt được?
3. Bạn đã sửa `CameraDirector` để thêm chế độ kết quả. Có vi phạm OCP không? Có cách thiết kế director nào để thêm chế
   độ mà không sửa nó?

## Nộp bài

`Nộp bài 23`.
