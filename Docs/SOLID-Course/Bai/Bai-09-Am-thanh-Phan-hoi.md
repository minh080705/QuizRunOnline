# Bài 09: Âm thanh và phản hồi

**Nguyên tắc:** D, O, Null Object · **Thời lượng:** 2 buổi · **Cần xong:** Bài 08

## Vì sao

- `AudioManager` cũ là singleton tự tạo. Thêm một âm thanh phải sửa enum `Sfx` **và** hai mảng `ClipNames`,
  `ClipVolumes` đúng thứ tự.
- Âm thanh, rung camera, hiệu ứng hạt được gọi thẳng từ logic (`PlayerJump.StartJump` phát tiếng nhảy,
  `PlayerCollisionHandler` phát tiếng va chạm).

Bài này đưa âm thanh về sau một **port** của Core, và cho các "người phản hồi" nghe sự kiện để phát âm thanh/rung/hiệu
ứng. Logic không biết gì về chúng.

## Kiến thức cần nắm

- **DIP:** Core định nghĩa `IAudioService`; Infrastructure implement bằng `AudioSource`.
- **Null Object:** `NullAudioService` không làm gì. Dùng trong test và khi chưa có âm thanh, thay cho
  `if (audio != null)` khắp nơi. Đây cũng là một bài kiểm tra LSP: mọi chỗ dùng `IAudioService` phải chạy đúng với bản
  "không làm gì".
- **OCP:** thêm phản hồi mới (ví dụ rung điện thoại) bằng một listener mới, không sửa logic.
- Bảng tra cứu có khóa (`SfxId` → clip) thay cho mảng song song.

## Thiết kế

```csharp
// Core/Audio
namespace QuizRun.Core.Audio
{
    public enum SfxId
    {
        UiClick, CountdownTick, CountdownGo, Jump, Slide, ObstacleHit, CrowdDisappointed, CoinPickup, ItemPickup,
        BuffActivate, AnswerCorrect, AnswerWrong, TimerTick, Eliminated, RaceFinish, RaceStartCheer, ResultsApplause,
        Streak2, Streak3, Streak4, Streak5, VoiceGood, VoiceGreat, VoiceExcellent, VoiceAmazing
    }
    public interface IAudioService
    {
        void Play(SfxId id);
        void PlayDelayed(SfxId id, float delaySeconds);
    }
    public enum MusicTrack { Menu, Race }
    public interface IMusicService { void Play(MusicTrack track); }
    public interface IVolumeChannel { float Volume { get; set; } }      // 0..1, dùng ở bài 25
    public sealed class NullAudioService : IAudioService, IMusicService { }
}

// Infrastructure/Audio
namespace QuizRun.Infrastructure.Audio
{
    [CreateAssetMenu(menuName = "QuizRun/Sfx Library", fileName = "SfxLibrary")]
    public sealed class SfxLibrary : ScriptableObject
    {
        // mảng các mục [SerializeField] private: SfxId id, AudioClip clip, float volume (0..1)
        public bool TryGet(SfxId id, out AudioClip clip, out float volume);
        public IReadOnlyList<SfxId> FindMissingIds();       // SfxId chưa có clip, để test dữ liệu
        private void OnValidate();                          // cảnh báo id trùng
    }

    public sealed class UnityAudioService : IAudioService, IVolumeChannel, ITickable
    {
        public UnityAudioService(AudioSource source, SfxLibrary library, float minRepeatInterval = 0.05f);
        // PlayOneShot(clip, volume × Volume); bỏ qua nếu cùng id vừa phát trong minRepeatInterval.
        // PlayDelayed: lưu vào List<struct> có sẵn sức chứa, Tick đếm giờ (không coroutine).
    }

    [CreateAssetMenu(menuName = "QuizRun/Music Library", fileName = "MusicLibrary")]
    public sealed class MusicLibrary : ScriptableObject { /* menu clip, mảng race clips */ }

    public sealed class UnityMusicService : IMusicService, IVolumeChannel, ITickable
    {
        public UnityMusicService(AudioSource source, MusicLibrary library, IRandom random);
        // Menu: lặp. Race: chọn ngẫu nhiên, hết bài thì sang bài khác (không lặp liền bài vừa nghe).
    }
}

// Gameplay/Feedback
namespace QuizRun.Gameplay.Feedback
{
    public interface ICameraShaker { void Shake(float duration, float magnitude); }

    public interface IVfxPlayer
    {
        void PlayAt(ParticleSystem prefab, Vector3 position);
        void PlayFollowing(ParticleSystem prefab, Transform target, Vector3 offset);
    }

    // pool theo prefab, giống SpawnEffect cũ nhưng không static
    public sealed class VfxPlayer : MonoBehaviour, IVfxPlayer { }

    [Serializable]
    public sealed class HitFeedbackSettings
    {
        // [SerializeField] private: ParticleSystem hitVfx; float shakeDuration = 0.3f; float shakeMagnitude = 0.2f;
    }

    public sealed class HitFeedback : IDisposable
    {
        public HitFeedback(RunnerId listenFor, IEventBus bus, IAudioService audio, ICameraShaker shaker,
                           IVfxPlayer vfx, HitFeedbackSettings settings);
        // RunnerHitEvent của listenFor → Play(ObstacleHit), Play(CrowdDisappointed), Shake, vfx tại điểm va chạm
        // RunnerEliminatedEvent của listenFor → Play(Eliminated)
    }

    public sealed class RunnerActionFeedback : IDisposable
    {
        public RunnerActionFeedback(RunnerStateMachine machine, IAudioService audio);
        // vào Jumping → Play(Jump); vào Sliding → Play(Slide)
    }
}

// Gameplay/CameraRig/CameraShaker.cs: đặt trên object Camera (con của rig), chỉ dịch localPosition của chính nó
namespace QuizRun.Gameplay.CameraRig { public sealed class CameraShaker : MonoBehaviour, ICameraShaker { } }

// Bootstrap/LegacyServicesSilencer.cs
namespace QuizRun.Bootstrap
{
    /// Tắt AudioManager và MusicManager của Scripts cũ (chúng tự tạo trong mọi scene).
    /// Ngoại lệ có chủ đích: chỉ chỗ này được dùng GameObject.Find. Xóa khi bỏ Scripts cũ.
    public static class LegacyServicesSilencer { public static void Silence(); }
}
```

