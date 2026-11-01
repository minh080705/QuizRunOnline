using System.Collections.Generic;
using Fusion;
using UnityEngine;

/// <summary>
/// Gắn lên mỗi chướng ngại vật chứa câu hỏi: phát hiện va chạm với nhân vật của máy này và nhờ QuestionManager hiển thị câu hỏi.
/// Câu hỏi được sinh thành hàng phủ cả các làn (SpawnPlanner): chạm một câu thì các câu còn lại cùng hàng biến mất;
/// vượt qua hàng mà không chạm câu nào (nhảy/trượt qua) thì câu ở làn gần nhất tự hiện, nên người chơi bắt buộc trả lời một câu.
/// </summary>
public class QuestionTrigger : MonoBehaviour
{
    [Tooltip("Loại câu hỏi prefab này hỏi: Math = toán, English = tiếng Anh, Any = trộn cả hai.")]
    [SerializeField] private QuestionCategory category = QuestionCategory.Any;

    [Tooltip("Người chơi đã vượt qua vùng trigger chừng này mét mà chưa chạm câu nào của hàng thì câu hỏi tự hiện.")]
    [SerializeField] private float forceAfterPassMeters = 1f;

    public QuestionCategory Category => category;

    // Các câu hỏi đang có trên máy này, để tìm câu cùng hàng (cùng Z).
    private static readonly List<QuestionTrigger> active = new List<QuestionTrigger>();
    private const float SameRowTolerance = 1f;
    private const float MaxForceDistance = 20f;

    private bool isTriggered = false;
    private float passZ; // Z mà người chơi vượt qua thì coi như đã bỏ qua hàng này

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    private void Start()
    {
        // Lấy mép sau của vùng trigger (trigger nằm lệch phía trước gốc prefab).
        float backZ = transform.position.z;
        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger) backZ = Mathf.Max(backZ, c.bounds.max.z);
        }
        passZ = backZ + forceAfterPassMeters;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        // Chỉ nhân vật do CHÍNH máy này điều khiển mới được kích hoạt câu hỏi.
        // Bản proxy của người chơi khác (được Fusion replicate sang) cũng mang tag "Player",
        // nếu không lọc thì họ chạm trigger sẽ bật câu hỏi trên màn hình của mình.
        NetworkObject playerObject = other.GetComponentInParent<NetworkObject>();
        if (playerObject == null || !playerObject.HasStateAuthority)
            return;

        // Truyền object gốc của nhân vật (có PlayerStats), không phải Hitbox con.
        TryShow(playerObject.gameObject);
    }

    // Bắt buộc chọn: người chơi đã qua hàng mà chưa chạm câu nào thì câu ở làn gần họ nhất tự hiện.
    private void Update()
    {
        if (isTriggered) return;

        PlayerContext context = PlayerContext.Instance;
        if (context == null || context.LocalPlayer == null || context.LocalStats == null) return;

        PlayerStats stats = context.LocalStats;
        if (stats.isDead || stats.hasFinishedRace || stats.IsEliminated) return;

        // Chỉ tính khi vừa vượt qua: hàng được dựng lại ở xa phía sau (vd. tâm thế giới đổi qua lại) thì bỏ qua.
        Vector3 playerPos = context.LocalPlayer.position;
        if (playerPos.z < passZ || playerPos.z > passZ + MaxForceDistance || !IsClosestInRow(playerPos.x)) return;

        TryShow(stats.gameObject);
    }

    private void TryShow(GameObject playerObj)
    {
        if (isTriggered)
            return;

        if (QuestionManager.Instance == null)
        {
            Debug.LogError("Không tìm thấy QuestionManager.Instance trong scene.");
            return;
        }

        // Chỉ khóa trigger nếu Manager thực sự chấp nhận hiển thị câu hỏi.
        // Nếu đang có câu hỏi khác chưa trả lời, Manager trả về false
        // -> trigger này KHÔNG bị khóa, player có thể chạm lại sau để hỏi tiếp.
        bool accepted = QuestionManager.Instance.ShowQuestion(this, playerObj);

        if (accepted)
        {
            isTriggered = true;
            RemoveOthersInRow();
        }
    }

    private bool IsClosestInRow(float playerX)
    {
        float myDistance = Mathf.Abs(transform.position.x - playerX);
        for (int i = 0; i < active.Count; i++)
        {
            QuestionTrigger other = active[i];
            if (other == this || !IsSameRow(other)) continue;
            if (Mathf.Abs(other.transform.position.x - playerX) < myDistance) return false;
        }
        return true;
    }

    // Đã chọn câu này: các câu còn lại của hàng biến mất để không chạm thêm khi người chơi chạy tiếp hoặc đổi làn.
    private void RemoveOthersInRow()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            QuestionTrigger other = active[i];
            if (other == this || !IsSameRow(other)) continue;

            other.isTriggered = true;
            Destroy(other.gameObject);
        }
    }

    private bool IsSameRow(QuestionTrigger other)
    {
        return Mathf.Abs(other.transform.position.z - transform.position.z) < SameRowTolerance;
    }

    // Được QuestionManager gọi ngược lại sau khi trả lời xong (đúng, sai hoặc hết giờ).
    // Câu hỏi là object CỤC BỘ của máy này và chỉ nhân vật của chính mình mới kích hoạt được (xem OnTriggerEnter),
    // nên ẩn ở đây chỉ ẩn bản trên máy mình; người chơi khác vẫn thấy câu hỏi của họ.

    public void OnAnsweredCorrectly()
    {
        HideAfterAnswer();
    }

    public void OnAnsweredWrong()
    {
        HideAfterAnswer();
    }

    private void HideAfterAnswer()
    {
        Destroy(gameObject);
    }
}
