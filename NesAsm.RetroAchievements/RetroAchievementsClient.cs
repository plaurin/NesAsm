using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NesAsm.RetroAchievements.Models;

namespace NesAsm.RetroAchievements;

public sealed class RetroAchievementsClient
{
    private static readonly Uri WebApiBaseAddress = new("https://retroachievements.org/API/");
    private static readonly Uri ConnectApiAddress = new("https://retroachievements.org/dorequest.php");
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly RetroAchievementsOptions _options;

    public RetroAchievementsClient(HttpClient httpClient, RetroAchievementsOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);

        _httpClient = httpClient;
        _options = options;
    }

    public Task<GameSummary> GetGameAsync(int gameId, CancellationToken cancellationToken = default)
    {
        ValidateGameId(gameId);
        return SendWebApiAsync<GameSummary>("API_GetGame.php", [("i", Format(gameId))], cancellationToken);
    }

    public async Task<IReadOnlyList<RetroAchievementsSystem>> GetSystemsAsync(
        bool activeOnly = false,
        bool gameSystemsOnly = false,
        CancellationToken cancellationToken = default)
    {
        var parameters = new List<(string Name, string Value)>();
        if (activeOnly)
        {
            parameters.Add(("a", "1"));
        }

        if (gameSystemsOnly)
        {
            parameters.Add(("g", "1"));
        }

        return await SendWebApiAsync<List<RetroAchievementsSystem>>(
            "API_GetConsoleIDs.php",
            parameters,
            cancellationToken);
    }

    public async Task<IReadOnlyList<SystemGame>> GetSystemGamesAsync(
        int consoleId,
        bool onlyGamesWithAchievements = true,
        bool includeHashes = false,
        int offset = 0,
        int count = 0,
        CancellationToken cancellationToken = default)
    {
        ValidateGameId(consoleId, nameof(consoleId));
        if (offset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), offset, "Offset cannot be negative.");
        }

        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Count cannot be negative.");
        }

        var parameters = new List<(string Name, string Value)> { ("i", Format(consoleId)) };
        if (onlyGamesWithAchievements)
        {
            parameters.Add(("f", "1"));
        }

        if (includeHashes)
        {
            parameters.Add(("h", "1"));
        }

        if (offset > 0)
        {
            parameters.Add(("o", Format(offset)));
        }

        if (count > 0)
        {
            parameters.Add(("c", Format(count)));
        }

        return await SendWebApiAsync<List<SystemGame>>("API_GetGameList.php", parameters, cancellationToken);
    }

    public Task<GameExtended> GetGameExtendedAsync(
        int gameId,
        int? flags = null,
        CancellationToken cancellationToken = default)
    {
        ValidateGameId(gameId);
        var parameters = new List<(string Name, string Value)> { ("i", Format(gameId)) };
        if (flags.HasValue)
        {
            parameters.Add(("f", Format(flags.Value)));
        }

        return SendWebApiAsync<GameExtended>("API_GetGameExtended.php", parameters, cancellationToken);
    }

    public Task<GameHashList> GetGameHashesAsync(int gameId, CancellationToken cancellationToken = default)
    {
        ValidateGameId(gameId);
        return SendWebApiAsync<GameHashList>("API_GetGameHashes.php", [("i", Format(gameId))], cancellationToken);
    }

    public Task<AchievementIdList> GetAchievementIdsAsync(int gameId, CancellationToken cancellationToken = default)
    {
        ValidateGameId(gameId);
        return SendWebApiAsync<AchievementIdList>("API_GetAchievementCount.php", [("i", Format(gameId))], cancellationToken);
    }

    public Task<GameWithUserProgress> GetGameInfoAndUserProgressAsync(
        int gameId,
        string usernameOrUlid,
        bool includeAwards = false,
        CancellationToken cancellationToken = default)
    {
        ValidateGameId(gameId);
        ValidateText(usernameOrUlid, nameof(usernameOrUlid));

        var parameters = new List<(string Name, string Value)>
        {
            ("g", Format(gameId)),
            ("u", usernameOrUlid)
        };
        if (includeAwards)
        {
            parameters.Add(("a", "1"));
        }

        return SendWebApiAsync<GameWithUserProgress>("API_GetGameInfoAndUserProgress.php", parameters, cancellationToken);
    }

    public Task<UserProfile> GetUserProfileAsync(string usernameOrUlid, CancellationToken cancellationToken = default)
    {
        ValidateText(usernameOrUlid, nameof(usernameOrUlid));
        return SendWebApiAsync<UserProfile>("API_GetUserProfile.php", [("u", usernameOrUlid)], cancellationToken);
    }

    public Task<GameLeaderboardList> GetGameLeaderboardsAsync(
        int gameId,
        int count = 100,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        ValidateGameId(gameId);
        ValidatePagination(count, offset);
        return SendWebApiAsync<GameLeaderboardList>(
            "API_GetGameLeaderboards.php",
            [("i", Format(gameId)), ("c", Format(count)), ("o", Format(offset))],
            cancellationToken);
    }

    public Task<LeaderboardEntryList> GetLeaderboardEntriesAsync(
        int leaderboardId,
        int count = 100,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        ValidateGameId(leaderboardId, nameof(leaderboardId));
        ValidatePagination(count, offset);
        return SendWebApiAsync<LeaderboardEntryList>(
            "API_GetLeaderboardEntries.php",
            [("i", Format(leaderboardId)), ("c", Format(count)), ("o", Format(offset))],
            cancellationToken);
    }

    public Task<UserGameLeaderboardList> GetUserGameLeaderboardsAsync(
        int gameId,
        string usernameOrUlid,
        int count = 200,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        ValidateGameId(gameId);
        ValidateText(usernameOrUlid, nameof(usernameOrUlid));
        ValidatePagination(count, offset);
        return SendWebApiAsync<UserGameLeaderboardList>(
            "API_GetUserGameLeaderboards.php",
            [("i", Format(gameId)), ("u", usernameOrUlid), ("c", Format(count)), ("o", Format(offset))],
            cancellationToken);
    }

    public Task<ConnectSessionResponse> StartSessionAsync(
        int gameId,
        string playerUsername,
        CancellationToken cancellationToken = default)
    {
        ValidateGameId(gameId);
        ValidateText(playerUsername, nameof(playerUsername));
        var request = CreateConnectRequest(
            "startsession",
            [("g", Format(gameId)), ("k", playerUsername)]);
        return SendConnectApiAsync<ConnectSessionResponse>(request, cancellationToken);
    }

    public Task<ConnectPingResponse> PingAsync(
        int gameId,
        string playerUsername,
        string? richPresence = null,
        CancellationToken cancellationToken = default)
    {
        ValidateGameId(gameId);
        ValidateText(playerUsername, nameof(playerUsername));
        var request = CreateConnectRequest(
            "ping",
            [("g", Format(gameId)), ("k", playerUsername)]);
        if (richPresence is not null)
        {
            var content = new MultipartFormDataContent();
            content.Add(new StringContent(richPresence), "m");
            request.Content = content;
        }

        return SendConnectApiAsync<ConnectPingResponse>(request, cancellationToken);
    }

    public Task<ConnectAwardAchievementResponse> AwardAchievementAsync(
        int achievementId,
        string playerUsername,
        bool hardcore,
        CancellationToken cancellationToken = default)
    {
        ValidateGameId(achievementId, nameof(achievementId));
        ValidateText(playerUsername, nameof(playerUsername));
        var hardcoreValue = hardcore ? "1" : "0";
        var verification = ComputeSingleAchievementVerification(achievementId, playerUsername, hardcoreValue);
        var request = CreateConnectRequest(
            "awardachievement",
            [("k", playerUsername), ("a", Format(achievementId)), ("v", verification), ("h", hardcoreValue)]);
        return SendConnectApiAsync<ConnectAwardAchievementResponse>(request, cancellationToken);
    }

    public Task<ConnectAwardAchievementsResponse> AwardAchievementsAsync(
        IReadOnlyCollection<int> achievementIds,
        string playerUsername,
        bool hardcore,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(achievementIds);
        if (achievementIds.Count == 0)
        {
            throw new ArgumentException("At least one achievement ID is required.", nameof(achievementIds));
        }

        foreach (var achievementId in achievementIds)
        {
            ValidateGameId(achievementId, nameof(achievementIds));
        }

        ValidateText(playerUsername, nameof(playerUsername));
        var ids = string.Join(',', achievementIds);
        var hardcoreValue = hardcore ? "1" : "0";
        var verification = ComputeMultipleAchievementVerification(ids, playerUsername, hardcoreValue);
        var request = CreateConnectRequest("awardachievements", [("k", playerUsername)]);
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(ids), "a");
        content.Add(new StringContent(hardcoreValue), "h");
        content.Add(new StringContent(verification), "v");
        request.Content = content;
        return SendConnectApiAsync<ConnectAwardAchievementsResponse>(request, cancellationToken);
    }

    private async Task<TResponse> SendWebApiAsync<TResponse>(
        string endpoint,
        IEnumerable<(string Name, string Value)> parameters,
        CancellationToken cancellationToken)
        where TResponse : class
    {
        var key = RequiredOption(_options.WebApiKey, nameof(_options.WebApiKey));
        var allParameters = new List<(string Name, string Value)> { ("y", key) };
        allParameters.AddRange(parameters);
        var requestUri = BuildUri(WebApiBaseAddress, endpoint, allParameters);
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        return await SendJsonAsync<TResponse>(request, endpoint, isConnectApi: false, cancellationToken);
    }

    private Task<TResponse> SendConnectApiAsync<TResponse>(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
        where TResponse : class, IConnectApiResponse =>
        SendJsonAsync<TResponse>(request, "dorequest.php", isConnectApi: true, cancellationToken);

    private HttpRequestMessage CreateConnectRequest(
        string requestType,
        IEnumerable<(string Name, string Value)> parameters)
    {
        var username = RequiredOption(_options.ConnectUsername, nameof(_options.ConnectUsername));
        var token = RequiredOption(_options.ConnectToken, nameof(_options.ConnectToken));
        var userAgent = RequiredOption(_options.ConnectUserAgent, nameof(_options.ConnectUserAgent));
        var allParameters = new List<(string Name, string Value)>
        {
            ("u", username),
            ("t", token),
            ("r", requestType)
        };
        allParameters.AddRange(parameters);

        var request = new HttpRequestMessage(HttpMethod.Post, BuildUri(ConnectApiAddress, string.Empty, allParameters));
        request.Headers.UserAgent.ParseAdd(userAgent);
        return request;
    }

    private async Task<TResponse> SendJsonAsync<TResponse>(
        HttpRequestMessage request,
        string endpoint,
        bool isConnectApi,
        CancellationToken cancellationToken)
        where TResponse : class
    {
        using (request)
        using (var response = await _httpClient.SendAsync(request, cancellationToken))
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new RetroAchievementsApiException(
                    endpoint,
                    $"RetroAchievements returned HTTP {(int)response.StatusCode} ({response.StatusCode}).",
                    response.StatusCode);
            }

            try
            {
                await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var document = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);
                var root = document.RootElement;
                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("Error", out _))
                {
                    throw new RetroAchievementsApiException(endpoint, "RetroAchievements returned an API error response.", response.StatusCode);
                }

                var result = root.Deserialize<TResponse>(SerializerOptions);
                if (result is null)
                {
                    throw new RetroAchievementsApiException(endpoint, "RetroAchievements returned an empty JSON response.", response.StatusCode);
                }

                if (isConnectApi && result is IConnectApiResponse { Success: false })
                {
                    throw new RetroAchievementsApiException(endpoint, "RetroAchievements Connect API returned Success=false.", response.StatusCode);
                }

                return result;
            }
            catch (JsonException exception)
            {
                throw new RetroAchievementsApiException(
                    endpoint,
                    "RetroAchievements returned an invalid JSON response.",
                    response.StatusCode,
                    exception);
            }
        }
    }

    private static Uri BuildUri(
        Uri baseAddress,
        string endpoint,
        IEnumerable<(string Name, string Value)> parameters)
    {
        var query = string.Join(
            "&",
            parameters.Select(parameter =>
                $"{Uri.EscapeDataString(parameter.Name)}={Uri.EscapeDataString(parameter.Value)}"));
        var path = endpoint.Length == 0 ? baseAddress.AbsolutePath : new Uri(baseAddress, endpoint).AbsolutePath;
        return new Uri($"{baseAddress.GetLeftPart(UriPartial.Authority)}{path}?{query}", UriKind.Absolute);
    }

    private static string ComputeSingleAchievementVerification(int achievementId, string username, string hardcoreValue)
    {
        var input = string.Concat(Format(achievementId), username, hardcoreValue, Format(achievementId));
        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant();
    }

    private static string ComputeMultipleAchievementVerification(string ids, string username, string hardcoreValue)
    {
        var input = string.Concat(ids, username, hardcoreValue);
        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant();
    }

    private static void ValidateGameId(int gameId, string parameterName = "gameId")
    {
        if (gameId <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, gameId, "The ID must be positive.");
        }
    }

    private static void ValidateText(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
    }

    private static void ValidatePagination(int count, int offset)
    {
        if (count is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Count must be between 1 and 500.");
        }

        if (offset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), offset, "Offset cannot be negative.");
        }
    }

    private static string RequiredOption(string? value, string optionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, optionName);
        return value;
    }

    private static string Format(int value) => value.ToString(CultureInfo.InvariantCulture);
}
