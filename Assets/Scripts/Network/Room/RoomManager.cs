using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RoomManager : NetworkBehaviour
{
    public static RoomManager Instance { get; private set; }

    // Cấu hình ván đấu: chỉ chủ phòng (StateAuthority của RoomManager) ghi, mọi máy đọc.
    [Networked] public int RaceLength { get; private set; }
    [Networked] public Difficulty QuestionDifficulty { get; private set; }
    [Networked] public Difficulty TrackDifficulty { get; private set; }

    /// <summary>Máy này được sửa cấu hình ván đấu hay không.</summary>
    public bool CanEditSettings => Object != null && Object.IsValid && Object.HasStateAuthority;

    private Dictionary<PlayerRef, PlayerRoomData> _players = new();
    private bool _sceneLoadRequested;

    public override void Spawned()
    {
        Instance = this;

        // RaceLength = 0 nghĩa là chưa khởi tạo (không ghi đè khi quyền ghi chuyển sang máy khác).
        if (Object.HasStateAuthority && RaceLength == 0)
        {
            RaceLength = MatchSettings.DefaultRaceLength;
            QuestionDifficulty = Difficulty.Medium;
            TrackDifficulty = Difficulty.Medium;
        }

        SyncMatchSettings();
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Instance == this) Instance = null;
    }

    public override void Render()
    {
        SyncMatchSettings();
    }

    public void SetRaceLength(int meters)
    {
        if (!CanEditSettings) return;
        RaceLength = MatchSettings.ClampRaceLength(meters);
    }

    public void SetQuestionDifficulty(Difficulty difficulty)
    {
        if (!CanEditSettings) return;
        QuestionDifficulty = difficulty;
    }

    public void SetTrackDifficulty(Difficulty difficulty)
    {
        if (!CanEditSettings) return;
        TrackDifficulty = difficulty;
    }

    // Chép giá trị đã đồng bộ ra MatchSettings (static) để RaceScene đọc được kể cả khi RoomManager không còn.
    private void SyncMatchSettings()
    {
        if (RaceLength <= 0) return;
        MatchSettings.Set(RaceLength, QuestionDifficulty, TrackDifficulty);
    }

    void Update()
    {
        if (_sceneLoadRequested || Runner == null || !Runner.IsSharedModeMasterClient) return;

        var allPlayers = FindObjectsOfType<PlayerRoomData>();
        if (allPlayers.Length == 0) return;

        bool allReady = true;
        foreach (var p in allPlayers)
            if (!p.IsReady) { allReady = false; break; }

        if (allReady)
        {
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (path.Contains(SceneNames.Race))
                {
                    _sceneLoadRequested = true; // chỉ gọi LoadScene một lần
                    // Khóa phòng: không ai vào giữa trận (bảng xếp hạng chỉ có MatchSettings.MaxPlayers chỗ, giữ cả người đã rời).
                    Runner.SessionInfo.IsOpen = false;
                    Runner.LoadScene(SceneRef.FromIndex(i));
                    return;
                }
            }

            Debug.LogError("Không tìm thấy RaceScene trong Build Settings!");
        }
    }
}
