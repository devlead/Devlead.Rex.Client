namespace Devlead.Rex.Client.Sample.Rendering;

/// <summary>
/// Renders a tab's layout, as <see cref="IRexClient.GetWindowLayoutAsync"/> reads it back, as a tree.
/// </summary>
public static class LayoutTree
{
    public static Tree Render(RexWindowLayout layout)
    {
        var tree = new Tree($"[bold]{Markup.Escape(layout.Label)}[/] [grey]{Markup.Escape(layout.WindowId)}[/]{(layout.Active ? " [green]active[/]" : string.Empty)}");
        if (layout.Root is { } root)
        {
            Add(tree, root, layout);
        }

        return tree;
    }

    private static void Add(IHasTreeNodes parent, RexLayoutNode node, RexWindowLayout layout)
    {
        switch (node)
        {
            case RexLayoutNode.Block block:
                var focused = block.BlockId == layout.FocusedBlock ? " [yellow]focused[/]" : string.Empty;
                var zoomed = block.BlockId == layout.ZoomedBlock ? " [blue]zoomed[/]" : string.Empty;
                parent.AddNode($"{Markup.Escape(block.Label)} [grey]{Markup.Escape(block.BlockId)}[/]{focused}{zoomed}");
                break;

            case RexLayoutNode.Split split:
                var child = parent.AddNode(string.Create(CultureInfo.InvariantCulture, $"[aqua]{split.Direction} split[/] {split.Ratio:0.##}"));
                Add(child, split.Before, layout);
                Add(child, split.After, layout);
                break;
        }
    }
}
