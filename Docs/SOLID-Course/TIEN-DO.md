# Tiến độ

Trạng thái: Chưa làm · Đang làm · Tạm dừng · Đã nộp · Cần sửa · Đạt. Claude cập nhật các bảng này sau mỗi lần
review.

## OOP nền tảng

Xem [OOP/README.md](OOP/README.md). Review chỉ có hai mức Đạt / Cần sửa, không chấm điểm.

| Buổi | Tên | Trạng thái | Số lần nộp | Ngày đạt |
|---|---|---|---|---|
| 01 | Class, property, constructor | Đạt | 1 | 2026-11-19 |
| 02 | Object luôn hợp lệ | Đạt | 1 | 2026-11-19 |
| 03 | `static` và instance | Đạt | 1 | 2026-11-19 |
| 04 | Ghép object | Đạt | 2 | 2026-11-19 |
| 05 | Nối mọi thứ ở một chỗ | Đạt | 3 | 2026-11-19 |
| 06 | Kế thừa và abstract class | Đạt | 2 | 2026-11-20 |
| 07 | Đa hình thay cho `switch` | Đạt | 3 | 2026-11-21 |
| 08 | Khi kế thừa sai | Đạt | 2 | 2026-11-21 |
| 09 | Interface | Cần sửa (bài tập 1) | 1 | |
| 10 | Phụ thuộc vào interface | Chưa làm | | |
| 11 | Delegate, `Action`, `Func`, lambda | Chưa làm | | |
| 12 | Event và `IDisposable` | Chưa làm | | |
| 13 | Generic và collection | Chưa làm | | |
| 14 | Class giả để test | Chưa làm | | |
| 15 | Dự án: vòng lặp chính | Chưa làm | | |
| 16 | Dự án: ô câu hỏi | Chưa làm | | |
| 17 | Dự án: tổng kết và test | Chưa làm | | |
| 18 | Dự án: thử thay đổi yêu cầu | Chưa làm | | |

Kiểm tra tuần 1 (2026-11-19): trắc nghiệm 9/11. Chắc: đóng gói, `static`, Composition Root. Cần ôn: nhận object qua
constructor (`Runner` còn tự `new Wallet`/`new Lives`), và trạng thái suy ra (`IsAlive`, `IsOut` lưu riêng nên lệch).
Buổi 05 còn thiếu: `Turn` không tăng, `IsOver` trễ một lượt, `Main` chưa lặp và chưa in kết quả.

Nộp lần 2 (2026-11-19): `Runner` nhận `Wallet`/`Lives` qua constructor, `IsAlive`/`IsOut`/`IsOver` tính khi đọc,
`Turn` tăng đúng. Buổi 05 còn: `Main` gọi tay 5 lần thay vì lặp tới `IsOver`, chưa in số xu, chưa chạy với seed 42.

Nộp lần 3 (2026-11-19): `Main` lặp tới `IsOver`; seed 42 hai lần cùng ra 5 lượt, 12 xu (seed 41 ra 4 lượt). Tuần 1 xong.
Còn nhắc: `Main` đọc xu qua `race.Runner.Wallet` dù đã có `w1`, nên `Race.Runner` không cần `public`.

Nộp 06–07 lần 1 (2026-11-20): cây kế thừa và `Race` đa hình đúng. Cần sửa: `Describe` không dùng `Name`, chưa in gì ra
Console, bản `switch` chưa có `Hole`, chưa duyệt danh sách gọi `Hit`, `Race` chưa chặn danh sách rỗng.

Nộp lại 06–07 (2026-11-20): `Describe` dùng `Name`, `Main` duyệt danh sách và in ra, `switch` có `Hole`. 06 đạt. 07 còn:
`Race` chặn `null` nhưng chưa chặn danh sách rỗng, chưa ghi hai danh sách "thêm `Hole` phải sửa chỗ nào".

Nộp lại 07 lần 3 (2026-11-21): chặn danh sách rỗng, đã ghi hai danh sách. 07 đạt. Lỗi lặp lại lần 3:
`new ArgumentException(nameof(x))` đưa tên tham số vào chỗ thông báo. `Race.PlayTurn` đang `Console.WriteLine`.

