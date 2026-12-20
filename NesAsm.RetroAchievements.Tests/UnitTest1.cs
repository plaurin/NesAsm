namespace NesAsm.RetroAchievements.Tests;

public class UnitTest1
{
    [Fact]
    public async Task Test1()
    {
        var httpClient = new HttpClient();
        var webApiKey = File.ReadAllText(Path.Combine(ProjectRootFolder(), "Keys.txt"));

        var options = new RetroAchievementsOptions
        {
            WebApiKey = webApiKey, //configuration["RetroAchievements:WebApiKey"],
            ConnectUsername = "titi", //configuration["RetroAchievements:ConnectUsername"],
            ConnectToken = "tata", //configuration["RetroAchievements:ConnectToken"],
            ConnectUserAgent = "NesAsm/1.0.0 (Windows)"
        };

        var retroAchievements = new RetroAchievementsClient(httpClient, options);

        var systems = await retroAchievements.GetSystemsAsync();

        foreach (var system in systems)
        {
            Console.WriteLine(system.Name);
        }
    }

    private static string ProjectRootFolder()
    {
        const string projectFolder = "NesAsm.RetroAchievements.Tests";
        var cur = Directory.GetCurrentDirectory();
        var ind = cur.IndexOf(projectFolder) + projectFolder.Length;
        return cur[..ind];
    }
}
