# Giáo trình thực hành SOLID: xây lại QuizRun trong `Assets/Scripts2`

Giáo trình này hướng dẫn bạn viết lại game QuizRun (bản **chơi một người**) từ con số 0 trong thư mục mới
`Assets/Scripts2`, theo một kiến trúc chuẩn SOLID. Thư mục `Assets/Scripts` cũ **giữ nguyên, không sửa**: chỉ dùng để
đọc, so sánh và hiểu vì sao cần làm khác đi.

Mỗi bài bạn tự code. Claude không viết lời giải, chỉ đưa yêu cầu, chữ ký interface/class, test cần có, rồi **review và
chấm điểm** khi bạn nộp.

## Đọc theo thứ tự này

0. [OOP/README.md](OOP/README.md): phần OOP nền tảng, làm trong một Console App riêng trước khi vào SOLID. Làm mục "Tự
   kiểm tra" ở đó để biết bạn cần làm từ buổi nào.
1. [01-SOLID-Tom-tat.md](01-SOLID-Tom-tat.md): 5 nguyên tắc giải thích bằng chính code cũ của bạn, kèm các pattern hay
   dùng trong Unity.
2. [02-Kien-truc-Scripts2.md](02-Kien-truc-Scripts2.md): bản thiết kế kiến trúc đích (assembly, thư mục, module, luật).
3. [03-Quy-trinh-review.md](03-Quy-trinh-review.md): cách nộp bài, thang điểm, các lỗi bị đánh trượt.
4. Các bài trong thư mục [Bai/](Bai/), làm lần lượt.
5. [TIEN-DO.md](TIEN-DO.md): bảng theo dõi tiến độ và điểm.

## Phạm vi

Làm lại: chạy 3 làn, nhảy, trượt, tăng tốc, vật cản, coin theo mẫu, nam châm, buff (tốc độ, khiên, chậm, nam châm), túi
đồ 3 ô, câu hỏi Toán/Tiếng Anh theo độ khó, 3 mạng và hồi sinh, đếm ngược, vạch đích, điểm và streak, HUD, màn kết quả,
hồ sơ lưu trên máy, shop nhân vật/màu da, cài đặt (âm lượng, FPS, đồ họa), menu. Bài bonus thêm bot đối thủ.

Không làm: multiplayer (Photon Fusion), đăng nhập và Firebase, lobby/phòng, spectator.

## Lộ trình

| Phần | Bài | Nội dung | Nguyên tắc chính |
|---|---|---|---|
| OOP nền tảng | [OOP 01–18](OOP/README.md) | Đóng gói, kế thừa, interface, event, test (Console App) | nền của cả 5 |
| 0. Chuẩn bị | [00](Bai/Bai-00-Nhan-dien-SOLID.md) | Nhận diện SOLID trong code cũ (không code) | cả 5 |
| | [01](Bai/Bai-01-Khung-Scripts2.md) | Thư mục, asmdef, test đầu tiên | D |
| 1. Nền tảng | [02](Bai/Bai-02-Lan-duong.md) | Làn đường và đường đua | S |
| | [03](Bai/Bai-03-Stat-Modifier.md) | Stat và modifier | O, L, I |
| | [04](Bai/Bai-04-Tick-Random-EventBus.md) | Tick, Random, Timer, EventBus, Composition Root | D |
| 2. Nhân vật | [05](Bai/Bai-05-Input.md) | Input bàn phím và vuốt | D, L, I |
| | [06](Bai/Bai-06-RunnerMotion.md) | Chuyển động và view | S |
| | [07](Bai/Bai-07-State-Machine.md) | Máy trạng thái nhân vật | O, L |
| | [08](Bai/Bai-08-Va-cham-Mang-song.md) | Va chạm, khiên, mạng sống | S, D |
| | [09](Bai/Bai-09-Am-thanh-Phan-hoi.md) | Âm thanh và phản hồi | D, O |
| 3. Thế giới | [10](Bai/Bai-10-Camera.md) | Camera theo chế độ | S, O |
| | [11](Bai/Bai-11-Dung-the-gioi.md) | Dựng đường ray, map, pooling | S |
| | [12](Bai/Bai-12-Spawn-Planner-1.md) | Lập kế hoạch spawn I | O, D |
| | [13](Bai/Bai-13-Spawn-Planner-2.md) | Lập kế hoạch spawn II | O, I |
| | [14](Bai/Bai-14-Spawn-trong-scene.md) | Đưa spawn vào scene | O, D |
| 4. Gameplay | [15](Bai/Bai-15-Buff.md) | Hệ thống buff | O, L, I |
| | [16](Bai/Bai-16-Pickup-Tui-do.md) | Pickup, túi đồ, ví xu, nam châm | S, I |
| | [17](Bai/Bai-17-Du-lieu-cau-hoi.md) | Dữ liệu câu hỏi | S, D |
| | [18](Bai/Bai-18-Phien-hoi-dap.md) | Phiên hỏi đáp và MVP đầu tiên | S, O |
| | [19](Bai/Bai-19-Diem-Streak.md) | Điểm và streak | S, O |
| 5. Trận và UI | [20](Bai/Bai-20-Tran-dau.md) | Đếm ngược, trọng tài, vạch đích | S |
| | [21](Bai/Bai-21-HUD-MVP.md) | HUD theo MVP | S, I, D |
| 6. Meta | [22](Bai/Bai-22-Ho-so-AppRoot.md) | Hồ sơ, lưu trữ, AppRoot | D, L |
| | [23](Bai/Bai-23-Ket-qua-Thuong.md) | Màn kết quả và phần thưởng | S |
| | [24](Bai/Bai-24-Shop.md) | Shop và chọn nhân vật | S, O |
| | [25](Bai/Bai-25-Cai-dat-Menu.md) | Cài đặt và menu | O, D |
| 7. Nâng cao | [26](Bai/Bai-26-Bot.md) | Bot đối thủ (bonus) | L, O |
| | [27](Bai/Bai-27-Tong-ket.md) | Kiểm toán kiến trúc và hiệu năng | cả 5 |

Mỗi bài thường mất 1 đến 3 buổi. Không cần vội: một bài làm chắc có giá trị hơn ba bài làm qua loa.

## Cách làm một bài

1. Đọc mục "Vì sao" của bài và mở file cũ được nhắc tới để thấy vấn đề.
2. Viết test trước cho phần Core (nếu bài có), rồi mới viết code cho test xanh.
3. Viết phần Unity (MonoBehaviour, prefab, scene) và nối bằng installer.
4. Chạy Test Runner (Window > General > Test Runner > EditMode > Run All) và bấm Play kiểm tra.
5. Commit lên branch `scripts2` với message `Bai NN: <tên bài>`.
6. Nhắn Claude: `Nộp bài NN`, kèm kết quả test, lỗi Console nếu có và câu trả lời phần "Câu hỏi suy ngẫm".

Chi tiết ở [03-Quy-trinh-review.md](03-Quy-trinh-review.md).

## Ghi chú

- Chữ ký trong các bài là **bản thiết kế**, không phải code chạy được. Bạn có thể đổi tên hoặc thêm method nếu có lý do;
  ghi lý do khi nộp để được chấm đúng.
- Bài sau dựa trên bài trước. Nếu review chỉ ra cần sửa thiết kế, sửa trước khi sang bài mới.
- Các bài từ phần 4 trở đi có thể được Claude chỉnh lại cho khớp với code thật của bạn sau mỗi lần review.
