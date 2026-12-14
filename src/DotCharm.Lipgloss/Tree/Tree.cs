using System.Text;

namespace DotCharm.Lipgloss.Tree;

/// <summary>
/// Delegate that returns the branch prefix for a child at <paramref name="index"/> in <paramref name="children"/>.
/// </summary>
public delegate string TreeEnumerator(IChildren children, int index);

/// <summary>
/// Delegate that returns the indentation prefix for nested children.
/// </summary>
public delegate string TreeIndenter(IChildren children, int index);

/// <summary>
/// Delegate for per-node styling.
/// </summary>
public delegate Style TreeStyleFunc(IChildren children, int index);

/// <summary>
/// Represents a node in a <see cref="Tree"/>.
/// </summary>
public interface INode
{
    string Value { get; }
    IChildren Children { get; }
    bool Hidden { get; }
}

/// <summary>
/// Ordered collection of child <see cref="INode"/>s.
/// </summary>
public interface IChildren
{
    int Length { get; }
    INode At(int index);
}

/// <summary>
/// A simple leaf node in a tree.
/// </summary>
public sealed class Leaf : INode
{
    private sealed class EmptyChildren : IChildren
    {
        public static readonly EmptyChildren Instance = new();
        public int Length => 0;
        public INode At(int index) => throw new ArgumentOutOfRangeException(nameof(index));
    }

    public Leaf(string value, bool hidden = false)
    {
        Value = value;
        Hidden = hidden;
    }

    public string Value { get; }
    public IChildren Children => EmptyChildren.Instance;
    public bool Hidden { get; }
}

internal sealed class NodeChildren : IChildren
{
    private readonly List<INode> _nodes = [];
    public void Add(INode node) => _nodes.Add(node);
    public int Length => _nodes.Count;
    public INode At(int index) => _nodes[index];
}

/// <summary>
/// Hierarchical tree renderer matching <c>charm.land/lipgloss/v2/tree</c>.
/// </summary>
public sealed class Tree : INode
{
    private string _value = string.Empty;
    private readonly NodeChildren _children = new();
    private TreeEnumerator _enumerator = DefaultEnumerator;
    private TreeIndenter _indenter = DefaultIndenter;
    private Style _rootStyle = new();
    private TreeStyleFunc _enumeratorStyleFunc = (_, _) => new Style().PaddingRight(1);
    private TreeStyleFunc _itemStyleFunc = (_, _) => new Style();
    private bool _hidden;
    private int _offsetStart;
    private int _offsetEnd;

    public static Tree New() => new();

    public static Tree Root(object? root) => new Tree().SetRoot(root);

    public Tree SetRoot(object? root)
    {
        _value = root?.ToString() ?? string.Empty;
        return this;
    }

    public Tree Child(params object?[] children)
    {
        foreach (object? c in children)
        {
            switch (c)
            {
                case null:
                    continue;
                case INode node:
                    _children.Add(node);
                    break;
                case IEnumerable<string> strs:
                    foreach (string s in strs)
                        _children.Add(new Leaf(s));
                    break;
                default:
                    _children.Add(new Leaf(c.ToString() ?? string.Empty));
                    break;
            }
        }
        return this;
    }

    public Tree Enumerator(TreeEnumerator enumerator) { _enumerator = enumerator; return this; }
    public Tree Indenter(TreeIndenter indenter) { _indenter = indenter; return this; }
    public Tree RootStyle(Style style) { _rootStyle = style; return this; }
    public Tree EnumeratorStyle(Style style) { _enumeratorStyleFunc = (_, _) => style; return this; }
    public Tree EnumeratorStyleFunc(TreeStyleFunc fn) { _enumeratorStyleFunc = fn; return this; }
    public Tree ItemStyle(Style style) { _itemStyleFunc = (_, _) => style; return this; }
    public Tree ItemStyleFunc(TreeStyleFunc fn) { _itemStyleFunc = fn; return this; }
    public Tree Hide(bool hide = true) { _hidden = hide; return this; }
    public Tree Offset(int start, int end) { _offsetStart = Math.Max(0, start); _offsetEnd = Math.Max(0, end); return this; }

