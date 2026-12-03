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
2. `Assets/Scripts/Player/PlayerStats.cs`
3. `Assets/Scripts/Player/PlayerCollisionHandler.cs`
4. `Assets/Scripts/Core/AudioManager.cs`
5. `Assets/Scripts/Backend/Account/UserProfileService.cs`

### Phần B: Tìm lỗi bằng cách đọc code

Đọc `Assets/Scripts/Buff/Types of Buffs/SpeedBuff.cs`, `SlowDebuff.cs` và `Assets/Scripts/Buff/PlayerBuffManager.cs`.
1. Mô tả một tình huống trong game làm `sideSpeed` (tốc độ đổi làn) bị kẹt sai vĩnh viễn. Ghi từng bước: buff nào áp lúc
   nào, giá trị chụp là bao nhiêu, giá trị trả về là bao nhiêu.
2. Vì sao `moveSpeed` không bị lỗi tương tự? (gợi ý: `PlayerStats.SetSpeedMultiplier`)
3. Lỗi này thuộc vi phạm nguyên tắc nào?

### Phần C: Sơ đồ phụ thuộc

Vẽ (bằng chữ hoặc ASCII) mọi class mà `QuestionManager.CheckAnswer` gọi tới. Đánh dấu cái nào là logic game, cái nào là
chi tiết (UI, âm thanh, VFX).

### Phần D: Ví dụ tốt

Chọn 2 trong các file sau và giải thích vì sao chúng **đạt** SOLID tốt hơn phần còn lại:
`Spawning/CoinPatternBuilder.cs`, `PlayerScore/PlayerScoreManager.cs`, `PlayerScore/PlayerScoreNetworkReporter.cs`,
`Camera/RaceSpectatorManager.cs`.

## Tiêu chí chấm riêng của bài này

Thay "Test" bằng "Bằng chứng": mỗi nhận định có dẫn dòng code cụ thể không. Thay "Ranh giới" bằng "Đề xuất": đề xuất
tách có khả thi và đúng hướng không.

## Câu hỏi suy ngẫm

1. Trong 5 nguyên tắc, nguyên tắc nào bạn thấy code cũ vi phạm nhiều nhất? Vì sao bạn nghĩ nó xảy ra (thói quen nào khi
   code Unity dẫn tới đó)?
2. Có chỗ nào bạn thấy vi phạm SOLID nhưng vẫn **chấp nhận được** với quy mô game này không? Vì sao?

## Nộp bài

`Nộp bài 00` kèm đường dẫn file `BaiLam/Bai-00.md`.
