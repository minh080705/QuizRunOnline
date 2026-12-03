using Fusion;
using UnityEngine;

/// <summary>
/// Đồng bộ trạng thái animation của nhân vật qua mạng (Shared mode).
/// Chủ sở hữu (StateAuthority) ghi trạng thái; các máy khác (proxy) đọc và điều khiển Animator của bản proxy.
/// Thêm vào cùng prefab với PlayerStats (cùng NetworkObject).
/// </summary>
public class PlayerNetworkState : NetworkBehaviour
{
    [SerializeField] private PlayerAnimation playerAnimation;
    [SerializeField] private PlayerStats stats;
    [SerializeField] private PlayerJump playerJump;

    [Header("Bù độ trễ proxy (chỉ hiển thị, xem ProxyLagCompensator)")]
    [SerializeField] private bool proxyLeadEnabled = false;
    [Tooltip("Hệ số nhân với (RTT_mình + RTT_họ)/2. GetPlayerRtt gồm cả thời gian xử lý nên < 1.")]
    [SerializeField, Range(0f, 1.5f)] private float latencyScale = 0.9f;
    [Tooltip("Bù cố định cho bộ đệm nội suy của Fusion (giây). Chọn theo số đo.")]
    [SerializeField] private float baseLead = 0.1f;
    [Tooltip("Trần thời gian bù (giây), chặn proxy chạy lố khi người đó dừng đột ngột.")]
    [SerializeField] private float maxLead = 0.25f;
    [SerializeField] private float leadSmoothTime = 0.15f;
    [Tooltip("In log ping / lead / offset của từng proxy mỗi giây, để hiệu chỉnh. Tắt khi xong.")]
    [SerializeField] private bool debugProxyLead = false;

    private const float PingPublishInterval = 0.5f;
    private float pingPublishTimer;

    [Networked] public float Speed { get; set; }
    /// <summary>RTT (ms, làm tròn 10 ms) do chủ nhân vật tự đăng. Máy khác không đọc được ping của người khác, nên phải đi đường này.</summary>
    [Networked] public int PingMs { get; set; }
    [Networked] public NetworkBool IsJumping { get; set; }
    [Networked] public NetworkBool IsDead { get; set; }
    /// <summary>Đang ăn mừng trên bục (hạng 1): máy khác chạy animation Happy cho bản proxy.</summary>
    [Networked] public NetworkBool IsCelebrating { get; set; }

    /// <summary>
    /// Buff đang có hiệu lực: bit i bật = buff thứ i trong BuffCatalog (khiên, tăng tốc, nam châm...). Chủ nhân vật ghi
    /// (qua PlayerBuffManager), máy khác đọc để hiện hiệu ứng buff trên bản proxy. Người vào sau cũng thấy vì nằm trong
    /// trạng thái mạng.
    /// </summary>
    [Networked] public int ActiveBuffMask { get; set; }

    // Bộ đếm tăng mỗi lần kích hoạt: proxy so với lần trước để bắn trigger đúng 1 lần, kể cả khi rớt gói tin.
    [Networked] public int JumpCount { get; set; }
    [Networked] public int SlideCount { get; set; }

    private int lastJumpCount;
    private int lastSlideCount;
    private bool deathPlayed;
    private bool celebrationPlayed;

    // Proxy: hiệu ứng buff đang hiện, theo bit của ActiveBuffMask.
    private int shownBuffMask;
    private readonly GameObject[] buffVisuals = new GameObject[BuffCatalog.MaxBuffs];

    public override void Spawned()
    {
        if (playerAnimation == null) playerAnimation = GetComponentInChildren<PlayerAnimation>();
        if (stats == null) stats = GetComponentInParent<PlayerStats>();
        if (playerJump == null) playerJump = GetComponentInChildren<PlayerJump>();

        // Proxy: Animator do dữ liệu mạng điều khiển, PlayerAnimation không tự đọc PlayerStats (moveSpeed của proxy luôn 0).
        if (!Object.HasStateAuthority && playerAnimation != null)
            playerAnimation.DrivenRemotely = true;

        // Proxy: bù độ trễ hiển thị theo ping. Gắn runtime nên không phải sửa prefab.
        if (!Object.HasStateAuthority && proxyLeadEnabled && !TryGetComponent<ProxyLagCompensator>(out _))
        {
            var compensator = gameObject.AddComponent<ProxyLagCompensator>();
            compensator.Init(this, latencyScale, baseLead, maxLead, leadSmoothTime, debugProxyLead);
        }

        // Người vào sau không phát lại các lần nhảy/trượt đã xảy ra.
        lastJumpCount = JumpCount;
        lastSlideCount = SlideCount;

        // Còn hiệu ứng buff thì Render tạo lại (người vào sau thấy buff đang bật của người khác).
        shownBuffMask = 0;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        ClearBuffVisuals();
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority) return;

