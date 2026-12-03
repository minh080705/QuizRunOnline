# SOLID tóm tắt, giải thích bằng code cũ của bạn

Tài liệu này giải thích 5 nguyên tắc theo cách thực dụng cho Unity. Mỗi nguyên tắc có: hiểu đơn giản, dấu hiệu vi phạm,
ví dụ **xấu** và **tốt** lấy từ `Assets/Scripts` cũ, và bài thực hành tương ứng.

Đường dẫn file cũ tính từ gốc project, ví dụ `Assets/Scripts/Question/QuestionManager.cs`.

---

## S: Single Responsibility (Một lý do để thay đổi)

**Hiểu đơn giản:** mỗi class chỉ nên có **một lý do để phải sửa**. "Một lý do" nghĩa là một nhóm người hoặc một loại yêu
cầu. Ví dụ: nhà thiết kế đổi luật tính điểm, nghệ sĩ đổi hiệu ứng, lập trình viên đổi cách lưu file. Nếu cả ba người đều
phải mở cùng một file thì file đó ôm quá nhiều việc.

**Dấu hiệu vi phạm**
- Tên class chung chung: `Manager`, `Handler`, `Controller` mà làm đủ thứ.
- Một method gọi 5 hệ thống khác nhau liên tiếp.
- Class có hơn ~200 dòng, hoặc có nhiều nhóm field không liên quan nhau.
- Muốn test một luật nhỏ mà phải dựng cả scene.

**Ví dụ xấu:** `Assets/Scripts/Question/QuestionManager.cs`. Một class vừa đọc JSON, chọn câu, hiện UI, đếm giờ, chấm,
dừng nhân vật, áp buff, phát VFX, phát âm thanh, cộng điểm. Đổi giao diện câu hỏi (2 nút thành 4 nút) cũng phải sửa
class đang lo luật buff.

**Ví dụ tốt:** `Assets/Scripts/Spawning/CoinPatternBuilder.cs`. Chỉ biến một mẫu coin thành danh sách vị trí, không biết
gì về prefab, mạng hay UI.

**Cách sửa:** tách theo "lý do thay đổi": dữ liệu câu hỏi, chọn câu, phiên hỏi (giờ, chấm), giao diện, và các hệ quả
(điểm, buff). Thực hành ở bài 06, 08, 17, 18, 19.

---

## O: Open/Closed (Mở để mở rộng, đóng với sửa đổi)

**Hiểu đơn giản:** thêm tính năng mới bằng cách **thêm class mới**, không phải mở class cũ ra sửa. Code đã chạy đúng thì
ít đụng vào nhất có thể.

**Dấu hiệu vi phạm**
- `switch`/`if` theo loại (`switch (kind)`, `if (category == "math")`) lặp ở nhiều nơi. Thêm một loại là phải sửa tất
  cả.
- Mảng song song phải giữ đúng thứ tự với enum.
- Copy cả class rồi đổi vài dòng để có "loại mới".

**Ví dụ xấu**
- `Assets/Scripts/Core/AudioManager.cs`: thêm một âm thanh phải sửa enum `Sfx` **và** hai mảng `ClipNames`,
  `ClipVolumes` cho đúng thứ tự. Lệch một dòng là phát sai tiếng, không có lỗi nào báo.
- `SpeedBuffItem.cs`, `ShieldBuffItem.cs`, `CoinBuffItem.cs` trong `Assets/Scripts/Items/BuffItems/`: ba class gần như
  giống hệt nhau. Thêm buff thứ tư lại phải copy thêm class.

**Ví dụ tốt:** `Assets/Scripts/Buff/Buff.cs`. Thêm buff mới chỉ cần thêm một class con, `PlayerBuffManager` không phải
sửa.

**Cách sửa:** Strategy (mỗi biến thể là một class cùng interface), dữ liệu cấu hình bằng ScriptableObject, bảng tra cứu
thay cho mảng song song. Thực hành ở bài 03, 07, 12, 13, 14, 15.

---

## L: Liskov Substitution (Thay được mà không bất ngờ)

**Hiểu đơn giản:** ở bất cứ đâu code nhận một kiểu cha hoặc một interface, đưa vào **bất kỳ** class con hoặc
implementation nào cũng phải chạy đúng, không cần `if (x is LoaiCuThe)`, và không làm hỏng giả định của người gọi.

