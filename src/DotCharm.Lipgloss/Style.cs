using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Lipgloss;

/// <summary>
/// Immutable, fluent terminal style definition matching Charmbracelet's Lipgloss v2 <c>Style</c>.
/// Every setter returns a new <see cref="Style"/> instance without mutating the receiver.
/// </summary>
public sealed partial class Style
{
    internal string? _value;
    internal bool? _bold;
    internal bool? _italic;
    internal UnderlineStyle? _underline;
    internal bool? _underlineSpaces;
    internal ITerminalColor? _underlineColor;
    internal bool? _strikethrough;
    internal bool? _strikethroughSpaces;
    internal bool? _reverse;
    internal bool? _blink;
    internal bool? _faint;
    internal ITerminalColor? _foreground;
    internal ITerminalColor? _background;
    internal bool? _colorWhitespace;
    internal int? _width;
    internal int? _height;
    internal int? _maxWidth;
    internal int? _maxHeight;
    internal Position? _alignHorizontal;
    internal Position? _alignVertical;
    internal int? _paddingTop;
    internal int? _paddingRight;
    internal int? _paddingBottom;
    internal int? _paddingLeft;
    internal int? _marginTop;
    internal int? _marginRight;
    internal int? _marginBottom;
    internal int? _marginLeft;
    internal ITerminalColor? _marginBackground;
    internal Border? _borderStyle;
    internal bool? _borderTop;
    internal bool? _borderRight;
    internal bool? _borderBottom;
    internal bool? _borderLeft;
    internal ITerminalColor? _borderTopFg;
    internal ITerminalColor? _borderRightFg;
    internal ITerminalColor? _borderBottomFg;
    internal ITerminalColor? _borderLeftFg;
    internal ITerminalColor? _borderTopBg;
    internal ITerminalColor? _borderRightBg;
    internal ITerminalColor? _borderBottomBg;
    internal ITerminalColor? _borderLeftBg;
    internal bool? _inline;
    internal int? _tabWidth;
    internal string? _hyperlink;
    internal string? _hyperlinkParams;
    internal Func<string, string>? _transform;

    /// <summary>Creates a new empty <see cref="Style"/>.</summary>
    public Style() { }

    private Style Clone() => (Style)MemberwiseClone();

    /// <summary>Sets the underlying string value for <see cref="ToString"/> / <see cref="Render"/>.</summary>
    public Style SetString(params string[] strs)
    {
        Style s = Clone();
        s._value = string.Join(" ", strs);
        return s;
    }

    /// <summary>Returns the string value set via <see cref="SetString"/>.</summary>
    public string Value => _value ?? string.Empty;

    /// <inheritdoc />
    public override string ToString() => Render();

    // Text attributes
    public Style Bold(bool v = true) { Style s = Clone(); s._bold = v; return s; }
    public Style Italic(bool v = true) { Style s = Clone(); s._italic = v; return s; }
    public Style Underline(bool v = true) { Style s = Clone(); s._underline = v ? Ansi.UnderlineStyle.Single : Ansi.UnderlineStyle.None; return s; }
    public Style UnderlineStyle(UnderlineStyle style) { Style s = Clone(); s._underline = style; return s; }
    public Style UnderlineSpaces(bool v = true) { Style s = Clone(); s._underlineSpaces = v; return s; }
    public Style UnderlineColor(ITerminalColor? c) { Style s = Clone(); s._underlineColor = c; return s; }
    public Style Strikethrough(bool v = true) { Style s = Clone(); s._strikethrough = v; return s; }
    public Style StrikethroughSpaces(bool v = true) { Style s = Clone(); s._strikethroughSpaces = v; return s; }
    public Style Reverse(bool v = true) { Style s = Clone(); s._reverse = v; return s; }
    public Style Blink(bool v = true) { Style s = Clone(); s._blink = v; return s; }
    public Style Faint(bool v = true) { Style s = Clone(); s._faint = v; return s; }
    public Style Foreground(ITerminalColor? c) { Style s = Clone(); s._foreground = c; return s; }
    public Style Background(ITerminalColor? c) { Style s = Clone(); s._background = c; return s; }
    public Style ColorWhitespace(bool v = true) { Style s = Clone(); s._colorWhitespace = v; return s; }

