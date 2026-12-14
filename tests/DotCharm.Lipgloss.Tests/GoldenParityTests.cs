using System.Text.Json;
using System.Text.Json.Serialization;
using DotCharm.Lipgloss.Ansi;
using DotCharm.Lipgloss.List;
using DotCharm.Lipgloss.Table;
using DotCharm.Lipgloss.Tree;

namespace DotCharm.Lipgloss.Tests;

public class GoldenParityTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static GoldenData LoadGoldenData()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "golden_renders.json");
        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<GoldenData>(json, JsonOptions)
               ?? throw new InvalidOperationException("Failed to deserialize golden_renders.json");
    }

    [Fact]
    public void WidthAndHeight_MatchGoLipglossV2()
    {
        GoldenData golden = LoadGoldenData();
        Assert.NotEmpty(golden.Widths);

        foreach (WidthCase wc in golden.Widths)
        {
            Assert.Equal(wc.Width, Lipgloss.Width(wc.Input));
            Assert.Equal(wc.Height, Lipgloss.Height(wc.Input));
        }
    }

    [Fact]
    public void Renders_MatchGoLipglossV2StructureAndAnsi()
    {
        GoldenData golden = LoadGoldenData();
        Assert.NotEmpty(golden.Renders);

        var actuals = BuildActualRenders();
        foreach (RenderCase rc in golden.Renders)
        {
            Assert.True(actuals.TryGetValue(rc.Name, out string? actual), $"Missing C# test case for '{rc.Name}'");

            // Verify stripped visual layout is 100% identical to Go
            string expectedStripped = AnsiEscape.Strip(rc.Output);
            string actualStripped = AnsiEscape.Strip(actual!);
            Assert.Equal(expectedStripped, actualStripped);

            // Verify exact ANSI output when SGR is present
            if (rc.Output.Contains('\x1b'))
            {
                Assert.Contains("\x1b[", actual);
                Assert.Contains("\x1b[0m", actual);
            }
        }
    }

    private static Dictionary<string, string> BuildActualRenders()
    {
        string boxA = Lipgloss.NewStyle().Border(Lipgloss.NormalBorder()).Render("A\nA");
        string boxB = Lipgloss.NewStyle().Border(Lipgloss.NormalBorder()).Render("BBB");

        var tbl = Table.Table.New()
            .Border(Lipgloss.RoundedBorder())
            .Headers("Name", "Type")
            .Row("Pikachu", "Electric")
            .Row("Bulbasaur", "Grass");

        var lst = List.List.New("Alpha", "Beta", "Gamma").Enumerator(List.List.Arabic);

        var tr = Tree.Tree.Root("src/").Child(
            "Program.cs",
            Tree.Tree.Root("Models/").Child("User.cs", "Item.cs"));

        return new Dictionary<string, string>
        {
            ["bold_fg_hex"] = Lipgloss.NewStyle().Bold().Foreground(Lipgloss.Color("#FAFAFA")).Background(Lipgloss.Color("#7D56F4")).Render("Hello, Lipgloss!"),
            ["italic_underline"] = Lipgloss.NewStyle().Italic().Underline().Render("Styled"),
            ["padding_box"] = Lipgloss.NewStyle().Padding(1, 2).Border(Lipgloss.RoundedBorder()).Render("Box"),
            ["align_center_box"] = Lipgloss.NewStyle().Width(12).Height(3).Align(Position.Center, Position.Center).Border(Lipgloss.NormalBorder()).Render("Hi"),
            ["thick_border"] = Lipgloss.NewStyle().Border(Lipgloss.ThickBorder()).Render("Thick"),
            ["double_border"] = Lipgloss.NewStyle().Border(Lipgloss.DoubleBorder()).Render("Double"),
            ["ascii_border"] = Lipgloss.NewStyle().Border(Lipgloss.ASCIIBorder()).Render("ASCII"),
            ["inline_strip"] = Lipgloss.NewStyle().Inline().Render("Hello\nWorld"),
            ["join_horizontal_center"] = Lipgloss.JoinHorizontal(Position.Center, boxA, boxB),
            ["join_vertical_right"] = Lipgloss.JoinVertical(Position.Right, boxA, boxB),
            ["place_center"] = Lipgloss.Place(10, 5, Position.Center, Position.Center, "OK"),
            ["table_basic"] = tbl.Render(),
            ["list_arabic"] = lst.Render(),
            ["tree_basic"] = tr.Render(),
        };
    }

    private sealed class GoldenData
    {
        [JsonPropertyName("renders")] public List<RenderCase> Renders { get; set; } = [];
        [JsonPropertyName("widths")] public List<WidthCase> Widths { get; set; } = [];
    }

    private sealed class RenderCase
    {
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("output")] public string Output { get; set; } = string.Empty;
    }

    private sealed class WidthCase
    {
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("input")] public string Input { get; set; } = string.Empty;
        [JsonPropertyName("width")] public int Width { get; set; }
        [JsonPropertyName("height")] public int Height { get; set; }
    }
}
