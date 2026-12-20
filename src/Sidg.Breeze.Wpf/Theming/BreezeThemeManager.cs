using System.Windows;
using System.Windows.Media;

namespace Sidg.Breeze.Wpf.Theming;

/// <summary>
/// Central runtime manager for KDE Plasma 6 Breeze Dark / Breeze Light palettes,
/// dynamic accent derivation, Wobbly Windows settings, font scale, animation timing,
/// and portable kdeglobals.json persistence.
/// </summary>
public sealed class BreezeThemeManager
{
    public static BreezeThemeManager Current { get; } = new();

    private BreezeConfig _config = new();
    private ResourceDictionary? _targetResources;

    public BreezeTheme Theme => _config.Theme;
    public Color AccentColor { get; private set; } = Color.FromRgb(0x3D, 0xAE, 0xE9);
    public BreezeTitleBarButtonsSide ButtonsSide => _config.ButtonsSide;
    public bool WobblyWindows => _config.WobblyWindows;
    public double WobblyIntensity => _config.WobblyIntensity;
    public bool WindowAnimations => _config.WindowAnimations;
    public double FontScale => _config.FontScale;
    public double AnimationSpeed => _config.AnimationSpeed;
    public bool RespectSystemAnimations => _config.RespectSystemAnimations;
    public BreezeConfig Config => _config;

    public event EventHandler? ThemeChanged;

    private BreezeThemeManager()
    {
    }

    public void Initialize(ResourceDictionary applicationResources, bool loadPersistedConfig = true)
    {
        _targetResources = applicationResources;
        if (loadPersistedConfig)
            _config = BreezeConfig.Load();

        AccentColor = BreezeColorUtils.ParseHex(_config.AccentHex, Color.FromRgb(0x3D, 0xAE, 0xE9));
        ApplyAll();
    }

    public void SetTheme(BreezeTheme theme)
    {
        _config.Theme = theme;
        ApplyAll();
    }

