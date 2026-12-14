using System.Globalization;
using System.Text;
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Lipgloss;

/// <summary>
/// Configuration options for whitespace rendering in <see cref="Lipgloss.Place"/> and related methods.
/// </summary>
public delegate void WhitespaceOption(WhitespaceOptions options);

/// <summary>
/// Options for rendering whitespace fill characters.
/// </summary>
public sealed class WhitespaceOptions
{
    /// <summary>Fill characters to repeat (default " ").</summary>
    public string Chars { get; set; } = " ";

    /// <summary>Foreground color for whitespace characters.</summary>
    public ITerminalColor? Foreground { get; set; }

    /// <summary>Background color for whitespace characters.</summary>
    public ITerminalColor? Background { get; set; }
}

internal sealed class WhitespaceRenderer
{
    private readonly string _chars;
    private readonly AnsiSgrStyle _style;

    public WhitespaceRenderer(params WhitespaceOption[] opts)
    {
        var options = new WhitespaceOptions();
        foreach (WhitespaceOption opt in opts)
            opt(options);

        _chars = string.IsNullOrEmpty(options.Chars) ? " " : options.Chars;
        _style = new AnsiSgrStyle
        {
            Foreground = options.Foreground,
            Background = options.Background,
        };
    }

    public string Render(int width)
    {
        if (width <= 0)
            return string.Empty;

        var runes = new List<string>();
        TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(_chars);
        while (enumerator.MoveNext())
            runes.Add(enumerator.GetTextElement());

        if (runes.Count == 0)
            runes.Add(" ");

        var sb = new StringBuilder(width);
        int j = 0;
        for (int i = 0; i < width;)
        {
            string elem = runes[j];
            int w = Math.Max(1, DisplayWidth.GraphemeWidth(elem.AsSpan()));
            if (i + w > width)
                break;
            sb.Append(elem);
            i += w;
            j = (j + 1) % runes.Count;
        }

        int remaining = width - DisplayWidth.PlainStringWidth(sb.ToString());
        if (remaining > 0)
            sb.Append(' ', remaining);

        return _style.HasAny ? _style.Apply(sb.ToString()) : sb.ToString();
    }
}

public static partial class Lipgloss
{
    /// <summary>Sets the characters used to fill whitespace in <see cref="Place"/>.</summary>
    public static WhitespaceOption WithWhitespaceChars(string chars) =>
        o => o.Chars = chars;

    /// <summary>Sets the foreground color of whitespace in <see cref="Place"/>.</summary>
    public static WhitespaceOption WithWhitespaceForeground(ITerminalColor? color) =>
        o => o.Foreground = color;

    /// <summary>Sets the background color of whitespace in <see cref="Place"/>.</summary>
    public static WhitespaceOption WithWhitespaceBackground(ITerminalColor? color) =>
        o => o.Background = color;
}
