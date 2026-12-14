using System.Text;
using DotCharm.Lipgloss;
using DotCharm.Lipgloss.Table;
using L = DotCharm.Lipgloss.Lipgloss;

Console.OutputEncoding = Encoding.UTF8;

var purple = L.Color("99");
var gray = L.Color("245");
var lightGray = L.Color("241");

var headerStyle = L.NewStyle().Foreground(purple).Bold().Align(Position.Center);
var cellStyle = L.NewStyle().Padding(0, 1).Width(14);
var oddRowStyle = cellStyle.Foreground(gray);
var evenRowStyle = cellStyle.Foreground(lightGray);

var table = Table.New()
    .Border(L.RoundedBorder())
    .BorderStyle(L.NewStyle().Foreground(purple))
    .StyleFunc((row, col) =>
    {
        if (row == Table.HeaderRow)
            return headerStyle;
        return row % 2 == 0 ? evenRowStyle : oddRowStyle;
    })
    .Headers("LANGUAGE", "FORMAL", "INFORMAL")
    .Row("Chinese", "Nǐn hǎo", "Nǐ hǎo")
    .Row("French", "Bonjour", "Salut")
    .Row("Japanese", "Kon'nichiwa", "Yā")
    .Row("Russian", "Zdravstvuyte", "Privet")
    .Row("Spanish", "Hola", "¿Qué tal?");

L.Println(table.Render());
