using System.Collections.Immutable;

namespace MarkupString.Layout;

/// <summary>Which way a <see cref="Graph"/> runs, from the nodes it starts at.</summary>
public enum GraphDirection
{
	/// <summary>Top to bottom.</summary>
	Down,

	/// <summary>Left to right.</summary>
	Right,

	/// <summary>Bottom to top.</summary>
	Up,

	/// <summary>Right to left.</summary>
	Left,
}

/// <summary>The outline a page draws a <see cref="GraphNode"/> in. A terminal draws every node as a box.</summary>
public enum GraphShape
{
	/// <summary>A rectangle: Mermaid's <c>[ ]</c>.</summary>
	Box,

	/// <summary>Rounded ends: Mermaid's <c>( )</c>.</summary>
	Round,

	/// <summary>A decision: Mermaid's <c>{ }</c>.</summary>
	Diamond,
}

/// <summary>How a <see cref="GraphEdge"/> is drawn.</summary>
public enum GraphLine
{
	/// <summary>A line with an arrowhead: Mermaid's <c>--&gt;</c>.</summary>
	Arrow,

	/// <summary>A line with no arrowhead: Mermaid's <c>---</c>.</summary>
	Plain,

	/// <summary>A dotted line with an arrowhead: Mermaid's <c>-.-&gt;</c>.</summary>
	Dotted,

	/// <summary>A thick line with an arrowhead: Mermaid's <c>==&gt;</c>.</summary>
	Thick,
}

/// <summary>One node of a <see cref="Graph"/>.</summary>
/// <param name="Id">The name edges know it by.</param>
/// <param name="Label">What it shows, which may carry formatting and links.</param>
public sealed record GraphNode(string Id, MarkupText Label)
{
	/// <summary>Its outline on a page.</summary>
	public GraphShape Shape { get; init; }

	/// <summary>Whether it stands out: a path through the graph, say. A page draws it in the accent and a terminal in double lines.</summary>
	public bool Highlight { get; init; }
}

/// <summary>One edge of a <see cref="Graph"/>.</summary>
/// <param name="From">The node it leaves.</param>
/// <param name="To">The node it reaches.</param>
public sealed record GraphEdge(string From, string To)
{
	/// <summary>A word on the edge; none when null.</summary>
	public MarkupText? Label { get; init; }

	/// <summary>How it is drawn.</summary>
	public GraphLine Line { get; init; }
}

/// <summary>
/// A directed graph, drawn the way a flowchart is: each node a layer past the nodes that lead to it. A page draws it
/// as boxes and curves; a terminal draws a small one (up to <see cref="MaxDrawnNodes"/> nodes that fit) in boxes and
/// lines and anything larger as one line a node, <c>WHIRL -&gt; DUAL, RIPOSTE</c>; a screen reader always hears that
/// list. An edge that leads back to a node before it, closing a loop, is said rather than drawn:
/// <c>RIPOSTE links back to WHIRL</c>.
/// </summary>
/// <param name="Nodes">The nodes. An edge naming a node not here is left out.</param>
/// <param name="Edges">The edges.</param>
public sealed record Graph(ImmutableArray<GraphNode> Nodes, ImmutableArray<GraphEdge> Edges) : Block
{
	/// <summary>The most nodes a terminal draws in boxes; past this, the list.</summary>
	public const int MaxDrawnNodes = 12;

	/// <summary>The widest a node's label is drawn in a terminal box.</summary>
	public const int MaxLabelCells = 24;

	/// <summary>Which way it runs.</summary>
	public GraphDirection Direction { get; init; }

