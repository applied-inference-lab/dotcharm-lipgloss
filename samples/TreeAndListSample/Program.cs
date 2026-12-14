using System.Text;
using DotCharm.Lipgloss;
using DotCharm.Lipgloss.List;
using DotCharm.Lipgloss.Tree;
using L = DotCharm.Lipgloss.Lipgloss;

Console.OutputEncoding = Encoding.UTF8;

// 1. CIELAB Gradient Banner
ITerminalColor[] grad = L.Blend1D(28, L.Color("#FF5F87"), L.Color("#874BFD"), L.Color("#43BF6D"));
var banner = new StringBuilder();
const string title = " DotCharm.Lipgloss v2 Demo ";
for (int i = 0; i < title.Length; i++)
{
    ITerminalColor c = grad[Math.Min(i, grad.Length - 1)];
    banner.Append(L.NewStyle().Foreground(L.Color("#FFFFFF")).Background(c).Bold().Render(title[i].ToString()));
}
L.Println(banner.ToString());
L.Println();

// 2. Tree
var tree = Tree.Root("dotcharm-lipgloss/")
    .Enumerator(Tree.RoundedEnumerator)
    .EnumeratorStyle(L.NewStyle().Foreground(L.Color("63")).PaddingRight(1))
    .RootStyle(L.NewStyle().Foreground(L.Color("99")).Bold())
    .Child(
        "DotCharm.Lipgloss.slnx",
        Tree.Root("src/").Child(
            Tree.Root("DotCharm.Lipgloss/").Child("Style.cs", "Color.cs", "Canvas.cs")),
        Tree.Root("tests/").Child("GoldenParityTests.cs"));

// 3. Nested List
var list = List.New(
    "Core Styling & ANSI",
    List.New("TrueColor / ANSI256 / ANSI16", "CIELAB Blend1D & Blend2D"),
    "Layout & Subpackages",
    List.New("Table", "Tree", "List", "Canvas & Layers"))
    .Enumerator(List.Roman)
    .EnumeratorStyle(L.NewStyle().Foreground(L.Color("212")).PaddingRight(1));

L.Println(L.JoinHorizontal(Position.Top,
    L.NewStyle().Border(L.RoundedBorder()).Padding(1, 2).Render(tree.Render()),
    "  ",
    L.NewStyle().Border(L.RoundedBorder()).Padding(1, 2).Render(list.Render())));

// 4. Canvas & Layer Compositing
Layer cardA = L.NewLayer(L.NewStyle().Border(L.NormalBorder()).BorderForeground(L.Color("63")).Padding(1, 2).Render("Layer A (Z=1)"))
    .X(0).Y(0).Z(1);
Layer cardB = L.NewLayer(L.NewStyle().Border(L.RoundedBorder()).BorderForeground(L.Color("212")).Padding(1, 2).Render("Layer B (Z=2)"))
    .X(12).Y(2).Z(2);

L.Println();
L.Println(L.NewCompositor(cardA, cardB).Render());
