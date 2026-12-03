# Quy trình nộp bài và review

## Chuẩn bị một lần

1. Tạo branch riêng từ `test`, làm toàn bộ giáo trình trên đó:
   ```bash
   git checkout -b scripts2
   ```
2. Mỗi bài một hoặc vài commit, message bắt đầu bằng `Bai NN:` (ví dụ `Bai 05: Input ban phim va vuot`). Nhờ vậy Claude
   xem được đúng phần thay đổi của bài bằng `git diff`.
3. Không commit thay đổi trong `Assets/Scripts` (cũ). Nếu lỡ sửa, review sẽ báo lỗi chặn.

## Nộp bài

Khi xong, nhắn trong chat:

```
Nộp bài NN
- Test: <số test xanh>/<tổng>, (dán tên test đỏ nếu có)
- Console: <không lỗi / dán lỗi và cảnh báo>
- Play: <đã kiểm tra được gì trong scene>
- Thay đổi so với thiết kế: <đổi tên, thêm method... và lý do>
- Câu hỏi suy ngẫm: <trả lời ngắn từng câu>
```

Các buổi của phần OOP nền tảng nộp theo mẫu riêng (`Nộp OOP NN`), xem [OOP/README.md](OOP/README.md). Phần đó không
dùng thang 20 điểm và luật cứng bên dưới.

## Claude sẽ làm gì khi review

1. Đọc các file của bài trong `Assets/Scripts2` (và `git diff` của commit `Bai NN`).
2. Kiểm tra file `.asmdef`: đúng tham chiếu, không có đường phụ thuộc bị cấm.
3. Quét các mẫu bị cấm (xem "Luật cứng" bên dưới).
4. Đối chiếu với yêu cầu và test bắt buộc của bài.
5. Viết nhận xét theo mẫu bên dưới, lưu vào `Docs/SOLID-Course/Reviews/Bai-NN.md` và cập nhật [TIEN-DO.md](TIEN-DO.md).

Claude **không sửa code** của bạn. Nếu cần minh họa, Claude chỉ đưa vài dòng ngắn để giải thích ý, không đưa lời giải
trọn vẹn.

## Thang điểm (tổng 20)

Năm tiêu chí, mỗi tiêu chí 0, 2 hoặc 4 điểm (điểm lẻ 1, 3 khi nằm giữa hai mức).

- **SOLID trọng tâm của bài**
  - 0: không áp dụng được nguyên tắc của bài.
  - 2: áp dụng một phần, còn vi phạm rõ.
  - 4: áp dụng đúng, giải thích được vì sao.
- **Ranh giới và phụ thuộc**
  - 0: vi phạm luật cứng.
  - 2: asmdef đúng nhưng còn phụ thuộc ngầm (static, tìm object).
  - 4: phụ thuộc đi đúng chiều, mọi thứ nối trong installer.
- **Đúng yêu cầu**
  - 0: thiếu chức năng chính.
  - 2: đủ chức năng chính, thiếu trường hợp biên.
  - 4: đủ chức năng và trường hợp biên.
- **Test**
  - 0: không có hoặc đỏ.
  - 2: có nhưng thiếu case bắt buộc, hoặc test vô nghĩa.
  - 4: đủ case bắt buộc, tên test rõ, xanh.
- **Code sạch và Unity**
  - 0: khó đọc, cấp phát trong Update.
  - 2: đọc được, vài chỗ cần sửa.
  - 4: tên rõ, `[SerializeField] private`, không cấp phát mỗi frame.

**Đạt** khi tổng từ **14/20** trở lên **và** không có lỗi chặn. Chưa đạt thì sửa theo mục "Bắt buộc sửa" rồi nộp lại
(ghi `Nộp lại bài NN`).

## Luật cứng (vi phạm là lỗi chặn)

| Mã | Luật | Cách Claude kiểm tra |
|---|---|---|
| L1 | Không sửa gì trong `Assets/Scripts` cũ | `git diff --stat -- Assets/Scripts` |
| L2 | `QuizRun.Core` không tham chiếu UnityEngine (asmdef bật No Engine References) | đọc `QuizRun.Core.asmdef` |
| L3 | Không có `static ... Instance` và không có singleton, trừ `AppRoot` trong Bootstrap | tìm `static` + `Instance` |
| L4 | Không `FindObjectOfType`, `FindObjectsOfType`, `GameObject.Find` ngoài Bootstrap | tìm chuỗi |
| L5 | Không `static event`, không field static giữ trạng thái | tìm `static event` và field static |
| L6 | Gameplay và UI không tham chiếu Infrastructure hay nhau | đọc asmdef |
| L7 | Code biên dịch được và mọi test xanh | kết quả bạn gửi |

## Mẫu nhận xét

```
# Review bài NN: <tên bài>  (lần nộp: 1)
Điểm: SOLID x/4 · Phụ thuộc x/4 · Yêu cầu x/4 · Test x/4 · Sạch x/4 = xx/20 → Đạt / Chưa đạt

## Làm tốt
- ...

## Bắt buộc sửa
1. <file:dòng> <vấn đề> → <hướng sửa> (nguyên tắc liên quan)

## Nên sửa
- ...

## Nhận xét câu hỏi suy ngẫm
- ...

## Chuẩn bị cho bài sau
- ...
```

## Tự kiểm nhanh trước khi nộp (PowerShell, chạy ở gốc project)

```powershell
Get-ChildItem Assets\Scripts2 -Recurse -Filter *.cs |
    Select-String -Pattern 'static .*Instance', 'FindObjects?OfType', 'GameObject\.Find', 'static event' |
    Where-Object { $_.Path -notmatch '\\Bootstrap\\' }
```

Lệnh trên không được trả kết quả nào (các file trong `Assets/Scripts2/Bootstrap` đã được lọc ra).

```bash
git diff --stat test -- Assets/Scripts
```

Lệnh trên phải trống (không thay đổi gì trong Scripts cũ).
