namespace DotCharm.Lipgloss;

/// <summary>
/// Represents a position along a horizontal or vertical axis (0.0 = start, 0.5 = center, 1.0 = end).
/// </summary>
public readonly record struct Position(double Value)
{
    /// <summary>Top / Start (0.0).</summary>
    public static readonly Position Top = new(0.0);

    /// <summary>Bottom / End (1.0).</summary>
    public static readonly Position Bottom = new(1.0);

    /// <summary>Center (0.5).</summary>
    public static readonly Position Center = new(0.5);

    /// <summary>Left / Start (0.0).</summary>
    public static readonly Position Left = new(0.0);

    /// <summary>Right / End (1.0).</summary>
    public static readonly Position Right = new(1.0);

    /// <summary>Clamps the position value into [0.0, 1.0].</summary>
    public double Clamped => Math.Clamp(Value, 0.0, 1.0);

    /// <summary>Implicit conversion from <see cref="double"/>.</summary>
    public static implicit operator Position(double value) => new(value);
}
