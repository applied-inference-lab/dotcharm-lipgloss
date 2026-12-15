using System.Text;
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Lipgloss;

/// <summary>
/// A positioned visual layer with optional Z-index and nested child layers (Lipgloss v2).
/// </summary>
public sealed class Layer
{
    private readonly List<Layer> _children = [];

    public string Id { get; private set; } = string.Empty;
    public string Content { get; }
    public int XPos { get; private set; }
    public int YPos { get; private set; }
    public int ZPos { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public IReadOnlyList<Layer> Layers => _children;

    public Layer(string content, params Layer[] layers)
    {
        Content = content;
        Width = Lipgloss.Width(content);
        Height = Lipgloss.Height(content);
        AddLayers(layers);
    }

    public Layer ID(string id) { Id = id; return this; }
    public Layer X(int x) { XPos = x; return this; }
    public Layer Y(int y) { YPos = y; return this; }
    public Layer Z(int z) { ZPos = z; return this; }

    public Layer AddLayers(params Layer[] layers)
    {
        foreach (Layer l in layers)
        {
            ArgumentNullException.ThrowIfNull(l);
            _children.Add(l);
        }
        return this;
    }

    public Layer? GetLayer(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (Id == id) return this;
        foreach (Layer child in _children)
        {
            if (child.GetLayer(id) is { } found)
                return found;
        }
        return null;
    }

    internal void CollectFlattened(int offsetX, int offsetY, List<(Layer Layer, int AbsX, int AbsY, int Order)> list, ref int order)
    {
        int ax = offsetX + XPos;
        int ay = offsetY + YPos;
        list.Add((this, ax, ay, order++));
        foreach (Layer child in _children)
            child.CollectFlattened(ax, ay, list, ref order);
    }
}

/// <summary>
/// Cell-buffer canvas for compositing <see cref="Layer"/>s in Z-order (Lipgloss v2).
/// </summary>
public sealed class Canvas
{
    private sealed record Cell(string Text, int Width, string AnsiPrefix);

    private Cell[,] _cells;

    public int Width { get; private set; }
    public int Height { get; private set; }

    public Canvas(int width, int height)
    {
        Width = Math.Max(0, width);
        Height = Math.Max(0, height);
        _cells = new Cell[Height, Width];
        Clear();
    }

    public void Resize(int width, int height)
    {
        Width = Math.Max(0, width);
        Height = Math.Max(0, height);
        _cells = new Cell[Height, Width];
        Clear();
    }

    public void Clear()
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                _cells[y, x] = new Cell(" ", 1, string.Empty);
    }

    public Canvas Compose(Layer layer)
    {
        var flat = new List<(Layer Layer, int AbsX, int AbsY, int Order)>();
        int order = 0;
        layer.CollectFlattened(0, 0, flat, ref order);

        foreach ((Layer l, int ax, int ay, _) in flat.OrderBy(t => t.Layer.ZPos).ThenBy(t => t.Order))
            DrawLayer(l.Content, ax, ay);

        return this;
    }

    internal void DrawLayerContent(string content, int startX, int startY) =>
        DrawLayer(content, startX, startY);

    private void DrawLayer(string content, int startX, int startY)
    {
        if (string.IsNullOrEmpty(content))
            return;

        string[] lines = content.Replace("\r\n", "\n").Split('\n');
        for (int row = 0; row < lines.Length; row++)
        {
            int y = startY + row;
            if (y >= 0 && y < Height)
                DrawLineTokens(lines[row], y, startX);
        }
    }

    private void DrawLineTokens(string lineText, int y, int startX)
    {
        int x = startX;
        var activeSgr = new StringBuilder();
        foreach (AnsiEscape.Token tok in AnsiEscape.Tokenize(lineText))
        {
            if (tok.IsEscape)
            {
                TrackSgr(activeSgr, tok.Text);
                continue;
            }

            int w = Math.Max(1, tok.Width);
            if (x >= 0 && x < Width)
            {
                _cells[y, x] = new Cell(tok.Text, w, activeSgr.ToString());
                if (w == 2 && x + 1 < Width)
                    _cells[y, x + 1] = new Cell(string.Empty, 0, string.Empty);
            }
            x += w;
        }
    }

