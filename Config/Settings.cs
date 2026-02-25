using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO;

namespace DesktopCompanion.Config;

/// <summary>
/// Manages user settings persistently. Uses JSON.
/// </summary>
public class Settings
{
    [JsonPropertyName("x")]
    public double WindowX { get; set; } = 100;

    [JsonPropertyName("y")]
    public double WindowY { get; set; } = 100;

    [JsonPropertyName("width")]
    public double WindowWidth { get; set; } = 300;

    [JsonPropertyName("height")]
    public double WindowHeight { get; set; } = 300;

    // Animation States - single PNG file paths
    [JsonPropertyName("idlePng")]
    public string IdlePng { get; set; } = "Assets/Sprites/idle";

    [JsonPropertyName("walkingPng")]
    public string WalkingPng { get; set; } = "Assets/Sprites/walking";

    [JsonPropertyName("sleepingPng")]
    public string SleepingPng { get; set; } = "Assets/Sprites/sleeping";

    [JsonPropertyName("audioClosedMouthPng")]
    public string AudioClosedMouthPng { get; set; } = "Assets/Sprites/talking_mouth_closed";

    [JsonPropertyName("audioOpenMouthPng")]
    public string AudioOpenMouthPng { get; set; } = "Assets/Sprites/talking_mouth_open";

    // Audio Settings
    [JsonPropertyName("audioThreshold")]
    public float AudioThreshold { get; set; } = 0.001f;  // Very sensitive - triggers on any audio

    [JsonPropertyName("frameRateMs")]
    public int FrameRateMs { get; set; } = 120;

    [JsonPropertyName("talkingAlternateRateMs")]
    public int TalkingAlternateRateMs { get; set; } = 150;

    [JsonPropertyName("audioReactionDurationMs")]
    public int AudioReactionDurationMs { get; set; } = 500;

    // Movement Settings
    [JsonPropertyName("enableAutoMovement")]
    public bool EnableAutoMovement { get; set; } = true;

    [JsonPropertyName("movementSpeed")]
    public int MovementSpeed { get; set; } = 2;

    [JsonPropertyName("movementDistance")]
    public int MovementDistance { get; set; } = 50;

    // UI Settings
    [JsonPropertyName("clickthrough")]
    public bool ClickThrough { get; set; } = false;

    [JsonPropertyName("enableIdleRandomWalk")]
    public bool EnableIdleRandomWalk { get; set; } = true;

    [JsonPropertyName("petScale")]
    public double PetScale { get; set; } = 1.0; // Multiplier for pet size (1.0 = normal)

    [JsonPropertyName("detectionTarget")]
    public string DetectionTarget { get; set; } = "Total"; // Options: Total, Bass, Mid, Treble
    
    [JsonPropertyName("audioAppFilter")]
    public string AudioAppFilter { get; set; } = ""; // Empty = all apps, else app name (e.g., "chrome")

    // Band Sensitivities (multipliers for spectral bands)
    [JsonPropertyName("bassSensitivity")]
    public float BassSensitivity { get; set; } = 1.0f; // 0.1 to 3.0

    [JsonPropertyName("midSensitivity")]
    public float MidSensitivity { get; set; } = 1.0f; // 0.1 to 3.0

    [JsonPropertyName("trebleSensitivity")]
    public float TrebleSensitivity { get; set; } = 1.0f; // 0.1 to 3.0

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DesktopCompanion",
        "settings.json");

    /// <summary>
    /// Load settings from disk, or return defaults if not found.
    /// </summary>
    public static Settings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                var loaded = JsonSerializer.Deserialize<Settings>(json);
                return loaded ?? new Settings();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Settings load failed: {ex.Message}");
        }

        return new Settings();
    }

    /// <summary>
    /// Save settings to disk.
    /// </summary>
    public void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            if (directory != null && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Settings save failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Get full path to sprite file (relative to app directory).
    /// </summary>
    public string GetFullSpritePath(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return "";
        if (Path.IsPathRooted(fileName)) return fileName; // Already absolute
        string basePath = AppDomain.CurrentDomain.BaseDirectory;
        return Path.Combine(basePath, fileName);
    }
}