    // Sizing & inline
    public Style Width(int w) { Style s = Clone(); s._width = Math.Max(0, w); return s; }
    public Style Height(int h) { Style s = Clone(); s._height = Math.Max(0, h); return s; }
    public Style MaxWidth(int w) { Style s = Clone(); s._maxWidth = Math.Max(0, w); return s; }
    public Style MaxHeight(int h) { Style s = Clone(); s._maxHeight = Math.Max(0, h); return s; }
    public Style Inline(bool v = true) { Style s = Clone(); s._inline = v; return s; }
    public Style TabWidth(int n) { Style s = Clone(); s._tabWidth = n <= -1 ? -1 : n; return s; }
    public Style Hyperlink(string link, string? linkParams = null) { Style s = Clone(); s._hyperlink = link; s._hyperlinkParams = linkParams; return s; }
    public Style Transform(Func<string, string>? fn) { Style s = Clone(); s._transform = fn; return s; }

    // Alignment
    public Style Align(params Position[] p)
    {
        Style s = Clone();
        if (p.Length > 0) s._alignHorizontal = p[0];
        if (p.Length > 1) s._alignVertical = p[1];
        return s;
    }
    public Style AlignHorizontal(Position p) { Style s = Clone(); s._alignHorizontal = p; return s; }
    public Style AlignVertical(Position p) { Style s = Clone(); s._alignVertical = p; return s; }

    // Padding (CSS shorthand: 1, 2, 3, or 4 values)
    public Style Padding(params int[] i)
    {
        (int top, int right, int bottom, int left, bool ok) = WhichSidesInt(i);
        if (!ok) return this;
        Style s = Clone();
        s._paddingTop = Math.Max(0, top);
        s._paddingRight = Math.Max(0, right);
        s._paddingBottom = Math.Max(0, bottom);
        s._paddingLeft = Math.Max(0, left);
        return s;
    }
    public Style PaddingTop(int v) { Style s = Clone(); s._paddingTop = Math.Max(0, v); return s; }
    public Style PaddingRight(int v) { Style s = Clone(); s._paddingRight = Math.Max(0, v); return s; }
    public Style PaddingBottom(int v) { Style s = Clone(); s._paddingBottom = Math.Max(0, v); return s; }
    public Style PaddingLeft(int v) { Style s = Clone(); s._paddingLeft = Math.Max(0, v); return s; }

    // Margin (CSS shorthand: 1, 2, 3, or 4 values)
    public Style Margin(params int[] i)
    {
        (int top, int right, int bottom, int left, bool ok) = WhichSidesInt(i);
        if (!ok) return this;
        Style s = Clone();
        s._marginTop = Math.Max(0, top);
        s._marginRight = Math.Max(0, right);
        s._marginBottom = Math.Max(0, bottom);
        s._marginLeft = Math.Max(0, left);
        return s;
    }
    public Style MarginTop(int v) { Style s = Clone(); s._marginTop = Math.Max(0, v); return s; }
    public Style MarginRight(int v) { Style s = Clone(); s._marginRight = Math.Max(0, v); return s; }
    public Style MarginBottom(int v) { Style s = Clone(); s._marginBottom = Math.Max(0, v); return s; }
    public Style MarginLeft(int v) { Style s = Clone(); s._marginLeft = Math.Max(0, v); return s; }
    public Style MarginBackground(ITerminalColor? c) { Style s = Clone(); s._marginBackground = c; return s; }

    // Borders
    public Style Border(Border b, params bool[] sides)
    {
        Style s = Clone();
        s._borderStyle = b;
        (bool top, bool right, bool bottom, bool left, bool ok) = WhichSidesBool(sides);
        if (!ok)
        {
            top = right = bottom = left = true;
        }
        s._borderTop = top;
        s._borderRight = right;
        s._borderBottom = bottom;
        s._borderLeft = left;
        return s;
    }
    public Style BorderStyle(Border b) { Style s = Clone(); s._borderStyle = b; return s; }
    public Style BorderTop(bool v = true) { Style s = Clone(); s._borderTop = v; return s; }
    public Style BorderRight(bool v = true) { Style s = Clone(); s._borderRight = v; return s; }
    public Style BorderBottom(bool v = true) { Style s = Clone(); s._borderBottom = v; return s; }
    public Style BorderLeft(bool v = true) { Style s = Clone(); s._borderLeft = v; return s; }

    public Style BorderForeground(params ITerminalColor?[] c)
    {
        (ITerminalColor? t, ITerminalColor? r, ITerminalColor? b, ITerminalColor? l, bool ok) = WhichSidesColor(c);
        if (!ok) return this;
        Style s = Clone();
        s._borderTopFg = t;
        s._borderRightFg = r;
        s._borderBottomFg = b;
        s._borderLeftFg = l;
        return s;
    }
    public Style BorderTopForeground(ITerminalColor? c) { Style s = Clone(); s._borderTopFg = c; return s; }
    public Style BorderRightForeground(ITerminalColor? c) { Style s = Clone(); s._borderRightFg = c; return s; }
    public Style BorderBottomForeground(ITerminalColor? c) { Style s = Clone(); s._borderBottomFg = c; return s; }
    public Style BorderLeftForeground(ITerminalColor? c) { Style s = Clone(); s._borderLeftFg = c; return s; }