**Dấu hiệu vi phạm**
- Class con ném `NotImplementedException` hoặc lặng lẽ bỏ qua một method của cha.
- Class con phải "vô hiệu hóa" một field của cha.
- Người gọi phải kiểm tra kiểu cụ thể trước khi dùng.
- Hai implementation của cùng interface cho kết quả khác hẳn nhau với cùng input.

**Ví dụ xấu**
- `Assets/Scripts/Buff/Types of Buffs/CoinBuff.cs`: không dùng `buffEffectPrefab` của lớp cha `Buff`, nên phải tự xóa nó
  trong `OnValidate` và ẩn bằng custom editor. Lớp con đang từ chối một phần lời hứa của lớp cha.
- `Assets/Scripts/Items/BuffItems/BuffItemBase.cs`: dùng `OnTriggerEnter2D` trong game 3D. Bất kỳ lớp con nào kế thừa
  đều không bao giờ chạy.

**Cách sửa:** thiết kế interface nhỏ để lời hứa nhỏ (ai cũng giữ được). Viết **contract test**: cùng một bộ test chạy
cho mọi implementation. Dùng Null Object thay cho `null`. Thực hành ở bài 05, 07, 09, 15, 22, 26.

---

## I: Interface Segregation (Interface nhỏ, đúng nhu cầu)

**Hiểu đơn giản:** đừng bắt một class phụ thuộc vào những thứ nó không dùng. Người cần **đọc** tốc độ không nên được
phép **ghi** tốc độ.

**Dấu hiệu vi phạm**
- Implement một interface lớn mà phần lớn method để trống.
- Một class có rất nhiều field public, và mỗi nơi dùng chỉ một hai field.
- Truyền cả object to vào chỉ để đọc một giá trị.

**Ví dụ xấu**
- `Assets/Scripts/Lobby/LobbyManager.cs`: implement `INetworkRunnerCallbacks` với 16 method rỗng.
- `Assets/Scripts/Player/PlayerStats.cs`: bị 30 file dùng. Speedometer chỉ cần đọc `moveSpeed`, nhưng vì đó là field
  public nên bất kỳ ai cũng ghi được. Buff ghi trực tiếp `sideSpeed`, `ShieldBuff` ghi trực tiếp `isShieldOn` của
  `PlayerCollisionHandler`.

**Ví dụ tốt:** `LeaderboardManager` chỉ implement đúng `IPlayerLeft` và `IStateAuthorityChanged` mà nó cần.

**Cách sửa:** tách interface theo vai trò người dùng: `IReadOnlyStat` (chỉ đọc) và `IModifiableStat` (thêm/bớt
modifier); `IShieldState` (hỏi có khiên không) và `IShield` (bật/tắt). Thực hành ở bài 03, 05, 08, 13, 15, 16, 21.

---

## D: Dependency Inversion (Phụ thuộc vào trừu tượng)

**Hiểu đơn giản:** logic quan trọng (luật game) không nên phụ thuộc vào chi tiết (UI, âm thanh, file, Unity). Cả hai
cùng phụ thuộc vào một **interface** do phía logic định nghĩa. Ai tạo object nào, nối với ai, là việc của một chỗ riêng
gọi là **Composition Root** (installer).

**Dấu hiệu vi phạm**
- `XxxManager.Instance.DoSomething()` rải khắp nơi (singleton).
- `FindObjectOfType<T>()` để tìm thứ mình cần.
- Logic game gọi thẳng UI hoặc âm thanh.
- Không viết được unit test vì class tự tạo hoặc tự tìm mọi phụ thuộc.

**Ví dụ xấu**
- `Assets/Scripts/Network/RaceStartController.cs` (logic mạng) gọi thẳng `UI_CountdownText.Instance`.
- `Assets/Scripts/Player/PlayerCollisionHandler.cs` khi va chạm gọi 7 hệ thống, trong đó có
  `FindObjectOfType<CameraShake>()`.
- `Assets/Scripts/Backend/Account/UserProfileService.cs`: mọi method có nhánh `if (!BackendMode.UseFirebase)` thay vì
  hai implementation của một interface.
