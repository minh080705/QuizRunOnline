# Bài 27: Kiểm toán kiến trúc và hiệu năng

**Nguyên tắc:** cả 5 · **Thời lượng:** 2 buổi · **Cần xong:** Bài 25 (bài 26 nếu đã làm)

## Mục tiêu

Nhìn lại toàn bộ Scripts2 như một người review khó tính: đo, so sánh với Scripts cũ, sửa những chỗ còn lệch, và viết lại
kiến trúc bằng lời của chính bạn.

## Yêu cầu

### 1. Kiểm tra luật

- Chạy lệnh tự kiểm trong [03-Quy-trinh-review.md](../03-Quy-trinh-review.md): không có kết quả nào ngoài Bootstrap.
- `ArchitectureTests` (bài 01) vẫn xanh. Thêm test: `Data` không tham chiếu `Gameplay`/`UI`/`Infrastructure`; không
  assembly nào ngoài `Tests` và `Editor` tham chiếu `UnityEditor`.
- Tìm mọi field `public` không phải `const`/`readonly` trong `Scripts2`. Sửa hoặc giải thích.

### 2. Đo hiệu năng

- Build Development cho Android (hoặc chạy Editor), chơi một trận 3000 m.
- Profiler, CPU Usage → Hierarchy, xem cột GC Alloc trong lúc chạy bình thường (không tính lúc spawn đợt lớn và lúc
  chuyển scene). Mục tiêu: **0 B mỗi frame**.
- `FpsCounter` cũ vẫn tự hiện trong Development Build: ghi lại dòng `[PerfReport]` để so với bản cũ.

### 3. Bảng so sánh

Điền vào `Docs/SOLID-Course/BaiLam/Bai-27.md`:

| Chỉ số | Scripts cũ | Scripts2 |
|---|---|---|
| Số singleton `static Instance` | 27 | |
| Số `static event` | 8 | |
| Số interface tự viết | 1 | |
| Số chỗ `FindObjectOfType`/`FindObjectsOfType` | 15 file | |
| Class lớn nhất (số dòng) | `SpawnPlanner` 591, `QuestionManager` 424 | |
| Số file tham chiếu tới "nhân vật trung tâm" | `PlayerStats`: 30 | `RunnerMotion`: ? |
| Số test | 0 | |
| Thời gian chạy toàn bộ test | | |
| GC Alloc mỗi frame lúc chạy | | |

### 4. Viết kiến trúc bằng lời của bạn

Tạo `Assets/Scripts2/ARCHITECTURE.md` (tối đa 2 trang): các assembly và vì sao chia như vậy; luồng chạy khi nhân vật va
vào vật cản, khi trả lời câu hỏi, khi trận kết thúc; những quyết định bạn đã đổi so với thiết kế ban đầu và lý do.

### 5. Thiết kế (chỉ viết, không code): đưa multiplayer quay lại

Giả sử phải thêm lại chế độ nhiều người bằng Photon Fusion. Viết 1 trang:
- Những port (interface) mới cần có, ví dụ cho việc báo về đích, đồng bộ dòng thời gian spawn, đồng bộ trạng thái nhân
  vật của người khác.
- Assembly mới nào, tham chiếu gì.
- Những class nào của Scripts2 giữ nguyên, class nào cần một implementation thứ hai.

## Câu hỏi suy ngẫm

1. Nguyên tắc nào bạn thấy khó áp dụng nhất? Nguyên tắc nào có ích nhất cho game này?
2. Chỗ nào trong Scripts2 bạn thấy đã **thiết kế quá tay** (thêm trừu tượng không cần)? Bạn sẽ đơn giản hóa thế nào?
3. Nếu bắt đầu lại từ bài 01, bạn sẽ làm khác điều gì?

## Nộp bài

`Nộp bài 27` kèm `BaiLam/Bai-27.md` và `Assets/Scripts2/ARCHITECTURE.md`.
