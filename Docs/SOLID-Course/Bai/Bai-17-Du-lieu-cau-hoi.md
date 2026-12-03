# Bài 17: Dữ liệu câu hỏi

**Nguyên tắc:** S, D, O · **Thời lượng:** 1–2 buổi · **Cần xong:** Bài 16

## Vì sao

`QuestionManager.Awake` cũ tự `Resources.Load` file JSON, tự parse bằng `JsonUtility`, tự chia túi theo chuỗi cố định
`"math"`/`"english"`, tự lọc độ khó bằng cách đọc `MatchSettings` static. Thêm môn "science" phải sửa enum
`QuestionCategory`, sửa `switch` và sửa chỗ tạo túi.

Bài này tách: **nguồn dữ liệu** (đọc và chuyển đổi), **mô hình câu hỏi**, **túi xáo trộn** dùng chung, **bộ chọn câu**
theo loại và độ khó.

## Kiến thức cần nắm

- **DIP + Adapter:** Core định nghĩa `IQuestionSource`. Infrastructure đọc JSON bằng `JsonUtility` và chuyển DTO sang
  `Question` của Core.
- **OCP theo dữ liệu:** loại câu hỏi là **chuỗi** đọc từ dữ liệu. Môn mới chỉ cần thêm câu vào JSON và đặt đúng chuỗi
  trên prefab câu hỏi.
- **Generic:** `ShuffleBag<T>` không biết gì về câu hỏi; dùng được cho bất cứ danh sách nào.

## Thiết kế

```csharp
// Core/Quiz
namespace QuizRun.Core.Quiz
{
    public sealed class Question
    {
        public Question(int id, string category, int level, string text, IReadOnlyList<string> options,
            int correctIndex);
        // kiểm tra: text không rỗng, ≥ 2 đáp án, correctIndex hợp lệ, level ≥ 1; category trim + chữ thường
        public int Id { get; }
        public string Category { get; }
        public int Level { get; }
        public string Text { get; }
        public IReadOnlyList<string> Options { get; }
        public int CorrectIndex { get; }
        public bool IsCorrect(int optionIndex);
    }

    public interface IQuestionSource { IReadOnlyList<Question> LoadAll(); }

    /// Lấy lần lượt hết túi rồi mới xáo lại; lượt mới không bắt đầu bằng đúng phần tử cuối của lượt trước.
    public sealed class ShuffleBag<T>
    {
        public ShuffleBag(IReadOnlyList<T> items, IRandom random);   // rỗng → ArgumentException
        public int Count { get; }
        public T Next();
    }

    public readonly struct DifficultyBand
    {
        public DifficultyBand(int minLevel, int maxLevel, float answerSeconds);
        public int MinLevel { get; }  public int MaxLevel { get; }  public float AnswerSeconds { get; }
        public bool Contains(int level);
    }

    public sealed class QuizDifficultySettings
    {
        public QuizDifficultySettings(DifficultyBand easy, DifficultyBand medium, DifficultyBand hard);
        public DifficultyBand BandFor(Difficulty difficulty);
    }

    public sealed class QuestionPicker
    {
        public const string AnyCategory = "any";
        public QuestionPicker(IReadOnlyList<Question> questions, DifficultyBand band, IRandom random);
        // lọc theo band; nếu band không còn câu nào thì dùng mọi level (giống code cũ)
        public IReadOnlyCollection<string> Categories { get; }
        public bool TryPick(string category, out Question question);
        // category rỗng, "any", hoặc không có câu → kho trộn; danh sách câu rỗng → false
    }
}

// Infrastructure/Quiz
namespace QuizRun.Infrastructure.Quiz
{
    public sealed class JsonQuestionSource : IQuestionSource
    {
        public JsonQuestionSource(string json);
        // DTO [Serializable] private cho JsonUtility, đúng định dạng Assets/Resources/questions.json cũ:
        // { "questions": [ { "id", "category", "type", "question", "options": [], "correctAnswer", "difficulty" } ] }
        // câu lỗi (constructor Question ném lỗi) thì bỏ qua và Debug.LogWarning id của câu đó
    }
}

// Data
namespace QuizRun.Data
{
    [CreateAssetMenu(menuName = "QuizRun/Quiz Difficulty", fileName = "QuizDifficulty")]
    public sealed class QuizDifficultyAsset : ScriptableObject
    {
        // mặc định: Dễ level 1–2, 10 s; Trung bình 3–4, 8 s; Khó 5–6, 6 s
        public QuizDifficultySettings CreateSettings();
    }
}
```

Installer nhận `TextAsset questionsJson` qua `[SerializeField]` (kéo `Assets/Resources/questions.json` vào), tạo
`JsonQuestionSource(questionsJson.text)`. Không dùng `Resources.Load`.

## Ràng buộc

- Không còn enum loại câu hỏi. Không `switch` theo chuỗi loại.
- `Question` bất biến: không có setter.
- `QuestionPicker` không đọc độ khó từ static; nhận `DifficultyBand` qua constructor.

## Test bắt buộc

- `Question`: các trường hợp không hợp lệ ném lỗi (`[TestCase]`); category `" Math "` thành `"math"`; `IsCorrect`.
- `ShuffleBag`:
  - Một lượt (Count lần `Next`) trả mỗi phần tử đúng một lần.
  - 1000 lượt với nhiều seed: phần tử đầu lượt mới không bao giờ trùng phần tử cuối lượt trước (khi Count ≥ 2).
  - Một phần tử: luôn trả nó.
  - Cùng seed cho cùng dãy.
- `QuestionPicker`: chỉ trả câu đúng loại; loại lạ dùng kho trộn; chỉ trả câu trong band; band rỗng thì dùng mọi level;
  `Categories` phát hiện cả loại mới (ví dụ `"science"`) mà không cần sửa code.
- `JsonQuestionSource` (test Infrastructure): parse một chuỗi JSON mẫu 3 câu; câu thiếu đáp án bị bỏ; **test dữ liệu:**
  đọc file `questions.json` thật (qua `AssetDatabase`), mọi câu hợp lệ và có ít nhất hai loại.

## Kiểm tra trong Unity

Tạm thời trong installer: tạo picker với band Trung bình, `Debug.Log` 5 câu Toán và 5 câu Tiếng Anh.

## Câu hỏi suy ngẫm

1. Thêm môn "science" cần sửa những file nào? So sánh với code cũ.
2. Nếu sau này câu hỏi tải từ server, class nào thay đổi, class nào giữ nguyên?
3. `ShuffleBag<T>` có thể dùng lại ở đâu khác trong game?

## Nộp bài

`Nộp bài 17`.
