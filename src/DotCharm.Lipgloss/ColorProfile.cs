namespace DotCharm.Lipgloss;

/// <summary>
/// Represents the color capability profile of a terminal.
/// </summary>
public enum ColorProfile
{
    /// <summary>
    /// No color support (strips all color codes).
    /// </summary>
    Ascii = 0,

    /// <summary>
    /// Standard 16-color ANSI palette (0-15).
    /// </summary>
    Ansi = 1,

    /// <summary>
    /// 256-color xterm palette (0-255).
    /// </summary>
    Ansi256 = 2,

    /// <summary>
    /// 24-bit TrueColor (16.7 million RGB colors).
    /// </summary>
    TrueColor = 3,

    /// <summary>
    /// Not a TTY; strips all ANSI escape sequences.
    /// </summary>
    NoTty = 4,
}