    string INode.Value => _value;
    IChildren INode.Children => _children;
    bool INode.Hidden => _hidden;

    public override string ToString() => Render();

    public string Render() => RenderNode(this, isRoot: true, prefix: string.Empty);

    private string RenderNode(Tree tree, bool isRoot, string prefix)
    {
        if (tree._hidden)
            return string.Empty;

        var sb = new StringBuilder();
        if (isRoot && !string.IsNullOrEmpty(tree._value))
        {
            sb.Append(tree._rootStyle.Render(tree._value));
        }

        int count = tree._children.Length;
        int start = Math.Min(tree._offsetStart, count);
        int end = Math.Max(start, count - tree._offsetEnd);

        for (int i = start; i < end; i++)
        {
            INode child = tree._children.At(i);
            if (child.Hidden)
                continue;

            if (sb.Length > 0)
                sb.Append('\n');

            string enumText = tree._enumerator(tree._children, i);
            Style enumStyle = tree._enumeratorStyleFunc(tree._children, i);
            Style itemStyle = tree._itemStyleFunc(tree._children, i);

            string renderedEnum = enumStyle.Render(enumText);
            string renderedItem = child is Tree subTree
                ? (string.IsNullOrEmpty(subTree._value) ? string.Empty : itemStyle.Render(subTree._value))
                : itemStyle.Render(child.Value);

            string line = prefix + renderedEnum + renderedItem;
            sb.Append(line);

            if (child.Children.Length > 0)
            {
                string indent = tree._indenter(tree._children, i);
                string childPrefix = prefix + enumStyle.Render(indent);
                if (child is Tree nested)
                {
                    string sub = nested.RenderChildrenOnly(childPrefix);
                    if (!string.IsNullOrEmpty(sub))
                    {
                        sb.Append('\n');
                        sb.Append(sub);
                    }
                }
            }
        }

        return sb.ToString();
    }

    private string RenderChildrenOnly(string prefix)
    {
        var sb = new StringBuilder();
        int count = _children.Length;
        int start = Math.Min(_offsetStart, count);
        int end = Math.Max(start, count - _offsetEnd);

        for (int i = start; i < end; i++)
        {
            INode child = _children.At(i);
            if (child.Hidden)
                continue;

            if (sb.Length > 0)
                sb.Append('\n');

            string enumText = _enumerator(_children, i);
            Style enumStyle = _enumeratorStyleFunc(_children, i);
            Style itemStyle = _itemStyleFunc(_children, i);

            string renderedEnum = enumStyle.Render(enumText);
            string renderedItem = child is Tree subTree
                ? (string.IsNullOrEmpty(subTree._value) ? string.Empty : itemStyle.Render(subTree._value))
                : itemStyle.Render(child.Value);

            sb.Append(prefix);
            sb.Append(renderedEnum);
            sb.Append(renderedItem);

            if (child.Children.Length > 0 && child is Tree nested)
            {
                string indent = _indenter(_children, i);
                string childPrefix = prefix + enumStyle.Render(indent);
                string sub = nested.RenderChildrenOnly(childPrefix);
                if (!string.IsNullOrEmpty(sub))
                {
                    sb.Append('\n');
                    sb.Append(sub);
                }
            }
        }

        return sb.ToString();
    }

    /// <summary>Standard box-drawing tree enumerator (<c>├──</c>, <c>└──</c>).</summary>
    public static string DefaultEnumerator(IChildren children, int index) =>
        index == children.Length - 1 ? "└──" : "├──";

    /// <summary>Rounded box-drawing tree enumerator (<c>├──</c>, <c>╰──</c>).</summary>
    public static string RoundedEnumerator(IChildren children, int index) =>
        index == children.Length - 1 ? "╰──" : "├──";

    /// <summary>Default indenter (<c>│  </c> or <c>   </c>).</summary>
    public static string DefaultIndenter(IChildren children, int index) =>
        index == children.Length - 1 ? "   " : "│  ";
}
