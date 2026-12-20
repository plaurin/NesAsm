using System.Text.Json.Serialization;

namespace NesAsm.RetroAchievements.Models;

public interface IConnectApiResponse
{
    bool Success { get; }
}

public sealed class ConnectSessionResponse : IConnectApiResponse
{
    [JsonPropertyName("Success")]
    public bool Success { get; init; }

    [JsonPropertyName("HardcoreUnlocks")]
    public List<ConnectUnlock>? HardcoreUnlocks { get; init; }

    [JsonPropertyName("ServerNow")]
    public long? ServerNow { get; init; }
}

public sealed class ConnectUnlock
{
    [JsonPropertyName("ID")]
    public int Id { get; init; }

    [JsonPropertyName("When")]
    public long When { get; init; }
}

public sealed class ConnectPingResponse : IConnectApiResponse
{
    [JsonPropertyName("Success")]
    public bool Success { get; init; }
}

public sealed class ConnectAwardAchievementResponse : IConnectApiResponse
{
    [JsonPropertyName("Success")]
    public bool Success { get; init; }

    [JsonPropertyName("AchievementsRemaining")]
    public int? AchievementsRemaining { get; init; }

    [JsonPropertyName("Score")]
    public int? Score { get; init; }

    [JsonPropertyName("SoftcoreScore")]
    public int? SoftcoreScore { get; init; }

    [JsonPropertyName("AchievementID")]
    public int? AchievementId { get; init; }
}

public sealed class ConnectAwardAchievementsResponse : IConnectApiResponse
{
    [JsonPropertyName("Success")]
    public bool Success { get; init; }

    [JsonPropertyName("Score")]
    public int? Score { get; init; }

    [JsonPropertyName("SoftcoreScore")]
    public int? SoftcoreScore { get; init; }

    [JsonPropertyName("ExistingIDs")]
    public List<int>? ExistingIds { get; init; }

    [JsonPropertyName("SuccessfulIDs")]
    public List<int>? SuccessfulIds { get; init; }
}
