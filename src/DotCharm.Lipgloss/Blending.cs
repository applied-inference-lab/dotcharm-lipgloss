using System.Globalization;

namespace DotCharm.Lipgloss;

/// <summary>
/// Top-level Lipgloss color helpers, blending functions, and constants.
/// </summary>
public static partial class Lipgloss
{
    /// <summary>Standard 4-bit ANSI Black (0).</summary>
    public static readonly BasicColor Black = new(0);
    /// <summary>Standard 4-bit ANSI Red (1).</summary>
    public static readonly BasicColor Red = new(1);
    /// <summary>Standard 4-bit ANSI Green (2).</summary>
    public static readonly BasicColor Green = new(2);
    /// <summary>Standard 4-bit ANSI Yellow (3).</summary>
    public static readonly BasicColor Yellow = new(3);
    /// <summary>Standard 4-bit ANSI Blue (4).</summary>
    public static readonly BasicColor Blue = new(4);
    /// <summary>Standard 4-bit ANSI Magenta (5).</summary>
    public static readonly BasicColor Magenta = new(5);
    /// <summary>Standard 4-bit ANSI Cyan (6).</summary>
    public static readonly BasicColor Cyan = new(6);
    /// <summary>Standard 4-bit ANSI White (7).</summary>
    public static readonly BasicColor White = new(7);

    /// <summary>Bright 4-bit ANSI Black (8).</summary>
    public static readonly BasicColor BrightBlack = new(8);
    /// <summary>Bright 4-bit ANSI Red (9).</summary>
    public static readonly BasicColor BrightRed = new(9);
    /// <summary>Bright 4-bit ANSI Green (10).</summary>
    public static readonly BasicColor BrightGreen = new(10);
    /// <summary>Bright 4-bit ANSI Yellow (11).</summary>
    public static readonly BasicColor BrightYellow = new(11);
    /// <summary>Bright 4-bit ANSI Blue (12).</summary>
    public static readonly BasicColor BrightBlue = new(12);
    /// <summary>Bright 4-bit ANSI Magenta (13).</summary>
    public static readonly BasicColor BrightMagenta = new(13);
    /// <summary>Bright 4-bit ANSI Cyan (14).</summary>
    public static readonly BasicColor BrightCyan = new(14);
    /// <summary>Bright 4-bit ANSI White (15).</summary>
    public static readonly BasicColor BrightWhite = new(15);

    /// <summary>Absence of color.</summary>
    public static readonly NoColor NoColorValue = new();

    /// <summary>
    /// Parses a hex (#RGB or #RRGGBB) or ANSI color string ("1", "21", "#0000ff") into an <see cref="ITerminalColor"/>.
    /// </summary>
    public static ITerminalColor Color(string s)
    {
        if (string.IsNullOrEmpty(s))
            return NoColorValue;

        if (s.StartsWith('#'))
        {
            if (TryParseHex(s, out RgbColor hex))
                return hex;
            return NoColorValue;
        }

        if (!int.TryParse(s, out int i))
            return NoColorValue;

        if (i < 0)
            i = -i;

        if (i < 16)
            return new BasicColor((byte)i);

        if (i < 256)
            return new AnsiColor((byte)i);

        byte r = (byte)((i >> 16) & 0xFF);
        byte g = (byte)((i >> 8) & 0xFF);
        byte b = (byte)(i & 0xFF);
        return new RgbColor(r, g, b);
    }

    /// <summary>
    /// Returns a selector function that picks <c>light</c> or <c>dark</c> based on <paramref name="isDark"/>.
    /// </summary>
    public static Func<ITerminalColor, ITerminalColor, ITerminalColor> LightDark(bool isDark) =>
        (light, dark) => isDark ? dark : light;

    /// <summary>
    /// Returns a selector function that picks the appropriate color for <paramref name="profile"/>.
    /// </summary>
    public static Func<ITerminalColor, ITerminalColor, ITerminalColor, ITerminalColor> Complete(ColorProfile profile) =>
        (ansi, ansi256, truecolor) => profile switch
        {
            ColorProfile.Ansi => ansi,
            ColorProfile.Ansi256 => ansi256,
            ColorProfile.TrueColor => truecolor,
            _ => NoColorValue,
        };

    /// <summary>
    /// Adjusts the alpha value of a color using a 0-1 (clamped) float scale.
    /// </summary>
    public static ITerminalColor? Alpha(ITerminalColor? c, double alpha)
    {
        if (c is null) return null;
        (byte r, byte g, byte b, _) = c.ToRgba();
        return new RgbColor(r, g, b, (byte)(Math.Clamp(alpha, 0.0, 1.0) * 255.0));
    }

    /// <summary>
    /// Returns the complementary color (180 degrees away on the color wheel).
    /// </summary>
    public static ITerminalColor? Complementary(ITerminalColor? c)
    {
        if (c is null) return null;
        (byte r, byte g, byte b, _) = c.ToRgba();
        (double h, double s, double v) = ColorMath.RgbToHsv(r, g, b);
        h = (h + 180.0) % 360.0;
        return ColorMath.HsvToRgb(h, s, v);
    }

