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
        string str;
        if (!string.IsNullOrEmpty(_value))
        {
            if (strs.Length == 0)
                str = _value;
            else
                str = _value + " " + string.Join(" ", strs);
        }
        else
        {
            str = string.Join(" ", strs);
        }

        if (_transform is not null)
            str = _transform(str);

        str = ConvertTabs(str);
        str = str.Replace("\r\n", "\n");

        bool inline = _inline ?? false;
        if (inline)
            str = str.Replace("\n", " ");

        int hBorder = GetHorizontalBorderSize();
        int vBorder = GetVerticalBorderSize();
        int width = Math.Max(0, GetWidth() - hBorder);
        int height = Math.Max(0, GetHeight() - vBorder);

        int topPad = GetPaddingTop();
        int rightPad = GetPaddingRight();
        int bottomPad = GetPaddingBottom();
        int leftPad = GetPaddingLeft();

        // Word wrap to inner width if Width is set and not inline
        if (!inline && width > 0)
        {
            int wrapWidth = Math.Max(1, width - leftPad - rightPad);
            str = AnsiEscape.WordWrap(str, wrapWidth);
        }

        // Core SGR text style
        bool hasUnderline = (_underline ?? Ansi.UnderlineStyle.None) != Ansi.UnderlineStyle.None;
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

        if (te.HasAny)
            str = te.Apply(str);

        // Padding (inside border)
        if (!inline)
        {
            if (leftPad > 0) str = PadLeft(str, leftPad, teWhitespace);
            if (rightPad > 0) str = PadRight(str, rightPad, teWhitespace);
            if (topPad > 0) str = PadTop(str, topPad);
            if (bottomPad > 0) str = PadBottom(str, bottomPad);
        }

        // Alignment & fixed Height/Width
        if (height > 0)
            str = AlignVertical(str, _alignVertical ?? Position.Top, height);

        int numLines = Lipgloss.Height(str);
        if (width > 0 || numLines > 1)
            str = AlignHorizontal(str, _alignHorizontal ?? Position.Left, width, teWhitespace);

        // Borders
        if (!inline && _borderStyle.HasValue)
            str = ApplyBorder(str);

        // Margins
        if (!inline)
            str = ApplyMargins(str);

        // MaxWidth / MaxHeight truncation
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
            string line = lines[i];
            int gap = targetWidth - AnsiEscape.StringWidth(line);
            if (gap <= 0)
            {
                sb.Append(line);
                continue;
            }

            if (pos == Position.Right)
            {
                string pad = new(' ', gap);
                sb.Append(ws.HasAny ? ws.Apply(pad) : pad);
                sb.Append(line);
            }
            else if (pos == Position.Center)
            {
                int left = gap / 2;
                int right = left + gap % 2;
                string lPad = new(' ', left);
                string rPad = new(' ', right);
                if (left > 0) sb.Append(ws.HasAny ? ws.Apply(lPad) : lPad);
                sb.Append(line);
                if (right > 0) sb.Append(ws.HasAny ? ws.Apply(rPad) : rPad);
            }
            else
            {
                sb.Append(line);
                string pad = new(' ', gap);
                sb.Append(ws.HasAny ? ws.Apply(pad) : pad);
            }
        }

        return sb.ToString();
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

        string topStyle(string s) => StyleBorderPart(s, _borderTopFg, _borderTopBg);
        string rightStyle(string s) => StyleBorderPart(s, _borderRightFg, _borderRightBg);
        string bottomStyle(string s) => StyleBorderPart(s, _borderBottomFg, _borderBottomBg);
        string leftStyle(string s) => StyleBorderPart(s, _borderLeftFg, _borderLeftBg);

        if (hasTop)
        {
            if (hasLeft && !string.IsNullOrEmpty(b.TopLeft)) sb.Append(topStyle(b.TopLeft));
            if (width > 0 && !string.IsNullOrEmpty(b.Top)) sb.Append(topStyle(RepeatToWidth(b.Top, width)));
            if (hasRight && !string.IsNullOrEmpty(b.TopRight)) sb.Append(topStyle(b.TopRight));
            sb.Append('\n');
        }

        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) sb.Append('\n');
            if (hasLeft && !string.IsNullOrEmpty(b.Left)) sb.Append(leftStyle(b.Left));
            sb.Append(lines[i]);
            int pad = width - AnsiEscape.StringWidth(lines[i]);
            if (pad > 0) sb.Append(' ', pad);
            if (hasRight && !string.IsNullOrEmpty(b.Right)) sb.Append(rightStyle(b.Right));
        }

        if (hasBottom)
        {
            sb.Append('\n');
            if (hasLeft && !string.IsNullOrEmpty(b.BottomLeft)) sb.Append(bottomStyle(b.BottomLeft));
            if (width > 0 && !string.IsNullOrEmpty(b.Bottom)) sb.Append(bottomStyle(RepeatToWidth(b.Bottom, width)));
            if (hasRight && !string.IsNullOrEmpty(b.BottomRight)) sb.Append(bottomStyle(b.BottomRight));
        }

        return sb.ToString();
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
