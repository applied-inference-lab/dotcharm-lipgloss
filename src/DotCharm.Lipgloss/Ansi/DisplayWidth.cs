using System.Globalization;
using System.Text;

namespace DotCharm.Lipgloss.Ansi;

/// <summary>
/// Unicode grapheme-cluster and East Asian display width calculation,
/// matching terminal cell width semantics (go-runewidth / uniseg / x/ansi).
/// </summary>
public static class DisplayWidth
{
    /// <summary>
    /// Returns the terminal cell width of a single Unicode scalar value.
    /// </summary>
    public static int RuneWidth(Rune rune)
    {
        int cp = rune.Value;

        if (cp == 0)
            return 0;

        // C0 / C1 control characters and DEL
        if (cp < 0x20 || (cp >= 0x7F && cp < 0xA0))
            return 0;

        // Combining marks and format characters
        UnicodeCategory cat = Rune.GetUnicodeCategory(rune);
        if (cat is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.EnclosingMark
            or UnicodeCategory.Format)
        {
            // Soft hyphen (0x00AD) has width 1 in terminals, most other Cf are 0
            return cp == 0x00AD ? 1 : 0;
        }

        // Hangul Jamo medial vowels and final consonants
        if ((cp >= 0x1160 && cp <= 0x11FF) ||
            (cp >= 0xD7B0 && cp <= 0xD7FF))
            return 0;

        // Variation selectors
        if ((cp >= 0xFE00 && cp <= 0xFE0F) ||
            (cp >= 0xE0100 && cp <= 0xE01EF))
            return 0;

        // East Asian Wide (W) and Fullwidth (F) + Emoji blocks
        if (IsWide(cp))
            return 2;

        return 1;
    }

    /// <summary>
    /// Returns the terminal cell width of a single grapheme cluster (no ANSI sequences).
    /// </summary>
    public static int GraphemeWidth(ReadOnlySpan<char> grapheme)
    {
        if (grapheme.IsEmpty)
            return 0;

        // Check for VS16 (U+FE0F) which forces emoji presentation (width 2)
        // or ZWJ (U+200D) sequences which render as a single 2-cell emoji.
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
        foreach (Rune r in grapheme.EnumerateRunes())
        {
            int cp = r.Value;
            // Common BMP symbols that take VS16 to become 2-cell emoji
            if ((cp >= 0x2194 && cp <= 0x21AA) ||
                (cp >= 0x231A && cp <= 0x23FA) ||
                (cp >= 0x25AA && cp <= 0x27BF) ||
                (cp >= 0x2934 && cp <= 0x2B55) ||
                cp == 0x00A9 || cp == 0x00AE ||
                cp == 0x203C || cp == 0x2049 ||
                cp == 0x2122 || cp == 0x2139 ||
                cp == 0x3030 || cp == 0x303D ||
                cp == 0x3297 || cp == 0x3299)
            {
                return true;
            }
            break;
        }
        return false;
    }

