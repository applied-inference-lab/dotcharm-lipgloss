using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Lipgloss;

/// <summary>
/// Defines the characters used to draw a box or table border.
/// </summary>
public readonly record struct Border(
    string Top = "",
    string Bottom = "",
    string Left = "",
    string Right = "",
    string TopLeft = "",
    string TopRight = "",
    string BottomLeft = "",
    string BottomRight = "",
    string MiddleLeft = "",
    string MiddleRight = "",
    string Middle = "",
    string MiddleTop = "",
    string MiddleBottom = "")
{
    /// <summary>Width of the top border edge in cells.</summary>
    public int GetTopSize() => GetEdgeWidth(TopLeft, Top, TopRight);

    /// <summary>Width of the right border edge in cells.</summary>
    public int GetRightSize() => GetEdgeWidth(TopRight, Right, BottomRight);

    /// <summary>Width of the bottom border edge in cells.</summary>
    public int GetBottomSize() => GetEdgeWidth(BottomLeft, Bottom, BottomRight);

    /// <summary>Width of the left border edge in cells.</summary>
    public int GetLeftSize() => GetEdgeWidth(TopLeft, Left, BottomLeft);

    private static int GetEdgeWidth(string a, string b, string c)
    {
        int w = Math.Max(MaxRuneWidth(a), MaxRuneWidth(b));
        return Math.Max(w, MaxRuneWidth(c));
    }

    private static int MaxRuneWidth(string s)
    {
        if (string.IsNullOrEmpty(s))
            return 0;
        int max = 0;
        foreach (var r in s.EnumerateRunes())
            max = Math.Max(max, DisplayWidth.RuneWidth(r));
        return max;
    }
}

public static partial class Lipgloss
{
    /// <summary>Empty border.</summary>
    public static Border NoBorder() => new();

    /// <summary>Standard single-line box-drawing border with 90-degree corners.</summary>
    public static Border NormalBorder() => new(
        Top: "─", Bottom: "─", Left: "│", Right: "│",
        TopLeft: "┌", TopRight: "┐", BottomLeft: "└", BottomRight: "┘",
        MiddleLeft: "├", MiddleRight: "┤", Middle: "┼", MiddleTop: "┬", MiddleBottom: "┴");

    /// <summary>Single-line border with rounded corners.</summary>
    public static Border RoundedBorder() => new(
        Top: "─", Bottom: "─", Left: "│", Right: "│",
        TopLeft: "╭", TopRight: "╮", BottomLeft: "╰", BottomRight: "╯",
        MiddleLeft: "├", MiddleRight: "┤", Middle: "┼", MiddleTop: "┬", MiddleBottom: "┴");

    /// <summary>Solid full-block border.</summary>
    public static Border BlockBorder() => new(
        Top: "█", Bottom: "█", Left: "█", Right: "█",
        TopLeft: "█", TopRight: "█", BottomLeft: "█", BottomRight: "█",
        MiddleLeft: "█", MiddleRight: "█", Middle: "█", MiddleTop: "█", MiddleBottom: "█");

    /// <summary>Outer half-block border.</summary>
    public static Border OuterHalfBlockBorder() => new(
        Top: "▀", Bottom: "▄", Left: "▌", Right: "▐",
        TopLeft: "▛", TopRight: "▜", BottomLeft: "▙", BottomRight: "▟");

    /// <summary>Inner half-block border.</summary>
    public static Border InnerHalfBlockBorder() => new(
        Top: "▄", Bottom: "▀", Left: "▐", Right: "▌",
        TopLeft: "▗", TopRight: "▖", BottomLeft: "▝", BottomRight: "▘");

    /// <summary>Heavy/thick box-drawing border.</summary>
    public static Border ThickBorder() => new(
        Top: "━", Bottom: "━", Left: "┃", Right: "┃",
        TopLeft: "┏", TopRight: "┓", BottomLeft: "┗", BottomRight: "┛",
        MiddleLeft: "┣", MiddleRight: "┫", Middle: "╋", MiddleTop: "┳", MiddleBottom: "┻");

    /// <summary>Double-line box-drawing border.</summary>
    public static Border DoubleBorder() => new(
        Top: "═", Bottom: "═", Left: "║", Right: "║",
        TopLeft: "╔", TopRight: "╗", BottomLeft: "╚", BottomRight: "╝",
        MiddleLeft: "╠", MiddleRight: "╣", Middle: "╬", MiddleTop: "╦", MiddleBottom: "╩");

    /// <summary>Invisible space-filled border.</summary>
    public static Border HiddenBorder() => new(
        Top: " ", Bottom: " ", Left: " ", Right: " ",
        TopLeft: " ", TopRight: " ", BottomLeft: " ", BottomRight: " ",
        MiddleLeft: " ", MiddleRight: " ", Middle: " ", MiddleTop: " ", MiddleBottom: " ");

    /// <summary>Markdown-compatible pipe/dash border.</summary>
    public static Border MarkdownBorder() => new(
        Top: "-", Bottom: "-", Left: "|", Right: "|",
        TopLeft: "|", TopRight: "|", BottomLeft: "|", BottomRight: "|",
        MiddleLeft: "|", MiddleRight: "|", Middle: "|", MiddleTop: "|", MiddleBottom: "|");

    /// <summary>ASCII-only + / - / | border.</summary>
    public static Border ASCIIBorder() => new(
        Top: "-", Bottom: "-", Left: "|", Right: "|",
        TopLeft: "+", TopRight: "+", BottomLeft: "+", BottomRight: "+",
        MiddleLeft: "+", MiddleRight: "+", Middle: "+", MiddleTop: "+", MiddleBottom: "+");
}
