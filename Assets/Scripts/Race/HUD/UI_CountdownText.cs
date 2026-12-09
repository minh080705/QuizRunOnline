using UnityEngine;
using TMPro;

public class UI_CountdownText : MonoBehaviour
{
    public static UI_CountdownText Instance;

    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private GameObject countdownPanel; // panel chứa text, để ẩn/hiện cả cụm

    [Header("Tùy chọn hiển thị")]
    [SerializeField] private string goText = "GO!";
    [SerializeField] private float goDisplayDuration = 0.6f;

    [Tooltip("Phát tiếng tick ở mỗi giây khi còn từ chừng này giây trở xuống.")]
    [SerializeField] private int tickFromSecond = 3;
    [Tooltip("Tiếng khán giả reo hò và hiệu ứng chúc mừng ở 3 làn phát sau tiếng GO chừng này giây.")]
    [SerializeField] private float cheerDelay = 1f;

    private bool _goShown = false;
    private int _lastSecond = -1;

    void Awake()
    {
        Instance = this;
    }

    public void UpdateCountdown(float remainingSeconds)
    {
        if (countdownPanel != null && !countdownPanel.activeSelf)
            countdownPanel.SetActive(true);

        // Làm tròn lên để hiện 3, 2, 1 thay vì 2.98, 1.87...
        int displaySecond = Mathf.CeilToInt(remainingSeconds);

        if (displaySecond <= 0)
        {
            ShowGo();
        }
        else
        {
            if (displaySecond != _lastSecond)
            {
                _lastSecond = displaySecond;
                countdownText.text = displaySecond.ToString();
                if (displaySecond <= tickFromSecond) AudioManager.Play(Sfx.CountdownTick);
            }
            _goShown = false;
        }
    }

    /// <summary>Hiện "GO!" và phát âm thanh xuất phát. RaceStartController gọi đúng lúc cuộc đua bắt đầu.</summary>
    public void ShowGo()
    {
        if (_goShown) return; // tránh set lại text mỗi frame gây nháy

        if (countdownPanel != null && !countdownPanel.activeSelf)
            countdownPanel.SetActive(true);

        countdownText.text = goText;
        _goShown = true;
        _lastSecond = -1;
        AudioManager.Play(Sfx.CountdownGo);
        AudioManager.PlayDelayed(Sfx.RaceStartCheer, cheerDelay);
        SpawnEffect.Instance?.PlayRaceStartCelebration(cheerDelay); // pháo hoa ở cả 3 làn, cùng lúc tiếng reo

        // Tự ẩn panel sau khi hiện "GO!" một lúc
        CancelInvoke(nameof(HideCountdown));
        Invoke(nameof(HideCountdown), goDisplayDuration);
    }

    public void HideCountdown()
    {
        if (countdownPanel != null)
            countdownPanel.SetActive(false);
    }
}