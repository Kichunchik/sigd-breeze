using System.Windows.Media;

namespace Sidg.Breeze.Wpf.Theming;

/// <summary>
/// Pure color math helpers used to derive Breeze AccentHover, AccentPressed,
/// AccentSoft, Focus, and high-contrast foreground colors from a single accent.
/// </summary>
public static class BreezeColorUtils
{
    public static Color ParseHex(string hex, Color fallback)
    {
        try
        {
            var obj = ColorConverter.ConvertFromString(hex.Trim());
            if (obj is Color c) return c;
        }
        catch
        {
            // Fall through to fallback
        }
        return fallback;
    }

    public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    public static Color WithAlpha(Color c, double alpha) =>
        Color.FromArgb((byte)Math.Clamp(Math.Round(alpha * 255), 0, 255), c.R, c.G, c.B);

    public static Color Blend(Color baseColor, Color overlay, double amount)
    {
        amount = Math.Clamp(amount, 0.0, 1.0);
        byte r = (byte)Math.Round(baseColor.R + (overlay.R - baseColor.R) * amount);
        byte g = (byte)Math.Round(baseColor.G + (overlay.G - baseColor.G) * amount);
        byte b = (byte)Math.Round(baseColor.B + (overlay.B - baseColor.B) * amount);
        return Color.FromArgb(baseColor.A, r, g, b);
    }

    public static Color Lighten(Color c, double amount) => Blend(c, Colors.White, amount);

    public static Color Darken(Color c, double amount) => Blend(c, Colors.Black, amount);

    public static double RelativeLuminance(Color c)
    {
        static double Channel(byte v)
        {
            double s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    public static Color ContrastText(Color background) =>
        RelativeLuminance(background) > 0.45
            ? Color.FromRgb(0x16, 0x19, 0x1C)
            : Color.FromRgb(0xFF, 0xFF, 0xFF);
}
