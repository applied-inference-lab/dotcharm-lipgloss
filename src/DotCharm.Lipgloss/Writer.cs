using System.Text;
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Lipgloss;

/// <summary>
/// Terminal color profile detection, SGR downsampling, and Writer/Print helpers.
/// </summary>
public static partial class Lipgloss
{
    private static ColorProfile? _detectedProfile;

    /// <summary>
    /// Gets or sets the default <see cref="ColorProfile"/> used by <see cref="Print"/>, <see cref="Println"/>,
    /// <see cref="Sprint"/>, and <see cref="Sprintln"/>.
    /// </summary>
    public static ColorProfile DefaultProfile
    {
        get => _detectedProfile ??= DetectColorProfile();
        set => _detectedProfile = value;
    }

    /// <summary>
    /// Detects the active terminal <see cref="ColorProfile"/> from environment variables and TTY state.
    /// </summary>
    public static ColorProfile DetectColorProfile()
    {
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR")))
            return ColorProfile.Ascii;

        string? cliForce = Environment.GetEnvironmentVariable("CLICOLOR_FORCE");
        bool forced = !string.IsNullOrEmpty(cliForce) && cliForce != "0";
        if (Console.IsOutputRedirected && !forced)
            return ColorProfile.NoTty;

        if (IsTrueColorEnv())
            return ColorProfile.TrueColor;

        if (DetectFromTerm(Environment.GetEnvironmentVariable("TERM")) is { } termProfile)
            return termProfile;

        return OperatingSystem.IsWindows() ? ColorProfile.TrueColor : ColorProfile.Ansi256;
    }

    private static bool IsTrueColorEnv()
    {
        string? colorTerm = Environment.GetEnvironmentVariable("COLORTERM")?.ToLowerInvariant();
        return colorTerm is "truecolor" or "24bit"
               || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WT_SESSION"));
    }

    private static ColorProfile? DetectFromTerm(string? term)
    {
        if (term is null)
            return null;

        string lower = term.ToLowerInvariant();
        if (lower == "dumb")
            return ColorProfile.Ascii;
        if (lower.Contains("256color", StringComparison.Ordinal))
            return ColorProfile.Ansi256;
        if (lower.Contains("truecolor", StringComparison.Ordinal) || lower.Contains("24bit", StringComparison.Ordinal))
            return ColorProfile.TrueColor;

        return null;
    }

    /// <summary>
    /// Heuristic detection of whether the terminal has a dark background.
    /// </summary>
    public static bool HasDarkBackground()
    {
        string? colorFgBg = Environment.GetEnvironmentVariable("COLORFGBG");
        if (!string.IsNullOrEmpty(colorFgBg))
        {
            string[] parts = colorFgBg.Split(';');
            if (parts.Length >= 2 && int.TryParse(parts[^1], out int bg))
                return bg < 7 || bg == 8;
        }
        return true;
    }

    /// <summary>
    /// Prints values to stdout, downsampling ANSI colors if needed for <see cref="DefaultProfile"/>.
    /// </summary>
    public static void Print(params object?[] values) =>
        Console.Write(Sprint(values));

    /// <summary>
    /// Prints values followed by a newline to stdout, downsampling ANSI colors if needed.
    /// </summary>
    public static void Println(params object?[] values) =>
        Console.WriteLine(string.Join(" ", values.Select(v => Downsample(v?.ToString() ?? string.Empty, DefaultProfile))));

    /// <summary>
    /// Formats values for stdout, downsampling ANSI colors for <see cref="DefaultProfile"/>.
    /// </summary>
    public static string Sprint(params object?[] values) =>
        string.Concat(values.Select(v => Downsample(v?.ToString() ?? string.Empty, DefaultProfile)));

