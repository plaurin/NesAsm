using System.IO;
using System.Text;

public static class Logger
{
    private static readonly StringBuilder _log = new StringBuilder();
    private static bool _isActive;

    public static bool IsActive
    { 
        get => _isActive;
        set
        {
            _isActive = value;
            if (!_isActive) Flush();
        }
    }

    public static void Log(string message)
    {
        if (IsActive)
            _log.AppendLine(message);
    }

    public static void LogAppend(string message)
    {
        if (IsActive)
            _log.Append(message);
    }

    public static void Reset()
    {
        _log.Clear();
    }

    public static void Flush()
    {
        File.WriteAllText(Path.Combine(GameDataFolder(), "logs.txt"), _log.ToString());
        Reset();
    }

    private static string GameDataFolder()
    {
        const string projectFolder = "NesAsm.UI";
        var cur = Directory.GetCurrentDirectory();
        var ind = cur.IndexOf(projectFolder) + projectFolder.Length;
        return Path.Combine(cur.Substring(0, ind), "GameData");
    }
}