    private static bool IsWide(int cp)
    {
        // Fast path for ASCII & Latin
        if (cp < 0x1100)
            return false;

        return
            (cp >= 0x1100 && cp <= 0x115F) || // Hangul Jamo init. consonants
            cp == 0x231A || cp == 0x231B ||   // Watch, Hourglass
            cp == 0x2329 || cp == 0x232A ||   // Angle brackets
            (cp >= 0x23E9 && cp <= 0x23EC) || // Media symbols
            cp == 0x23F0 || cp == 0x23F3 ||
            (cp >= 0x25FD && cp <= 0x25FE) ||
            cp == 0x2614 || cp == 0x2615 ||
            (cp >= 0x2648 && cp <= 0x2653) ||
            cp == 0x267F || cp == 0x2693 ||
            cp == 0x26A1 || cp == 0x26AA || cp == 0x26AB ||
            cp == 0x26BD || cp == 0x26BE ||
            cp == 0x26C4 || cp == 0x26C5 ||
            cp == 0x26CE || cp == 0x26D4 || cp == 0x26EA ||
            cp == 0x26F2 || cp == 0x26F3 || cp == 0x26F5 ||
            cp == 0x26FA || cp == 0x26FD ||
            cp == 0x2705 ||
            (cp >= 0x270A && cp <= 0x270B) ||
            cp == 0x2728 || cp == 0x274C || cp == 0x274E ||
            (cp >= 0x2753 && cp <= 0x2755) ||
            cp == 0x2757 ||
            (cp >= 0x2795 && cp <= 0x2797) ||
            cp == 0x27B0 || cp == 0x27BF ||
            (cp >= 0x2B1B && cp <= 0x2B1C) ||
            cp == 0x2B50 || cp == 0x2B55 ||
            (cp >= 0x2E80 && cp <= 0x2E99) || // CJK Radicals Supplement
            (cp >= 0x2E9B && cp <= 0x2EF3) ||
            (cp >= 0x2F00 && cp <= 0x2FD5) || // Kangxi Radicals
            (cp >= 0x2FF0 && cp <= 0x303E) || // Ideographic Description, CJK Symbols
            (cp >= 0x3041 && cp <= 0x3096) || // Hiragana
            (cp >= 0x3099 && cp <= 0x30FF) || // Katakana
            (cp >= 0x3105 && cp <= 0x312F) || // Bopomofo
            (cp >= 0x3131 && cp <= 0x318E) || // Hangul Compatibility Jamo
            (cp >= 0x3190 && cp <= 0x31E3) || // Kanbun, CJK Strokes
            (cp >= 0x31F0 && cp <= 0x321E) ||
            (cp >= 0x3220 && cp <= 0x3247) ||
            (cp >= 0x3250 && cp <= 0x4DBF) || // CJK Unified Ideographs Ext A
            (cp >= 0x4E00 && cp <= 0xA48C) || // CJK Unified Ideographs + Yi
            (cp >= 0xA490 && cp <= 0xA4C6) ||
            (cp >= 0xA960 && cp <= 0xA97C) || // Hangul Jamo Ext A
            (cp >= 0xAC00 && cp <= 0xD7A3) || // Hangul Syllables
            (cp >= 0xF900 && cp <= 0xFAFF) || // CJK Compatibility Ideographs
            (cp >= 0xFE10 && cp <= 0xFE19) || // Vertical forms
            (cp >= 0xFE30 && cp <= 0xFE6B) || // CJK Compatibility Forms
            (cp >= 0xFF01 && cp <= 0xFF60) || // Fullwidth ASCII variants
            (cp >= 0xFFE0 && cp <= 0xFFE6) || // Fullwidth symbol variants
            (cp >= 0x16FE0 && cp <= 0x16FE4) ||
            (cp >= 0x17000 && cp <= 0x18CD5) || // Tangut
            (cp >= 0x18D00 && cp <= 0x18D08) ||
            (cp >= 0x1AFF0 && cp <= 0x1B2FB) || // Kana Extended
            (cp >= 0x1CF00 && cp <= 0x1CFCF) ||
            (cp >= 0x1D300 && cp <= 0x1D356) ||
            (cp >= 0x1F004 && cp <= 0x1F0CF) || // Mahjong, Playing Cards
            (cp >= 0x1F18E && cp <= 0x1F1FF) || // Regional indicators / enclosed
            (cp >= 0x1F200 && cp <= 0x1F265) ||
            (cp >= 0x1F300 && cp <= 0x1F64F) || // Misc Symbols & Pictographs, Emoticons
            (cp >= 0x1F680 && cp <= 0x1F6FF) || // Transport & Map Symbols
            (cp >= 0x1F900 && cp <= 0x1FAFF) || // Supplemental Symbols & Pictographs
            (cp >= 0x20000 && cp <= 0x2FFFD) || // CJK Unified Ideographs Ext B-F
            (cp >= 0x30000 && cp <= 0x3FFFD);   // CJK Unified Ideographs Ext G+
    }
}
