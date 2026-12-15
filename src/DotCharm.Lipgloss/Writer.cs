using System.Buffers;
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

        string? colorTerm = Environment.GetEnvironmentVariable("COLORTERM")?.ToLowerInvariant();
        if (colorTerm is "truecolor" or "24bit")
            return ColorProfile.TrueColor;

        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WT_SESSION")))
            return ColorProfile.TrueColor;

        string? term = Environment.GetEnvironmentVariable("TERM")?.ToLowerInvariant();
        if (term is not null)
        {
            if (term == "dumb")
                return ColorProfile.Ascii;
            if (term.Contains("256color", StringComparison.Ordinal))
                return ColorProfile.Ansi256;
            if (term.Contains("truecolor", StringComparison.Ordinal) || term.Contains("24bit", StringComparison.Ordinal))
                return ColorProfile.TrueColor;
        }

        // Modern Windows 10/11 & Unix terminals support TrueColor when interactive
        return OperatingSystem.IsWindows() ? ColorProfile.TrueColor : ColorProfile.Ansi256;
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
    public static void Print(params object?[] values)
    {
        using var stdout = Console.OpenStandardOutput();
        Fprint(stdout, DefaultProfile, values);
    }

    /// <summary>
    /// Prints values followed by a newline to stdout, downsampling ANSI colors if needed.
    /// </summary>
    public static void Println(params object?[] values)
    {
        using var stdout = Console.OpenStandardOutput();
        Fprintln(stdout, DefaultProfile, values);
    }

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
    /// Writes values as UTF-8 bytes to <paramref name="stream"/>, downsampling colors for <paramref name="profile"/>.
    /// </summary>
    public static void Fprint(Stream stream, ColorProfile profile, params object?[] values)
    {
        ArgumentNullException.ThrowIfNull(stream);
        for (int i = 0; i < values.Length; i++)
        {
            string s = Downsample(values[i]?.ToString() ?? string.Empty, profile);
            WriteUtf8(stream, s);
        }
    }

    /// <summary>
    /// Writes values with a trailing newline as UTF-8 bytes to <paramref name="stream"/>, downsampling colors for <paramref name="profile"/>.
    /// </summary>
    public static void Fprintln(Stream stream, ColorProfile profile, params object?[] values)
    {
        ArgumentNullException.ThrowIfNull(stream);
        for (int i = 0; i < values.Length; i++)
        {
            if (i > 0)
                stream.WriteByte((byte)' ');
            string s = Downsample(values[i]?.ToString() ?? string.Empty, profile);
            WriteUtf8(stream, s);
        }
        WriteUtf8(stream, Environment.NewLine);
    }

    private static void WriteUtf8(Stream stream, ReadOnlySpan<char> text)
    {
        if (text.IsEmpty) return;
        int maxBytes = Encoding.UTF8.GetMaxByteCount(text.Length);
        byte[] rented = ArrayPool<byte>.Shared.Rent(maxBytes);
        try
        {
            int written = Encoding.UTF8.GetBytes(text, rented);
            stream.Write(rented.AsSpan(0, written));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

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
                if (seq.StartsWith("\x1b[", StringComparison.Ordinal) && seq.EndsWith('m'))
                {
                    string converted = ConvertSgrSequence(seq, profile);
                    sb.Append(converted);
                }
                else
                {
                    sb.Append(seq);
                }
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

        for (int i = 0; i < parts.Length; i++)
        {
            if ((parts[i] is "38" or "48") && i + 1 < parts.Length)
            {
                bool fg = parts[i] == "38";
                if (parts[i + 1] == "2" && i + 4 < parts.Length &&
                    byte.TryParse(parts[i + 2], out byte r) &&
                    byte.TryParse(parts[i + 3], out byte g) &&
                    byte.TryParse(parts[i + 4], out byte b))
                {
                    string? param = new RgbColor(r, g, b).ToSgrParam(fg, profile);
                    if (param is not null)
                        outParts.Add(param);
                    i += 4;
                    continue;
                }
                if (parts[i + 1] == "5" && i + 2 < parts.Length &&
                    byte.TryParse(parts[i + 2], out byte idx))
                {
                    string? param = new AnsiColor(idx).ToSgrParam(fg, profile);
                    if (param is not null)
                        outParts.Add(param);
                    i += 2;
                    continue;
                }
            }

            // Strip basic color codes on Ascii profile
            if (profile == ColorProfile.Ascii && int.TryParse(parts[i], out int code) &&
                ((code >= 30 && code <= 39) || (code >= 40 && code <= 49) ||
                 (code >= 90 && code <= 97) || (code >= 100 && code <= 107)))
            {
                continue;
            }

            outParts.Add(parts[i]);
        }

        return outParts.Count == 0 ? string.Empty : $"\x1b[{string.Join(';', outParts)}m";
    }
}
