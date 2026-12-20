using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sidg.Breeze.Wpf.Theming;

/// <summary>
/// Persisted Breeze UI configuration (analog of KDE's kdeglobals).
/// Strictly portable: stored in kdeglobals.json next to the executable (AppContext.BaseDirectory).
/// </summary>
public sealed class BreezeConfig
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public BreezeTheme Theme { get; set; } = BreezeTheme.Dark;

    public string AccentHex { get; set; } = "#3DAEE9";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public BreezeTitleBarButtonsSide ButtonsSide { get; set; } = BreezeTitleBarButtonsSide.Left;

    /// <summary>KWin-style spring-physics Wobbly Windows effect when dragging.</summary>
    public bool WobblyWindows { get; set; } = true;

    /// <summary>Wobbly spring intensity (0.2..1.5).</summary>
    public double WobblyIntensity { get; set; } = 0.85;

    /// <summary>Smooth maximize, restore, and minimize window animations.</summary>
    public bool WindowAnimations { get; set; } = true;

    /// <summary>Typography scale factor (0.85..1.30).</summary>
    public double FontScale { get; set; } = 1.0;

    /// <summary>Animation speed multiplier (0.0 = instant, 1.0 = normal, 2.0 = slow).</summary>
    public double AnimationSpeed { get; set; } = 1.0;

    public bool RespectSystemAnimations { get; set; } = true;

    public static string DefaultPath => Path.Combine(
        AppContext.BaseDirectory,
        "kdeglobals.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public static BreezeConfig Load(string? path = null)
    {
        var target = path ?? DefaultPath;
        try
        {
            if (File.Exists(target))
            {
                var json = File.ReadAllText(target);
                var cfg = JsonSerializer.Deserialize<BreezeConfig>(json, JsonOptions);
                if (cfg is not null)
                {
                    cfg.WobblyIntensity = Math.Clamp(cfg.WobblyIntensity, 0.2, 1.5);
                    cfg.FontScale = Math.Clamp(cfg.FontScale, 0.85, 1.30);
                    cfg.AnimationSpeed = Math.Clamp(cfg.AnimationSpeed, 0.0, 2.0);
                    return cfg;
                }
            }
        }
        catch
        {
            // Corrupted or inaccessible file -> fall back to clean defaults
        }

        return new BreezeConfig();
    }

    public void Save(string? path = null)
    {
        var target = path ?? DefaultPath;
        var dir = Path.GetDirectoryName(target);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(target, ToJson());
    }
}
