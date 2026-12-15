using System.Globalization;

namespace DotCharm.Lipgloss;

/// <summary>
/// Represents a terminal color that can be converted to RGBA and SGR escape parameters.
/// </summary>
public interface ITerminalColor
{
    /// <summary>
    /// Gets the 8-bit RGBA components of this color.
    /// </summary>
    (byte R, byte G, byte B, byte A) ToRgba();

    /// <summary>
    /// Formats the SGR parameter(s) for this color under the given <paramref name="profile"/>.
    /// Returns <see langword="null"/> if no color should be emitted (e.g. <see cref="NoColor"/> or <see cref="ColorProfile.Ascii"/>).
    /// </summary>
    string? ToSgrParam(bool foreground, ColorProfile profile);
}

/// <summary>
/// Represents the absence of color styling (uses terminal default foreground/background).
/// </summary>
public readonly record struct NoColor : ITerminalColor
{
    /// <inheritdoc />
    public (byte R, byte G, byte B, byte A) ToRgba() => (0, 0, 0, 255);

    /// <inheritdoc />
    public string? ToSgrParam(bool foreground, ColorProfile profile) => null;
}

/// <summary>
/// A 4-bit basic ANSI color (0-15).
/// </summary>
public readonly record struct BasicColor(byte Value) : ITerminalColor
{
    /// <inheritdoc />
    public (byte R, byte G, byte B, byte A) ToRgba() => ColorPalette.Ansi16ToRgba(Value);

    /// <inheritdoc />
    public string? ToSgrParam(bool foreground, ColorProfile profile)
    {
        if (profile is ColorProfile.Ascii or ColorProfile.NoTty)
            return null;

        int v = Value & 0x0F;
        if (v < 8)
            return (foreground ? 30 + v : 40 + v).ToString(CultureInfo.InvariantCulture);

        return (foreground ? 90 + (v - 8) : 100 + (v - 8)).ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>
/// An 8-bit ANSI256 indexed color (0-255).
/// </summary>
public readonly record struct AnsiColor(byte Value) : ITerminalColor
{
    /// <inheritdoc />
    public (byte R, byte G, byte B, byte A) ToRgba() => ColorPalette.Ansi256ToRgba(Value);

    /// <inheritdoc />
    public string? ToSgrParam(bool foreground, ColorProfile profile)
    {
        if (profile is ColorProfile.Ascii or ColorProfile.NoTty)
            return null;

        if (profile == ColorProfile.Ansi)
        {
            byte basic = ColorPalette.Ansi256ToAnsi16(Value);
            return new BasicColor(basic).ToSgrParam(foreground, profile);
        }

        if (Value < 16)
            return new BasicColor(Value).ToSgrParam(foreground, profile);

        return foreground
            ? $"38;5;{Value.ToString(CultureInfo.InvariantCulture)}"
            : $"48;5;{Value.ToString(CultureInfo.InvariantCulture)}";
    }
}

/// <summary>
/// A 24-bit RGB color (or RGBA with alpha).
/// </summary>
public readonly record struct RgbColor(byte R, byte G, byte B, byte A = 255) : ITerminalColor
{
    /// <inheritdoc />
    public (byte R, byte G, byte B, byte A) ToRgba() => (R, G, B, A);

    /// <inheritdoc />
    public string? ToSgrParam(bool foreground, ColorProfile profile)
    {
        return profile switch
        {
            ColorProfile.Ascii or ColorProfile.NoTty => null,
            ColorProfile.TrueColor => foreground
                ? $"38;2;{R};{G};{B}"
                : $"48;2;{R};{G};{B}",
            ColorProfile.Ansi256 => new AnsiColor(ColorPalette.RgbToAnsi256(R, G, B)).ToSgrParam(foreground, profile),
            ColorProfile.Ansi => new BasicColor(ColorPalette.RgbToAnsi16(R, G, B)).ToSgrParam(foreground, profile),
            _ => null,
        };
    }
}

internal static class ColorPalette
{
    private static readonly (byte R, byte G, byte B)[] Ansi16 =
    [
        (0, 0, 0),       // 0 Black
        (128, 0, 0),     // 1 Red
        (0, 128, 0),     // 2 Green
        (128, 128, 0),   // 3 Yellow
        (0, 0, 128),     // 4 Blue
        (128, 0, 128),   // 5 Magenta
        (0, 128, 128),   // 6 Cyan
        (192, 192, 192), // 7 White
        (128, 128, 128), // 8 BrightBlack
        (255, 0, 0),     // 9 BrightRed
        (0, 255, 0),     // 10 BrightGreen
        (255, 255, 0),   // 11 BrightYellow
        (0, 0, 255),     // 12 BrightBlue
        (255, 0, 255),   // 13 BrightMagenta
        (0, 255, 255),   // 14 BrightCyan
        (255, 255, 255), // 15 BrightWhite
    ];

    private static readonly byte[] CubeSteps = [0, 95, 135, 175, 215, 255];

    public static (byte R, byte G, byte B, byte A) Ansi16ToRgba(byte index)
    {
        (byte r, byte g, byte b) = Ansi16[index & 0x0F];
        return (r, g, b, 255);
    }

    public static (byte R, byte G, byte B, byte A) Ansi256ToRgba(byte index)
    {
        if (index < 16)
            return Ansi16ToRgba(index);

        if (index < 232)
        {
            int idx = index - 16;
            byte r = CubeSteps[idx / 36];
            byte g = CubeSteps[(idx % 36) / 6];
            byte b = CubeSteps[idx % 6];
            return (r, g, b, 255);
        }

        byte gray = (byte)(8 + (index - 232) * 10);
        return (gray, gray, gray, 255);
    }

    public static byte RgbToAnsi256(byte r, byte g, byte b)
    {
        // Grayscale ramp check
        if (r == g && g == b)
        {
            if (r < 8) return 16;
            if (r > 248) return 231;
            return (byte)(Math.Round((r - 8) / 247.0 * 24.0) + 232);
        }

        int ri = (int)Math.Round(r / 255.0 * 5.0);
        int gi = (int)Math.Round(g / 255.0 * 5.0);
        int bi = (int)Math.Round(b / 255.0 * 5.0);
        return (byte)(16 + 36 * ri + 6 * gi + bi);
    }

    public static byte RgbToAnsi16(byte r, byte g, byte b)
    {
        byte best = 0;
        double bestDist = double.MaxValue;
        for (int i = 0; i < 16; i++)
        {
            (byte ar, byte ag, byte ab) = Ansi16[i];
            double dr = r - ar;
            double dg = g - ag;
            double db = b - ab;
            double dist = dr * dr + dg * dg + db * db;
            if (dist < bestDist)
            {
                bestDist = dist;
                best = (byte)i;
            }
        }
        return best;
    }

    public static byte Ansi256ToAnsi16(byte index)
    {
        if (index < 16)
            return index;
        (byte r, byte g, byte b, _) = Ansi256ToRgba(index);
        return RgbToAnsi16(r, g, b);
    }
}

/// <summary>
/// Internal CIELAB / HSV color math matching lucasb-eyer/go-colorful for Blend1D/Blend2D/Complementary.
/// </summary>
internal static class ColorMath
{
    private const double D65X = 0.95047;
    private const double D65Y = 1.00000;
    private const double D65Z = 1.08883;

    public static (double L, double A, double B) RgbToLab(byte rByte, byte gByte, byte bByte)
    {
        double r = Linearize(rByte / 255.0);
        double g = Linearize(gByte / 255.0);
        double b = Linearize(bByte / 255.0);

        double x = 0.4124564 * r + 0.3575761 * g + 0.1804375 * b;
        double y = 0.2126729 * r + 0.7151522 * g + 0.0721750 * b;
        double z = 0.0193339 * r + 0.1191920 * g + 0.9503041 * b;

        double fx = LabF(x / D65X);
        double fy = LabF(y / D65Y);
        double fz = LabF(z / D65Z);

        double l = 1.16 * fy - 0.16;
        double a = 5.0 * (fx - fy);
        double bb = 2.0 * (fy - fz);
        return (l, a, bb);
    }

    public static RgbColor LabToRgbClamped(double l, double a, double bb)
    {
        double fy = (l + 0.16) / 1.16;
        double fx = a / 5.0 + fy;
        double fz = fy - bb / 2.0;

        double x = LabFinv(fx) * D65X;
        double y = LabFinv(fy) * D65Y;
        double z = LabFinv(fz) * D65Z;

        double r = 3.2404542 * x - 1.5371385 * y - 0.4985314 * z;
        double g = -0.9692660 * x + 1.8760108 * y + 0.0415560 * z;
        double b = 0.0556434 * x - 0.2040259 * y + 1.0572252 * z;

        return new RgbColor(
            ToSrgbByte(r),
            ToSrgbByte(g),
            ToSrgbByte(b));
    }

    public static (double H, double S, double V) RgbToHsv(byte rByte, byte gByte, byte bByte)
    {
        byte minByte = Math.Min(rByte, Math.Min(gByte, bByte));
        byte maxByte = Math.Max(rByte, Math.Max(gByte, bByte));

        double r = rByte / 255.0;
        double g = gByte / 255.0;
        double b = bByte / 255.0;
        double v = maxByte / 255.0;
        double c = (maxByte - minByte) / 255.0;

        double s = maxByte == 0 ? 0 : c / v;
        double h = 0;
        if (minByte != maxByte)
        {
            if (maxByte == rByte) h = ((g - b) / c) % 6.0;
            else if (maxByte == gByte) h = (b - r) / c + 2.0;
            else h = (r - g) / c + 4.0;
            h *= 60.0;
            if (h < 0) h += 360.0;
        }
        return (h, s, v);
    }

    public static RgbColor HsvToRgb(double h, double s, double v)
    {
        double hp = h / 60.0;
        double c = v * s;
        double x = c * (1.0 - Math.Abs(hp % 2.0 - 1.0));
        double m = v - c;

        double r = 0, g = 0, b = 0;
        switch ((int)Math.Floor(hp))
        {
            case 0: r = c; g = x; break;
            case 1: r = x; g = c; break;
            case 2: g = c; b = x; break;
            case 3: g = x; b = c; break;
            case 4: r = x; b = c; break;
            case 5: r = c; b = x; break;
        }

        return new RgbColor(
            (byte)Math.Clamp((int)((r + m) * 255.0 + 0.5), 0, 255),
            (byte)Math.Clamp((int)((g + m) * 255.0 + 0.5), 0, 255),
            (byte)Math.Clamp((int)((b + m) * 255.0 + 0.5), 0, 255));
    }

    private static double Linearize(double v) =>
        v > 0.04045 ? Math.Pow((v + 0.055) / 1.055, 2.4) : v / 12.92;

    private static double Delinearize(double v) =>
        v > 0.0031308 ? 1.055 * Math.Pow(v, 1.0 / 2.4) - 0.055 : 12.92 * v;

    private static byte ToSrgbByte(double linear)
    {
        double clamped = Math.Clamp(linear, 0.0, 1.0);
        return (byte)Math.Clamp((int)(Delinearize(clamped) * 255.0 + 0.5), 0, 255);
    }

    private static double LabF(double t) =>
        t > 6.0 / 29.0 * (6.0 / 29.0) * (6.0 / 29.0)
            ? Math.Cbrt(t)
            : t / 3.0 * (29.0 / 6.0) * (29.0 / 6.0) + 4.0 / 29.0;

    private static double LabFinv(double t) =>
        t > 6.0 / 29.0
            ? t * t * t
            : 3.0 * (6.0 / 29.0) * (6.0 / 29.0) * (t - 4.0 / 29.0);
}