    /// <summary>
    /// Darkens a color by <paramref name="percent"/> (0-1, clamped).
    /// </summary>
    public static ITerminalColor? Darken(ITerminalColor? c, double percent)
    {
        if (c is null) return null;
        double mult = 1.0 - Math.Clamp(percent, 0.0, 1.0);
        (byte r, byte g, byte b, byte a) = c.ToRgba();
        return new RgbColor((byte)(r * mult), (byte)(g * mult), (byte)(b * mult), a);
    }

    /// <summary>
    /// Lightens a color by <paramref name="percent"/> (0-1, clamped).
    /// </summary>
    public static ITerminalColor? Lighten(ITerminalColor? c, double percent)
    {
        if (c is null) return null;
        double add = 255.0 * Math.Clamp(percent, 0.0, 1.0);
        (byte r, byte g, byte b, byte a) = c.ToRgba();
        return new RgbColor(
            (byte)Math.Min(255, r + add),
            (byte)Math.Min(255, g + add),
            (byte)Math.Min(255, b + add),
            a);
    }

    /// <summary>
    /// Blends a series of color stops in 1D using the CIELAB color space.
    /// </summary>
    public static ITerminalColor[] Blend1D(int steps, params ITerminalColor?[] stops)
    {
        if (steps < 0)
            steps = 0;

        var valid = stops.Where(s => s is not null).Cast<ITerminalColor>().ToArray();
        if (valid.Length == 0)
            return [];

        if (steps <= valid.Length)
            return valid[..steps];

        if (valid.Length == 1)
        {
            var single = new ITerminalColor[steps];
            Array.Fill(single, valid[0]);
            return single;
        }

        var labStops = new (double L, double A, double B)[valid.Length];
        for (int i = 0; i < valid.Length; i++)
        {
            (byte r, byte g, byte b, _) = valid[i].ToRgba();
            labStops[i] = ColorMath.RgbToLab(r, g, b);
        }

        var blended = new ITerminalColor[steps];
        int numSegments = labStops.Length - 1;
        int defaultSize = steps / numSegments;
        int remaining = steps % numSegments;
        int idx = 0;

        for (int i = 0; i < numSegments; i++)
        {
            var from = labStops[i];
            var to = labStops[i + 1];
            int segSize = defaultSize + (i < remaining ? 1 : 0);
            double divisor = segSize - 1;

            for (int j = 0; j < segSize; j++)
            {
                double t = segSize > 1 ? j / divisor : 0.0;
                double l = from.L + t * (to.L - from.L);
                double a = from.A + t * (to.A - from.A);
                double bb = from.B + t * (to.B - from.B);
                blended[idx++] = ColorMath.LabToRgbClamped(l, a, bb);
            }
        }

        return blended;
    }

    /// <summary>
    /// Blends a series of color stops in 2D (row-major) using CIELAB at <paramref name="angle"/> degrees.
    /// </summary>
    public static ITerminalColor[] Blend2D(int width, int height, double angle, params ITerminalColor?[] stops)
    {
        if (width < 1) width = 1;
        if (height < 1) height = 1;

        angle %= 360.0;
        if (angle < 0) angle += 360.0;

        var valid = stops.Where(s => s is not null).Cast<ITerminalColor>().ToArray();
        if (valid.Length == 0)
            return [];

        if (valid.Length == 1)
        {
            var single = new ITerminalColor[width * height];
            Array.Fill(single, valid[0]);
            return single;
        }

        ITerminalColor[] diagonal = Blend1D(Math.Max(width, height), valid);
        var result = new ITerminalColor[width * height];

        double centerX = (width - 1) / 2.0;
        double centerY = (height - 1) / 2.0;
        double rad = angle * Math.PI / 180.0;
        double cosA = Math.Cos(rad);
        double sinA = Math.Sin(rad);
        double diagLen = Math.Sqrt(width * width + height * height);
        double gradLen = diagonal.Length - 1;

        for (int y = 0; y < height; y++)
        {
            double dy = y - centerY;
            for (int x = 0; x < width; x++)
            {
                double dx = x - centerX;
                double rotX = dx * cosA - dy * sinA;
                double pos = Math.Clamp((rotX + diagLen / 2.0) / diagLen, 0.0, 1.0);
                int gIdx = Math.Min((int)(pos * gradLen), diagonal.Length - 1);
                result[y * width + x] = diagonal[gIdx];
            }
        }

        return result;
    }

    private static bool TryParseHex(string s, out RgbColor color)
    {
        color = default;
        if (s.Length == 7)
        {
            if (byte.TryParse(s.AsSpan(1, 2), NumberStyles.HexNumber, null, out byte r) &&
                byte.TryParse(s.AsSpan(3, 2), NumberStyles.HexNumber, null, out byte g) &&
                byte.TryParse(s.AsSpan(5, 2), NumberStyles.HexNumber, null, out byte b))
            {
                color = new RgbColor(r, g, b);
                return true;
            }
        }
        else if (s.Length == 4)
        {
            if (byte.TryParse(s.AsSpan(1, 1), NumberStyles.HexNumber, null, out byte r) &&
                byte.TryParse(s.AsSpan(2, 1), NumberStyles.HexNumber, null, out byte g) &&
                byte.TryParse(s.AsSpan(3, 1), NumberStyles.HexNumber, null, out byte b))
            {
                color = new RgbColor((byte)(r * 17), (byte)(g * 17), (byte)(b * 17));
                return true;
            }
        }
        return false;
    }
}
