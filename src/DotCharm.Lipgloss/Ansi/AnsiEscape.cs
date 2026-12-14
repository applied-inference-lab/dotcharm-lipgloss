using System.Globalization;
using System.Text;

namespace DotCharm.Lipgloss.Ansi;

/// <summary>
/// ANSI escape sequence utilities: stripping, measuring display width,
/// truncating, cutting, and wrapping while preserving SGR/OSC sequences.
/// </summary>
public static class AnsiEscape
{
    private const char Esc = '\x1b';

    /// <summary>
    /// Attempts to read an ANSI escape sequence starting at <paramref name="index"/>.
    /// Returns the length of the escape sequence in chars, or 0 if not an escape sequence.
    /// </summary>
    public static int MatchEscapeSequence(string text, int index)
    {
        if (index >= text.Length || text[index] != Esc)
            return 0;

        if (index + 1 >= text.Length)
            return 1;

        char next = text[index + 1];

        // CSI sequence: ESC [ ... <0x40..0x7E>
        if (next == '[')
        {
            int i = index + 2;
            while (i < text.Length)
            {
                char c = text[i];
                if (c >= 0x40 && c <= 0x7E)
                    return i - index + 1;
                i++;
            }
            return text.Length - index;
        }

        // OSC sequence: ESC ] ... (BEL | ESC \)
        if (next == ']')
        {
            int i = index + 2;
            while (i < text.Length)
            {
                if (text[i] == '\x07')
                    return i - index + 1;
                if (text[i] == Esc && i + 1 < text.Length && text[i + 1] == '\\')
                    return i - index + 2;
                i++;
            }
            return text.Length - index;
        }

        // DCS / SOS / PM / APC: ESC P / X / ^ / _ ... ESC \
        if (next is 'P' or 'X' or '^' or '_')
        {
            int i = index + 2;
            while (i < text.Length)
            {
                if (text[i] == Esc && i + 1 < text.Length && text[i + 1] == '\\')
                    return i - index + 2;
                i++;
            }
            return text.Length - index;
        }

        // 2-byte escape sequence (e.g. ESC c, ESC 7, ESC 8, etc.)
        return 2;
    }

    /// <summary>
    /// Strips all ANSI escape sequences from <paramref name="text"/>.
    /// </summary>
    public static string Strip(string text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains(Esc))
            return text;

