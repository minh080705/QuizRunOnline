/// <summary>Mức độ khó, dùng cho cả câu hỏi và màn đua.</summary>
public enum Difficulty
{
    Easy = 0,
    Medium = 1,
    Hard = 2
}

/// <summary>
/// Cấu hình ván đấu do chủ phòng chọn ở LobbyScene, đọc lại trong RaceScene.
/// RoomManager chép giá trị đã đồng bộ vào đây trên mọi máy, nên RaceScene không cần tìm RoomManager.
/// HasValue = false khi mở thẳng RaceScene trong Editor: lúc đó các hệ thống giữ giá trị đặt sẵn trong scene/prefab.
/// </summary>
public static class MatchSettings
{
    public const int MinRaceLength = 800;
    public const int MaxRaceLength = 8000;
    public const int DefaultRaceLength = 3000;
    public const int RaceLengthStep = 100;

    // Số người tối đa một phòng. Đổi số này thì phải đổi cả [Capacity(3)] trong LeaderboardManager và RaceResultManager.
    public const int MaxPlayers = 3;

    /// <summary>Kẹp số người chơi vào [1, MaxPlayers].</summary>
    public static int ClampPlayers(int players)
    {
        if (players < 1) return 1;
        return players > MaxPlayers ? MaxPlayers : players;
    }

    public static bool HasValue { get; private set; }
    public static int RaceLength { get; private set; } = DefaultRaceLength;
    public static Difficulty QuestionDifficulty { get; private set; } = Difficulty.Medium;
    public static Difficulty TrackDifficulty { get; private set; } = Difficulty.Medium;

    public static void Set(int raceLength, Difficulty questionDifficulty, Difficulty trackDifficulty)
    {
        HasValue = true;
        RaceLength = ClampRaceLength(raceLength);
        QuestionDifficulty = questionDifficulty;
        TrackDifficulty = trackDifficulty;
    }

    public static void Clear()
    {
        HasValue = false;
        RaceLength = DefaultRaceLength;
        QuestionDifficulty = Difficulty.Medium;
        TrackDifficulty = Difficulty.Medium;
    }

    /// <summary>Kẹp vào [800, 8000] và làm tròn tới bội số 100 m.</summary>
    public static int ClampRaceLength(int meters)
    {
        int rounded = (meters + RaceLengthStep / 2) / RaceLengthStep * RaceLengthStep;
        if (rounded < MinRaceLength) return MinRaceLength;
        if (rounded > MaxRaceLength) return MaxRaceLength;
        return rounded;
    }
}
