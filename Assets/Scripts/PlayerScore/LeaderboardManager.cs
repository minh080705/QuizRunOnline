using System.Collections.Generic;
using Fusion;
using UnityEngine;

/// <summary>
/// NetworkObject duy nhất tổng hợp số liệu của mọi người chơi (điểm, xu, số lần chết, tên) trong một NetworkDictionary.
/// Các máy báo số liệu qua RPC, chỉ StateAuthority (Master) ghi, Fusion đồng bộ xuống các máy còn lại.
/// Mỗi người một struct nên các chỉ số luôn được cập nhật cùng lúc. Đặt sẵn trong RaceScene.
///
/// Người rời trận vẫn giữ dòng của mình (điểm lúc rời) nhưng được đánh dấu HasLeft: xếp sau mọi người còn trong trận
/// và không được lên bục. Master đánh dấu trong PlayerLeft; Master rời thì máy nhận quyền Master đánh dấu bù
/// trong StateAuthorityChanged (lúc PlayerLeft chạy, máy đó có thể chưa có quyền ghi).
/// </summary>
public class LeaderboardManager : NetworkBehaviour, IPlayerLeft, IStateAuthorityChanged
{
    public static LeaderboardManager Instance { get; private set; }

    // Capacity = MatchSettings.MaxPlayers. Đủ chỗ cho cả người đã rời vì phòng bị khóa khi vào đua (RoomManager), không ai vào thay.
    [Networked, Capacity(3)]
    private NetworkDictionary<PlayerRef, PlayerRaceEntry> Entries => default;

    public override void Spawned()
    {
        Instance = this;
    }

    private static string LocalDisplayName(PlayerRef me)
    {
        UserProfile profile = UserProfileService.Instance != null ? UserProfileService.Instance.Current : null;
        string name = profile != null ? profile.characterName : null;
        if (string.IsNullOrEmpty(name)) name = $"Player {me.PlayerId}";
        return name.Length > 16 ? name.Substring(0, 16) : name; // khớp giới hạn tên ở lobby
    }

    public string GetName(PlayerRef player)
    {
        return Entries.TryGet(player, out var entry) ? entry.Name.ToString() : $"Player {player.PlayerId}";
    }

    /// <summary>Tên đã được người chơi này báo lên bảng chung; false nếu họ chưa báo lần nào.</summary>
    public bool TryGetName(PlayerRef player, out string name)
    {
        if (Entries.TryGet(player, out var entry))
        {
            name = entry.Name.ToString();
            return true;
        }

        name = null;
        return false;
    }

    private void OnDisable()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Gọi hàm này từ máy local mỗi khi số liệu của player
    /// TRÊN MÁY ĐÓ thay đổi. Bên trong sẽ tự gửi RPC lên StateAuthority.
    /// </summary>
    public void ReportStats(int totalScore, int coins, int deaths)
    {
        RPC_ReportStats(Runner.LocalPlayer, totalScore, coins, deaths, LocalDisplayName(Runner.LocalPlayer));
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_ReportStats(PlayerRef player, int totalScore, int coins, int deaths, string displayName)
    {
        // Giữ cờ đã rời nếu có (RPC gửi ngay trước lúc rời có thể tới sau khi đã đánh dấu).
        bool hasLeft = Entries.TryGet(player, out var old) && old.HasLeft;

        Entries.Set(player, new PlayerRaceEntry
        {
            Score = totalScore,
            Coins = coins,
            Deaths = deaths,
            Name = displayName,
            HasLeft = hasLeft,
        });
    }

    public void PlayerLeft(PlayerRef player)
    {
        if (Object.HasStateAuthority) MarkMissingPlayersLeft(player);
    }

    public void StateAuthorityChanged()
    {
        if (Object.HasStateAuthority) MarkMissingPlayersLeft(default);
    }

    /// <summary>Đánh dấu đã rời cho người vừa rời (justLeft) và mọi người không còn trong phòng.</summary>
    private void MarkMissingPlayersLeft(PlayerRef justLeft)
    {
        var missing = new List<PlayerRef>();
        foreach (var kvp in Entries)
        {
            if (kvp.Value.HasLeft) continue;
            if (kvp.Key == justLeft || !IsInRoom(kvp.Key)) missing.Add(kvp.Key);
        }

        // Sửa sau khi duyệt xong: không ghi vào dictionary đang duyệt.
        foreach (PlayerRef p in missing)
        {
            PlayerRaceEntry entry = Entries[p];
            entry.HasLeft = true;
            Entries.Set(p, entry);
        }
    }

    private bool IsInRoom(PlayerRef player)
    {
        foreach (PlayerRef p in Runner.ActivePlayers)
            if (p == player) return true;
        return false;
    }

    /// <summary>
    /// Tên hiển thị của người đã rời trận: chữ xám kèm biểu tượng ngắt kết nối (🔌, lấy từ font emoji dự phòng) thay cho chữ "(Đã rời)"
    /// để tên không bị dài. Dùng rich text của TMP nên ô chữ cần bật Rich Text (mặc định đã bật).
    /// </summary>
    public static string FormatLeftName(string name) => $"<color=#9A9A9A>{name} 🔌</color>";

    /// <summary>Người này đã rời trận chưa (false nếu chưa có dòng nào).</summary>
    public bool HasLeft(PlayerRef player)
    {
        return Entries.TryGet(player, out var entry) && entry.HasLeft;
    }

    /// <summary>
    /// Danh sách theo điểm giảm dần, người đã rời xếp sau mọi người còn trong trận; hòa điểm xếp theo PlayerId
    /// để thứ tự giống nhau trên mọi máy. Bục nhận giải dùng GetSortedActiveScores (bỏ người đã rời).
    /// </summary>
    public List<LeaderboardEntry> GetSortedScores()
    {
        var result = new List<LeaderboardEntry>();

        foreach (var kvp in Entries)
        {
            result.Add(new LeaderboardEntry
            {
                Player = kvp.Key,
                Score = kvp.Value.Score,
                Coins = kvp.Value.Coins,
                Deaths = kvp.Value.Deaths,
                Name = kvp.Value.Name.ToString(),
                HasLeft = kvp.Value.HasLeft,
            });
        }

        result.Sort((a, b) =>
        {
            if (a.HasLeft != b.HasLeft) return a.HasLeft ? 1 : -1;
            int byScore = b.Score.CompareTo(a.Score);
            return byScore != 0 ? byScore : a.Player.PlayerId.CompareTo(b.Player.PlayerId);
        });
        return result;
    }

    /// <summary>Như GetSortedScores nhưng chỉ gồm người còn trong trận (dùng để xếp bục).</summary>
    public List<LeaderboardEntry> GetSortedActiveScores()
    {
        List<LeaderboardEntry> result = GetSortedScores();
        result.RemoveAll(e => e.HasLeft);
        return result;
    }
}

/// <summary>Số liệu của 1 người chơi, nằm trong NetworkDictionary của LeaderboardManager.</summary>
public struct PlayerRaceEntry : INetworkStruct
{
    public int Score;
    public int Coins;
    public int Deaths;
    public NetworkString<_16> Name;
    public NetworkBool HasLeft; // đã rời trận: giữ điểm lúc rời, xếp cuối bảng, không lên bục
}

/// <summary>
/// 1 dòng dữ liệu trong bảng xếp hạng / bảng tổng kết - tách riêng khỏi PlayerRef thô để UI dễ dùng hơn.
/// </summary>
public struct LeaderboardEntry
{
    public PlayerRef Player;
    public int Score;
    public int Coins;
    public int Deaths;
    public string Name;
    public bool HasLeft;
}
