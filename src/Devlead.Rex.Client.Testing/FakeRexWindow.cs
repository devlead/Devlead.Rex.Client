namespace Devlead.Rex.Client.Testing;

/// <summary>
/// A window (tab) in a <see cref="FakeRexServer"/>, with its tiled layout tree.
/// </summary>
internal sealed class FakeRexWindow(string windowId, string label)
{
    public string WindowId { get; } = windowId;

    public string Label { get; set; } = label;

    public string? FocusedBlockId { get; set; }

    public string? ZoomedBlockId { get; set; }

    public Node? Root { get; private set; }

    public IEnumerable<string> BlockIds => Root?.Nodes.OfType<Leaf>().Select(leaf => leaf.BlockId) ?? [];

    /// <summary>Finds a block or split by its id.</summary>
    public Node? Find(string id) => Root?.Nodes.FirstOrDefault(node => node.Id == id);

    /// <summary>Puts <paramref name="node"/> beside the node <paramref name="anchorId"/>, or makes it the root of an empty window.</summary>
    public void Insert(string? anchorId, Split? split, Node node)
    {
        if (anchorId is null || split is null)
        {
            Root = node;
            return;
        }

        var anchor = Find(anchorId) ?? throw new InvalidOperationException($"{anchorId} isn't in {WindowId}.");
        var parent = ParentOf(anchor);
        if (split.Before is null)
        {
            split.Before = anchor;
        }
        else
        {
            split.After = anchor;
        }

        Replace(parent, anchor, split);
    }

    /// <summary>Takes a block out, giving its space to its sibling.</summary>
    public void Remove(string blockId)
    {
        if (Find(blockId) is not Leaf leaf)
        {
            return;
        }

        if (ParentOf(leaf) is { } parent)
        {
            Replace(ParentOf(parent), parent, parent.Before == leaf ? parent.After! : parent.Before!);
        }
        else
        {
            Root = null;
        }

        if (FocusedBlockId == blockId)
        {
            FocusedBlockId = BlockIds.FirstOrDefault();
        }

        if (ZoomedBlockId == blockId)
        {
            ZoomedBlockId = null;
        }
    }

    /// <summary>The splits that hold the node, the innermost first.</summary>
    public IEnumerable<Split> AncestorsOf(Node node)
    {
        for (var parent = ParentOf(node); parent is not null; parent = ParentOf(parent))
        {
            yield return parent;
        }
    }

    private Split? ParentOf(Node node)
        => Root?.Nodes.OfType<Split>().FirstOrDefault(split => split.Before == node || split.After == node);

    private void Replace(Split? parent, Node old, Node replacement)
    {
        if (parent is null)
        {
            Root = replacement;
        }
        else if (parent.Before == old)
        {
            parent.Before = replacement;
        }
        else
        {
            parent.After = replacement;
        }
    }

    internal abstract class Node
    {
        public abstract string Id { get; }

        /// <summary>This node and every node under it, before parts first.</summary>
        public abstract IEnumerable<Node> Nodes { get; }

        public bool Holds(Node node) => Nodes.Contains(node);
    }

    internal sealed class Leaf(string blockId) : Node
    {
        public string BlockId { get; set; } = blockId;

        public override string Id => BlockId;

        public override IEnumerable<Node> Nodes => [this];
    }

    /// <remarks>Either part may be null until <see cref="Insert"/> puts the anchor in its place.</remarks>
    internal sealed class Split(string splitId, RexDirection direction, double ratio, Node? before, Node? after) : Node
    {
        public override string Id => splitId;

        public RexDirection Direction { get; } = direction;

        public double Ratio { get; set; } = ratio;

        public Node? Before { get; set; } = before;

        public Node? After { get; set; } = after;

        public override IEnumerable<Node> Nodes => [this, .. Before?.Nodes ?? [], .. After?.Nodes ?? []];
    }
}