- Cả project cũ chỉ có 1 interface tự viết (`IScoreRule`) và 27 singleton.

**Ví dụ tốt:** `Assets/Scripts/PlayerScore/PlayerScoreNetworkReporter.cs`. Giữ `PlayerScoreManager` không biết gì về
mạng, có một lớp cầu nối riêng.

**Cách sửa:** Core định nghĩa interface (`IAudioService`, `IProfileRepository`...), Infrastructure implement, installer
nối lại. Logic phát **event**, các hệ thống khác tự nghe. Thực hành ở bài 01, 04, 05, 08, 09, 22, 25.

---

## Các pattern hay dùng để đạt SOLID trong Unity

| Pattern | Dùng để | Gặp ở bài |
|---|---|---|
| Humble Object | MonoBehaviour chỉ chuyển callback của Unity sang class C# thuần chứa logic | 02, 06 |
| Composition Root / Pure DI | Một installer tạo mọi object và truyền phụ thuộc vào, không dùng singleton | 04, 22 |
| Observer (C# event, EventBus) | Phía phát không cần biết ai nghe | 04, 08, 19 |
| Strategy | Mỗi biến thể là một class cùng interface (mẫu hàng vật cản, chế độ camera, hiệu ứng buff) | 10, 12, 15 |
| State | Mỗi trạng thái nhân vật là một class | 07 |
| Null Object | Implementation "không làm gì" thay cho `null` | 09 |
| Composite | Gộp nhiều implementation thành một (nhiều nguồn input, nhiều hiệu ứng) | 05, 15 |
| Factory | Tạo prefab lúc chạy và truyền phụ thuộc vào nó | 14, 16 |
| Object Pool | Tái sử dụng object thay vì Instantiate/Destroy | 11, 14 |
| Adapter | Bọc API của Unity sau interface của Core (AnimationCurve, PlayerPrefs, JsonUtility) | 12, 17, 22 |
| MVP (Model-View-Presenter) | View chỉ hiển thị, Presenter nối model với view | 18, 21 |

---

## Hiểu lầm thường gặp

- **"Càng nhiều interface càng SOLID."** Sai. Tạo interface khi có ít nhất một lý do thật: có từ hai implementation, cần
  thay bằng bản giả khi test, hoặc là ranh giới giữa Core và Unity/hệ thống ngoài. Class dữ liệu đơn giản như
  `LaneLayout` không cần interface.
- **"SOLID nghĩa là class phải thật nhỏ."** Không hẳn. Một class 150 dòng chỉ lo một việc vẫn tốt; một class 40 dòng làm
  ba việc vẫn vi phạm S.
- **"Singleton là tiện, dùng một ít không sao."** Rủi ro không nằm ở chỗ có một static mà ở chỗ **ai cũng gọi được**.
  Trong kiến trúc mới, chỉ Composition Root được thấy object tạo một lần, còn Gameplay/UI không thể gọi tới vì assembly
  không tham chiếu.
- **"Event giải quyết mọi thứ."** Event làm luồng chạy khó đọc hơn. Chỉ dùng khi phía phát thật sự không nên biết ai
  nghe. Nếu A cần B trả lời ngay thì truyền B (qua interface) vào A.
- **YAGNI (You Aren't Gonna Need It).** Đừng thiết kế cho tính năng chưa có. Các bài đã chọn sẵn chỗ nào cần mở rộng (ví
  dụ thêm mẫu vật cản, thêm buff); chỗ khác cứ viết đơn giản.

---

## Bộ câu hỏi tự kiểm (dùng cho mọi bài)

1. **S:** Class này có mấy lý do để phải sửa? Liệt kê ra.
2. **O:** Thêm một biến thể mới (loại vật cản, loại buff...) thì phải sửa những file nào? Lý tưởng là chỉ thêm file mới
   và sửa installer.
3. **L:** Nếu thay implementation này bằng bản giả trong test, hoặc bằng bản khác, người gọi có cần đổi gì không?
4. **I:** Người dùng class này có thấy những method họ không được phép gọi không?
5. **D:** Class này có `new` một dịch vụ, tìm singleton, hoặc `FindObjectOfType` không? Phụ thuộc có đi vào trong (về
   Core) không?
