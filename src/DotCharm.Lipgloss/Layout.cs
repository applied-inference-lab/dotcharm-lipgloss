using System.Globalization;
using System.Text;
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Lipgloss;

/// <summary>
/// A styled character range for use with <see cref="Lipgloss.StyleRanges"/>.
/// </summary>
public readonly record struct StyleRange(int Start, int End, Style Style);

public static partial class Lipgloss
{
    /// <summary>
    /// Creates a new empty <see cref="Style"/>.
    /// </summary>
    public static Style NewStyle() => new();

    /// <summary>
    /// Creates a <see cref="StyleRange"/> covering <c>[start, end)</c>.
    /// </summary>
    public static StyleRange NewRange(int start, int end, Style style) => new(start, end, style);

    /// <summary>
    /// Returns the maximum cell width across all lines in <paramref name="str"/>, ignoring ANSI sequences.
    /// </summary>
    public static int Width(string str)
    {
        if (string.IsNullOrEmpty(str))
            return 0;

        int max = 0;
        foreach (string line in str.Split('\n'))
        {
            int w = AnsiEscape.StringWidth(line);
            if (w > max)
                max = w;
        }
        return max;
    }

    /// <summary>
    /// Returns the number of lines in <paramref name="str"/>.
    /// </summary>
    public static int Height(string str)
    {
        if (str is null)
            return 0;
        int count = 1;
        foreach (char c in str)
        {
            if (c == '\n')
                count++;
        }
        return count;
    }

    /// <summary>
    /// Returns <c>(Width, Height)</c> of <paramref name="str"/> in terminal cells.
    /// </summary>
    public static (int Width, int Height) Size(string str) => (Width(str), Height(str));

