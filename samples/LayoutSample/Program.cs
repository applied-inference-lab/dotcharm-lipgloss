using System.Text;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

Console.OutputEncoding = Encoding.UTF8;

var subtle = L.Color("#D9DCCF");
var highlight = L.Color("#874BFD");
var special = L.Color("#43BF6D");

var activeTabBorder = new Border(
    Top: "─", Bottom: " ", Left: "│", Right: "│",
    TopLeft: "╭", TopRight: "╮", BottomLeft: "┘", BottomRight: "└");

var tabBorder = new Border(
    Top: "─", Bottom: "─", Left: "│", Right: "│",
    TopLeft: "╭", TopRight: "╮", BottomLeft: "┴", BottomRight: "┴");

var tabStyle = L.NewStyle().Border(tabBorder).BorderForeground(highlight).Padding(0, 1);
var activeTabStyle = tabStyle.Border(activeTabBorder);
var tabGap = tabStyle.BorderTop(false).BorderLeft(false).BorderRight(false);

string tabs = L.JoinHorizontal(
    Position.Top,
    activeTabStyle.Render("Lipgloss"),
    tabStyle.Render("Blush"),
    tabStyle.Render("Eye Shadow"),
    tabStyle.Render("Mascara"),
    tabGap.Render(new string(' ', 18)));

var dialogBoxStyle = L.NewStyle()
    .Border(L.RoundedBorder())
    .BorderForeground(L.Color("#874BFD"))
    .Padding(1, 0)
    .Width(50)
    .Align(Position.Center);

var buttonStyle = L.NewStyle()
    .Foreground(L.Color("#FFF7DB"))
    .Background(L.Color("#888B7E"))
    .Padding(0, 3)
    .MarginTop(1);

var activeButtonStyle = buttonStyle
    .Foreground(L.Color("#FFF7DB"))
    .Background(L.Color("#F25D94"))
    .MarginRight(2)
    .Underline();

string question = L.NewStyle().Width(44).Align(Position.Center).Render("Are you sure you want to eat marmalade?");
string buttons = L.JoinHorizontal(Position.Top, activeButtonStyle.Render("Yes"), buttonStyle.Render("Maybe"));
string dialog = L.Place(62, 9, Position.Center, Position.Center,
    dialogBoxStyle.Render(L.JoinVertical(Position.Center, question, buttons)),
    L.WithWhitespaceChars("猫咪"),
    L.WithWhitespaceForeground(subtle));

var statusBarStyle = L.NewStyle()
    .Foreground(L.Color("#C1C6B2"))
    .Background(L.Color("#353533"));

var statusStyle = L.NewStyle()
    .Foreground(L.Color("#FFFDF5"))
    .Background(L.Color("#FF5F87"))
    .Padding(0, 1)
    .MarginRight(1);

var encodingStyle = L.NewStyle()
    .Foreground(L.Color("#FFFDF5"))
    .Background(L.Color("#A550DF"))
    .Padding(0, 1);

string statusKey = statusStyle.Render("STATUS");
string encoding = encodingStyle.Render("UTF-8");
string statusVal = statusBarStyle.Width(62 - L.Width(statusKey) - L.Width(encoding)).Padding(0, 1).Render("Ravishing");
string statusBar = L.JoinHorizontal(Position.Top, statusKey, statusVal, encoding);

var doc = L.JoinVertical(Position.Left, tabs, "", dialog, "", statusBar);
L.Println(L.NewStyle().Padding(1, 2).Render(doc));
