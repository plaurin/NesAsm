# NesAsm.RetroAchievements

Dependency-free HTTP clients for the RetroAchievements Web API and the documented Standalones Connect API.
This project uses the .NET `HttpClient` and `System.Text.Json` APIs; it adds no package dependencies and does not connect to or modify the emulator.

## Configuration

Create a `RetroAchievementsOptions` instance and provide it with an `HttpClient`:

```csharp
var options = new RetroAchievementsOptions
{
	WebApiKey = configuration["RetroAchievements:WebApiKey"],
	ConnectUsername = configuration["RetroAchievements:ConnectUsername"],
	ConnectToken = configuration["RetroAchievements:ConnectToken"],
	ConnectUserAgent = "NesAsm/1.0.0 (Windows)"
};

var retroAchievements = new RetroAchievementsClient(httpClient, options);
```

Keep the Web API key and Connect token in a secret store or environment-based configuration; do not commit them.
The client does not own or dispose the supplied `HttpClient`.

Connect token acquisition (`login2`) is intentionally not implemented.
Connect requests require a separately provisioned integration username/token and a User-Agent header, as required by the official documentation.
The target player's RetroAchievements username is passed to the relevant methods.

## Supported endpoints

### Web API

- `API_GetConsoleIDs.php` — available systems
- `API_GetGameList.php` — games for a system, optionally including hashes (cache this response as recommended by RetroAchievements)
- `API_GetGame.php` — game summary
- `API_GetGameExtended.php` — game metadata and achievement catalog
- `API_GetGameHashes.php` — supported ROM hashes
- `API_GetAchievementCount.php` — achievement IDs
- `API_GetGameInfoAndUserProgress.php` — game details and a user's unlock progress
- `API_GetUserProfile.php` — user profile and motto (usable for motto-based account-link verification)
- `API_GetGameLeaderboards.php` — game leaderboard catalog
- `API_GetLeaderboardEntries.php` — leaderboard scores
- `API_GetUserGameLeaderboards.php` — a user's leaderboard entries for a game

### Connect API

- `startsession` — start a player session and retrieve hardcore unlocks
- `ping` — send a heartbeat and optional rich-presence text
- `awardachievement` — award one achievement
- `awardachievements` — award multiple achievements

Connect calls use `dorequest.php` and send a User-Agent. Achievement verification hashes are generated according to the official Standalones guide.
Leaderboard score submission and achievement-definition evaluation are not part of this Web API/Connect subset; no emulator integration logic is included.

## Documentation

- [RetroAchievements API documentation](https://api-docs.retroachievements.org/)
- [Standalones integration guide](https://api-docs.retroachievements.org/connect/standalone.html)
