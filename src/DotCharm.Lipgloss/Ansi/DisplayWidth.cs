using System.Globalization;
using System.Text;

namespace DotCharm.Lipgloss.Ansi;

/// <summary>
/// Unicode grapheme-cluster and East Asian display width calculation,
/// matching terminal cell width semantics (go-runewidth / uniseg / x/ansi).
/// </summary>
public static class DisplayWidth
{
    private static readonly (int Start, int End)[] WideRanges =
    [
        (0x1100, 0x115F), (0x231A, 0x231B), (0x2329, 0x232A), (0x23E9, 0x23EC),
        (0x23F0, 0x23F0), (0x23F3, 0x23F3), (0x25FD, 0x25FE), (0x2614, 0x2615),
        (0x2648, 0x2653), (0x267F, 0x267F), (0x2693, 0x2693), (0x26A1, 0x26A1),
        (0x26AA, 0x26AB), (0x26BD, 0x26BE), (0x26C4, 0x26C5), (0x26CE, 0x26CE),
        (0x26D4, 0x26D4), (0x26EA, 0x26EA), (0x26F2, 0x26F3), (0x26F5, 0x26F5),
        (0x26FA, 0x26FA), (0x26FD, 0x26FD), (0x2705, 0x2705), (0x270A, 0x270B),
        (0x2728, 0x2728), (0x274C, 0x274C), (0x274E, 0x274E), (0x2753, 0x2755),
        (0x2757, 0x2757), (0x2795, 0x2797), (0x27B0, 0x27B0), (0x27BF, 0x27BF),
        (0x2B1B, 0x2B1C), (0x2B50, 0x2B50), (0x2B55, 0x2B55), (0x2E80, 0x2E99),
        (0x2E9B, 0x2EF3), (0x2F00, 0x2FD5), (0x2FF0, 0x303E), (0x3041, 0x3096),
        (0x3099, 0x30FF), (0x3105, 0x312F), (0x3131, 0x318E), (0x3190, 0x31E3),
        (0x31F0, 0x321E), (0x3220, 0x3247), (0x3250, 0x4DBF), (0x4E00, 0xA48C),
        (0xA490, 0xA4C6), (0xA960, 0xA97C), (0xAC00, 0xD7A3), (0xF900, 0xFAFF),
        (0xFE10, 0xFE19), (0xFE30, 0xFE6B), (0xFF01, 0xFF60), (0xFFE0, 0xFFE6),
        (0x16FE0, 0x16FE4), (0x17000, 0x18CD5), (0x18D00, 0x18D08), (0x1AFF0, 0x1B2FB),
        (0x1CF00, 0x1CFCF), (0x1D300, 0x1D356), (0x1F004, 0x1F0CF), (0x1F18E, 0x1F1FF),
        (0x1F200, 0x1F265), (0x1F300, 0x1F64F), (0x1F680, 0x1F6FF), (0x1F900, 0x1FAFF),
        (0x20000, 0x2FFFD), (0x30000, 0x3FFFD),
    ];

    /// <summary>
    /// Returns the terminal cell width of a single Unicode scalar value.
    /// </summary>
    public static int RuneWidth(Rune rune)
    {
        int cp = rune.Value;
        if (IsZeroWidth(rune, cp))
            return 0;

        return IsWide(cp) ? 2 : 1;
    }

    private static bool IsZeroWidth(Rune rune, int cp)
    {
        if (cp == 0 || cp < 0x20 || (cp >= 0x7F && cp < 0xA0))
            return true;

        UnicodeCategory cat = Rune.GetUnicodeCategory(rune);
        if (cat is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format)
            return cp != 0x00AD;

        return (cp >= 0x1160 && cp <= 0x11FF) ||
               (cp >= 0xD7B0 && cp <= 0xD7FF) ||
               (cp >= 0xFE00 && cp <= 0xFE0F) ||
               (cp >= 0xE0100 && cp <= 0xE01EF);
    }

    /// <summary>
    /// Returns the terminal cell width of a single grapheme cluster (no ANSI sequences).
    /// </summary>
    public static int GraphemeWidth(ReadOnlySpan<char> grapheme)
    {
        if (grapheme.IsEmpty)
            return 0;

        bool hasVs16 = false;
        bool hasZwj = false;
        int firstWidth = -1;

        foreach (Rune rune in grapheme.EnumerateRunes())
        {
            int cp = rune.Value;
            if (cp == 0xFE0F)
                hasVs16 = true;
            else if (cp == 0x200D)
                hasZwj = true;

            if (firstWidth < 0)
                firstWidth = RuneWidth(rune);
        }

        if (firstWidth <= 0)
            return 0;

        if (hasZwj || (hasVs16 && firstWidth == 1 && IsEmojiPresentationCapable(grapheme)))
            return 2;

        return firstWidth;
    }

    /// <summary>
    /// Returns the terminal cell width of a plain string (without ANSI escape sequences).
    /// </summary>
    public static int PlainStringWidth(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        int width = 0;
        TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            string element = enumerator.GetTextElement();
            width += GraphemeWidth(element.AsSpan());
        }
        return width;
    }

    private static bool IsEmojiPresentationCapable(ReadOnlySpan<char> grapheme)
    {
        var enumerator = grapheme.EnumerateRunes();
        if (!enumerator.MoveNext())
            return false;

        int cp = enumerator.Current.Value;
        return (cp >= 0x2194 && cp <= 0x21AA) ||
               (cp >= 0x231A && cp <= 0x23FA) ||
               (cp >= 0x25AA && cp <= 0x27BF) ||
               (cp >= 0x2934 && cp <= 0x2B55) ||
               cp == 0x00A9 || cp == 0x00AE ||
               cp == 0x203C || cp == 0x2049 ||
               cp == 0x2122 || cp == 0x2139 ||
               cp == 0x3030 || cp == 0x303D ||
               cp == 0x3297 || cp == 0x3299;
    }

    private static bool IsWide(int cp)
    {
        if (cp < 0x1100)
            return false;

        int lo = 0;
        int hi = WideRanges.Length - 1;
        while (lo <= hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            (int start, int end) = WideRanges[mid];
            if (cp < start)
                hi = mid - 1;
            else if (cp > end)
                lo = mid + 1;
            else
                return true;
        }
        return false;
    }
}
