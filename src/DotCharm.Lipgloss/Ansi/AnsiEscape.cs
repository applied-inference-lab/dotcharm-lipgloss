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

        return text[index + 1] switch
        {
            '[' => MatchCsi(text, index),
            ']' => MatchOsc(text, index),
            'P' or 'X' or '^' or '_' => MatchStTerminated(text, index),
            _ => 2,
        };
    }

    private static int MatchCsi(string text, int index)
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

    private static int MatchOsc(string text, int index)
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

    private static int MatchStTerminated(string text, int index)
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
                i += MatchEscapeSequence(text, i);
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
    public static int StringWidth(string text) =>
        string.IsNullOrEmpty(text) ? 0 : DisplayWidth.PlainStringWidth(Strip(text));

    /// <summary>
    /// Truncates a single-line string to at most <paramref name="maxWidth"/> cells,
    /// appending <paramref name="tail"/> if truncation occurs, while preserving ANSI SGR state
    /// and resetting with \x1b[0m if any ANSI sequence was opened.
    /// </summary>
    public static string Truncate(string text, int maxWidth, string tail = "")
    {
        if (maxWidth <= 0)
            return string.Empty;

        if (string.IsNullOrEmpty(text) || StringWidth(text) <= maxWidth)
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

            int nextEsc = text.IndexOf(Esc, i);
            string segment = nextEsc < 0 ? text[i..] : text[i..nextEsc];
            if (!AppendSegmentWithinWidth(segment, targetWidth, ref currentWidth, sb))
                break;

            i += segment.Length;
        }

        if (!string.IsNullOrEmpty(tail) && maxWidth >= tailWidth)
            sb.Append(tail);

        if (hasAnsi)
            sb.Append("\x1b[0m");

        return sb.ToString();
    }

    private static bool AppendSegmentWithinWidth(string segment, int targetWidth, ref int currentWidth, StringBuilder sb)
    {
        TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(segment);
        while (enumerator.MoveNext())
        {
            string elem = enumerator.GetTextElement();
            int w = DisplayWidth.GraphemeWidth(elem.AsSpan());
            if (currentWidth + w > targetWidth)
                return false;

            sb.Append(elem);
            currentWidth += w;
        }
        return true;
    }

    /// <summary>
    /// Wraps text to <paramref name="width"/> cells at word boundaries (falling back to
    /// character/grapheme boundaries for long words), preserving ANSI SGR codes across lines.
    /// </summary>
    public static string WordWrap(string text, int width, string breakChars = " -") =>
        WrapLines(text, width, breakChars, wordBoundary: true);

    /// <summary>
    /// Hard-wraps text at exact cell width <paramref name="width"/> without word boundaries,
    /// preserving ANSI SGR sequences.
    /// </summary>
    public static string HardWrap(string text, int width) =>
        WrapLines(text, width, breakChars: "", wordBoundary: false);

    private static string WrapLines(string text, int width, string breakChars, bool wordBoundary)
    {
        if (string.IsNullOrEmpty(text) || width <= 0)
            return text;

        string[] inputLines = text.Replace("\r\n", "\n").Split('\n');
        var result = new StringBuilder(text.Length);

        for (int lineIdx = 0; lineIdx < inputLines.Length; lineIdx++)
        {
            if (lineIdx > 0)
                result.Append('\n');

            WrapSingleLine(inputLines[lineIdx], width, breakChars, wordBoundary, result);
        }

        return result.ToString();
    }

    private sealed class WrapState
    {
        public StringBuilder CurrentLine { get; } = new();
        public StringBuilder ActiveSgr { get; } = new();
        public int CurrentWidth { get; set; }
        public int LastBreakOutputLen { get; set; } = -1;
        public int LastBreakWidth { get; set; }
        public int LastBreakTokenIdx { get; set; } = -1;

        public void ResetBreak()
        {
            LastBreakTokenIdx = -1;
            LastBreakOutputLen = -1;
            LastBreakWidth = 0;
        }
    }

    private static void WrapSingleLine(string line, int width, string breakChars, bool wordBoundary, StringBuilder output)
    {
        if (StringWidth(line) <= width)
        {
            output.Append(line);
            return;
        }

        var tokens = Tokenize(line);
        var state = new WrapState();
        int idx = 0;

        while (idx < tokens.Count)
        {
            Token tok = tokens[idx];
            if (tok.IsEscape)
            {
                state.CurrentLine.Append(tok.Text);
                UpdateActiveSgr(state.ActiveSgr, tok.Text);
                idx++;
                continue;
            }

            if (state.CurrentWidth + tok.Width > width && state.CurrentWidth > 0)
            {
                idx = FlushWrappedLine(tokens, idx, tok, wordBoundary, state, output);
                continue;
            }

            state.CurrentLine.Append(tok.Text);
            state.CurrentWidth += tok.Width;

            if (wordBoundary && tok.Text.Length == 1 && breakChars.Contains(tok.Text[0]))
            {
                state.LastBreakTokenIdx = idx;
                state.LastBreakOutputLen = state.CurrentLine.Length;
                state.LastBreakWidth = state.CurrentWidth;
            }
            idx++;
        }

        output.Append(state.CurrentLine);
    }

    private static int FlushWrappedLine(List<Token> tokens, int idx, Token tok, bool wordBoundary, WrapState state, StringBuilder output)
    {
        bool canWordBreak = wordBoundary && state.LastBreakTokenIdx >= 0 && state.LastBreakWidth > 0;
        if (canWordBreak)
        {
            string beforeBreak = state.CurrentLine.ToString(0, state.LastBreakOutputLen);
            output.Append(beforeBreak.TrimEnd(' '));
            idx = SkipTrailingSpaces(tokens, state.LastBreakTokenIdx + 1);
        }
        else
        {
            output.Append(state.CurrentLine);
            if (wordBoundary && tok.Text == " ")
                idx++;
        }

        if (state.ActiveSgr.Length > 0)
            output.Append("\x1b[0m");
        output.Append('\n');

        state.CurrentLine.Clear();
        if (state.ActiveSgr.Length > 0)
            state.CurrentLine.Append(state.ActiveSgr);
        state.CurrentWidth = 0;
        state.ResetBreak();
        return idx;
    }

    private static int SkipTrailingSpaces(List<Token> tokens, int startIdx)
    {
        int i = startIdx;
        while (i < tokens.Count && !tokens[i].IsEscape && tokens[i].Text == " ")
            i++;
        return i;
    }

    private static void UpdateActiveSgr(StringBuilder activeSgr, string escSeq)
    {
        if (escSeq is "\x1b[0m" or "\x1b[m")
            activeSgr.Clear();
        else if (escSeq.StartsWith("\x1b[", StringComparison.Ordinal) && escSeq.EndsWith('m'))
            activeSgr.Append(escSeq);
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
