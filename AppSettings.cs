using System.IO;
using System.Text.Json;

namespace TransparentYouTubeChatOverlay;

public class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TransparentYouTubeChatOverlay");

    public static string SettingsFilePath => Path.Combine(SettingsDirectory, "settings.json");

    // Source
    public string YouTubeSource { get; set; } = string.Empty;
    public bool UseCustomUrl { get; set; } = false;
    public string CustomUrl { get; set; } = string.Empty;

    // Window geometry
    public double WindowLeft { get; set; } = 80;
    public double WindowTop { get; set; } = 80;
    public double WindowWidth { get; set; } = 420;
    public double WindowHeight { get; set; } = 620;

    // Appearance
    public double BackgroundOpacity { get; set; } = 0.0; // 0.0 = fully transparent, 0.9 = dark tint
    public double ChatOpacity { get; set; } = 1.0;       // Overall window opacity
    public double ZoomFactor { get; set; } = 1.0;        // 0.5 to 2.0
    public bool TextShadow { get; set; } = true;
    public bool ShowAvatars { get; set; } = true;
    public bool ShowTimestamps { get; set; } = false;
    public bool ShowBadges { get; set; } = true;
    public bool ShowSuperChatTicker { get; set; } = false;
    public bool ShowPinnedMessage { get; set; } = false;
    public bool ShowChatInputWhenUnlocked { get; set; } = false;
    public int FadeAfterSeconds { get; set; } = 0;       // 0 = disabled
    public string CustomCss { get; set; } = string.Empty;

    // Behavior
    public bool AlwaysOnTop { get; set; } = true;
    public bool StartLocked { get; set; } = false;
    public bool HideFromTaskbar { get; set; } = false;
    public bool EnableHotkeys { get; set; } = true;

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                string json = File.ReadAllText(SettingsFilePath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch
        {
            // Fall back to defaults if settings file is corrupt
        }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            string json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(SettingsFilePath, json);
        }
        catch
        {
            // Ignore write errors
        }
    }

    public AppSettings Clone()
    {
        string json = JsonSerializer.Serialize(this);
        return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
    }
}
