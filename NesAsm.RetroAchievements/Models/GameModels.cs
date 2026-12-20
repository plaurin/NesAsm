using System.Text.Json;
using System.Text.Json.Serialization;

namespace NesAsm.RetroAchievements.Models;

public class GameSummary
{
    [JsonPropertyName("Title")]
    public string? Title { get; init; }

    [JsonPropertyName("GameTitle")]
    public string? GameTitle { get; init; }

    [JsonPropertyName("ConsoleID")]
    public int? ConsoleId { get; init; }

    [JsonPropertyName("ConsoleName")]
    public string? ConsoleName { get; init; }

    [JsonPropertyName("Console")]
    public string? Console { get; init; }

    [JsonPropertyName("ForumTopicID")]
    public int? ForumTopicId { get; init; }

    [JsonPropertyName("GameIcon")]
    public string? GameIcon { get; init; }

    [JsonPropertyName("ImageIcon")]
    public string? ImageIcon { get; init; }

    [JsonPropertyName("ImageTitle")]
    public string? ImageTitle { get; init; }

    [JsonPropertyName("ImageIngame")]
    public string? ImageIngame { get; init; }

    [JsonPropertyName("ImageBoxArt")]
    public string? ImageBoxArt { get; init; }

    [JsonPropertyName("Publisher")]
    public string? Publisher { get; init; }

    [JsonPropertyName("Developer")]
    public string? Developer { get; init; }

    [JsonPropertyName("Genre")]
    public string? Genre { get; init; }

    [JsonPropertyName("Released")]
    public string? Released { get; init; }

    [JsonPropertyName("ReleasedAtGranularity")]
    public string? ReleasedAtGranularity { get; init; }
}

public class GameExtended : GameSummary
{
    [JsonPropertyName("ID")]
    public int Id { get; init; }

    [JsonPropertyName("Flags")]
    public int? Flags { get; init; }

    [JsonPropertyName("RichPresencePatch")]
    public string? RichPresencePatch { get; init; }

    [JsonPropertyName("GuideURL")]
    public string? GuideUrl { get; init; }

    [JsonPropertyName("ParentGameID")]
    public int? ParentGameId { get; init; }

    [JsonPropertyName("NumDistinctPlayers")]
    public int? NumDistinctPlayers { get; init; }

    [JsonPropertyName("NumAchievements")]
    public int? NumAchievements { get; init; }

    [JsonPropertyName("Achievements")]
    public Dictionary<int, Achievement>? Achievements { get; init; }

    [JsonPropertyName("Claims")]
    public List<JsonElement>? Claims { get; init; }

    [JsonPropertyName("NumDistinctPlayersCasual")]
    public int? NumDistinctPlayersCasual { get; init; }

    [JsonPropertyName("NumDistinctPlayersHardcore")]
    public int? NumDistinctPlayersHardcore { get; init; }
}

public sealed class GameWithUserProgress : GameExtended
{
    [JsonPropertyName("NumAwardedToUser")]
    public int? NumAwardedToUser { get; init; }

    [JsonPropertyName("NumAwardedToUserHardcore")]
    public int? NumAwardedToUserHardcore { get; init; }

    [JsonPropertyName("UserCompletion")]
    public string? UserCompletion { get; init; }

    [JsonPropertyName("UserCompletionHardcore")]
    public string? UserCompletionHardcore { get; init; }

    [JsonPropertyName("UserTotalPlaytime")]
    public int? UserTotalPlaytime { get; init; }

    [JsonPropertyName("HighestAwardKind")]
    public string? HighestAwardKind { get; init; }

    [JsonPropertyName("HighestAwardDate")]
    public string? HighestAwardDate { get; init; }
}

public sealed class Achievement
{
    [JsonPropertyName("ID")]
    public int Id { get; init; }

    [JsonPropertyName("Title")]
    public string? Title { get; init; }

    [JsonPropertyName("Description")]
    public string? Description { get; init; }

    [JsonPropertyName("Points")]
    public int? Points { get; init; }

    [JsonPropertyName("TrueRatio")]
    public int? TrueRatio { get; init; }

    [JsonPropertyName("Author")]
    public string? Author { get; init; }

    [JsonPropertyName("AuthorULID")]
    public string? AuthorUlid { get; init; }

    [JsonPropertyName("DateModified")]
    public string? DateModified { get; init; }

    [JsonPropertyName("DateCreated")]
    public string? DateCreated { get; init; }

    [JsonPropertyName("BadgeName")]
    public string? BadgeName { get; init; }

    [JsonPropertyName("DisplayOrder")]
    public int? DisplayOrder { get; init; }

    [JsonPropertyName("MemAddr")]
    public string? MemAddr { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("DateEarned")]
    public string? DateEarned { get; init; }

    [JsonPropertyName("DateEarnedHardcore")]
    public string? DateEarnedHardcore { get; init; }

    [JsonPropertyName("NumAwarded")]
    public int? NumAwarded { get; init; }

    [JsonPropertyName("NumAwardedHardcore")]
    public int? NumAwardedHardcore { get; init; }
}

public sealed class GameHashList
{
    [JsonPropertyName("Results")]
    public List<GameHash>? Results { get; init; }
}

public sealed class GameHash
{
    [JsonPropertyName("MD5")]
    public string? Md5 { get; init; }

    [JsonPropertyName("Name")]
    public string? Name { get; init; }

    [JsonPropertyName("Labels")]
    public List<string>? Labels { get; init; }

    [JsonPropertyName("PatchUrl")]
    public string? PatchUrl { get; init; }
}

public sealed class AchievementIdList
{
    [JsonPropertyName("GameID")]
    public int GameId { get; init; }

    [JsonPropertyName("AchievementIDs")]
    public List<int>? AchievementIds { get; init; }
}
