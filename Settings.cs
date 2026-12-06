using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KillAny;

internal sealed class Settings
{
    public const string DefaultHotkey = "Ctrl+Alt+K";
    public const string DefaultExitHotkey = "Ctrl+Alt+Shift+Q";

    public string Hotkey { get; set; } = DefaultHotkey;
    public string ExitHotkey { get; set; } = DefaultExitHotkey;
    public string Sound { get; set; } = "assets/anykillersfx.mp3";
    public string Video { get; set; } = "assets/antiany.mp4";
    public int Volume { get; set; } = 100;
    public bool MuteVideo { get; set; } = true;
    public bool AllMonitors { get; set; } = true;
    public bool Log { get; set; } = true;

    [JsonIgnore] public string SoundPath { get; private set; } = string.Empty;
    [JsonIgnore] public string VideoPath { get; private set; } = string.Empty;
    [JsonIgnore] public List<string> Warnings { get; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public static Settings Load(out string settingsPath)
    {
        string baseDir = AppContext.BaseDirectory;
        settingsPath = Path.Combine(baseDir, "settings.json");

        Settings settings;
        bool existed = File.Exists(settingsPath);

        if (existed)
        {
            try
            {
                settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(settingsPath), JsonOptions)
                           ?? new Settings();
            }
            catch (Exception ex)
            {
                settings = new Settings();
                settings.Warnings.Add($"settings.json could not be read; using defaults: {ex.Message}");
            }
        }
        else
        {
            settings = new Settings();
            settings.Warnings.Add("settings.json was not found; created with default settings.");
            try
            {
                File.WriteAllText(settingsPath, JsonSerializer.Serialize(settings, JsonOptions));
            }
            catch (Exception ex)
            {
                settings.Warnings.Add($"settings.json could not be written: {ex.Message}");
            }
        }

        settings.Volume = Math.Clamp(settings.Volume, 0, 100);
        settings.Sound = settings.Sound?.Trim() ?? string.Empty;
        settings.Video = settings.Video?.Trim() ?? string.Empty;

        settings.SoundPath = ResolveMedia(baseDir, settings.Sound, "anykillersfx.mp3", "anykiller.mp3");
        settings.VideoPath = ResolveMedia(baseDir, settings.Video, "antiany.mp4");

        if (settings.SoundPath.Length == 0)
            settings.Warnings.Add("Sound file not found (anykillersfx.mp3 / anykiller.mp3).");
        if (settings.VideoPath.Length == 0)
            settings.Warnings.Add("Video file not found (antiany.mp4).");

        return settings;
    }

    private static string ResolveMedia(string baseDir, string configured, params string[] fallbackNames)
    {
        var candidates = new List<string>();

        if (!string.IsNullOrWhiteSpace(configured))
        {
            string file = Path.GetFileName(configured);
            candidates.Add(Path.IsPathRooted(configured) ? configured : Path.Combine(baseDir, configured));
            if (!string.IsNullOrEmpty(file))
            {
                candidates.Add(Path.Combine(baseDir, file));
                candidates.Add(Path.Combine(baseDir, "assets", file));
            }
        }

        foreach (string name in fallbackNames)
        {
            candidates.Add(Path.Combine(baseDir, "assets", name));
            candidates.Add(Path.Combine(baseDir, name));
        }

        foreach (string candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (File.Exists(candidate))
                    return Path.GetFullPath(candidate);
            }
            catch
            {
                // Invalid path; try the next candidate.
            }
        }

        return string.Empty;
    }
}
