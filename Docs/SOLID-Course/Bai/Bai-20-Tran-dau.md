# Bài 20: Đếm ngược, trọng tài và vạch đích

**Nguyên tắc:** S, D, Pipeline · **Thời lượng:** 3 buổi · **Cần xong:** Bài 19

## Vì sao

- `RaceStartController` cũ vừa giữ đồng hồ đếm ngược vừa gọi thẳng `UI_CountdownText.Instance`. `UI_CountdownText` lại
  phát âm thanh và gọi `SpawnEffect` pháo hoa.
- `RaceResultManager.RPC_NotifyPlayerFinished` gọi thẳng `PlayerScoreManager`, `PlayerFinishHandler`,
  `RaceSpectatorManager`.
- Lúc kết thúc trận, ba hệ thống (thưởng hạng, lưu xu, hiện kết quả) cùng nghe `OnRaceFinish` và phụ thuộc ngầm vào việc
  ai chạy trước.

Bài này chuyển từ `Sandbox2` sang scene thật `Race2`, thêm **phiên trận** (đếm ngược → chạy → kết thúc), **trọng tài**
xếp hạng (C# thuần, làm việc với N người chơi ngay từ đầu), và một **pipeline** kết thúc trận chạy các bước theo thứ tự
khai báo.

## Kiến thức cần nắm

- **SRP:** `RaceSession` biết pha của trận. `RaceReferee` biết thứ hạng. Các "flow" nối sự kiện của hai thứ đó với nhân
  vật.
- **Pipeline:** danh sách `IRaceEndStep` chạy tuần tự. Thứ tự nằm ở **một chỗ** (installer), đọc là thấy. Thêm bước =
  thêm class (OCP).
- **Composition Root lớn dần:** installer bắt đầu dài. Tách việc tạo một nhân vật thành `RunnerFactory` (Bootstrap) trả
  về một `RunnerRig` gom các object của nhân vật đó. Bài 26 dùng lại để tạo bot.

## Thiết kế

```csharp
// Core/Race
namespace QuizRun.Core.Race
{
    public sealed class RaceSetup
    {
        // raceLength kẹp [800, 8000], bội số 100
        public RaceSetup(int raceLength, Difficulty trackDifficulty, Difficulty questionDifficulty);
        public int RaceLength { get; }
        public Difficulty TrackDifficulty { get; }
        public Difficulty QuestionDifficulty { get; }
        public static RaceSetup CreateDefault();   // 3000 m, Trung bình, Trung bình
    }

    public enum RacePhase { Countdown, Running, Ended }

    public readonly struct RunnerPlacement
    {
        public RunnerPlacement(RunnerId runner, int rank, bool finished, float finishTime, float eliminatedZ);
        // Runner, Rank (1 = nhất), Finished, FinishTime, EliminatedZ
    }

    public sealed class RaceReferee
    {
        public RaceReferee(IReadOnlyList<RunnerId> participants);   // ≥ 1, không trùng
        public bool IsResolved { get; }
        public IReadOnlyList<RunnerPlacement> Placements { get; }   // rỗng cho tới khi Resolved
        public void ReportFinished(RunnerId runner, float time);    // báo lần đầu mới tính; runner lạ → lỗi
        public void ReportEliminated(RunnerId runner, float z);
        public event Action<RunnerId, int> RunnerFinished;          // hạng về đích, bắn ngay khi chạm vạch
        public event Action<IReadOnlyList<RunnerPlacement>> Resolved;   // khi mọi người đã về đích hoặc bị loại
        // Xếp hạng: người về đích theo thứ tự chạm vạch; sau đó người bị loại, Z lớn hơn hạng cao hơn; bằng nhau xếp
        // theo RunnerId.
    }

    public sealed class RaceSession : ITickable
    {
        public RaceSession(float countdownSeconds, RaceReferee referee);
        public RacePhase Phase { get; }
        public float CountdownRemaining { get; }
        public float CountdownProgress01 { get; }    // 0 → 1 trong lúc đếm ngược (camera intro dùng)
        public float ElapsedRunning { get; }
        public event Action<int> CountdownSecond;    // mỗi khi số giây làm tròn lên đổi: 8, 7, … 1
        public event Action Started;
        public event Action<IReadOnlyList<RunnerPlacement>> Ended;   // khi referee Resolved, đúng một lần
        public void Tick(float deltaTime);
    }

    public sealed class RaceStartFlow : IDisposable
    {
        // Started → mọi runner WaitingStart → Running
        public RaceStartFlow(RaceSession session, IReadOnlyList<RunnerStateMachine> runners);
    }

    public interface IFinishReporter { void ReportFinish(RunnerId runner); }

    public sealed class SessionFinishReporter : IFinishReporter
    {
        public SessionFinishReporter(RaceSession session, RaceReferee referee);   // thời gian = session.ElapsedRunning
    }

    public sealed class RunnerFinishFlow : IDisposable
    {
        public RunnerFinishFlow(RunnerId runner, RaceReferee referee, RunnerStateMachine machine, RunnerLives lives,
                                BuffController buffs, IEventBus bus);
        // referee.RunnerFinished của runner → machine Finished; lives.CancelRespawn; buffs.ClearAll;
        // Publish(RunnerFinishedEvent)
    }

    public sealed class EliminationReporter : IDisposable
    {
        // RunnerEliminatedEvent → referee.ReportEliminated
        public EliminationReporter(IEventBus bus, RaceReferee referee);
    }

    public readonly struct RunnerFinishedEvent { /* RunnerId Runner; int Rank; float Time */ }

    // Pipeline kết thúc trận
    public sealed class RaceEndContext
    {
        public RaceEndContext(IReadOnlyList<RunnerPlacement> placements, RunnerId localRunner);
        public IReadOnlyList<RunnerPlacement> Placements { get; }
        public RunnerPlacement Local { get; }
        public bool IsNewBest { get; set; }          // bài 23 dùng
    }
    public interface IRaceEndStep { void Execute(RaceEndContext context); }
    public sealed class RaceEndPipeline : IDisposable
    {
        public RaceEndPipeline(RaceSession session, RunnerId localRunner, IReadOnlyList<IRaceEndStep> steps);
        public event Action<RaceEndContext> Completed;   // sau khi mọi bước đã chạy
    }
}

// Core/Scoring (Data: ScoreRulesAsset thêm CreateFinishRule(), mặc định 500, 300, 150, ngoài danh sách 0)
namespace QuizRun.Core.Scoring
{
    public sealed class FinishBonusRule : IScoreRule<int>
    {
        public FinishBonusRule(IReadOnlyList<int> bonusByRank, int defaultBonus);
    }
    // cộng theo Local.Rank
    public sealed class FinishBonusStep : IRaceEndStep
    {
        public FinishBonusStep(IScoreRule<int> rule, ScoreBoard board);
    }
}

// Gameplay
namespace QuizRun.Gameplay.Race
{
    public sealed class FinishLineView : MonoBehaviour
    {
        public void Construct(IFinishReporter reporter, float finishZ);   // tự đặt vị trí Z
        private void OnTriggerEnter(Collider other);                     // RunnerBody → reporter.ReportFinish(body.Id)
    }
}
namespace QuizRun.Gameplay.Feedback
{
    public sealed class RaceStartFeedback : IDisposable
    {
        public RaceStartFeedback(RaceSession session, IAudioService audio, IVfxPlayer vfx, LaneLayout lanes,
                                 Transform localRunner, RaceStartFeedbackSettings settings);
        // CountdownSecond ≤ 3 → CountdownTick; Started → CountdownGo, PlayDelayed(RaceStartCheer, 1 s), pháo hoa ở mọi
        // làn
    }
}

// Bootstrap
namespace QuizRun.Bootstrap
{
    /// Gom mọi object của một nhân vật (motion, máy trạng thái, mạng, khiên, buff, túi đồ, ví...) để installer gọn và
    /// bài 26 tạo được nhiều nhân vật.
    public sealed class RunnerRig { /* các property get */ }
    public sealed class RunnerFactory
    {
        public RunnerRig Create(RunnerId id, int startLane, GameObject prefab, /* cấu hình */ bool isLocalPlayer);
    }

    [DefaultExecutionOrder(-1000)]
    public sealed class RaceInstaller : MonoBehaviour { }   // thay SandboxInstaller cho scene Race2
}
```

**Thay thế ở bài này:**
- `CameraDirector` (bài 10) nhận `Func<float>` intro từ `session.CountdownProgress01` thay cho timer tạm, và đổi sang
  follow khi `Started`. Chỉ sửa installer và constructor của director.
- `TrackConfig` dùng `RaceSetup.RaceLength` (tạm thời `RaceSetup.CreateDefault()`; bài 25 lấy từ menu).
- Gia tốc dùng `RaceSetup.TrackDifficulty`; band câu hỏi dùng `RaceSetup.QuestionDifficulty`.

Tạo scene `Assets/Scenes2/Race2.unity`, chuyển các object từ `Sandbox2` sang. Giữ `Sandbox2` để thử nghiệm riêng.

## Ràng buộc

- `RaceReferee` không biết Unity, không biết có bao nhiêu người là "người thật".
- Không class nào ngoài pipeline nghe `RaceSession.Ended` để làm việc có thứ tự.
- `RaceInstaller.Awake` nên đọc được từ trên xuống như một danh sách: phần chung → nhân vật (qua `RunnerFactory`) → thế
  giới → spawn → quiz → điểm → trận → phản hồi.

## Test bắt buộc

- `RaceSetup`: kẹp và làm tròn độ dài.
- `RaceReferee`:
  - 1 người về đích → Resolved, hạng 1.
  - 3 người: thứ tự về đích A, C, B → hạng 1, 2, 3.
  - Người bị loại xếp sau mọi người về đích, theo Z giảm dần; Z bằng nhau theo RunnerId.
  - Báo trùng bị bỏ qua; người đã về đích báo bị loại cũng bị bỏ qua.
  - Chưa Resolved khi còn người chưa báo; `Resolved` bắn đúng một lần.
- `RaceSession`: `CountdownSecond` đúng dãy; `Started` một lần; `Phase` đổi đúng; `Ended` một lần sau khi referee
  Resolved; `CountdownProgress01` từ 0 tới 1.
- `RaceEndPipeline`: các bước chạy đúng thứ tự khai báo (bước giả ghi log), `Completed` sau bước cuối, chỉ chạy một lần.
- `FinishBonusRule` và `FinishBonusStep`.
- `RunnerFinishFlow`: hạng của đúng runner → Finished, buff bị xóa, có event.
- `RaceStartFlow`: mọi runner WaitingStart → Running khi Started.

## Kiểm tra trong Unity

Play `Race2`: đếm ngược 8 giây (camera bay vòng, tiếng tích 3 giây cuối), GO có tiếng reo và pháo hoa, chạy hết quãng
đường, vạch đích xuất hiện, chạm vạch thì nhân vật dừng. Console in hạng và điểm thưởng. Thử để hết mạng giữa đường:
trận vẫn kết thúc với hạng chốt.

## Câu hỏi suy ngẫm

1. Thêm bước "mở khóa thành tựu khi về nhất" vào cuối trận cần những file nào?
2. Vì sao `RaceReferee` được thiết kế cho N người dù game chỉ có một người chơi?
3. Đọc lại `RaceInstaller`. Có đoạn nào bạn thấy nên tách ra như `RunnerFactory` không? Vì sao composition root được
   phép biết nhiều thứ, còn các class khác thì không?

## Nộp bài

`Nộp bài 20`.
