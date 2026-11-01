using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện chọn cấu hình ván đấu trong RoomPanel: độ dài đường đua, độ khó câu hỏi, độ khó màn đua.
/// Chủ phòng chỉnh được (khi chưa Sẵn sàng); người khác chỉ xem giá trị đồng bộ từ RoomManager.
/// </summary>
public class RoomSettingsUI : MonoBehaviour
{
    private static readonly string[] DifficultyLabels = { "Dễ", "Trung bình", "Khó" };

    [Header("Độ dài đường đua (m)")]
    [SerializeField] private TMP_InputField raceLengthInput;

    [Header("Độ khó câu hỏi")]
    [SerializeField] private Slider questionSlider;
    [SerializeField] private TMP_Text questionValueText;

    [Header("Độ khó màn đua")]
    [SerializeField] private Slider trackSlider;
    [SerializeField] private TMP_Text trackValueText;

    [Header("Dòng gợi ý (tùy chọn)")]
    [Tooltip("Hiện lý do không chỉnh được: không phải chủ phòng, hoặc chủ phòng đã Sẵn sàng.")]
    [SerializeField] private TMP_Text hintText;

    private PlayerRoomData _myData;
    private int _shownRaceLength = -1; // tránh dựng chuỗi mỗi frame
    private bool _lastEditable = true;

    void Awake()
    {
        SetupSlider(questionSlider);
        SetupSlider(trackSlider);

        if (raceLengthInput != null)
        {
            raceLengthInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            raceLengthInput.characterLimit = 4;
        }
    }

    void OnEnable()
    {
        if (raceLengthInput != null) raceLengthInput.onEndEdit.AddListener(OnRaceLengthEndEdit);
        if (questionSlider != null) questionSlider.onValueChanged.AddListener(OnQuestionSliderChanged);
        if (trackSlider != null) trackSlider.onValueChanged.AddListener(OnTrackSliderChanged);

        _shownRaceLength = -1;
        ApplyEditable(false, force: true); // khóa cho tới khi RoomManager xuất hiện
    }

    void OnDisable()
    {
        if (raceLengthInput != null) raceLengthInput.onEndEdit.RemoveListener(OnRaceLengthEndEdit);
        if (questionSlider != null) questionSlider.onValueChanged.RemoveListener(OnQuestionSliderChanged);
        if (trackSlider != null) trackSlider.onValueChanged.RemoveListener(OnTrackSliderChanged);
    }

    private static void SetupSlider(Slider slider)
    {
        if (slider == null) return;
        slider.minValue = (int)Difficulty.Easy;
        slider.maxValue = (int)Difficulty.Hard;
        slider.wholeNumbers = true;
    }

    void Update()
    {
        // RoomManager là NetworkObject, có thể spawn sau khi panel đã mở.
        RoomManager room = RoomManager.Instance;
        if (room == null || room.RaceLength <= 0)
        {
            ApplyEditable(false);
            SetText(hintText, "Đang tải cấu hình phòng...");
            return;
        }

        bool isOwner = room.CanEditSettings;
        bool ownerReady = isOwner && IsMyPlayerReady();
        bool editable = isOwner && !ownerReady;
        ApplyEditable(editable);

        if (!isOwner) SetText(hintText, "Chỉ chủ phòng được chỉnh cấu hình.");
        else if (ownerReady) SetText(hintText, "Bỏ sẵn sàng để chỉnh cấu hình.");
        else SetText(hintText, string.Empty);

        RefreshValues(room);
    }

    // Hiện giá trị đã đồng bộ. Không ghi đè ô nhập khi chủ phòng đang gõ.
    private void RefreshValues(RoomManager room)
    {
        if (raceLengthInput != null && !raceLengthInput.isFocused && room.RaceLength != _shownRaceLength)
        {
            _shownRaceLength = room.RaceLength;
            raceLengthInput.SetTextWithoutNotify(_shownRaceLength.ToString());
        }

        RefreshSlider(questionSlider, questionValueText, room.QuestionDifficulty);
        RefreshSlider(trackSlider, trackValueText, room.TrackDifficulty);
    }

    private static void RefreshSlider(Slider slider, TMP_Text label, Difficulty value)
    {
        if (slider != null && (int)slider.value != (int)value)
            slider.SetValueWithoutNotify((int)value);

        SetText(label, DifficultyLabels[(int)value]);
    }

    private void ApplyEditable(bool editable, bool force = false)
    {
        if (!force && editable == _lastEditable) return;
        _lastEditable = editable;

        if (raceLengthInput != null) raceLengthInput.interactable = editable;
        if (questionSlider != null) questionSlider.interactable = editable;
        if (trackSlider != null) trackSlider.interactable = editable;
    }

    // Chỉ chủ phòng gọi hàm này nên PlayerRoomData của máy mình chính là của chủ phòng.
    private bool IsMyPlayerReady()
    {
        if (_myData == null || _myData.Object == null || !_myData.Object.IsValid)
        {
            _myData = null;
            foreach (var data in FindObjectsOfType<PlayerRoomData>())
            {
                if (data.Object != null && data.Object.IsValid && data.Object.HasStateAuthority)
                {
                    _myData = data;
                    break;
                }
            }
        }

        return _myData != null && _myData.IsReady;
    }

    private void OnRaceLengthEndEdit(string text)
    {
        RoomManager room = RoomManager.Instance;
        if (room == null) return;

        // Gõ sai hoặc để trống thì giữ giá trị cũ.
        int meters = int.TryParse(text, out int parsed) ? parsed : room.RaceLength;
        int clamped = MatchSettings.ClampRaceLength(meters);
        room.SetRaceLength(clamped);

        // Hiện ngay giá trị đã kẹp (vd. gõ 50 → 800), không chờ frame đồng bộ.
        _shownRaceLength = room.CanEditSettings ? clamped : room.RaceLength;
        raceLengthInput.SetTextWithoutNotify(_shownRaceLength.ToString());
    }

    private void OnQuestionSliderChanged(float value)
    {
        RoomManager room = RoomManager.Instance;
        if (room != null) room.SetQuestionDifficulty((Difficulty)Mathf.RoundToInt(value));
    }

    private void OnTrackSliderChanged(float value)
    {
        RoomManager room = RoomManager.Instance;
        if (room != null) room.SetTrackDifficulty((Difficulty)Mathf.RoundToInt(value));
    }

    // Chỉ gán khi đổi, vì hàm này chạy mỗi frame (gán cùng chuỗi vẫn làm TMP dựng lại mesh).
    private static void SetText(TMP_Text label, string value)
    {
        if (label != null && label.text != value) label.text = value;
    }
}