	/// <summary>The nodes placed first and read first, by id; unset, the nodes nothing leads to.</summary>
	public ImmutableArray<string> Start { get; init; } = [];

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) => this with
	{
		Nodes = Nodes.IsDefault ? [] : [.. Nodes.Select(node => node with { Label = map(node.Label) })],
		Edges = Edges.IsDefault ? [] : [.. Edges.Select(edge => edge with { Label = edge.Label is null ? null : map(edge.Label) })],
	};

	/// <summary>The edges between known nodes, by index, in the order given.</summary>
	public (List<(int From, int To)> Pairs, List<GraphEdge> Edges) Known()
	{
		var index = Index();
		var pairs = new List<(int, int)>();
		var edges = new List<GraphEdge>();
		foreach (var edge in Edges.IsDefault ? [] : Edges)
			if (index.TryGetValue(edge.From, out var from) && index.TryGetValue(edge.To, out var to))
			{
				pairs.Add((from, to));
				edges.Add(edge);
			}
		return (pairs, edges);
	}

	private Dictionary<string, int> Index()
	{
		var index = new Dictionary<string, int>(StringComparer.Ordinal);
		var nodes = Nodes.IsDefault ? [] : Nodes;
		for (var i = 0; i < nodes.Length; i++) index.TryAdd(nodes[i].Id, i);
		return index;
	}

	/// <summary>The plan both a page and a terminal draw from.</summary>
	public GraphPlan Plan()
	{
		var index = Index();
		var (pairs, _) = Known();
		var start = (Start.IsDefault ? [] : Start).Where(index.ContainsKey).Select(id => index[id]).ToList();
		return GraphPlan.Of(Nodes.IsDefault ? 0 : Nodes.Length, pairs, start);
	}

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(lines);
		if (Nodes.IsDefaultOrEmpty) return;
		if (Nodes.Length <= MaxDrawnNodes && GraphCanvas.Draw(this, context) is { } drawn && drawn.Max(line => line.DisplayWidth) <= width)
		{
			lines.AddRange(drawn);
			return;
		}

		foreach (var line in Listed(context, spoken: false)) lines.AddRange(line.WrapLines(width));
	}

	/// <inheritdoc/>
	/// <remarks>One line a node, in reading order: <c>WHIRL leads to DUAL and RIPOSTE</c>; then each loop.</remarks>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		if (Nodes.IsDefaultOrEmpty) return;
		foreach (var line in Listed(context, spoken: true)) lines.AddRange(line.WrapLines(width));
	}

	/// <summary>
	/// One line a node in reading order, with what it leads to; for a screen reader in words, with each edge that closes
	/// a loop said on a line of its own after the rest.
	/// </summary>
	public IEnumerable<MarkupText> Listed(LayoutContext context, bool spoken)
	{
		var plan = Plan();
		var (pairs, edges) = Known();
		var back = plan.Back.ToHashSet();
		foreach (var node in plan.Order)
		{
			var leaving = Enumerable.Range(0, pairs.Count).Where(e => pairs[e].From == node && (!spoken || !back.Contains(e))).ToList();
			var label = Nodes[node].Label;
			if (leaving.Count == 0)
			{
				if (!spoken || !pairs.Any(pair => pair.To == node)) yield return label;
				continue;
			}

			// The lines with an arrowhead, then the plain ones, which lead nowhere in particular and are said so.
			foreach (var plain in new[] { false, true })
			{
				var targets = leaving.Where(e => (edges[e].Line == GraphLine.Plain) == plain).Select(e => Target(edges[e], Nodes[pairs[e].To].Label)).ToList();
				if (targets.Count == 0) continue;
				yield return spoken
					? MarkupText.Concat([label, MarkupText.Plain(plain ? " is joined to " : " leads to "), Said(targets)])
					: MarkupText.Concat([label, Joiner(plain ? GraphLine.Plain : GraphLine.Arrow, context.AsciiOnly), MarkupText.Join(MarkupText.Plain(", "), targets)]);
			}
		}

		if (!spoken) yield break;
		foreach (var e in plan.Back)
			yield return MarkupText.Concat([Nodes[pairs[e].From].Label, MarkupText.Plain(" links back to "), Target(edges[e], Nodes[pairs[e].To].Label)]);
	}

	/// <summary>What stands between two nodes written on a line: an arrow, or a dash for a plain line.</summary>
	internal static MarkupText Joiner(GraphEdge edge, bool ascii) => Joiner(edge.Line, ascii);

	private static MarkupText Joiner(GraphLine line, bool ascii) => MarkupText.Plain(line == GraphLine.Plain
		? ascii ? " - " : " — "
		: ascii ? " -> " : " → ");

	private static MarkupText Target(GraphEdge edge, MarkupText label) =>
		edge.Label is { } word && word.ToPlainText().Trim().Length > 0
			? MarkupText.Concat([label, MarkupText.Plain(" ("), word, MarkupText.Plain(")")])
			: label;

	/// <summary><c>A</c>, <c>A and B</c>, <c>A, B and C</c>.</summary>
	private static MarkupText Said(IReadOnlyList<MarkupText> items) => items.Count switch
	{
		1 => items[0],
		_ => MarkupText.Concat([MarkupText.Join(MarkupText.Plain(", "), items.Take(items.Count - 1)), MarkupText.Plain(" and "), items[^1]]),
	};

	/// <inheritdoc/>
	public override BlockMeasure Measure(LayoutContext context, int width)
	{
		ArgumentNullException.ThrowIfNull(context);
		if (Nodes.IsDefaultOrEmpty) return new BlockMeasure(1, 1);
		var widest = Nodes.Max(node => Math.Min(MaxLabelCells, node.Label.DisplayWidth)) + 4;
		var drawn = Nodes.Length <= MaxDrawnNodes ? GraphCanvas.Draw(this, context) : null;
		var natural = drawn?.Max(line => line.DisplayWidth) ?? Listed(context, spoken: false).Max(line => line.DisplayWidth);
		return new BlockMeasure(Math.Min(width, widest), Math.Min(width, natural));
	}
}
