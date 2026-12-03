using UnityEngine;

/// <summary>
/// Danh sách các buff có hiệu ứng hiện cho người chơi KHÁC thấy (xem PlayerNetworkState.ActiveBuffMask).
/// Asset nằm ở Resources/BuffCatalog nên mọi máy tự nạp, không cần gán tay vào prefab hay scene.
/// Vị trí trong danh sách là số bit trong ActiveBuffMask: mọi máy phải chạy cùng một bản build, và chỉ nên THÊM buff mới
/// vào cuối danh sách. Tối đa 32 buff. Buff không có trong danh sách vẫn chạy bình thường, chỉ người khác không thấy hiệu ứng.
/// </summary>
[CreateAssetMenu(fileName = "BuffCatalog", menuName = "Buffs/Buff Catalog")]
public class BuffCatalog : ScriptableObject
{
    public const int MaxBuffs = 32;
    private const string ResourcePath = "BuffCatalog";

    [SerializeField] private Buff[] buffs;

    private static BuffCatalog instance;

    /// <summary>Asset trong Resources; null (kèm cảnh báo) nếu chưa có.</summary>
    public static BuffCatalog Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<BuffCatalog>(ResourcePath);
                if (instance == null)
                    Debug.LogWarning($"[BuffCatalog] Không tìm thấy Resources/{ResourcePath}: người chơi khác sẽ không thấy hiệu ứng buff.");
            }
            return instance;
        }
    }

    /// <summary>Vị trí của buff trong danh sách, -1 nếu không có hoặc vượt quá MaxBuffs.</summary>
    public int IndexOf(Buff buff)
    {
        if (buffs == null || buff == null) return -1;
        int index = System.Array.IndexOf(buffs, buff);
        return index < MaxBuffs ? index : -1;
    }

    public Buff Get(int index)
    {
        return buffs != null && index >= 0 && index < buffs.Length ? buffs[index] : null;
    }
}