        var sb = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == Esc)
            {
                int len = MatchEscapeSequence(text, i);
                i += len;
                continue;
            }
            sb.Append(text[i]);
            i++;
        }
        return sb.ToString();
    }

    /// <summary>
    /// Returns the cell width of a single line (ignoring ANSI escape sequences).
    /// </summary>
    public static int StringWidth(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        string stripped = Strip(text);
        return DisplayWidth.PlainStringWidth(stripped);
    }

    /// <summary>
    /// Truncates a single-line string to at most <paramref name="maxWidth"/> cells,
    /// appending <paramref name="tail"/> if truncation occurs, while preserving ANSI SGR state
    /// and resetting with \x1b[0m if any ANSI sequence was opened.
    /// </summary>
    public static string Truncate(string text, int maxWidth, string tail = "")
    {
        if (string.IsNullOrEmpty(text) || maxWidth <= 0)
            return maxWidth <= 0 ? string.Empty : text;

        if (StringWidth(text) <= maxWidth)
            return text;

        int tailWidth = StringWidth(tail);
        int targetWidth = Math.Max(0, maxWidth - tailWidth);

        var sb = new StringBuilder(text.Length);
        int currentWidth = 0;
        bool hasAnsi = false;
        int i = 0;

        while (i < text.Length)
        {
            if (text[i] == Esc)
            {
                int seqLen = MatchEscapeSequence(text, i);
                sb.Append(text, i, seqLen);
                hasAnsi = true;
                i += seqLen;
                continue;
            }

            // Read next grapheme cluster from non-escape slice
            int nextEsc = text.IndexOf(Esc, i);
            string segment = nextEsc < 0 ? text[i..] : text[i..nextEsc];

            TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(segment);
            bool stopped = false;
            while (enumerator.MoveNext())
            {
                string elem = enumerator.GetTextElement();
                int w = DisplayWidth.GraphemeWidth(elem.AsSpan());
                if (currentWidth + w > targetWidth)
                {
                    stopped = true;
                    break;
                }
                sb.Append(elem);
                currentWidth += w;
            }

            if (stopped)
                break;

            i += segment.Length;
        }

        if (!string.IsNullOrEmpty(tail) && maxWidth >= tailWidth)
            sb.Append(tail);

        if (hasAnsi)
            sb.Append("\x1b[0m");

        return sb.ToString();
    }

    /// <summary>
    /// Wraps text to <paramref name="width"/> cells at word boundaries (falling back to
    /// character/grapheme boundaries for long words), preserving ANSI SGR codes across lines.
    /// </summary>
    public static string WordWrap(string text, int width, string breakChars = " -")
    {
        if (string.IsNullOrEmpty(text) || width <= 0)
            return text;

        string[] inputLines = text.Replace("\r\n", "\n").Split('\n');
        var result = new StringBuilder(text.Length);

        for (int lineIdx = 0; lineIdx < inputLines.Length; lineIdx++)
        {
            if (lineIdx > 0)
                result.Append('\n');

            WrapSingleLine(inputLines[lineIdx], width, breakChars, wordBoundary: true, result);
        }

        return result.ToString();
    }

    /// <summary>
    /// Hard-wraps text at exact cell width <paramref name="width"/> without word boundaries,
    /// preserving ANSI SGR sequences.
    /// </summary>
    public static string HardWrap(string text, int width)
    {
        if (string.IsNullOrEmpty(text) || width <= 0)
            return text;

        string[] inputLines = text.Replace("\r\n", "\n").Split('\n');
        var result = new StringBuilder(text.Length);

        for (int lineIdx = 0; lineIdx < inputLines.Length; lineIdx++)
        {
            if (lineIdx > 0)
                result.Append('\n');

            WrapSingleLine(inputLines[lineIdx], width, breakChars: "", wordBoundary: false, result);
        }

        return result.ToString();
    }

    private static void WrapSingleLine(string line, int width, string breakChars, bool wordBoundary, StringBuilder output)
    {
        if (StringWidth(line) <= width)
        {
            output.Append(line);
            return;
        }

        // Tokenize into ANSI sequences + grapheme clusters
        var tokens = Tokenize(line);
        var currentLine = new StringBuilder();
        var activeSgr = new StringBuilder();
        int currentWidth = 0;
        int lastBreakTokenOutputLen = -1;
        int lastBreakWidth = 0;
        int lastBreakTokenIdx = -1;

        for (int idx = 0; idx < tokens.Count; idx++)
        {
            Token tok = tokens[idx];
            if (tok.IsEscape)
            {
                currentLine.Append(tok.Text);
                UpdateActiveSgr(activeSgr, tok.Text);
                continue;
            }

            int w = tok.Width;
            if (currentWidth + w > width && currentWidth > 0)
            {
                if (wordBoundary && lastBreakTokenIdx >= 0 && lastBreakWidth > 0)
                {
                    // Emit up to last break
                    string beforeBreak = currentLine.ToString(0, lastBreakTokenOutputLen);
                    output.Append(beforeBreak.TrimEnd(' '));
                    if (activeSgr.Length > 0)
                        output.Append("\x1b[0m");
                    output.Append('\n');

                    // Rewind to token after break
                    currentLine.Clear();
                    if (activeSgr.Length > 0)
                        currentLine.Append(activeSgr);
                    currentWidth = 0;
                    idx = lastBreakTokenIdx;
                    lastBreakTokenIdx = -1;
                    lastBreakTokenOutputLen = -1;
                    // Skip leading spaces after wrap
                    while (idx + 1 < tokens.Count && !tokens[idx + 1].IsEscape && tokens[idx + 1].Text == " ")
                        idx++;
                    continue;
                }
                else
                {
                    output.Append(currentLine);
                    if (activeSgr.Length > 0)
                        output.Append("\x1b[0m");
                    output.Append('\n');
                    currentLine.Clear();
                    if (activeSgr.Length > 0)
                        currentLine.Append(activeSgr);
                    currentWidth = 0;
                    lastBreakTokenIdx = -1;
                    lastBreakTokenOutputLen = -1;

                    if (tok.Text == " " && wordBoundary)
                        continue;
                }
            }

            currentLine.Append(tok.Text);
            currentWidth += w;

            if (wordBoundary && tok.Text.Length == 1 && breakChars.Contains(tok.Text[0]))
            {
                lastBreakTokenIdx = idx;
                lastBreakTokenOutputLen = currentLine.Length;
                lastBreakWidth = currentWidth;
            }
        }

        output.Append(currentLine);
    }

    private static void UpdateActiveSgr(StringBuilder activeSgr, string escSeq)
    {
        if (escSeq is "\x1b[0m" or "\x1b[m")
        {
            activeSgr.Clear();
        }
        else if (escSeq.StartsWith("\x1b[", StringComparison.Ordinal) && escSeq.EndsWith('m'))
        {
            activeSgr.Append(escSeq);
        }
    }

    internal readonly record struct Token(string Text, int Width, bool IsEscape);

    internal static List<Token> Tokenize(string text)
    {
        var tokens = new List<Token>();
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == Esc)
            {
                int len = MatchEscapeSequence(text, i);
                tokens.Add(new Token(text.Substring(i, len), 0, true));
                i += len;
                continue;
            }

            int nextEsc = text.IndexOf(Esc, i);
            string segment = nextEsc < 0 ? text[i..] : text[i..nextEsc];
            TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(segment);
            while (enumerator.MoveNext())
            {
                string elem = enumerator.GetTextElement();
                tokens.Add(new Token(elem, DisplayWidth.GraphemeWidth(elem.AsSpan()), false));
            }
            i += segment.Length;
        }
        return tokens;
    }
}