    /// <summary>
    /// Formats values with a trailing newline, downsampling ANSI colors for <see cref="DefaultProfile"/>.
    /// </summary>
    public static string Sprintln(params object?[] values) =>
        string.Join(" ", values.Select(v => Downsample(v?.ToString() ?? string.Empty, DefaultProfile))) + Environment.NewLine;

    /// <summary>
    /// Writes values to <paramref name="writer"/>, downsampling colors for <paramref name="profile"/>.
    /// </summary>
    public static void Fprint(TextWriter writer, ColorProfile profile, params object?[] values) =>
        writer.Write(string.Concat(values.Select(v => Downsample(v?.ToString() ?? string.Empty, profile))));

    /// <summary>
    /// Writes values with a trailing newline to <paramref name="writer"/>, downsampling colors for <paramref name="profile"/>.
    /// </summary>
    public static void Fprintln(TextWriter writer, ColorProfile profile, params object?[] values) =>
        writer.WriteLine(string.Join(" ", values.Select(v => Downsample(v?.ToString() ?? string.Empty, profile))));

    /// <summary>
    /// Downsamples ANSI SGR color sequences in <paramref name="text"/> to match <paramref name="profile"/>.
    /// </summary>
    public static string Downsample(string text, ColorProfile profile)
    {
        if (string.IsNullOrEmpty(text) || profile == ColorProfile.TrueColor)
            return text;

        if (profile == ColorProfile.NoTty)
            return AnsiEscape.Strip(text);

        if (!text.Contains('\x1b'))
            return text;

        var sb = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '\x1b')
            {
                int seqLen = AnsiEscape.MatchEscapeSequence(text, i);
                string seq = text.Substring(i, seqLen);
                bool isSgr = seq.StartsWith("\x1b[", StringComparison.Ordinal) && seq.EndsWith('m');
                sb.Append(isSgr ? ConvertSgrSequence(seq, profile) : seq);
                i += seqLen;
                continue;
            }

            sb.Append(text[i]);
            i++;
        }
        return sb.ToString();
    }

    private static string ConvertSgrSequence(string seq, ColorProfile profile)
    {
        string inner = seq[2..^1];
        if (string.IsNullOrEmpty(inner))
            return seq;

        string[] parts = inner.Split(';');
        var outParts = new List<string>(parts.Length);
        int i = 0;

        while (i < parts.Length)
        {
            int consumed = TryConvertExtendedColor(parts, i, profile, outParts);
            if (consumed > 0)
            {
                i += consumed;
                continue;
            }

            if (profile != ColorProfile.Ascii || !IsBasicAsciiColorCode(parts[i]))
                outParts.Add(parts[i]);

            i++;
        }

        return outParts.Count == 0 ? string.Empty : $"\x1b[{string.Join(';', outParts)}m";
    }

    private static int TryConvertExtendedColor(string[] parts, int i, ColorProfile profile, List<string> outParts)
    {
        if (parts[i] is not ("38" or "48") || i + 1 >= parts.Length)
            return 0;

        bool fg = parts[i] == "38";
        if (parts[i + 1] == "2" && i + 4 < parts.Length &&
            byte.TryParse(parts[i + 2], out byte r) &&
            byte.TryParse(parts[i + 3], out byte g) &&
            byte.TryParse(parts[i + 4], out byte b))
        {
            if (new RgbColor(r, g, b).ToSgrParam(fg, profile) is { } param)
                outParts.Add(param);
            return 5;
        }

        if (parts[i + 1] == "5" && i + 2 < parts.Length &&
            byte.TryParse(parts[i + 2], out byte idx))
        {
            if (new AnsiColor(idx).ToSgrParam(fg, profile) is { } param)
                outParts.Add(param);
            return 3;
        }

        return 0;
    }

    private static bool IsBasicAsciiColorCode(string part) =>
        int.TryParse(part, out int code) &&
        ((code >= 30 && code <= 39) || (code >= 40 && code <= 49) ||
         (code >= 90 && code <= 97) || (code >= 100 && code <= 107));
}