    private static void TrackSgr(StringBuilder activeSgr, string seq)
    {
        if (seq is "\x1b[0m" or "\x1b[m")
            activeSgr.Clear();
        else if (seq.StartsWith("\x1b[", StringComparison.Ordinal) && seq.EndsWith('m'))
            activeSgr.Append(seq);
    }

    public override string ToString() => Render();

    public string Render()
    {
        var sb = new StringBuilder();
        for (int y = 0; y < Height; y++)
        {
            if (y > 0) sb.Append('\n');
            sb.Append(RenderRow(y));
        }
        return sb.ToString().TrimEnd('\n');
    }

    private string RenderRow(int y)
    {
        var line = new StringBuilder();
        string prevSgr = string.Empty;

        for (int x = 0; x < Width; x++)
        {
            Cell c = _cells[y, x];
            if (c.Width == 0)
                continue;

            if (c.AnsiPrefix != prevSgr)
            {
                AppendSgrTransition(line, prevSgr, c.AnsiPrefix);
                prevSgr = c.AnsiPrefix;
            }
            line.Append(c.Text);
        }

        if (!string.IsNullOrEmpty(prevSgr))
            line.Append("\x1b[0m");

        return line.ToString().TrimEnd(' ');
    }

    private static void AppendSgrTransition(StringBuilder line, string prevSgr, string nextSgr)
    {
        if (!string.IsNullOrEmpty(prevSgr))
            line.Append("\x1b[0m");
        if (!string.IsNullOrEmpty(nextSgr))
            line.Append(nextSgr);
    }
}

/// <summary>
/// High-level compositor that automatically sizes a <see cref="Canvas"/> to fit all <see cref="Layer"/>s.
/// </summary>
public sealed class Compositor
{
    private readonly List<Layer> _layers = [];

    public Compositor(params Layer[] layers) => AddLayers(layers);

    public Compositor AddLayers(params Layer[] layers)
    {
        _layers.AddRange(layers);
        return this;
    }

    public Layer? Hit(int x, int y)
    {
        var flat = FlattenAll();
        foreach ((Layer l, int ax, int ay, _) in flat.OrderByDescending(t => t.Layer.ZPos).ThenByDescending(t => t.Order))
        {
            if (x >= ax && x < ax + l.Width && y >= ay && y < ay + l.Height)
                return l;
        }
        return null;
    }

    public string Render()
    {
        var flat = FlattenAll();
        int maxW = 0, maxH = 0;
        foreach ((Layer l, int ax, int ay, _) in flat)
        {
            maxW = Math.Max(maxW, ax + l.Width);
            maxH = Math.Max(maxH, ay + l.Height);
        }

        var canvas = new Canvas(maxW, maxH);
        foreach ((Layer l, int ax, int ay, _) in flat.OrderBy(t => t.Layer.ZPos).ThenBy(t => t.Order))
            canvas.DrawLayerContent(l.Content, ax, ay);
        return canvas.Render();
    }

    private List<(Layer Layer, int AbsX, int AbsY, int Order)> FlattenAll()
    {
        var flat = new List<(Layer Layer, int AbsX, int AbsY, int Order)>();
        int order = 0;
        foreach (Layer l in _layers)
            l.CollectFlattened(0, 0, flat, ref order);
        return flat;
    }
}

public static partial class Lipgloss
{
    /// <summary>Creates a new <see cref="Layer"/>.</summary>
    public static Layer NewLayer(string content, params Layer[] layers) => new(content, layers);

    /// <summary>Creates a new <see cref="Canvas"/>.</summary>
    public static Canvas NewCanvas(int width, int height) => new(width, height);

    /// <summary>Creates a new <see cref="Compositor"/>.</summary>
    public static Compositor NewCompositor(params Layer[] layers) => new(layers);
}