    public Style BorderBackground(params ITerminalColor?[] c)
    {
        (ITerminalColor? t, ITerminalColor? r, ITerminalColor? b, ITerminalColor? l, bool ok) = WhichSidesColor(c);
        if (!ok) return this;
        Style s = Clone();
        s._borderTopBg = t;
        s._borderRightBg = r;
        s._borderBottomBg = b;
        s._borderLeftBg = l;
        return s;
    }
    public Style BorderTopBackground(ITerminalColor? c) { Style s = Clone(); s._borderTopBg = c; return s; }
    public Style BorderRightBackground(ITerminalColor? c) { Style s = Clone(); s._borderRightBg = c; return s; }
    public Style BorderBottomBackground(ITerminalColor? c) { Style s = Clone(); s._borderBottomBg = c; return s; }
    public Style BorderLeftBackground(ITerminalColor? c) { Style s = Clone(); s._borderLeftBg = c; return s; }

    // Unsetters
    public Style UnsetBold() { Style s = Clone(); s._bold = null; return s; }
    public Style UnsetItalic() { Style s = Clone(); s._italic = null; return s; }
    public Style UnsetUnderline() { Style s = Clone(); s._underline = null; return s; }
    public Style UnsetStrikethrough() { Style s = Clone(); s._strikethrough = null; return s; }
    public Style UnsetReverse() { Style s = Clone(); s._reverse = null; return s; }
    public Style UnsetBlink() { Style s = Clone(); s._blink = null; return s; }
    public Style UnsetFaint() { Style s = Clone(); s._faint = null; return s; }
    public Style UnsetForeground() { Style s = Clone(); s._foreground = null; return s; }
    public Style UnsetBackground() { Style s = Clone(); s._background = null; return s; }
    public Style UnsetWidth() { Style s = Clone(); s._width = null; return s; }
    public Style UnsetHeight() { Style s = Clone(); s._height = null; return s; }
    public Style UnsetMaxWidth() { Style s = Clone(); s._maxWidth = null; return s; }
    public Style UnsetMaxHeight() { Style s = Clone(); s._maxHeight = null; return s; }
    public Style UnsetPadding() { Style s = Clone(); s._paddingTop = s._paddingRight = s._paddingBottom = s._paddingLeft = null; return s; }
    public Style UnsetMargins() { Style s = Clone(); s._marginTop = s._marginRight = s._marginBottom = s._marginLeft = null; return s; }
    public Style UnsetBorderStyle() { Style s = Clone(); s._borderStyle = null; return s; }

    /// <summary>
    /// Inherits any unset properties from <paramref name="other"/> (excluding margins and padding, matching Lipgloss).
    /// </summary>
    public Style Inherit(Style other)
    {
        Style s = Clone();
        s._bold ??= other._bold;
        s._italic ??= other._italic;
        s._underline ??= other._underline;
        s._underlineSpaces ??= other._underlineSpaces;
        s._underlineColor ??= other._underlineColor;
        s._strikethrough ??= other._strikethrough;
        s._strikethroughSpaces ??= other._strikethroughSpaces;
        s._reverse ??= other._reverse;
        s._blink ??= other._blink;
        s._faint ??= other._faint;
        s._foreground ??= other._foreground;
        if (s._background is null && other._background is not null)
        {
            s._background = other._background;
            s._marginBackground ??= other._marginBackground ?? other._background;
        }
        s._colorWhitespace ??= other._colorWhitespace;
        s._width ??= other._width;
        s._height ??= other._height;
        s._maxWidth ??= other._maxWidth;
        s._maxHeight ??= other._maxHeight;
        s._alignHorizontal ??= other._alignHorizontal;
        s._alignVertical ??= other._alignVertical;
        s._borderStyle ??= other._borderStyle;
        s._borderTop ??= other._borderTop;
        s._borderRight ??= other._borderRight;
        s._borderBottom ??= other._borderBottom;
        s._borderLeft ??= other._borderLeft;
        s._borderTopFg ??= other._borderTopFg;
        s._borderRightFg ??= other._borderRightFg;
        s._borderBottomFg ??= other._borderBottomFg;
        s._borderLeftFg ??= other._borderLeftFg;
        s._borderTopBg ??= other._borderTopBg;
        s._borderRightBg ??= other._borderRightBg;
        s._borderBottomBg ??= other._borderBottomBg;
        s._borderLeftBg ??= other._borderLeftBg;
        s._inline ??= other._inline;
        s._tabWidth ??= other._tabWidth;
        s._transform ??= other._transform;
        return s;
    }

