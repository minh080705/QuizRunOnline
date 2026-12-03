# Tuần 4: Dự án nhỏ "QuizRun bản chữ"

Buổi 15–18. Ghép mọi thứ của tuần 1–3 thành một trò chơi chạy trong console. Sau đó thử thay đổi yêu cầu và ghi lại
chỗ nào sửa đau. Bảng ghi chép đó là đầu vào để bạn nhận diện SOLID trên code của chính mình.

## Luật chơi

- Mỗi lượt người chơi bấm Enter. Runner gặp ngẫu nhiên một vật cản, một đồng xu hoặc một ô câu hỏi.
- Ô câu hỏi: hiện câu và các đáp án, người chơi gõ số. Đúng thì cộng điểm theo `Scoring`, sai thì mất 1 mạng.
- Đo thời gian trả lời bằng `System.Diagnostics.Stopwatch`. Giới hạn 10 giây: `secondsLeft` = 10 trừ số giây đã dùng.
  Quá 10 giây thì tính là sai dù chọn đúng.
- Hết mạng: in tổng kết gồm số lượt, số xu, điểm, số câu đúng.

Một chỗ bạn phải tự thiết kế: ô câu hỏi cần người chơi gõ phím, nhưng class logic không được gọi `Console`. Gợi ý: dùng
event (buổi 12) hoặc một interface (buổi 09) để logic báo "cần hỏi một câu" mà không biết ai sẽ hỏi.

## Ràng buộc

- Class logic (`Wallet`, `Lives`, `Runner`, `Race`, `QuizGame`, `Inventory`, các vật cản) không gọi `Console` và không
  dùng `Stopwatch`.
- Chỉ một chỗ tạo và nối các object chính: `Main`, hoặc một class `GameSetup` mà `Main` gọi.
- Không có `static` giữ trạng thái, không có singleton.
- Tỷ lệ gặp vật cản, xu, câu hỏi đặt trong `Main`, không viết cứng trong `Race`.
- Bộ test của buổi 14 vẫn PASS. Thêm test cho phần mới.

## Các buổi

| Buổi | Việc |
|---|---|
| 15 | Vòng lặp chính: `Race` với vật cản và xu, `ConsoleHud`, bấm Enter để qua lượt |
| 16 | Ô câu hỏi: ghép `QuizGame`, đo thời gian, cộng điểm |
| 17 | Tổng kết cuối trận, dọn code, thêm test cho phần mới |
| 18 | Thử thay đổi yêu cầu và ghi chép (mục dưới) |

## Buổi 18: thử thay đổi yêu cầu

Làm lần lượt 3 yêu cầu dưới đây. **Trước khi sửa**, đoán và ghi những file sẽ phải sửa. **Sau khi sửa**, ghi những file
đã thật sự sửa.

1. Câu hỏi có 4 đáp án thay vì 2.
2. Vật phẩm khiên: nhặt được thì cất vào túi đồ 2 ô (`Inventory`); gõ `k` để bật; khiên chặn lần va chạm kế tiếp.
3. In "[âm thanh] ting" mỗi khi nhặt xu.

Ghi theo mẫu:

| Yêu cầu | File đoán sẽ sửa | File đã sửa | File phải sửa dù không liên quan |
|---|---|---|---|
| 4 đáp án | | | |
| Khiên | | | |
| Âm thanh xu | | | |

Cột cuối chính là những chỗ SOLID sẽ chữa. Khi nộp buổi 18, trả lời thêm:
- Yêu cầu nào dễ nhất? Code của bạn đã sẵn sàng cho nó nhờ điều gì?
- Yêu cầu nào sửa đau nhất? Nếu làm lại, bạn sẽ tách class nào?

## Sau tuần 4

Quay lại [README](README.md), mục "Khi nào quay lại giáo trình SOLID".
