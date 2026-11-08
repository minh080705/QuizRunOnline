using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Thông báo dạng hàng đợi, hiển thị tuần tự trên máy này (vd. "Bạn còn 2 mạng!", "PlayerA đã rời trận").
/// Không qua mạng: sự kiện cần báo cho mọi người (như có người rời trận) thì mỗi máy tự phát hiện rồi tự gọi ShowLocalMessage,
/// nên mỗi máy chỉ hiện đúng một lần.
///
/// Gắn thẳng lên object chữ thông báo (vd. MainNotification trong RaceScene): bỏ trống notificationText thì tự lấy TMP_Text
/// trên object hoặc object con, bỏ trống canvasGroup thì tự thêm. Object luôn active, chỉ ẩn/hiện bằng CanvasGroup.alpha
/// để các component con dùng chung parent vẫn nhận được Start/OnEnable.
/// </summary>
public class UI_Notification : MonoBehaviour
{
    public static UI_Notification Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private TMP_Text notificationText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Settings")]
    [SerializeField] private float displayDuration = 2f;
    [SerializeField] private float fadeDuration = 0.3f;

    private readonly Queue<string> messageQueue = new Queue<string>();
    private bool isShowing = false;

    void Awake()
    {
        if (Instance == null) Instance = this;

        if (notificationText == null) notificationText = GetComponentInChildren<TMP_Text>(true);
        if (canvasGroup == null && !TryGetComponent(out canvasGroup)) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false; // chỉ là chữ, không chặn thao tác vuốt/bấm
        canvasGroup.interactable = false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void ShowLocalMessage(string message)
    {
        if (notificationText == null) return;

        messageQueue.Enqueue(message);
        if (!isShowing)
        {
            StartCoroutine(ProcessQueue());
        }
    }

    private IEnumerator ProcessQueue()
    {
        isShowing = true;

        while (messageQueue.Count > 0)
        {
            string message = messageQueue.Dequeue();
            notificationText.text = message;

            yield return StartCoroutine(Fade(0f, 1f, fadeDuration));
            yield return new WaitForSeconds(displayDuration);
            yield return StartCoroutine(Fade(1f, 0f, fadeDuration));
        }

        isShowing = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        canvasGroup.alpha = to;
    }
}
