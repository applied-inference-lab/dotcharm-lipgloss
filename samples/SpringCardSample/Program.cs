using System.Text;
using DotCharm.Harmonica;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

Console.OutputEncoding = Encoding.UTF8;

// Reuse DotCharm.Harmonica NuGet package for spring-driven Lipgloss UI animation
var spring = new Spring(Harmonica.Fps(60), angularFrequency: 7.0, dampingRatio: 0.35);
double pos = 0.0;
double vel = 0.0;
const double target = 30.0;

ITerminalColor[] palette = L.Blend1D(30, L.Color("#FF5F87"), L.Color("#874BFD"), L.Color("#43BF6D"));

Console.WriteLine("Animating Lipgloss card with DotCharm.Harmonica spring physics...\n");

for (int frame = 0; frame < 45; frame++)
{
    (pos, vel) = spring.Update(pos, vel, target);
    int filled = Math.Clamp((int)Math.Round(pos), 0, 30);

    if (frame % 9 == 0 || frame == 44)
    {
        var bar = new StringBuilder();
        for (int i = 0; i < 30; i++)
        {
            bar.Append(i < filled
                ? L.NewStyle().Foreground(palette[i]).Render("█")
                : L.NewStyle().Foreground(L.Color("238")).Render("░"));
        }

        string card = L.NewStyle()
            .Border(L.RoundedBorder())
            .BorderForeground(L.Color("#874BFD"))
            .Padding(0, 1)
            .Render($"Frame {frame,2}  [{bar}]  {filled * 100 / 30,3}%");

        L.Println(card);
    }
}