        if (stats != null) Speed = stats.moveSpeed;
        IsJumping = playerJump != null && playerJump.IsJumping;

        // Đăng RTT của máy mình ~2 lần/giây, làm tròn 10 ms để giá trị ít đổi (biến mạng chỉ gửi khi thay đổi).
        pingPublishTimer -= Runner.DeltaTime;
        if (pingPublishTimer <= 0f)
        {
            pingPublishTimer = PingPublishInterval;
            PingMs = Mathf.RoundToInt((float)Runner.GetPlayerRtt(Runner.LocalPlayer) * 100f) * 10;
        }
    }

    public override void Render()
    {
        if (Object.HasStateAuthority) return;

        if (ActiveBuffMask != shownBuffMask) UpdateBuffVisuals();

        if (playerAnimation == null) return;

        if (JumpCount != lastJumpCount)
        {
            lastJumpCount = JumpCount;
            playerAnimation.TriggerJump();
        }

        if (SlideCount != lastSlideCount)
        {
            lastSlideCount = SlideCount;
            playerAnimation.TriggerSlide();
        }

        if (IsDead && !deathPlayed)
        {
            deathPlayed = true;
            playerAnimation.TriggerDeath();
        }
        else if (!IsDead && deathPlayed)
        {
            // Chủ sở hữu vừa hồi sinh: đưa Animator của bản proxy về chạy lại.
            deathPlayed = false;
            playerAnimation.ResetDeath();
        }

        // Hạng 1 lên bục: chạy Happy đúng một lần (người vào sau khi đã ăn mừng cũng thấy vì cờ nằm trong trạng thái mạng).
        if (IsCelebrating && !celebrationPlayed)
        {
            celebrationPlayed = true;
            playerAnimation.PlayHappy();
        }
        else if (!IsCelebrating)
        {
            celebrationPlayed = false;
        }

        playerAnimation.UpdateMovement(Speed, !IsJumping);
    }

    /// <summary>Chủ nhân vật báo buff vừa bật (stack 0 -> 1) hoặc vừa hết hẳn. Buff không có trong BuffCatalog thì bỏ qua.</summary>
    public void NotifyBuffActive(Buff buff, bool active)
    {
        // Coroutine hết hạn buff có thể chạy lúc nhân vật đã despawn: khi đó không ghi biến mạng được nữa.
        if (Object == null || !Object.IsValid || !Object.HasStateAuthority) return;

        BuffCatalog catalog = BuffCatalog.Instance;
        int index = catalog != null ? catalog.IndexOf(buff) : -1;
        if (index < 0) return;

        int bit = 1 << index;
        ActiveBuffMask = active ? ActiveBuffMask | bit : ActiveBuffMask & ~bit;
    }

    // Proxy: chỉ chạy khi ActiveBuffMask đổi. Tạo hiệu ứng cho buff vừa bật, hủy hiệu ứng của buff vừa tắt.
    private void UpdateBuffVisuals()
    {
        int mask = ActiveBuffMask;
        int changed = mask ^ shownBuffMask;
        shownBuffMask = mask;

        BuffCatalog catalog = BuffCatalog.Instance;
        Transform parent = stats != null ? stats.transform : transform; // cùng chỗ PlayerBuffManager gắn hiệu ứng

        for (int i = 0; i < BuffCatalog.MaxBuffs; i++)
        {
            int bit = 1 << i;
            if ((changed & bit) == 0) continue;

            if ((mask & bit) != 0)
            {
                Buff buff = catalog != null ? catalog.Get(i) : null;
                if (buff != null && buffVisuals[i] == null) buffVisuals[i] = buff.CreateRemoteVisual(parent);
            }
            else if (buffVisuals[i] != null)
            {
                Destroy(buffVisuals[i]);
                buffVisuals[i] = null;
            }
        }
    }

    private void ClearBuffVisuals()
    {
        for (int i = 0; i < buffVisuals.Length; i++)
        {
            if (buffVisuals[i] != null) Destroy(buffVisuals[i]);
            buffVisuals[i] = null;
        }
        shownBuffMask = 0;
    }

    public void NotifyJump() { if (Object.HasStateAuthority) JumpCount++; }
    public void NotifySlide() { if (Object.HasStateAuthority) SlideCount++; }
    public void NotifyDead() { if (Object.HasStateAuthority) IsDead = true; }
    public void NotifyRevived() { if (Object.HasStateAuthority) IsDead = false; }
    public void NotifyCelebrate(bool celebrating) { if (Object.HasStateAuthority) IsCelebrating = celebrating; }
}
