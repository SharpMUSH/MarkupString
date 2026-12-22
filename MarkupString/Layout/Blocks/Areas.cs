using System.Collections.Immutable;

namespace MarkupString.Layout;

/// <summary>One named region of an <see cref="Areas"/>.</summary>
/// <param name="Name">The name the template places it by.</param>
/// <param name="Content">What it holds.</param>
public sealed record AreaItem(string Name, Block Content);

/// <summary>
/// Blocks placed into named regions of a template, as CSS grid template areas place them: each template row is a row
/// of cells, each cell names its region, and a name that repeats spans those cells. A page lays it out as a grid; a
/// terminal cuts the template into rows and columns where no region crosses the cut and lays those out as flex rows;
/// a reader too narrow for a row, and a screen reader, gets the regions one under another in template order.
/// </summary>
/// <param name="Template">The rows, each a cell a column, each naming its region.</param>
/// <param name="Regions">What goes in each region. A region the template does not name is left out.</param>
public sealed record Areas(ImmutableArray<ImmutableArray<string>> Template, ImmutableArray<AreaItem> Regions) : Block
{
	/// <summary>The fewest cells a region is drawn in side by side with another; below this the regions stack.</summary>
	public const int MinRegion = 12;

	/// <summary>Cells between two regions side by side.</summary>
	public int Gap { get; init; } = 2;

	/// <summary>
	/// Whether the regions share one frame: a line between each two instead of a gap, each region as tall as the row it
	/// sits in, and a card's or box's title set into the line above it where that line is its own. <see cref="Border"/>
	/// draws it; a page draws one bordered grid.
	/// </summary>
	public bool Joined { get; init; }