    internal static (string[] Lines, int Widest) GetLines(string str)
    {
        string normalized = str.Replace("\r\n", "\n");
        string[] lines = normalized.Split('\n');
        int widest = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            int w = AnsiEscape.StringWidth(lines[i]);
            if (w > widest)
                widest = w;
        }
        return (lines, widest);
    }

    /// <summary>
    /// Horizontally joins multi-line text blocks along vertical alignment <paramref name="pos"/>.
    /// </summary>
    public static string JoinHorizontal(Position pos, params string[] strs)
    {
        if (strs.Length == 0) return string.Empty;
        if (strs.Length == 1) return strs[0];

        var blocks = new List<string>[strs.Length];
        var maxWidths = new int[strs.Length];
        int maxHeight = 0;

        for (int i = 0; i < strs.Length; i++)
        {
            (string[] lines, int widest) = GetLines(strs[i]);
            blocks[i] = [.. lines];
            maxWidths[i] = widest;
            if (lines.Length > maxHeight)
                maxHeight = lines.Length;
        }

        for (int i = 0; i < blocks.Length; i++)
        {
            int diff = maxHeight - blocks[i].Count;
            if (diff <= 0)
                continue;

            var extra = Enumerable.Repeat(string.Empty, diff).ToArray();
            if (pos == Position.Top)
            {
                blocks[i].AddRange(extra);
            }
            else if (pos == Position.Bottom)
            {
                blocks[i].InsertRange(0, extra);
            }
            else
            {
                int split = (int)Math.Round(diff * pos.Clamped, MidpointRounding.AwayFromZero);
                int top = split;
                int bottom = diff - top;
                if (top > 0)
                    blocks[i].InsertRange(0, Enumerable.Repeat(string.Empty, top));
                if (bottom > 0)
                    blocks[i].AddRange(Enumerable.Repeat(string.Empty, bottom));
            }
        }

        var sb = new StringBuilder();
        for (int row = 0; row < maxHeight; row++)
        {
            if (row > 0)
                sb.Append('\n');

            for (int col = 0; col < blocks.Length; col++)
            {
                string line = blocks[col][row];
                sb.Append(line);
                int pad = maxWidths[col] - AnsiEscape.StringWidth(line);
                if (pad > 0)
                    sb.Append(' ', pad);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Vertically joins multi-line text blocks along horizontal alignment <paramref name="pos"/>.
    /// </summary>
    public static string JoinVertical(Position pos, params string[] strs)
    {
        if (strs.Length == 0) return string.Empty;
        if (strs.Length == 1) return strs[0];

        var blocks = new string[strs.Length][];
        var maxWidths = new int[strs.Length];
        int maxWidth = 0;

        for (int i = 0; i < strs.Length; i++)
        {
            (string[] lines, int widest) = GetLines(strs[i]);
            blocks[i] = lines;
            maxWidths[i] = widest;
            if (widest > maxWidth)
                maxWidth = widest;
        }

        var sb = new StringBuilder();
        for (int i = 0; i < blocks.Length; i++)
        {
            if (i > 0)
                sb.Append('\n');

            for (int j = 0; j < blocks[i].Length; j++)
            {
                if (j > 0)
                    sb.Append('\n');

                string line = blocks[i][j];
                int w = maxWidth - AnsiEscape.StringWidth(line);
                if (w > 0)
                {
                    if (pos == Position.Left)
                    {
                        sb.Append(line);
                        sb.Append(' ', w);
                    }
                    else if (pos == Position.Right)
                    {
                        sb.Append(' ', w);
                        sb.Append(line);
                    }
                    else
                    {
                        int split = (int)Math.Round(w * pos.Clamped, MidpointRounding.AwayFromZero);
                        int right = w - split;
                        int left = w - right;
                        if (left > 0) sb.Append(' ', left);
                        sb.Append(line);
                        if (right > 0) sb.Append(' ', right);
                    }
                }
                else
                {
                    sb.Append(line);
                }
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Places <paramref name="str"/> in a box of <paramref name="width"/> x <paramref name="height"/>.
    /// </summary>
    public static string Place(int width, int height, Position hPos, Position vPos, string str, params WhitespaceOption[] opts) =>
        PlaceVertical(height, vPos, PlaceHorizontal(width, hPos, str, opts), opts);

    /// <summary>
    /// Places <paramref name="str"/> horizontally in a box of <paramref name="width"/>.
    /// </summary>
    public static string PlaceHorizontal(int width, Position pos, string str, params WhitespaceOption[] opts)
    {
        (string[] lines, int contentWidth) = GetLines(str);
        int gap = width - contentWidth;
        if (gap <= 0)
            return str;

        var ws = new WhitespaceRenderer(opts);
        var sb = new StringBuilder();

        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0)
                sb.Append('\n');

            string line = lines[i];
            int shortBy = Math.Max(0, contentWidth - AnsiEscape.StringWidth(line));
            int totalGap = gap + shortBy;

            if (pos == Position.Left)
            {
                sb.Append(line);
                sb.Append(ws.Render(totalGap));
            }
            else if (pos == Position.Right)
            {
                sb.Append(ws.Render(totalGap));
                sb.Append(line);
            }
            else
            {
                int split = (int)Math.Round(totalGap * pos.Clamped, MidpointRounding.AwayFromZero);
                int left = totalGap - split;
                int right = totalGap - left;
                sb.Append(ws.Render(left));
                sb.Append(line);
                sb.Append(ws.Render(right));
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Places <paramref name="str"/> vertically in a box of <paramref name="height"/>.
    /// </summary>
    public static string PlaceVertical(int height, Position pos, string str, params WhitespaceOption[] opts)
    {
        int contentHeight = Height(str);
        int gap = height - contentHeight;
        if (gap <= 0)
            return str;

        (_, int contentWidth) = GetLines(str);
        var ws = new WhitespaceRenderer(opts);
        string emptyLine = ws.Render(contentWidth);
        var sb = new StringBuilder();

        if (pos == Position.Top)
        {
            sb.Append(str);
            for (int i = 0; i < gap; i++)
            {
                sb.Append('\n');
                sb.Append(emptyLine);
            }
        }
        else if (pos == Position.Bottom)
        {
            for (int i = 0; i < gap; i++)
            {
                sb.Append(emptyLine);
                sb.Append('\n');
            }
            sb.Append(str);
        }
        else
        {
            int split = (int)Math.Round(gap * pos.Clamped, MidpointRounding.AwayFromZero);
            int top = gap - split;
            int bottom = gap - top;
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
        }

        return sb.ToString();
    }

    /// <summary>
    /// Applies styles to specific rune index ranges <c>[Start, End)</c> in <paramref name="str"/>,
    /// preserving any existing ANSI escape sequences outside those ranges.
    /// </summary>
    public static string StyleRanges(string str, params StyleRange[] ranges)
    {
        if (string.IsNullOrEmpty(str) || ranges.Length == 0)
            return str;

        var tokens = AnsiEscape.Tokenize(str);
        var sb = new StringBuilder(str.Length);
        int runeIdx = 0;

        foreach (AnsiEscape.Token tok in tokens)
        {
            if (tok.IsEscape)
            {
                sb.Append(tok.Text);
                continue;
            }

            Style? matched = null;
            for (int r = 0; r < ranges.Length; r++)
            {
                if (runeIdx >= ranges[r].Start && runeIdx < ranges[r].End)
                {
                    matched = ranges[r].Style;
                    break;
                }
            }

            sb.Append(matched is not null ? matched.Render(tok.Text) : tok.Text);
            runeIdx += tok.Text.EnumerateRunes().Count();
        }

        return sb.ToString();
    }

    /// <summary>
    /// Applies <paramref name="matched"/> to characters at the given rune <paramref name="indices"/>
    /// and <paramref name="unmatched"/> to all other characters.
    /// </summary>
    public static string StyleRunes(string str, int[] indices, Style matched, Style unmatched)
    {
        if (string.IsNullOrEmpty(str))
            return str;

        var set = new HashSet<int>(indices);
        var tokens = AnsiEscape.Tokenize(str);
        var sb = new StringBuilder(str.Length);
        int runeIdx = 0;

        foreach (AnsiEscape.Token tok in tokens)
        {
            if (tok.IsEscape)
            {
                sb.Append(tok.Text);
                continue;
            }

            bool isMatch = set.Contains(runeIdx);
            sb.Append(isMatch ? matched.Render(tok.Text) : unmatched.Render(tok.Text));
            runeIdx += tok.Text.EnumerateRunes().Count();
        }

        return sb.ToString();
    }
}
