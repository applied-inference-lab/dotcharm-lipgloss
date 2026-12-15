using System.Text;
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Lipgloss;

public sealed partial class Style
{
    /// <summary>
    /// Applies this style to the given strings (joined by space, prepending <see cref="Value"/> if set).
    /// </summary>
    public string Render(params string[] strs)
    {
        string str = ResolveInputText(strs);
        bool inline = _inline ?? false;
        if (inline)
            str = str.Replace("\n", " ");

        int width = Math.Max(0, GetWidth() - GetHorizontalBorderSize());
        int height = Math.Max(0, GetHeight() - GetVerticalBorderSize());
        int leftPad = GetPaddingLeft();
        int rightPad = GetPaddingRight();

        if (!inline && width > 0)
            str = AnsiEscape.WordWrap(str, Math.Max(1, width - leftPad - rightPad));

        (AnsiSgrStyle te, AnsiSgrStyle teWhitespace) = BuildSgrStyles();
        if (te.HasAny)
            str = te.Apply(str);

        if (!inline)
            str = ApplyPadding(str, leftPad, rightPad, teWhitespace);

        if (height > 0)
            str = AlignVertical(str, _alignVertical ?? Position.Top, height);

        if (width > 0 || Lipgloss.Height(str) > 1)
            str = AlignHorizontal(str, _alignHorizontal ?? Position.Left, width, teWhitespace);

        if (!inline && _borderStyle.HasValue)
            str = ApplyBorder(str);

        if (!inline)
            str = ApplyMargins(str);

        return ApplyMaxBounds(str);
    }

    private string ResolveInputText(string[] strs)
    {
        string joined = string.Join(" ", strs);
        string str;
        if (string.IsNullOrEmpty(_value))
            str = joined;
        else
            str = strs.Length == 0 ? _value : _value + " " + joined;

        if (_transform is not null)
            str = _transform(str);

        return ConvertTabs(str).Replace("\r\n", "\n");
    }

    private (AnsiSgrStyle Text, AnsiSgrStyle Whitespace) BuildSgrStyles()
    {
        bool colorWhitespace = _colorWhitespace ?? true;
        bool reverse = _reverse ?? false;

        var te = new AnsiSgrStyle
        {
            Bold = _bold ?? false,
            Italic = _italic ?? false,
            Underline = _underline ?? Ansi.UnderlineStyle.None,
            Strikethrough = _strikethrough ?? false,
            Reverse = reverse,
            Blink = _blink ?? false,
            Faint = _faint ?? false,
            Foreground = _foreground,
            Background = _background,
            UnderlineColor = _underlineColor,
            Hyperlink = _hyperlink,
            HyperlinkParams = _hyperlinkParams,
        };

        var teWhitespace = new AnsiSgrStyle
        {
            Reverse = reverse,
            Foreground = reverse ? _foreground : null,
            Background = colorWhitespace ? _background : null,
            UnderlineColor = colorWhitespace ? _underlineColor : null,
        };

        return (te, teWhitespace);
    }

    private string ApplyPadding(string str, int leftPad, int rightPad, AnsiSgrStyle ws)
    {
        int topPad = GetPaddingTop();
        int bottomPad = GetPaddingBottom();
        if (leftPad > 0) str = PadLeft(str, leftPad, ws);
        if (rightPad > 0) str = PadRight(str, rightPad, ws);
        if (topPad > 0) str = PadTop(str, topPad);
        if (bottomPad > 0) str = PadBottom(str, bottomPad);
        return str;
    }

    private string ApplyMaxBounds(string str)
    {
        int maxWidth = GetMaxWidth();
        if (maxWidth > 0)
        {
            string[] lines = str.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = AnsiEscape.Truncate(lines[i], maxWidth);
            str = string.Join('\n', lines);
        }

        int maxHeight = GetMaxHeight();
        if (maxHeight > 0)
        {
            string[] lines = str.Split('\n');
            if (lines.Length > maxHeight)
                str = string.Join('\n', lines[..maxHeight]);
        }

        return str;
    }

    private string ConvertTabs(string str)
    {
        int tw = _tabWidth ?? 4;
        if (tw < 0) return str;
        if (tw == 0) return str.Replace("\t", string.Empty);
        return str.Replace("\t", new string(' ', tw));
    }

    private static string PadLeft(string str, int n, AnsiSgrStyle ws)
    {
        string pad = ws.HasAny ? ws.Apply(new string(' ', n)) : new string(' ', n);
        string[] lines = str.Split('\n');
        for (int i = 0; i < lines.Length; i++)
            lines[i] = pad + lines[i];
        return string.Join('\n', lines);
    }

    private static string PadRight(string str, int n, AnsiSgrStyle ws)
    {
        string pad = ws.HasAny ? ws.Apply(new string(' ', n)) : new string(' ', n);
        string[] lines = str.Split('\n');
        for (int i = 0; i < lines.Length; i++)
            lines[i] = lines[i] + pad;
        return string.Join('\n', lines);
    }

    private static string PadTop(string str, int n) =>
        new string('\n', n) + str;

    private static string PadBottom(string str, int n) =>
        str + new string('\n', n);