    // Getters
    public int GetWidth() => _width ?? 0;
    public int GetHeight() => _height ?? 0;
    public int GetMaxWidth() => _maxWidth ?? 0;
    public int GetMaxHeight() => _maxHeight ?? 0;
    public int GetPaddingTop() => _paddingTop ?? 0;
    public int GetPaddingRight() => _paddingRight ?? 0;
    public int GetPaddingBottom() => _paddingBottom ?? 0;
    public int GetPaddingLeft() => _paddingLeft ?? 0;
    public int GetHorizontalPadding() => GetPaddingLeft() + GetPaddingRight();
    public int GetVerticalPadding() => GetPaddingTop() + GetPaddingBottom();
    public int GetMarginTop() => _marginTop ?? 0;
    public int GetMarginRight() => _marginRight ?? 0;
    public int GetMarginBottom() => _marginBottom ?? 0;
    public int GetMarginLeft() => _marginLeft ?? 0;
    public int GetHorizontalMargins() => GetMarginLeft() + GetMarginRight();
    public int GetVerticalMargins() => GetMarginTop() + GetMarginBottom();

    public Border GetBorderStyle() => _borderStyle ?? default;
    public bool GetBorderTop() => _borderTop ?? (_borderStyle.HasValue && !string.IsNullOrEmpty(_borderStyle.Value.Top));
    public bool GetBorderRight() => _borderRight ?? (_borderStyle.HasValue && !string.IsNullOrEmpty(_borderStyle.Value.Right));
    public bool GetBorderBottom() => _borderBottom ?? (_borderStyle.HasValue && !string.IsNullOrEmpty(_borderStyle.Value.Bottom));
    public bool GetBorderLeft() => _borderLeft ?? (_borderStyle.HasValue && !string.IsNullOrEmpty(_borderStyle.Value.Left));

    public int GetBorderTopSize() => GetBorderTop() && _borderStyle.HasValue ? _borderStyle.Value.GetTopSize() : 0;
    public int GetBorderRightSize() => GetBorderRight() && _borderStyle.HasValue ? _borderStyle.Value.GetRightSize() : 0;
    public int GetBorderBottomSize() => GetBorderBottom() && _borderStyle.HasValue ? _borderStyle.Value.GetBottomSize() : 0;
    public int GetBorderLeftSize() => GetBorderLeft() && _borderStyle.HasValue ? _borderStyle.Value.GetLeftSize() : 0;
    public int GetHorizontalBorderSize() => GetBorderLeftSize() + GetBorderRightSize();
    public int GetVerticalBorderSize() => GetBorderTopSize() + GetBorderBottomSize();

    public int GetHorizontalFrameSize() => GetHorizontalMargins() + GetHorizontalPadding() + GetHorizontalBorderSize();
    public int GetVerticalFrameSize() => GetVerticalMargins() + GetVerticalPadding() + GetVerticalBorderSize();
    public (int Horizontal, int Vertical) GetFrameSize() => (GetHorizontalFrameSize(), GetVerticalFrameSize());

    private static (int T, int R, int B, int L, bool Ok) WhichSidesInt(int[] i) => i.Length switch
    {
        1 => (i[0], i[0], i[0], i[0], true),
        2 => (i[0], i[1], i[0], i[1], true),
        3 => (i[0], i[1], i[2], i[1], true),
        4 => (i[0], i[1], i[2], i[3], true),
        _ => (0, 0, 0, 0, false),
    };

    private static (bool T, bool R, bool B, bool L, bool Ok) WhichSidesBool(bool[] b) => b.Length switch
    {
        1 => (b[0], b[0], b[0], b[0], true),
        2 => (b[0], b[1], b[0], b[1], true),
        3 => (b[0], b[1], b[2], b[1], true),
        4 => (b[0], b[1], b[2], b[3], true),
        _ => (false, false, false, false, false),
    };

    private static (ITerminalColor? T, ITerminalColor? R, ITerminalColor? B, ITerminalColor? L, bool Ok) WhichSidesColor(ITerminalColor?[] c) => c.Length switch
    {
        1 => (c[0], c[0], c[0], c[0], true),
        2 => (c[0], c[1], c[0], c[1], true),
        3 => (c[0], c[1], c[2], c[1], true),
        4 => (c[0], c[1], c[2], c[3], true),
        _ => (null, null, null, null, false),
    };
}
