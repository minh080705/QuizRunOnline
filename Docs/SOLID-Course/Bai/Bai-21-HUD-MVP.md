# Bài 21: HUD theo MVP

**Nguyên tắc:** S, I, D · **Thời lượng:** 2–3 buổi · **Cần xong:** Bài 20

## Vì sao

HUD cũ mỗi thành phần một kiểu: `LivesUI` đọc `PlayerLives.Local` (static) và gọi `string.Format` mỗi frame;
`Speedometer` nghe `PlayerContext.OnLocalPlayerReady`; `StreakPopupUI` dò `PlayerScoreManager.Instance` trong `Update`;
`UI_CountdownText` là singleton bị code mạng gọi vào; `InventoryUI` tự áp buff.

Bài này làm **toàn bộ HUD** theo một khuôn duy nhất: **View** (MonoBehaviour, chỉ hiển thị) + **Presenter** (C# thuần,
nghe model và gọi view). Presenter test được bằng View giả.

## Kiến thức cần nắm

- **SRP:** View không biết model, presenter không biết `TMP_Text`.
- **ISP:** mỗi View có interface nhỏ đúng nhu cầu hiển thị của nó.
- **DIP:** presenter phụ thuộc interface của view. Đổi giao diện (đổi bố cục, đổi font, đổi từ chữ sang icon) không đụng
  presenter.
- **Không cấp phát:** view dùng `TMP_Text.SetText("{0}", value)`; presenter chỉ gọi view khi giá trị **hiển thị** đổi
  (ví dụ số giây làm tròn).

## Thiết kế

Mỗi cặp một file interface view, một file view, một file presenter trong `UI/Hud`.

Mỗi presenter (C# thuần): constructor, những gì nó nghe, và các method của view interface tương ứng.

- `LivesPresenter(RunnerLives lives, ILivesView view)`, có thêm `ITickable`
  - Nghe: `LifeLost`, `Respawned`, `Eliminated`; Tick đọc `RespawnRemaining`.
  - View: `SetHearts(int current, int max)`, `ShowRespawn(int seconds)`, `ShowEliminated()`, `ClearStatus()`.
- `ScorePresenter(ScoreBoard board, IScoreView view)`
  - Nghe: `Changed`.
  - View: `SetTotal(int)`, `ShowGain(int)`.
- `CoinsPresenter(CoinWallet wallet, ICounterView view)`
  - Nghe: `Changed`.
  - View: `SetValue(int)`.
- `SpeedPresenter(IReadOnlyStat forwardSpeed, ISpeedView view, float kmhPerUnit)`
  - Nghe: `ValueChanged`.
  - View: `SetSpeed(int kmh)`, chỉ gọi khi số nguyên đổi.
- `CountdownPresenter(RaceSession session, ICountdownView view)`
  - Nghe: `CountdownSecond`, `Started`.
  - View: `ShowNumber(int)`, `ShowGo()`, `Hide()`.
- `ProgressPresenter(TrackConfig track, IProgressView view)`, có thêm `ITickable`
  - Nghe: Tick đọc vị trí.
  - View: `int AddMarker(bool isLocal)`, `SetMarker(int index, float progress01, bool down)`.
- `StreakPresenter(RunnerId runner, IEventBus bus, StreakTiersAsset tiers, IStreakView view)`
  - Nghe: `QuizScoredEvent`.
  - View: `Show(string count, string label, Color color)`.
- `InventoryPresenter(Inventory<IBuffBlueprint> inventory, IItemUser user, IBuffVisuals visuals, IInventoryView view)`
  - Nghe: `Changed` của túi đồ; `SlotClicked` của view.
  - View: `SetSlot(int index, Sprite icon)`, `event Action<int> SlotClicked`.
- `NotificationPresenter(RunnerLives lives, INotificationView view)`
  - Nghe: `LifeLost`, `Eliminated`.
  - View: `Enqueue(string message)` (view tự xếp hàng và mờ dần).

```csharp
// ví dụ một cặp đầy đủ
namespace QuizRun.UI.Hud
{
    public interface ILivesView
    {
        void SetHearts(int current, int max);
        void ShowRespawn(int seconds);
        void ShowEliminated();
        void ClearStatus();
    }

    public sealed class LivesView : MonoBehaviour, ILivesView
    {
        // [SerializeField] private GameObject[] hearts; TMP_Text statusText; string respawnFormat = "Hồi sinh sau
        // {0}s";
    }

    public sealed class LivesPresenter : ITickable, IDisposable
    {
        public LivesPresenter(RunnerLives lives, ILivesView view);
    }

    /// Cho progress bar biết vị trí của từng người chơi.
    public interface IProgressTracked { float Z { get; } bool IsDown { get; } }
    // ProgressPresenter.Track(IProgressTracked runner, bool isLocal) — Bootstrap viết adapter từ RunnerRig
}
```

**Trong `RaceInstaller`:** dựng Canvas HUD trong `Race2`, kéo các view vào, tạo presenter, đăng ký presenter có Tick,
thêm vào `DisposableBag`. Xóa `DebugItemKeys` của bài 16 (thay bằng `InventoryPresenter`) và các `Debug.Log` tạm.

## Ràng buộc

- View không tham chiếu kiểu nào của Core ngoài kiểu đơn giản. Không có `RunnerLives`, `ScoreBoard` trong file view.
- Presenter không `using UnityEngine.UI` hay `TMPro`.
- Không view nào chạy `Update` để dò model (trừ hiệu ứng tự chạy như mờ dần, bay chữ).
- Không cấp phát mỗi frame: chuỗi cố định tạo sẵn; số dùng `SetText`.

## Test bắt buộc (ít nhất 6 presenter)

Viết view giả ghi lại lần gọi cuối, ví dụ `FakeLivesView`.
- `LivesPresenter`: bắt đầu hiện đủ tim; mất mạng → `SetHearts(2, 3)`; khi chờ hồi sinh chỉ gọi `ShowRespawn` khi số
  giây đổi (Tick nhiều lần trong cùng giây không gọi thêm); hết mạng → `ShowEliminated`.
- `ScorePresenter`: `ShowGain` chỉ khi gained > 0.
- `SpeedPresenter`: không gọi view nếu km/h làm tròn không đổi.
- `CountdownPresenter`: dãy số rồi `ShowGo`.
- `InventoryPresenter`: túi đổi → `SetSlot` đúng icon; bấm ô → `IItemUser.UseSlot` đúng index (dùng `FakeItemUser`).
- `NotificationPresenter`: mất mạng → "Bạn còn 2 mạng!".
- Sau `Dispose`, presenter không gọi view nữa.

## Kiểm tra trong Unity

Play `Race2`: tim, điểm (có "+n" bay lên), xu, tốc độ, đếm ngược, thanh tiến trình, popup streak, túi đồ bấm được, thông
báo mất mạng. Profiler: không GC Alloc mỗi frame từ HUD trong lúc chạy bình thường.

## Câu hỏi suy ngẫm

1. Muốn hiển thị tốc độ bằng thanh đo thay cho chữ thì sửa những file nào?
2. Vì sao `InventoryView` chỉ phát `SlotClicked(int)` mà không tự gọi `IItemUser`?
3. So sánh số file HUD cũ phải mở ra khi đổi cách tính mạng sống, với Scripts2.

## Nộp bài

`Nộp bài 21`.
