# Bài 26 (bonus): Bot đối thủ

**Nguyên tắc:** L, O · **Thời lượng:** 2–3 buổi · **Cần xong:** Bài 25

## Vì sao

Đây là bài "thu hoạch". Nếu các bài trước đúng kiến trúc, thêm 2 bot chạy cùng người chơi sẽ **gần như chỉ là thêm class
mới và sửa installer**:
- Bot là một `IRunnerCommandSource` khác (LSP: thay bàn phím bằng bot, nhân vật không biết khác biệt).
- `RaceReferee` đã làm việc với N người từ bài 20.
- `RunnerFactory` đã tạo được một nhân vật hoàn chỉnh.

Đo kết quả bằng `git diff --stat` của commit bài này: liệt kê mọi file **cũ** bị sửa và giải thích từng cái.

## Kiến thức cần nắm

- **LSP:** `BotCommandSource` phải giữ đúng hợp đồng của `IRunnerCommandSource` (bài 05).
- **OCP:** thêm loại đối thủ không cần sửa `RunnerMotion`, các state, `RunnerDamageHandler`, `RaceReferee`, spawn.

## Thiết kế

```csharp
// Core/Bots
namespace QuizRun.Core.Bots
{
    public sealed class BotSettings
    {
        public BotSettings(float lookAheadSeconds, float mistakeChance, float decisionCooldown);
        // lookAheadSeconds × tốc độ hiện tại = khoảng nhìn trước (m); mistakeChance 0..1
    }

    public sealed class BotCommandSource : IRunnerCommandSource, ITickable
    {
        public BotCommandSource(RunnerMotion motion, RunnerStateMachine machine, SpawnTimeline timeline,
                                SpawnCatalog catalog, LaneLayout lanes, BotSettings settings, IRandom random);
        // Mỗi decisionCooldown: tìm vật cản gần nhất phía trước trên làn hiện tại trong khoảng nhìn trước (duyệt
        // timeline.Active theo chỉ số).
        //   BlockLane → đổi sang làn kề không bị chặn ở cùng Z (ưu tiên làn gần giữa)
        //   Low → Jump;  Overhead → Slide
        // Với xác suất mistakeChance thì bỏ qua lần quyết định đó (để bot thua được).
    }
}

// Gameplay: name tag nhỏ trên đầu bot (World Space hoặc Screen Space), không cần MVP phức tạp
namespace QuizRun.Gameplay.Runner
{
    public sealed class RunnerNameTag : MonoBehaviour { public void Construct(string displayName); }
}
```

**Trong `RaceInstaller`:**
- Tạo 2 bot bằng `RunnerFactory` với `RunnerId(1)`, `RunnerId(2)`, làn xuất phát trái/phải, `collectsPickups = false`,
  nguồn lệnh là `BotCommandSource`.
- Bot không có quiz, không có điểm, không có HUD. Bot vẫn có mạng sống, hồi sinh, bị loại, về đích.
- Đưa cả 3 `RunnerId` vào `RaceReferee`; `ProgressPresenter.Track` cả 3.
- `FinishBonusRule` giờ có ý nghĩa: hạng 1/2/3 nhận thưởng khác nhau.
- Phản hồi va chạm (`HitFeedback`) chỉ nghe `RunnerId` của người chơi, nên bot va chạm không làm rung camera của bạn.

## Ràng buộc

- Không sửa: `RunnerMotion`, các state, `RunnerController`, `RunnerDamageHandler`, `RunnerLives`, `RaceReferee`,
  `SpawnPlanner`, `SpawnTimeline`.
- `BotCommandSource.Tick` không cấp phát.
- Bot đi qua vật cản bằng đúng luật như người chơi (không xuyên vật cản, không đặc quyền).

## Test bắt buộc

Dựng `SpawnTimeline` giả hoặc planner với entry đặt tay.
- Vật cản BlockLane trên làn giữa phía trước, làn trái trống → `MoveLeft` hoặc `MoveRight` tới làn trống.
- Vật cản Low → `Jump`; Overhead → `Slide`.
- Không có gì phía trước → không phát lệnh.
- `mistakeChance = 1` → không bao giờ phát lệnh; `0` → luôn phản ứng.
- Cùng seed cho cùng chuỗi lệnh.
- Đang Dead → không phát lệnh.

## Kiểm tra trong Unity

Play `Race2`: hai bot chạy cùng, né được phần lớn vật cản, thỉnh thoảng đâm (do `mistakeChance`), có tên trên đầu; thanh
tiến trình có 3 chấm; màn kết quả hiện hạng trong 3 người.

## Câu hỏi suy ngẫm

1. Gửi `git diff --stat` của commit bài này. File cũ nào bị sửa, vì sao từng cái?
2. Nếu bot cần "giả vờ" trả lời câu hỏi, bạn sẽ thêm gì và ở đâu?
3. Nguyên tắc nào giúp bài này dễ nhất? Chỉ ra một chỗ trong các bài trước mà nếu làm sai thì bài này sẽ khó.

## Nộp bài

`Nộp bài 26`.
