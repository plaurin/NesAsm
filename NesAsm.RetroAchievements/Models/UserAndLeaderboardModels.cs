using System.Text.Json.Serialization;

namespace NesAsm.RetroAchievements.Models;

public sealed class UserProfile
{
    [JsonPropertyName("User")]
    public string? User { get; init; }

    [JsonPropertyName("ULID")]
    public string? Ulid { get; init; }

    [JsonPropertyName("UserPic")]
    public string? UserPic { get; init; }

    [JsonPropertyName("MemberSince")]
    public string? MemberSince { get; init; }

    [JsonPropertyName("RichPresenceMsg")]
    public string? RichPresenceMessage { get; init; }

    [JsonPropertyName("LastGameID")]
    public int? LastGameId { get; init; }

    [JsonPropertyName("ContribCount")]
    public int? ContributionCount { get; init; }

    [JsonPropertyName("ContribYield")]
    public int? ContributionYield { get; init; }

    [JsonPropertyName("TotalPoints")]
    public int? TotalPoints { get; init; }

    [JsonPropertyName("TotalSoftcorePoints")]
    public int? TotalSoftcorePoints { get; init; }

    [JsonPropertyName("TotalTruePoints")]
    public int? TotalTruePoints { get; init; }

    [JsonPropertyName("Permissions")]
    public int? Permissions { get; init; }

    [JsonPropertyName("Untracked")]
    public int? Untracked { get; init; }

    [JsonPropertyName("ID")]
    public int Id { get; init; }

    [JsonPropertyName("UserWallActive")]
    public int? UserWallActive { get; init; }

    [JsonPropertyName("Motto")]
    public string? Motto { get; init; }
}

public sealed class GameLeaderboardList
{
    [JsonPropertyName("Count")]
    public int Count { get; init; }

    [JsonPropertyName("Total")]
    public int Total { get; init; }

    [JsonPropertyName("Results")]
    public List<GameLeaderboard>? Results { get; init; }
}

public sealed class GameLeaderboard
{
    [JsonPropertyName("ID")]
    public int Id { get; init; }

    [JsonPropertyName("RankAsc")]
    public bool RankAscending { get; init; }

    [JsonPropertyName("Title")]
    public string? Title { get; init; }

    [JsonPropertyName("Description")]
    public string? Description { get; init; }

    [JsonPropertyName("Format")]
    public string? Format { get; init; }

    [JsonPropertyName("Author")]
    public string? Author { get; init; }

    [JsonPropertyName("AuthorULID")]
    public string? AuthorUlid { get; init; }

    [JsonPropertyName("TopEntry")]
    public LeaderboardEntry? TopEntry { get; init; }

    [JsonPropertyName("UserEntry")]
    public LeaderboardEntry? UserEntry { get; init; }
}

public sealed class LeaderboardEntryList
{
    [JsonPropertyName("Count")]
    public int Count { get; init; }

    [JsonPropertyName("Total")]
    public int Total { get; init; }

    [JsonPropertyName("Results")]
    public List<LeaderboardEntry>? Results { get; init; }
}

public sealed class LeaderboardEntry
{
    [JsonPropertyName("Rank")]
    public int? Rank { get; init; }

    [JsonPropertyName("User")]
    public string? User { get; init; }

    [JsonPropertyName("ULID")]
    public string? Ulid { get; init; }

    [JsonPropertyName("Score")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long? Score { get; init; }

    [JsonPropertyName("FormattedScore")]
    public string? FormattedScore { get; init; }

    [JsonPropertyName("DateSubmitted")]
    public string? DateSubmitted { get; init; }

    [JsonPropertyName("DateUpdated")]
    public string? DateUpdated { get; init; }
}

public sealed class UserGameLeaderboardList
{
    [JsonPropertyName("Count")]
    public int Count { get; init; }

    [JsonPropertyName("Total")]
    public int Total { get; init; }

    [JsonPropertyName("Results")]
    public List<GameLeaderboard>? Results { get; init; }
}
