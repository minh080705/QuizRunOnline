using UnityEngine;

public abstract class Buff : ScriptableObject
{
    [Header("Thông tin Buff")]
    public float buffDuration = 5f;
    public Sprite icon;
    public int maxStack = 3;

    [Header("Effect")]
    public GameObject buffEffectPrefab;

    // Gọi đúng 1 lần lúc buff bắt đầu áp dụng (từ 0 lên 1 stack)
    public abstract void OnFirstApplied(PlayerStats player, BuffContext context);

    // Gọi mỗi khi số stack thay đổi (tăng lúc nhặt thêm, giảm lúc hết hạn)
    public abstract void OnStackChanged(PlayerStats player, int currentStack, BuffContext context);

    /// <summary>
    /// Tạo hiệu ứng của buff trên nhân vật của người chơi KHÁC (proxy), khi PlayerNetworkState thấy buff này đang bật.
    /// Mặc định giống PlayerBuffManager: buffEffectPrefab làm con của nhân vật, đặt ở chân. Trả về null nếu không có hiệu ứng.
    /// Buff nào có hiệu ứng riêng (vd. model nam châm của CoinBuff) thì override.
    /// </summary>
    public virtual GameObject CreateRemoteVisual(Transform player)
    {
        if (buffEffectPrefab == null) return null;
        return Instantiate(buffEffectPrefab, player.position, Quaternion.identity, player);
    }

    // Tiện ích cho item/UI: áp buff lên nhân vật.
    public void ApplyBuff(PlayerStats targetPlayer)
    {
        if (!targetPlayer.Object.HasStateAuthority) return;

        var manager = targetPlayer.GetComponent<PlayerBuffManager>();
        if (manager != null) manager.ApplyStack(this);
    }
}

