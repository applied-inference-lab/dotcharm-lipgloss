using System.Text;

namespace DotCharm.Lipgloss.Ansi;

/// <summary>
/// Underline styles supported by Lipgloss v2.
/// </summary>
public enum UnderlineStyle
{
    /// <summary>No underline.</summary>
    None = 0,
    /// <summary>Single straight underline.</summary>
    Single = 1,
    /// <summary>Double underline.</summary>
    Double = 2,
    /// <summary>Curly/wavy underline.</summary>
    Curly = 3,
    /// <summary>Dotted underline.</summary>
    Dotted = 4,
    /// <summary>Dashed underline.</summary>
    Dashed = 5,
}

internal sealed class AnsiSgrStyle
{
    public bool Bold { get; set; }
    public bool Italic { get; set; }
    public UnderlineStyle Underline { get; set; }
    public bool Strikethrough { get; set; }
    public bool Reverse { get; set; }
    public bool Blink { get; set; }
    public bool Faint { get; set; }
    public ITerminalColor? Foreground { get; set; }
    public ITerminalColor? Background { get; set; }
    public ITerminalColor? UnderlineColor { get; set; }
    public string? Hyperlink { get; set; }
    public string? HyperlinkParams { get; set; }

    public bool HasAny =>
        Bold || Italic || Underline != UnderlineStyle.None || Strikethrough ||
        Reverse || Blink || Faint || Foreground is not null || Background is not null ||
        UnderlineColor is not null || !string.IsNullOrEmpty(Hyperlink);

    public string Apply(string text, ColorProfile profile = ColorProfile.TrueColor)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        string sgr = BuildSgrPrefix(profile);
        bool hasLink = !string.IsNullOrEmpty(Hyperlink);

        if (string.IsNullOrEmpty(sgr) && !hasLink)
            return text;

        var lines = text.Replace("\r\n", "\n").Split('\n');
        var sb = new StringBuilder(text.Length + lines.Length * 16);

        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0)
                sb.Append('\n');

            if (hasLink)
                sb.Append($"\x1b]8;{HyperlinkParams ?? string.Empty};{Hyperlink}\x1b\\");

            if (!string.IsNullOrEmpty(sgr))
                sb.Append(sgr);

            sb.Append(lines[i]);

            if (!string.IsNullOrEmpty(sgr))
                sb.Append("\x1b[0m");

            if (hasLink)
                sb.Append("\x1b]8;;\x1b\\");
        }

        return sb.ToString();
    }

    internal string BuildSgrPrefix(ColorProfile profile = ColorProfile.TrueColor)
    {
        if (profile == ColorProfile.NoTty)
            return string.Empty;

        var codes = new List<string>(8);
        AddAttributeCodes(codes);
        AddUnderlineCode(codes);
        AddColorCodes(codes, profile);

        return codes.Count == 0 ? string.Empty : $"\x1b[{string.Join(';', codes)}m";
    }

    private void AddAttributeCodes(List<string> codes)
    {
        if (Bold) codes.Add("1");
        if (Faint) codes.Add("2");
        if (Italic) codes.Add("3");
        if (Blink) codes.Add("5");
        if (Reverse) codes.Add("7");
        if (Strikethrough) codes.Add("9");
    }

    private void AddUnderlineCode(List<string> codes)
    {
        switch (Underline)
        {
            case UnderlineStyle.Single: codes.Add("4"); break;
            case UnderlineStyle.Double: codes.Add("4:2"); break;
            case UnderlineStyle.Curly: codes.Add("4:3"); break;
            case UnderlineStyle.Dotted: codes.Add("4:4"); break;
            case UnderlineStyle.Dashed: codes.Add("4:5"); break;
        }
    }

    private void AddColorCodes(List<string> codes, ColorProfile profile)
    {
        if (Foreground?.ToSgrParam(foreground: true, profile) is { } fg)
            codes.Add(fg);

        if (Background?.ToSgrParam(foreground: false, profile) is { } bg)
            codes.Add(bg);

        if (UnderlineColor is not null && profile is ColorProfile.TrueColor or ColorProfile.Ansi256)
        {
            (byte r, byte g, byte b, _) = UnderlineColor.ToRgba();
            codes.Add(profile == ColorProfile.TrueColor
                ? $"58;2;{r};{g};{b}"
                : $"58;5;{ColorPalette.RgbToAnsi256(r, g, b)}");
        }
    }
}
