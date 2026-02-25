using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DesktopCompanion.Config;

/// <summary>
/// Manages preset saving and loading for settings.
/// </summary>
public sealed class SettingsPreset
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "Default";

    [JsonPropertyName("settings")]
    public Settings Settings { get; set; } = new();

    // Constructors
    public SettingsPreset() { }

    public SettingsPreset(string name, Settings settings)
    {
        Name = name;
        Settings = settings;
    }

    private static readonly string PresetsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DesktopCompanion", "Presets");

    public static void EnsurePresetsDir()
    {
        if (!Directory.Exists(PresetsDir))
            Directory.CreateDirectory(PresetsDir);
    }

    public void Save()
    {
        try
        {
            EnsurePresetsDir();
            string path = Path.Combine(PresetsDir, $"{Name}.json");
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Preset save failed: {ex.Message}");
        }
    }

    public static SettingsPreset Load(string presetName)
    {
        try
        {
            EnsurePresetsDir();
            string path = Path.Combine(PresetsDir, $"{presetName}.json");
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<SettingsPreset>(json) ?? new SettingsPreset { Name = presetName };
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Preset load failed: {ex.Message}");
        }
        return new SettingsPreset { Name = presetName };
    }

    public static List<string> ListPresets()
    {
        try
        {
            EnsurePresetsDir();
            var presets = new List<string>();
            foreach (var file in Directory.GetFiles(PresetsDir, "*.json"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                presets.Add(name);
            }
            return presets;
        }
        catch
        {
            return new List<string>();
        }
    }
}
