# Bài 10: Camera theo chế độ

**Nguyên tắc:** S, O, D · **Thời lượng:** 1–2 buổi · **Cần xong:** Bài 09

## Vì sao

`CameraFollow` cũ (238 dòng) chứa 4 chế độ trong một class: theo nhân vật, bay vòng lúc đếm ngược, nhảy khi đổi người
xem, lia cảnh bục. Mỗi chế độ là một nhánh `if` trong `LateUpdate`, và class tự đăng ký lười vào
`RaceSpectatorManager.Instance` lẫn bục trao giải.

Bài này dùng **Strategy**: mỗi chế độ là một class. `CameraRig` chỉ áp tư thế; `CameraDirector` quyết định dùng chế độ
nào.

## Kiến thức cần nắm

- **SRP:** tính tư thế (mode), áp tư thế (rig), chọn chế độ (director), rung (shaker từ bài 09) là bốn việc khác nhau.
- **OCP:** thêm chế độ "quay màn kết quả" ở bài 23 bằng một class mới.
- **DIP:** director phụ thuộc `ICameraModeSwitcher`, không phụ thuộc `CameraRig` cụ thể, nên test được.

## Thiết kế

```csharp
// Gameplay/CameraRig (dùng Vector3/Quaternion nên ở Gameplay; các mode là class C# thường, không phải MonoBehaviour)
namespace QuizRun.Gameplay.CameraRig
{
    public readonly struct CameraPose
    {
        public CameraPose(Vector3 position, Quaternion rotation);
        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
    }

    public interface ICameraMode
    {
        void Enter(in CameraPose current);      // nhận tư thế hiện tại để chuyển mượt
        CameraPose Evaluate(float deltaTime);
    }

    public interface ICameraModeSwitcher { void SetMode(ICameraMode mode); }

    [Serializable]
    public sealed class FollowCameraSettings
    {
        // [SerializeField] private: Vector3 offset = (0, 6, -10); float pitch = 8; float smoothSpeed = 5; float
        // snapDistance = 40;
    }

    public sealed class FollowCameraMode : ICameraMode
    {
        public FollowCameraMode(Transform target, FollowCameraSettings settings);
        // vị trí = Lerp theo 1 − exp(−smoothSpeed·dt); xa hơn snapDistance thì nhảy thẳng; góc cố định pitch
    }

    [Serializable]
    public sealed class IntroOrbitSettings
    {
        // startAzimuth = 150, startRadius = 7, startHeight = 2, lookHeight = 1.2
    }

    public sealed class IntroOrbitCameraMode : ICameraMode
    {
        public IntroOrbitCameraMode(Transform target, IntroOrbitSettings orbit, FollowCameraSettings follow,
            Func<float> progress01);
        // bay vòng quanh nhân vật; tại progress = 1 tư thế TRÙNG với tư thế đứng yên của FollowCameraMode
    }

    public sealed class CameraRig : MonoBehaviour, ICameraModeSwitcher
    {
        public void SetMode(ICameraMode mode);    // gọi mode.Enter(tư thế hiện tại)
        private void LateUpdate();                // transform.SetPositionAndRotation(mode.Evaluate(Time.deltaTime))
    }

    public sealed class CameraDirector : IDisposable
    {
        public CameraDirector(ICameraModeSwitcher switcher, ICameraMode intro, ICameraMode follow,
            RunnerStateMachine machine);
        // ban đầu: state là WaitingStart → intro, ngược lại → follow; rời WaitingStart → follow
    }
}
```

Cấu trúc object: `CameraRig` (gốc, có `CameraRig`) → con `Camera` (có `Camera` và `CameraShaker`). Rig di chuyển gốc,
shaker chỉ lệch localPosition của con, nên hai việc không giẫm lên nhau.

**Trong `SandboxInstaller`:** nhân vật bắt đầu ở `WaitingStart`; một `Timer` 5 giây làm đồng hồ intro tạm, hết giờ thì
chuyển nhân vật sang `Running`. `progress01` của intro lấy từ timer đó. Bài 20 sẽ thay timer này bằng đếm ngược thật của
trận, chỉ đổi đúng một dòng trong installer.

## Ràng buộc

- Không mode nào tìm camera, tìm nhân vật hay đọc singleton. Mọi thứ vào qua constructor.
- `CameraRig.LateUpdate` không cấp phát.

## Test bắt buộc

EditMode, test tham chiếu Gameplay. Tạo `new GameObject()` làm target, rồi `Object.DestroyImmediate` ở TearDown.

- `FollowCameraMode`: gọi `Evaluate` nhiều lần thì tiến về `target + offset`; target đứng xa hơn `snapDistance` thì một
  lần `Evaluate` đã tới nơi; góc xoay luôn bằng `pitch`.
- `IntroOrbitCameraMode`: tại `progress01 = 1`, tư thế trùng (sai số nhỏ) với tư thế đứng yên của `FollowCameraMode`
  cùng target, cùng settings. Đây là test bảo đảm "chuyển chế độ không giật".
- `CameraDirector` với `FakeCameraModeSwitcher`: WaitingStart → intro; chuyển sang Running → follow; chuyển Running →
  Jumping không đổi mode lần nữa; sau `Dispose` không đổi nữa.

## Kiểm tra trong Unity

Play: 5 giây đầu camera bay vòng quanh nhân vật đứng yên rồi hạ về sau lưng, nhân vật bắt đầu chạy, camera theo mượt; va
chạm vẫn rung.

## Câu hỏi suy ngẫm

1. Bài 23 cần thêm chế độ quay quanh nhân vật ở màn kết quả. Liệt kê file sẽ thêm và file sẽ sửa.
2. Vì sao `CameraShaker` không phải là một `ICameraMode`?
3. Test "tư thế cuối của intro trùng tư thế follow" bảo vệ bạn khỏi lỗi gì khi ai đó chỉnh offset?

## Nộp bài

`Nộp bài 10`.
