using System.Collections.Immutable;

namespace MarkupString.Layout;

/// <summary>
/// Items and the items under them, each level drawn under its parent with guide lines —
/// <c>├─ </c>, <c>└─ </c> — joining them. The top level sits at the left edge with no guide.
/// </summary>
/// <param name="Items">The top-level items.</param>
public sealed record Tree(ImmutableArray<TreeItem> Items) : Block
{
	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Items = BlockText.Map(Items, map) };

	/// <summary>The characters the guide lines are drawn with; unset, the theme's.</summary>
	public TreeGuide? Guide { get; init; }

	/// <summary>
	/// How it is drawn: an indented outline, or an org chart with the root on top (<see cref="TreeLayout.Down"/>) or at
	/// the left (<see cref="TreeLayout.Right"/>). A terminal draws a chart that does not fit its width as the outline,
	/// and a screen reader always hears the outline.
	/// </summary>
	public TreeLayout Layout { get; init; }

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Items.IsDefaultOrEmpty) return;
		if (Layout != TreeLayout.Outline && Chart(context) is { } chart && GraphCanvas.Draw(chart, context) is { } drawn
			&& drawn.Max(line => line.DisplayWidth) <= width)
		{
			lines.AddRange(drawn);
			return;
		}
		var guide = context.Paint(context.Guide(Guide));
		foreach (var item in Items) DrawItem(item, MarkupText.Empty, null, guide, context, width, lines);
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Items.IsDefaultOrEmpty) return;
		foreach (var item in Items) Speak(item, 0, context, width, lines);
	}

	/// <summary>
	/// One item at <paramref name="prefix"/>: its first line after the branch or last guide (none at the
	/// top level), the rest after the guide that carries its level on, then its children one level in.
	/// </summary>
	private static void DrawItem(TreeItem item, MarkupText prefix, bool? last, TreeGuide guide, LayoutContext context, int width, IList<MarkupText> lines)
	{
		var head = last switch { null => MarkupText.Empty, true => guide.Last, false => guide.Branch };
		var carry = last switch { null => MarkupText.Empty, true => guide.Blank, false => guide.Pipe };
		var lead = MarkupText.Concat([prefix, head]);
		var content = context.Lines(item.Content, width - lead.DisplayWidth);
		for (var i = 0; i < content.Count; i++)
			lines.Add(BlockText.Fit(MarkupText.Concat([i == 0 ? lead : MarkupText.Concat([prefix, carry]), content[i]]), width));

		if (item.Children.IsDefaultOrEmpty) return;
		var inner = MarkupText.Concat([prefix, carry]);
		for (var i = 0; i < item.Children.Length; i++)
			DrawItem(item.Children[i], inner, i == item.Children.Length - 1, guide, context, width, lines);
	}

	/// <summary>
	/// The tree as a <see cref="Graph"/> running the way <see cref="Layout"/> says, each item a node showing its content
	/// on one line; null when it has more items than a terminal draws in boxes.
	/// </summary>
	internal Graph? Chart(LayoutContext context) => AsGraph(context, Graph.MaxDrawnNodes);

	/// <summary>The tree as a <see cref="Graph"/>, as <see cref="Chart"/> makes it; null past <paramref name="limit"/> items.</summary>
	public Graph? AsGraph(LayoutContext context, int limit)
	{
		var nodes = new List<GraphNode>();
		var edges = new List<GraphEdge>();
		void Add(TreeItem item, string? parent)
		{
			var id = nodes.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
			var shown = MarkupText.Join(MarkupText.Space, context.Lines(item.Content, 4096).Select(line => line.Trim(TrimType.TrimBoth)));
			nodes.Add(new GraphNode(id, shown));
			if (parent is not null) edges.Add(new GraphEdge(parent, id) { Line = GraphLine.Plain });
			if (!item.Children.IsDefaultOrEmpty) foreach (var child in item.Children) Add(child, id);
		}

		foreach (var item in Items) Add(item, null);
		if (nodes.Count > limit) return null;
		return new Graph([.. nodes], [.. edges]) { Direction = Layout == TreeLayout.Right ? GraphDirection.Right : GraphDirection.Down };
	}

	/// <summary>A reader hears the levels as indentation, not as line drawing: two spaces a level.</summary>
	private static void Speak(TreeItem item, int depth, LayoutContext context, int width, IList<MarkupText> lines)
	{
		var indent = BlockText.Blank(depth);
		foreach (var line in context.Lines(item.Content, width - depth)) lines.Add(MarkupText.Concat([indent, line]));
		if (item.Children.IsDefaultOrEmpty) return;
		foreach (var child in item.Children) Speak(child, depth + 2, context, width, lines);
	}
}

/// <summary>How a <see cref="Tree"/> is drawn.</summary>
public enum TreeLayout
{
	/// <summary>An indented outline, each level under its parent.</summary>
	Outline,

	/// <summary>An org chart, the root on top and each level in a row under it.</summary>
	Down,

	/// <summary>An org chart, the root at the left and each level in a column to its right.</summary>
	Right,
}

/// <summary>One item of a <see cref="Tree"/> and the items under it.</summary>
/// <param name="Content">What the item shows.</param>
/// <param name="Children">The items under it, or none.</param>
public sealed record TreeItem(Block Content, ImmutableArray<TreeItem> Children = default);
