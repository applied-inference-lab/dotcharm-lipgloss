using System.Text;
using DotCharm.Lipgloss.Tree;
using TreeBuilder = DotCharm.Lipgloss.Tree.Tree;

namespace DotCharm.Lipgloss.List;

/// <summary>
/// Delegate returning the list marker/prefix for item at <paramref name="index"/>.
/// </summary>
public delegate string ListEnumerator(IChildren items, int index);

/// <summary>
/// Ordered/unordered/nested list renderer matching <c>charm.land/lipgloss/v2/list</c>.
/// </summary>
public sealed class List
{
    private readonly TreeBuilder _tree = TreeBuilder.New()
        .Enumerator((c, i) => Bullet(c, i))
        .Indenter((_, _) => "  ");

    private List() { }

    /// <summary>Creates a new <see cref="List"/> with the given items (strings or nested <see cref="List"/>s).</summary>
    public static List New(params object?[] items)
    {
        var list = new List();
        list.Items(items);
        return list;
    }

    public List Item(object? item)
    {
        if (item is List subList)
            _tree.Child(subList._tree);
        else
            _tree.Child(item);
        return this;
    }

    public List Items(params object?[] items)
    {
        foreach (object? item in items)
            Item(item);
        return this;
    }

    public List Enumerator(ListEnumerator enumerator)
    {
        _tree.Enumerator((c, i) => enumerator(c, i));
        return this;
    }

    public List EnumeratorStyle(Style style) { _tree.EnumeratorStyle(style); return this; }
    public List EnumeratorStyleFunc(TreeStyleFunc fn) { _tree.EnumeratorStyleFunc(fn); return this; }
    public List ItemStyle(Style style) { _tree.ItemStyle(style); return this; }
    public List ItemStyleFunc(TreeStyleFunc fn) { _tree.ItemStyleFunc(fn); return this; }
    public List Indenter(TreeIndenter indenter) { _tree.Indenter(indenter); return this; }
    public List Hide(bool hide = true) { _tree.Hide(hide); return this; }
    public List Offset(int start, int end) { _tree.Offset(start, end); return this; }

    public override string ToString() => Render();
    public string Render() => _tree.Render();

    // Built-in enumerators
    public static string Bullet(IChildren _, int __) => "•";
    public static string Dash(IChildren _, int __) => "-";
    public static string Asterisk(IChildren _, int __) => "*";
    public static string Arabic(IChildren _, int index) => $"{index + 1}.";

    public static string Alphabet(IChildren _, int index)
    {
        const int abcLen = 26;
        if (index >= abcLen * abcLen + abcLen)
            return $"{(char)('A' + index / abcLen / abcLen - 1)}{(char)('A' + index / abcLen % abcLen - 1)}{(char)('A' + index % abcLen)}.";
        if (index >= abcLen)
            return $"{(char)('A' + index / abcLen - 1)}{(char)('A' + index % abcLen)}.";
        return $"{(char)('A' + index % abcLen)}.";
    }

    public static string Roman(IChildren _, int index)
    {
        int num = index + 1;
        (int Val, string Sym)[] map =
        [
            (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"),
            (100, "C"), (90, "XC"), (50, "L"), (40, "XL"),
            (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
        ];
        var sb = new StringBuilder();
        foreach ((int val, string sym) in map)
        {
            while (num >= val)
            {
                sb.Append(sym);
                num -= val;
            }
        }
        sb.Append('.');
        return sb.ToString();
    }

    public static string Tree(IChildren children, int index) =>
        TreeBuilder.DefaultEnumerator(children, index);
}
