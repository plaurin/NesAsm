using System.Text.Json.Serialization;

namespace NesAsm.RetroAchievements.Models;

public sealed class RetroAchievementsSystem
{
    [JsonPropertyName("ID")]
    public int Id { get; init; }

    [JsonPropertyName("Name")]
    public string? Name { get; init; }

    [JsonPropertyName("IconURL")]
    public string? IconUrl { get; init; }

    [JsonPropertyName("Active")]
    public bool? Active { get; init; }

    [JsonPropertyName("IsGameSystem")]
    public bool? IsGameSystem { get; init; }
}

public sealed class SystemGame
{
    [JsonPropertyName("Title")]
    public string? Title { get; init; }

    [JsonPropertyName("ID")]
    public int Id { get; init; }

    [JsonPropertyName("ConsoleID")]
    public int ConsoleId { get; init; }

    [JsonPropertyName("ConsoleName")]
    public string? ConsoleName { get; init; }

    [JsonPropertyName("ImageIcon")]
    public string? ImageIcon { get; init; }

    [JsonPropertyName("NumAchievements")]
    public int? NumAchievements { get; init; }

    [JsonPropertyName("NumLeaderboards")]
    public int? NumLeaderboards { get; init; }

    [JsonPropertyName("Points")]
    public int? Points { get; init; }

    [JsonPropertyName("DateModified")]
    public string? DateModified { get; init; }

    [JsonPropertyName("ForumTopicID")]
    public int? ForumTopicId { get; init; }

    [JsonPropertyName("Hashes")]
    public List<string>? Hashes { get; init; }
}