Nộp 08 lần 1 (2026-11-21): không viết bản sai, thay bằng phân tích trong file bài (phải nới `Damage > 0`, in "mất 0
mạng"); chấp nhận cách này. Bản sửa đúng. Cần sửa: `Lives.LoseOne(int)` sai (3 mạng mất 2 còn 0; số âm vượt `Max`),
`Coin(0)` làm `Wallet.Add` ném lỗi, đảo thứ tự tham số `ArgumentOutOfRangeException`, thiếu ý `is Coin` và 2 câu tự hỏi.

Nộp lại 08 (2026-11-21): `Lives.Lose` chặn số âm và tính đúng, `Coin` chặn 0, thứ tự tham số đúng, trả lời đủ 3 câu
(đoán đúng hướng interface của buổi 09). 08 đạt.

Kiểm tra buổi 06–08 (2026-11-21): trắc nghiệm 13/13. Phân biệt đúng `abstract`/`virtual`, áp được phép thử "là một"
cho tình huống mới (Magnet). Còn thiếu: lý do chọn `abstract` (không có hành vi mặc định hợp lý), và chưa thấy `Race`
phình ra khi mỗi loại mới là một class riêng (buổi 09 giải quyết).

Nộp 09 bài tập 1 (2026-11-21): đủ 4 class, đọc file và tách dòng tốt (`[1..^1]`, `TryParse`, bỏ dòng trống). Cần sửa:
`Next()` bỏ qua câu đầu (ra B, A, B); `Question` nhận `correctIndex` quá số đáp án và `options` null; mảng rỗng chỉ
lỗi lúc `Next()`; lỗi đọc file không có số dòng; lại đảo tham số `ArgumentOutOfRangeException` (lần 4).
Bài tập 2 chưa làm.

## Giáo trình SOLID

| Bài | Tên | Trạng thái | Điểm | Số lần nộp | Ngày đạt | Review |
|---|---|---|---|---|---|---|
| 00 | Nhận diện SOLID trong code cũ | Tạm dừng (đã gửi nháp mục 1 phần A) | | | | |
| 01 | Khung Scripts2 | Chưa làm | | | | |
| 02 | Làn đường và đường đua | Chưa làm | | | | |
| 03 | Stat và modifier | Chưa làm | | | | |
| 04 | Tick, Random, Timer, EventBus | Chưa làm | | | | |
| 05 | Input | Chưa làm | | | | |
| 06 | RunnerMotion và view | Chưa làm | | | | |
| 07 | Máy trạng thái nhân vật | Chưa làm | | | | |
| 08 | Va chạm, khiên, mạng sống | Chưa làm | | | | |
| 09 | Âm thanh và phản hồi | Chưa làm | | | | |
| 10 | Camera | Chưa làm | | | | |
| 11 | Dựng thế giới | Chưa làm | | | | |
| 12 | Spawn planner I | Chưa làm | | | | |
| 13 | Spawn planner II | Chưa làm | | | | |
| 14 | Spawn trong scene | Chưa làm | | | | |
| 15 | Buff | Chưa làm | | | | |
| 16 | Pickup, túi đồ, ví xu | Chưa làm | | | | |
| 17 | Dữ liệu câu hỏi | Chưa làm | | | | |
| 18 | Phiên hỏi đáp | Chưa làm | | | | |
| 19 | Điểm và streak | Chưa làm | | | | |
| 20 | Trận đấu | Chưa làm | | | | |
| 21 | HUD theo MVP | Chưa làm | | | | |
| 22 | Hồ sơ và AppRoot | Chưa làm | | | | |
| 23 | Kết quả và phần thưởng | Chưa làm | | | | |
| 24 | Shop | Chưa làm | | | | |
| 25 | Cài đặt và menu | Chưa làm | | | | |
| 26 | Bot đối thủ (bonus) | Chưa làm | | | | |
| 27 | Tổng kết | Chưa làm | | | | |

## Ghi chú thay đổi thiết kế

Ghi lại ở đây mọi quyết định lệch khỏi [02-Kien-truc-Scripts2.md](02-Kien-truc-Scripts2.md) (ngày, bài, thay đổi, lý
do), để các bài sau và các lần review dùng đúng thiết kế mới.

| Ngày | Bài | Thay đổi | Lý do |
|---|---|---|---|
| 2026-11-17 | OOP, 00 | Thêm phần OOP nền tảng (18 buổi) trước bài 00 | Bài 00: L, I, D còn chưa rõ |
