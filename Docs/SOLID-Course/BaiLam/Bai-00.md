# Bài 00: Nhận diện SOLID trong code cũ

**Nguyên tắc:** cả 5 · **Thời lượng:** 1–2 buổi · **Không viết code**

## Mục tiêu

Trước khi xây cái mới, tập **nhìn ra** vấn đề trong cái cũ. Bài này rèn khả năng đọc code và gọi đúng tên vi phạm, để
các bài sau bạn hiểu vì sao phải làm khác.

## Chuẩn bị

Đọc [01-SOLID-Tom-tat.md](../01-SOLID-Tom-tat.md) và mục 10 của [02-Kien-truc-Scripts2.md](../02-Kien-truc-Scripts2.md).

## Yêu cầu

Tạo file `Docs/SOLID-Course/BaiLam/Bai-00.md` và trả lời 4 phần dưới đây.

### Phần A: Phân tích 5 file

Với **mỗi** file, điền bảng:

| Mục | Nội dung |
|---|---|
| Các trách nhiệm | liệt kê từng việc class đang làm |
| Nguyên tắc bị vi phạm | S/O/L/I/D, mỗi cái kèm dòng code làm bằng chứng |
| Hậu quả cụ thể | một yêu cầu thay đổi thực tế khiến sửa file này đau đầu |
| Đề xuất bằng lời | tách thành những class nào, mỗi class làm gì |

File cần phân tích:
1. `Assets/Scripts/Question/QuestionManager.cs`
Các trách nhiệm: nạp JSON, ẩn hiện UI, chấm đáp án, áp buff, tính điểm, quản lý thời gian trả lời, phát hiệu ứng buff,...

Nguyên tắc bị vi phạm: 
S: Đang làm quá nhiều trách nhiệm. 
O: Đang phụ thuộc trực tiếp nhiều class ([SerializeField] private SpeedBuff speedBuffAsset;
[SerializeField] private SlowDebuff slowDebuffAsset;), đang hard code (case "math": math.Add(i); break;
                case "english": english.Add(i); break;
                default: unknown++; break;)
L: chưa rõ
I: chưa rõ
D: chưa rõ

Hậu quả: sửa 1 trong nhiều chức năng nguy cơ làm hỏng các chức năng khác. Muốn mở rộng phải sửa hard code

Đề xuất: Tách nhiều thành nhiều class mỗi class làm 1 chức năng riêng biệt. chưa nghĩ ra cách cụ thể  
2. `Assets/Scripts/Player/PlayerStats.cs`
| Các trách nhiệm : Quản lý trạng thái player , tăng gia tốc, hồi sinh nhân vật, áp dụng độ khó, 
bật các cờ bool(hasFinishedRace,isDead )|

| Nguyên tắc bị vi phạm : 
S: làm quá nhiều trách nhiệm() 
O: chưa rõ
L: chưa rõ
I: chưa rõ 
D: chưa rõ |

| Hậu quả cụ thể | một yêu cầu thay đổi thực tế khiến sửa file này đau đầu |
| Đề xuất bằng lời | tách thành những class nào, mỗi class làm gì |
3. `Assets/Scripts/Player/PlayerCollisionHandler.cs`
4. `Assets/Scripts/Core/AudioManager.cs`
5. `Assets/Scripts/Backend/Account/UserProfileService.cs`