	/// <summary>The lines of a <see cref="Joined"/> frame; unset, the reader's.</summary>
	public BorderStyle? Border { get; init; }

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Regions = Regions.IsDefault ? [] : [.. Regions.Select(region => region with { Content = region.Content.MapText(map) })] };

	/// <summary>The template's columns: its widest row.</summary>
	public int ColumnCount => Template.IsDefaultOrEmpty ? 0 : Template.Max(row => row.IsDefault ? 0 : row.Length);

	/// <summary>The region names in template order: left to right, top to bottom, each once.</summary>
	public IReadOnlyList<string> Order()
	{
		var seen = new List<string>();
		foreach (var row in Template.IsDefault ? [] : Template)
			foreach (var name in row.IsDefault ? [] : row)
				if (name != "." && !seen.Contains(name, StringComparer.Ordinal)) seen.Add(name);
		return seen;
	}

	private Block? Content(string name) => (Regions.IsDefault ? [] : Regions).FirstOrDefault(region => string.Equals(region.Name, name, StringComparison.Ordinal))?.Content;

	/// <summary>The regions in template order, as one stack.</summary>
	private Block Stacked() => new Stack([.. Order().Select(Content).OfType<Block>()]);

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		if (Template.IsDefaultOrEmpty) return;
		if (Joined && (Plan(0, Template.Length, 0, ColumnCount) ?? StackedPlan()) is { } plan)
		{
			// Panes too narrow to sit side by side stack, each region still in its own part of the one frame.
			var panes = Rows(plan).Max(row => { var list = new List<(Piece, int)>(); Panes(row, list); return list.Count; });
			if (panes > 1 && width - 2 < panes * MinRegion + panes - 1) plan = StackedPlan() ?? plan;
			context.Draw(JoinedFrame(plan, context), width, lines);
			return;
		}
		context.Draw(Cut(0, Template.Length, 0, ColumnCount) ?? Stacked(), width, lines);
	}

	/// <summary>A part of the template: one region, or two parts cut apart across (side by side) or down (one over the other).</summary>
	private abstract record Piece;

	private sealed record Region(string Name) : Piece;

	private sealed record Split(Piece First, Piece Second, bool Across, int FirstColumns, int SecondColumns) : Piece;

	/// <summary>The regions in template order, one over another; null when there is none.</summary>
	private Piece? StackedPlan() =>
		Order().Where(name => Content(name) is not null).Select(name => (Piece)new Region(name))
			.Aggregate((Piece?)null, (above, below) => above is null ? below : new Split(above, below, Across: false, 1, 1));

	/// <summary>
	/// The regions in one frame: the parts one over another are the frame's rows with a divider between, and the parts
	/// side by side are panes sharing its edges.
	/// </summary>
	private Frame JoinedFrame(Piece plan, LayoutContext context)
	{
		var rows = new List<Block>();
		MarkupText? frameTitle = null;
		foreach (var (piece, index) in Rows(plan).Select((piece, index) => (piece, index)))
		{
			var (title, body) = piece is Region region ? Titled(region) : (null, Pane(piece, context));
			if (index == 0) frameTitle = title;
			else rows.Add(new Rule(title) { Border = Border, TitleAlignment = Alignment.Left });
			// A card's own dividers (its footer's) meet the frame's edges too.
			rows.AddRange(body is Stack { Children.IsDefault: false } stack ? stack.Children : [body]);
		}
		return new Frame(new Stack([.. rows])) { Title = frameTitle, TitleAlignment = Alignment.Left, Border = Border };
	}

	/// <summary>The parts one over another, top to bottom.</summary>
	private static IEnumerable<Piece> Rows(Piece piece) => piece is Split { Across: false } split
		? Rows(split.First).Concat(Rows(split.Second))
		: [piece];

	/// <summary>A row of the frame that is not one region: its parts side by side, as panes sharing the frame's edges.</summary>
	private Block Pane(Piece piece, LayoutContext context)
	{
		var panes = new List<(Piece Piece, int Columns)>();
		Panes(piece, panes);
		var total = panes.Sum(pane => pane.Columns);
		return new Flex([.. panes.Select(pane => (Block)new Sized(PaneBody(pane.Piece, context))
		{
			Basis = BlockSize.Percent(pane.Columns * 100 / total),
			Min = MinRegion,
			Grow = pane.Columns,
		})])
		{ Join = true, Gap = 1 };
	}

	/// <summary>The parts side by side in a row, left to right, each with the columns it spans.</summary>
	private static void Panes(Piece piece, List<(Piece, int)> panes)
	{
		if (piece is not Split { Across: true } split)
		{
			panes.Add((piece, 1));
			return;
		}
		foreach (var (part, columns) in new[] { (split.First, split.FirstColumns), (split.Second, split.SecondColumns) })
		{
			if (part is Split { Across: true }) Panes(part, panes);
			else panes.Add((part, columns));
		}
	}

	/// <summary>
	/// One pane: its regions one over another, the first with its title as a heading and each after it with its
	/// title in the divider above. Parts side by side inside a pane sit apart, as a frame has one row of panes.
	/// </summary>
	private Block PaneBody(Piece piece, LayoutContext context, bool edged = true)
	{
		var parts = new List<Block>();
		foreach (var (part, index) in Rows(piece).Select((part, index) => (part, index)))
		{
			var (title, body) = part is Region region ? Titled(region) : (null, Bare(part, context));
			// A divider meets the frame's edges only in a pane; out of one, a region's title is a heading.
			if (index > 0 && edged) parts.Add(new Rule(title) { Border = Border, TitleAlignment = Alignment.Left });
			else if (title is not null) parts.Add(new TextBlock(context.Paint(theme => theme.TitleColor, title)));
			parts.AddRange(edged && body is Stack { Children.IsDefault: false } stack ? stack.Children : [body]);
		}
		return parts.Count == 1 ? parts[0] : new Stack([.. parts]);
	}

	/// <summary>
	/// Parts side by side inside a pane: each region under its title as a heading, out of its own box, since the frame
	/// already holds it.
	/// </summary>
	private Block Bare(Piece piece, LayoutContext context)
	{
		var panes = new List<(Piece Piece, int Columns)>();
		Panes(piece, panes);
		var total = panes.Sum(pane => pane.Columns);
		return new Flex([.. panes.Select(pane => (Block)new Sized(PaneBody(pane.Piece, context, edged: false))
		{
			Basis = BlockSize.Percent(pane.Columns * 100 / total),
			Min = MinRegion,
			Grow = pane.Columns,
		})])
		{ Gap = Gap };
	}

	/// <summary>A part as the blocks the plain layout draws it as.</summary>
	private Block Cut(Piece piece) => piece switch
	{
		Region region => Content(region.Name) ?? new Stack([]),
		Split split => Join(Cut(split.First), Cut(split.Second), split.Across, split.FirstColumns, split.SecondColumns) ?? new Stack([]),
		_ => new Stack([]),
	};

	/// <summary>A region's title, from the card or box it holds, and what it holds without that card's or box's own edges.</summary>
	private (MarkupText? Title, Block Body) Titled(Region region) => Content(region.Name) is { } content ? Titled(content) : (null, new Stack([]));

	/// <summary>
	/// A card's or titled box's title and what it holds, through the wrappers a layout function puts round it: its look
	/// stays on what it holds, and its width and names give way to the frame's.
	/// </summary>
	private static (MarkupText? Title, Block Body) Titled(Block content) => content switch
	{
		Card { Background: null, Backdrop: null } card => (Heading(card.Title), card.Footer is null ? card.Body : new Stack([card.Body, new Rule(), card.Footer])),
		Frame { Background: null } frame when Heading(frame.Title) is not null => (Heading(frame.Title), frame.Body),
		Themed themed when Titled(themed.Content) is ({ } title, var body) => (title, themed with { Content = body }),
		Bounded bounded when Titled(bounded.Content) is ({ } title, var body) => (title, body),
		Styled styled when Titled(styled.Content) is ({ } title, var body) => (title, body),
		_ => (null, content),
	};

	private static MarkupText? Heading(MarkupText? title) => title is { } text && text.ToPlainText().Trim().Length > 0 ? text : null;


	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		context.Draw(Stacked(), width, lines);
	}

	private string At(int row, int column) =>
		!Template[row].IsDefault && column < Template[row].Length ? Template[row][column] : ".";

	/// <summary>The part of the template from <paramref name="top"/> to <paramref name="bottom"/> and <paramref name="left"/> to <paramref name="right"/> as blocks: see <see cref="Plan"/>.</summary>
	private Block? Cut(int top, int bottom, int left, int right) => Plan(top, bottom, left, right) is { } plan ? Cut(plan) : null;

	/// <summary>
	/// The part of the template from <paramref name="top"/> to <paramref name="bottom"/> and <paramref name="left"/> to
	/// <paramref name="right"/>, cut across between two rows that share no region (one over the other), else down between
	/// two columns that share no region (side by side, each part as wide as its columns), else one region; null when it
	/// holds no region or its regions cannot be cut apart, so that no region is drawn twice or left out.
	/// </summary>
	private Piece? Plan(int top, int bottom, int left, int right)
	{
		var names = Names(top, bottom, left, right);
		if (names.Count == 0) return null;
		if (names.Count == 1) return new Region(names.First());

		for (var r = top + 1; r < bottom; r++)
			if (Names(top, r, left, right) is var above && above.Count > 0 && !above.Overlaps(Names(r, bottom, left, right)))
				return Pair(Plan(top, r, left, right), Plan(r, bottom, left, right), above.Count < names.Count, across: false, right - left, right - left);

		for (var c = left + 1; c < right; c++)
			if (Names(top, bottom, left, c) is var before && before.Count > 0 && !before.Overlaps(Names(top, bottom, c, right)))
				return Pair(Plan(top, bottom, left, c), Plan(top, bottom, c, right), before.Count < names.Count, across: true, c - left, right - c);

		return null;
	}

	/// <summary>The two parts of a cut; null when a part that names a region could not itself be cut apart.</summary>
	private static Piece? Pair(Piece? first, Piece? second, bool secondHasRegions, bool across, int firstColumns, int secondColumns) =>
		first is null || (secondHasRegions && second is null) ? null
		: second is null ? first
		: new Split(first, second, across, firstColumns, secondColumns);

	/// <summary>The regions named in the part of the template from <paramref name="top"/> to <paramref name="bottom"/> and <paramref name="left"/> to <paramref name="right"/>.</summary>
	private HashSet<string> Names(int top, int bottom, int left, int right)
	{
		var names = new HashSet<string>(StringComparer.Ordinal);
		for (var r = top; r < bottom; r++)
			for (var c = left; c < right; c++)
				if (At(r, c) != ".") names.Add(At(r, c));
		return names;
	}

	private Block? Join(Block? first, Block? second, bool across, int firstColumns, int secondColumns)
	{
		if (first is null || second is null) return first ?? second;
		if (!across) return new Stack([first, second]);
		var total = firstColumns + secondColumns;
		return new Flex([
			new Sized(first) { Basis = BlockSize.Percent(firstColumns * 100 / total), Min = MinRegion, Grow = firstColumns },
			new Sized(second) { Basis = BlockSize.Auto, Min = MinRegion, Grow = secondColumns },
		])
		{ Gap = Gap };
	}
}
