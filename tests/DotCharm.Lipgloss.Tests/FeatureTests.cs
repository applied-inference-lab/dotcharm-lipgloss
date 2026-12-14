using DotCharm.Lipgloss.Ansi;
using DotCharm.Lipgloss.List;
using DotCharm.Lipgloss.Table;
using DotCharm.Lipgloss.Tree;

namespace DotCharm.Lipgloss.Tests;

public class FeatureTests
{
    [Fact]
    public void Style_IsImmutable()
    {
        Style baseStyle = Lipgloss.NewStyle().Bold();
        Style derived = baseStyle.Foreground(Lipgloss.Color("#FF0000"));

        Assert.DoesNotContain("38;2;255;0;0", baseStyle.Render("test"));
        Assert.Contains("38;2;255;0;0", derived.Render("test"));
    }

    [Fact]
    public void Color_DownsamplesAcrossProfiles()
    {
        string trueColor = Lipgloss.NewStyle().Foreground(Lipgloss.Color("#FF0000")).Render("hi");
        Assert.Contains("38;2;255;0;0", trueColor);

        string ansi256 = Lipgloss.Downsample(trueColor, ColorProfile.Ansi256);
        Assert.Contains("38;5;", ansi256);

        string ansi16 = Lipgloss.Downsample(trueColor, ColorProfile.Ansi);
        Assert.DoesNotContain("38;2;", ansi16);
        Assert.DoesNotContain("38;5;", ansi16);

        string ascii = Lipgloss.Downsample(trueColor, ColorProfile.Ascii);
        Assert.Equal("hi", AnsiEscape.Strip(ascii));
    }

    [Fact]
    public void Blend1D_And_Blend2D_ProduceExpectedCounts()
    {
        ITerminalColor[] grad1d = Lipgloss.Blend1D(10, Lipgloss.Color("#FF0000"), Lipgloss.Color("#0000FF"));
        Assert.Equal(10, grad1d.Length);

        ITerminalColor[] grad2d = Lipgloss.Blend2D(5, 4, 45.0, Lipgloss.Color("#00FF00"), Lipgloss.Color("#FF00FF"));
        Assert.Equal(20, grad2d.Length);
    }

    [Fact]
    public void LightDark_And_Complete_SelectCorrectColors()
    {
        var ldDark = Lipgloss.LightDark(true);
        var ldLight = Lipgloss.LightDark(false);
        var light = Lipgloss.Color("#FFFFFF");
        var dark = Lipgloss.Color("#000000");

        Assert.Equal(dark, ldDark(light, dark));
        Assert.Equal(light, ldLight(light, dark));

        var comp = Lipgloss.Complete(ColorProfile.Ansi256);
        Assert.Equal(Lipgloss.Color("124"), comp(Lipgloss.Red, Lipgloss.Color("124"), Lipgloss.Color("#FF0000")));
    }

    [Fact]
    public void Canvas_And_Compositor_RenderLayeredZOrder()
    {
        Layer back = Lipgloss.NewLayer("AAAA\nAAAA\nAAAA").ID("back").X(0).Y(0).Z(1);
        Layer front = Lipgloss.NewLayer("BB\nBB").ID("front").X(1).Y(1).Z(2);

        var comp = Lipgloss.NewCompositor(front, back);
        string rendered = comp.Render();

        Assert.Equal("AAAA\nABBA\nABBA", rendered);
        Assert.Equal("front", comp.Hit(1, 1)?.Id);
        Assert.Equal("back", comp.Hit(0, 0)?.Id);
    }

    [Fact]
    public void StyleRanges_And_StyleRunes_PreserveAnsi()
    {
        Style red = Lipgloss.NewStyle().Foreground(Lipgloss.Red);
        Style green = Lipgloss.NewStyle().Foreground(Lipgloss.Green);

        string ranged = Lipgloss.StyleRanges("Hello World", Lipgloss.NewRange(0, 5, red));
        Assert.Contains("Hello", AnsiEscape.Strip(ranged));
        Assert.Equal("Hello World", AnsiEscape.Strip(ranged));

        string runed = Lipgloss.StyleRunes("abc", [0, 2], red, green);
        Assert.Equal("abc", AnsiEscape.Strip(runed));
    }

    [Fact]
    public void Table_Filter_And_RomanList_Work()
    {
        var data = new StringData(["A", "1"], ["B", "2"], ["C", "3"]);
        var filtered = new Table.Filter(data, row => row != 1);
        Assert.Equal(2, filtered.Rows);
        Assert.Equal("C", filtered.At(1, 0));

        string roman = List.List.New("First", "Second", "Third", "Fourth")
            .Enumerator(List.List.Roman)
            .Render();
        Assert.Contains("IV.", roman);
    }
}