    private static string AlignHorizontal(string str, Position pos, int width, AnsiSgrStyle ws)
    {
        (string[] lines, int widest) = Lipgloss.GetLines(str);
        int targetWidth = Math.Max(widest, width);
        var sb = new StringBuilder();

        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) sb.Append('\n');
            AlignSingleLine(sb, lines[i], targetWidth, pos, ws);
        }

        return sb.ToString();
    }

    private static void AlignSingleLine(StringBuilder sb, string line, int targetWidth, Position pos, AnsiSgrStyle ws)
    {
        int gap = targetWidth - AnsiEscape.StringWidth(line);
        if (gap <= 0)
        {
            sb.Append(line);
            return;
        }

        if (pos == Position.Right)
        {
            sb.Append(RenderPaddingSpaces(gap, ws));
            sb.Append(line);
        }
        else if (pos == Position.Center)
        {
            int left = gap / 2;
            int right = left + gap % 2;
            sb.Append(RenderPaddingSpaces(left, ws));
            sb.Append(line);
            sb.Append(RenderPaddingSpaces(right, ws));
        }
        else
        {
            sb.Append(line);
            sb.Append(RenderPaddingSpaces(gap, ws));
        }
    }

    private static string RenderPaddingSpaces(int count, AnsiSgrStyle ws)
    {
        if (count <= 0) return string.Empty;
        string pad = new(' ', count);
        return ws.HasAny ? ws.Apply(pad) : pad;
    }

    private static string AlignVertical(string str, Position pos, int height)
    {
        int strHeight = Lipgloss.Height(str);
        if (height <= strHeight)
            return str;

        int diff = height - strHeight;
        if (pos == Position.Top)
            return str + new string('\n', diff);
        if (pos == Position.Bottom)
            return new string('\n', diff) + str;

        int top = diff / 2;
        int bottom = diff - top;
        return new string('\n', top) + str + new string('\n', bottom);
    }

    private string ApplyBorder(string str)
    {
        Border b = _borderStyle!.Value;
        bool hasTop = GetBorderTop();
        bool hasRight = GetBorderRight();
        bool hasBottom = GetBorderBottom();
        bool hasLeft = GetBorderLeft();

        if (!hasTop && !hasRight && !hasBottom && !hasLeft)
            return str;

        (string[] lines, int width) = Lipgloss.GetLines(str);
        var sb = new StringBuilder();

        if (hasTop)
        {
            AppendHorizontalBorderEdge(sb, hasLeft ? b.TopLeft : "", b.Top, hasRight ? b.TopRight : "", width, _borderTopFg, _borderTopBg);
            sb.Append('\n');
        }

        AppendBorderedBody(sb, lines, width, hasLeft ? b.Left : "", hasRight ? b.Right : "");

        if (hasBottom)
        {
            sb.Append('\n');
            AppendHorizontalBorderEdge(sb, hasLeft ? b.BottomLeft : "", b.Bottom, hasRight ? b.BottomRight : "", width, _borderBottomFg, _borderBottomBg);
        }

        return sb.ToString();
    }

    private static void AppendHorizontalBorderEdge(
        StringBuilder sb, string leftCorner, string edgeChar, string rightCorner,
        int width, ITerminalColor? fg, ITerminalColor? bg)
    {
        if (!string.IsNullOrEmpty(leftCorner))
            sb.Append(StyleBorderPart(leftCorner, fg, bg));
        if (width > 0 && !string.IsNullOrEmpty(edgeChar))
            sb.Append(StyleBorderPart(RepeatToWidth(edgeChar, width), fg, bg));
        if (!string.IsNullOrEmpty(rightCorner))
            sb.Append(StyleBorderPart(rightCorner, fg, bg));
    }

    private void AppendBorderedBody(StringBuilder sb, string[] lines, int width, string leftEdge, string rightEdge)
    {
        string styledLeft = string.IsNullOrEmpty(leftEdge) ? string.Empty : StyleBorderPart(leftEdge, _borderLeftFg, _borderLeftBg);
        string styledRight = string.IsNullOrEmpty(rightEdge) ? string.Empty : StyleBorderPart(rightEdge, _borderRightFg, _borderRightBg);

        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) sb.Append('\n');
            sb.Append(styledLeft);
            sb.Append(lines[i]);
            int pad = width - AnsiEscape.StringWidth(lines[i]);
            if (pad > 0) sb.Append(' ', pad);
            sb.Append(styledRight);
        }
    }

    private string ApplyMargins(string str)
    {
        int top = GetMarginTop();
        int right = GetMarginRight();
        int bottom = GetMarginBottom();
        int left = GetMarginLeft();

        if (top == 0 && right == 0 && bottom == 0 && left == 0)
            return str;

        var marginStyle = new AnsiSgrStyle { Background = _marginBackground };

        if (left > 0) str = PadLeft(str, left, marginStyle);
        if (right > 0) str = PadRight(str, right, marginStyle);

        if (top > 0 || bottom > 0)
        {
            (_, int width) = Lipgloss.GetLines(str);
            string emptyLine = marginStyle.HasAny ? marginStyle.Apply(new string(' ', width)) : new string(' ', width);
            var sb = new StringBuilder();
            for (int i = 0; i < top; i++)
            {
                sb.Append(emptyLine);
                sb.Append('\n');
            }
            sb.Append(str);
            for (int i = 0; i < bottom; i++)
            {
                sb.Append('\n');
                sb.Append(emptyLine);
            }
            str = sb.ToString();
        }

        return str;
    }

    private static string StyleBorderPart(string s, ITerminalColor? fg, ITerminalColor? bg)
    {
        if (fg is null && bg is null)
            return s;
        var st = new AnsiSgrStyle { Foreground = fg, Background = bg };
        return st.Apply(s);
    }

    private static string RepeatToWidth(string ch, int targetWidth)
    {
        if (string.IsNullOrEmpty(ch) || targetWidth <= 0)
            return string.Empty;
        int w = Math.Max(1, AnsiEscape.StringWidth(ch));
        int count = targetWidth / w;
        var sb = new StringBuilder(count * ch.Length);
        for (int i = 0; i < count; i++)
            sb.Append(ch);
        int rem = targetWidth - count * w;
        if (rem > 0)
            sb.Append(' ', rem);
        return sb.ToString();
    }
}