    public void SetAccent(Color color)
    {
        AccentColor = color;
        _config.AccentHex = BreezeColorUtils.ToHex(color);
        ApplyAccentTokens();
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetButtonsSide(BreezeTitleBarButtonsSide side)
    {
        _config.ButtonsSide = side;
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetWobblyWindows(bool enabled)
    {
        _config.WobblyWindows = enabled;
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetWobblyIntensity(double intensity)
    {
        _config.WobblyIntensity = Math.Clamp(intensity, 0.2, 1.5);
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetWindowAnimations(bool enabled)
    {
        _config.WindowAnimations = enabled;
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetFontScale(double scale)
    {
        _config.FontScale = Math.Clamp(scale, 0.85, 1.30);
        ApplyFontTokens();
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetAnimationSpeed(double speed)
    {
        _config.AnimationSpeed = Math.Clamp(speed, 0.0, 2.0);
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetRespectSystemAnimations(bool respect)
    {
        _config.RespectSystemAnimations = respect;
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool AreAnimationsEnabled =>
        _config.AnimationSpeed > 0.01 &&
        (!_config.RespectSystemAnimations || SystemParameters.ClientAreaAnimation);

    public Duration ScaleDuration(double baseMilliseconds)
    {
        if (!AreAnimationsEnabled)
            return new Duration(TimeSpan.Zero);

        double ms = Math.Clamp(baseMilliseconds / _config.AnimationSpeed, 16, 1200);
        return new Duration(TimeSpan.FromMilliseconds(ms));
    }

    public void SaveConfig(string? path = null) => _config.Save(path);

    public void ReloadConfig(string? path = null)
    {
        _config = BreezeConfig.Load(path);
        AccentColor = BreezeColorUtils.ParseHex(_config.AccentHex, Color.FromRgb(0x3D, 0xAE, 0xE9));
        ApplyAll();
    }

    public void ResetDefaults()
    {
        _config = new BreezeConfig();
        AccentColor = BreezeColorUtils.ParseHex(_config.AccentHex, Color.FromRgb(0x3D, 0xAE, 0xE9));
        ApplyAll();
    }

    private void ApplyAll()
    {
        if (_targetResources is null) return;
        ApplySurfaceTokens();
        ApplyAccentTokens();
        ApplyFontTokens();
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplySurfaceTokens()
    {
        if (_targetResources is null) return;

        if (_config.Theme == BreezeTheme.Dark)
        {
            SetBrush("Breeze.HeaderBg", Rgb(0x29, 0x2C, 0x30));
            SetBrush("Breeze.HeaderInactiveBg", Rgb(0x23, 0x26, 0x29));
            SetBrush("Breeze.SidebarBg", Rgb(0x23, 0x26, 0x29));
            SetBrush("Breeze.WindowBg", Rgb(0x20, 0x23, 0x26));
            SetBrush("Breeze.ViewBg", Rgb(0x1B, 0x1E, 0x20));
            SetBrush("Breeze.CardBg", Rgb(0x25, 0x29, 0x2D));
            SetBrush("Breeze.ElevatedBg", Rgb(0x2A, 0x2E, 0x33));
            SetBrush("Breeze.PopupBg", Rgb(0x26, 0x2A, 0x2E));
            SetBrush("Breeze.TooltipBg", Rgb(0x31, 0x36, 0x3B));
            SetBrush("Breeze.InputBg", Rgb(0x18, 0x1B, 0x1E));
            SetBrush("Breeze.RowHoverBg", BreezeColorUtils.WithAlpha(Colors.White, 0.045));
            SetBrush("Breeze.RowSeparator", Rgb(0x32, 0x36, 0x3B));
            SetBrush("Breeze.BorderSubtle", Rgb(0x36, 0x3B, 0x41));
            SetBrush("Breeze.BorderStrong", Rgb(0x4D, 0x53, 0x5A));
            SetBrush("Breeze.FrameBorder", Rgb(0x3F, 0x44, 0x4A));
            SetBrush("Breeze.TrackBg", Rgb(0x3A, 0x3F, 0x45));
            SetBrush("Breeze.TextPrimary", Rgb(0xFC, 0xFC, 0xFC));
            SetBrush("Breeze.TextSecondary", Rgb(0xA7, 0xB0, 0xB9));
            SetBrush("Breeze.TextMuted", Rgb(0x73, 0x7C, 0x85));
            SetBrush("Breeze.TextInactive", Rgb(0x7F, 0x87, 0x8F));
            SetBrush("Breeze.ButtonTop", Rgb(0x36, 0x3B, 0x41));
            SetBrush("Breeze.ButtonBottom", Rgb(0x2D, 0x31, 0x36));
            SetBrush("Breeze.ButtonHoverBg", Rgb(0x3B, 0x41, 0x48));
            SetBrush("Breeze.ButtonPressedBg", Rgb(0x24, 0x28, 0x2C));
            SetBrush("Breeze.KnobTop", Rgb(0xF6, 0xF7, 0xF8));
            SetBrush("Breeze.KnobBottom", Rgb(0xD3, 0xD8, 0xDD));
            SetBrush("Breeze.ScrollThumb", Rgb(0x5E, 0x65, 0x6E));
            SetBrush("Breeze.Danger", Rgb(0xDA, 0x44, 0x53));
            SetBrush("Breeze.DangerSoft", BreezeColorUtils.WithAlpha(Rgb(0xDA, 0x44, 0x53), 0.16));
            SetBrush("Breeze.Positive", Rgb(0x27, 0xAE, 0x60));
            SetBrush("Breeze.PositiveSoft", BreezeColorUtils.WithAlpha(Rgb(0x27, 0xAE, 0x60), 0.16));
            SetBrush("Breeze.Warning", Rgb(0xF6, 0x74, 0x00));
            SetBrush("Breeze.WarningSoft", BreezeColorUtils.WithAlpha(Rgb(0xF6, 0x74, 0x00), 0.16));
            SetBrush("Breeze.Info", Rgb(0x3D, 0xAE, 0xE9));
            SetBrush("Breeze.InfoSoft", BreezeColorUtils.WithAlpha(Rgb(0x3D, 0xAE, 0xE9), 0.16));
            SetBrush("Breeze.Scrim", BreezeColorUtils.WithAlpha(Colors.Black, 0.52));
            SetBrush("Breeze.ButtonGradient", new LinearGradientBrush(
                Rgb(0x36, 0x3B, 0x41), Rgb(0x2D, 0x31, 0x36), 90));
            SetBrush("Breeze.KnobGradient", new LinearGradientBrush(
                Rgb(0xF6, 0xF7, 0xF8), Rgb(0xD3, 0xD8, 0xDD), 90));
            SetBrush("Breeze.WindowBorderColorRef", Rgb(0x3F, 0x44, 0x4A));
            SetBrush("Breeze.CircleGrayFill", Rgb(0x52, 0x58, 0x60));
            SetBrush("Breeze.CircleGrayStroke", Rgb(0x67, 0x6E, 0x78));
            SetBrush("Breeze.CircleGrayGlyph", Rgb(0xEF, 0xF0, 0xF1));
            SetBrush("Breeze.CircleInactiveFill", Rgb(0x3C, 0x41, 0x47));
            SetBrush("Breeze.OverlayHighlight", BreezeColorUtils.WithAlpha(Colors.White, 0.08));
        }
        else
        {
            SetBrush("Breeze.HeaderBg", Rgb(0xDE, 0xE0, 0xE2));
            SetBrush("Breeze.HeaderInactiveBg", Rgb(0xEA, 0xEC, 0xEE));
            SetBrush("Breeze.SidebarBg", Rgb(0xF7, 0xF8, 0xF9));
            SetBrush("Breeze.WindowBg", Rgb(0xEF, 0xF0, 0xF1));
            SetBrush("Breeze.ViewBg", Rgb(0xF3, 0xF4, 0xF5));
            SetBrush("Breeze.CardBg", Rgb(0xFF, 0xFF, 0xFF));
            SetBrush("Breeze.ElevatedBg", Rgb(0xF7, 0xF8, 0xF9));
            SetBrush("Breeze.PopupBg", Rgb(0xFC, 0xFC, 0xFC));
            SetBrush("Breeze.TooltipBg", Rgb(0xF7, 0xF8, 0xF9));
            SetBrush("Breeze.InputBg", Rgb(0xFF, 0xFF, 0xFF));
            SetBrush("Breeze.RowHoverBg", BreezeColorUtils.WithAlpha(Colors.Black, 0.04));
            SetBrush("Breeze.RowSeparator", Rgb(0xE1, 0xE3, 0xE6));
            SetBrush("Breeze.BorderSubtle", Rgb(0xD5, 0xD8, 0xDC));
            SetBrush("Breeze.BorderStrong", Rgb(0xB8, 0xBE, 0xC4));
            SetBrush("Breeze.FrameBorder", Rgb(0xC2, 0xC7, 0xCD));
            SetBrush("Breeze.TrackBg", Rgb(0xCF, 0xD4, 0xD9));
            SetBrush("Breeze.TextPrimary", Rgb(0x23, 0x26, 0x29));
            SetBrush("Breeze.TextSecondary", Rgb(0x55, 0x5E, 0x67));
            SetBrush("Breeze.TextMuted", Rgb(0x70, 0x78, 0x80));
            SetBrush("Breeze.TextInactive", Rgb(0x88, 0x90, 0x98));
            SetBrush("Breeze.ButtonTop", Rgb(0xFC, 0xFC, 0xFC));
            SetBrush("Breeze.ButtonBottom", Rgb(0xEC, 0xEE, 0xF0));
            SetBrush("Breeze.ButtonHoverBg", Rgb(0xE4, 0xE7, 0xEA));
            SetBrush("Breeze.ButtonPressedBg", Rgb(0xD5, 0xD9, 0xDD));
            SetBrush("Breeze.KnobTop", Rgb(0xFF, 0xFF, 0xFF));
            SetBrush("Breeze.KnobBottom", Rgb(0xE7, 0xEA, 0xED));
            SetBrush("Breeze.ScrollThumb", Rgb(0x9E, 0xA5, 0xAD));
            SetBrush("Breeze.Danger", Rgb(0xDA, 0x44, 0x53));
            SetBrush("Breeze.DangerSoft", BreezeColorUtils.WithAlpha(Rgb(0xDA, 0x44, 0x53), 0.12));
            SetBrush("Breeze.Positive", Rgb(0x1E, 0x94, 0x51));
            SetBrush("Breeze.PositiveSoft", BreezeColorUtils.WithAlpha(Rgb(0x27, 0xAE, 0x60), 0.12));
            SetBrush("Breeze.Warning", Rgb(0xD9, 0x66, 0x00));
            SetBrush("Breeze.WarningSoft", BreezeColorUtils.WithAlpha(Rgb(0xF6, 0x74, 0x00), 0.12));
            SetBrush("Breeze.Info", Rgb(0x1E, 0x88, 0xC8));
            SetBrush("Breeze.InfoSoft", BreezeColorUtils.WithAlpha(Rgb(0x3D, 0xAE, 0xE9), 0.12));
            SetBrush("Breeze.Scrim", BreezeColorUtils.WithAlpha(Colors.Black, 0.28));
            SetBrush("Breeze.ButtonGradient", new LinearGradientBrush(
                Rgb(0xFC, 0xFC, 0xFC), Rgb(0xEC, 0xEE, 0xF0), 90));
            SetBrush("Breeze.KnobGradient", new LinearGradientBrush(
                Rgb(0xFF, 0xFF, 0xFF), Rgb(0xE7, 0xEA, 0xED), 90));
            SetBrush("Breeze.WindowBorderColorRef", Rgb(0xC2, 0xC7, 0xCD));
            SetBrush("Breeze.CircleGrayFill", Rgb(0xB4, 0xBA, 0xC2));
            SetBrush("Breeze.CircleGrayStroke", Rgb(0x9A, 0xA1, 0xAA));
            SetBrush("Breeze.CircleGrayGlyph", Rgb(0x23, 0x26, 0x29));
            SetBrush("Breeze.CircleInactiveFill", Rgb(0xCB, 0xD0, 0xD6));
            SetBrush("Breeze.OverlayHighlight", BreezeColorUtils.WithAlpha(Colors.White, 0.55));
        }
    }

    private void ApplyAccentTokens()
    {
        if (_targetResources is null) return;

        bool dark = _config.Theme == BreezeTheme.Dark;
        var accent = AccentColor;
        var hover = dark ? BreezeColorUtils.Lighten(accent, 0.16) : BreezeColorUtils.Darken(accent, 0.08);
        var pressed = BreezeColorUtils.Darken(accent, 0.18);
        var soft = BreezeColorUtils.WithAlpha(accent, dark ? 0.22 : 0.16);
        var focus = BreezeColorUtils.WithAlpha(accent, 0.72);
        var contrast = BreezeColorUtils.ContrastText(accent);
        var inactive = dark
            ? BreezeColorUtils.Blend(accent, Rgb(0x55, 0x5B, 0x62), 0.65)
            : BreezeColorUtils.Blend(accent, Rgb(0x9A, 0xA2, 0xAA), 0.65);

        SetBrush("Breeze.Accent", accent);
        SetBrush("Breeze.AccentHover", hover);
        SetBrush("Breeze.AccentPressed", pressed);
        SetBrush("Breeze.AccentSoft", soft);
        SetBrush("Breeze.AccentFocus", focus);
        SetBrush("Breeze.AccentContrastText", contrast);
        SetBrush("Breeze.AccentInactive", inactive);
    }

    private void ApplyFontTokens()
    {
        if (_targetResources is null) return;
        double s = _config.FontScale;
        _targetResources["Breeze.FontSizeMicro"] = Math.Round(10.5 * s, 1);
        _targetResources["Breeze.FontSizeSmall"] = Math.Round(11.5 * s, 1);
        _targetResources["Breeze.FontSizeBase"] = Math.Round(13.0 * s, 1);
        _targetResources["Breeze.FontSizeSubtitle"] = Math.Round(14.0 * s, 1);
        _targetResources["Breeze.FontSizeHeading"] = Math.Round(16.0 * s, 1);
        _targetResources["Breeze.FontSizeTitle"] = Math.Round(21.0 * s, 1);
    }

    private void SetBrush(string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        _targetResources![key] = brush;
    }

    private void SetBrush(string key, Brush brush)
    {
        if (brush.CanFreeze) brush.Freeze();
        _targetResources![key] = brush;
    }

    private static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);
}
