using System.Text.Json;

namespace NesAsm.RetroAchievements.Tests;

public class WebClientTests
{
    private const int NES = 7;
    private const int MM2 = 1451;

    private readonly RetroAchievementsOptions _apiOptions;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly RetroAchievementsClient _client;
    private readonly string _usernameOrUlid;

    public WebClientTests()
    {
        var keys = File.ReadAllLines(Path.Combine(ProjectRootFolder(), "Keys.txt"));
        _usernameOrUlid = keys[0];
        var webApiKey = keys[1];

        _apiOptions = new RetroAchievementsOptions
        {
            WebApiKey = webApiKey, //configuration["RetroAchievements:WebApiKey"],
            //ConnectUsername = "titi", //configuration["RetroAchievements:ConnectUsername"],
            //ConnectToken = "tata", //configuration["RetroAchievements:ConnectToken"],
            ConnectUserAgent = "NesAsm/1.0.0 (Windows)"
        };

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
        };

        _client = new RetroAchievementsClient(new HttpClient(), _apiOptions);
    }

    [Fact]
    public async Task GetSystemsTest()
    {
        var systems = await _client.GetSystemsAsync();

        Save(systems, "Systems.json");
    }

    [Fact]
    public async Task GetNESGamesTest()
    {
        var games = await _client.GetSystemGamesAsync(NES, includeHashes: true); // NES

        Save(games, "NESGames.json");
    }

    [Fact]
    public async Task GetGameTest()
    {
        var game = await _client.GetGameAsync(MM2); // MM2

        Save(game, "GameSummary.json");
    }

    [Fact]
    public async Task GetGameExtendedTest()
    {
        var game = await _client.GetGameExtendedAsync(MM2); // MM2

        Save(game, "GameExtended.json");
    }

    [Fact]
    public async Task GetGameHashesTest()
    {
        var game = await _client.GetGameHashesAsync(MM2); // MM2

        Save(game, "GameHashes.json");
    }

    [Fact]
    public async Task GetGameInfoAndUserProgressTest()
    {
        var game = await _client.GetGameInfoAndUserProgressAsync(MM2, _usernameOrUlid); // MM2

        Save(game, "GameInfoAndUserProgress.json");
    }

    [Fact]
    public async Task GetGameLeaderboardsTest()
    {
        var game = await _client.GetGameLeaderboardsAsync(MM2); // MM2

        Save(game, "GameLeaderboards.json");
    }

    [Fact]
    public async Task GetAchievementIdsTest()
    {
        var game = await _client.GetAchievementIdsAsync(MM2); // MM2

        Save(game, "AchievementIds.json");
    }

    [Fact]
    public async Task GetLeaderboardEntriesTest()
    {
        var game = await _client.GetLeaderboardEntriesAsync(MM2); // MM2

        Save(game, "LeaderboardEntries.json");
    }

    // -------------- USER --------------

    //[Fact]
    public async Task GetUserGameLeaderboardsTest()
    {
        var game = await _client.GetUserGameLeaderboardsAsync(MM2, "sexyraisin"); // MM2

        Save(game, "UserGameLeaderboards.json");
    }

    [Fact]
    public async Task GetUserProfileTest()
    {
        var game = await _client.GetUserProfileAsync("sexyraisin");

        Save(game, "UserProfile.json");
    }

    private static string ProjectRootFolder()
    {
        const string projectFolder = "NesAsm.RetroAchievements.Tests";
        var cur = Directory.GetCurrentDirectory();
        var ind = cur.IndexOf(projectFolder) + projectFolder.Length;
        return cur[..ind];
    }

    private void Save<T>(T value, string fileName)
    {
        var json = JsonSerializer.Serialize(value, _jsonOptions);

        File.WriteAllText(Path.Combine(ProjectRootFolder(), "WebCache", fileName), json);
    }
}