Trong `SandboxInstaller.Awake`: gọi `LegacyServicesSilencer.Silence()` **đầu tiên**. Tạo một GameObject con có
`AudioSource` cho SFX và một cho nhạc, tạo `UnityAudioService`, `UnityMusicService`, gọi `Play(MusicTrack.Race)`, tạo
`HitFeedback`, `RunnerActionFeedback`.

## Ràng buộc

- Logic Core (state, damage handler) không gọi `IAudioService`. Chỉ các class Feedback gọi.
- Gameplay không tham chiếu Infrastructure: `HitFeedback` chỉ thấy `IAudioService`.
- Dùng lại file âm thanh trong `Assets/Resources/Audio` bằng cách kéo vào `SfxLibrary`. Không cần `Resources.Load`.

## Test bắt buộc

Viết `RecordingAudioService : IAudioService` trong thư mục test (lưu danh sách id đã phát) và `FakeCameraShaker`,
`FakeVfxPlayer`.

- `NullAudioService`: gọi mọi method không lỗi.
- `HitFeedback`: một `RunnerHitEvent` → đúng `ObstacleHit` và `CrowdDisappointed`, rung đúng một lần, vfx đúng một lần;
  event của runner khác không phát gì; sau `Dispose` không phát nữa.
- `RunnerActionFeedback`: Running → Jumping phát `Jump`; Jumping → Running không phát gì.
- **Test dữ liệu** (Tests được dùng `UnityEditor`): tìm asset `SfxLibrary` bằng
  `AssetDatabase.FindAssets("t:SfxLibrary")`, kiểm tra `FindMissingIds()` rỗng. Thêm một giá trị vào `SfxId` mà quên kéo
  clip thì test này đỏ.

## Kiểm tra trong Unity

Play: nhạc đua phát (không có nhạc menu cũ chồng lên), nhảy/trượt có tiếng, va chạm có tiếng + rung + hiệu ứng hạt.

## Câu hỏi suy ngẫm

1. Thêm một âm thanh mới cần sửa những gì? So với `AudioManager` cũ thì sao?
2. Vì sao `HitFeedback` nằm ở Gameplay mà không nằm ở Core?
3. `LegacyServicesSilencer` phá luật "không dùng Find". Vì sao chấp nhận được, và điều gì giữ cho ngoại lệ này không lan
   ra?

## Nộp bài

`Nộp bài 09`.
