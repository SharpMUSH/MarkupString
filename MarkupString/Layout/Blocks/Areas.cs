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
		context.Draw(Cut(0, Template.Length, 0, ColumnCount) ?? Stacked(), width, lines);
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		context.Draw(Stacked(), width, lines);
	}

	private string At(int row, int column) =>
		!Template[row].IsDefault && column < Template[row].Length ? Template[row][column] : ".";

	/// <summary>
	/// The part of the template from <paramref name="top"/> to <paramref name="bottom"/> and <paramref name="left"/> to
	/// <paramref name="right"/> as blocks: cut across between two rows that share no region (a stack), else down between
	/// two columns that share no region (a flex row, each part as wide as its columns), else one region; null when the
	/// regions there cannot be cut apart, so that no region is drawn twice or left out.
	/// </summary>
	private Block? Cut(int top, int bottom, int left, int right)
	{
		var names = Names(top, bottom, left, right);
		if (names.Count == 0) return null;
		if (names.Count == 1) return Content(names.First());

		for (var r = top + 1; r < bottom; r++)
			if (Names(top, r, left, right) is var above && above.Count > 0 && !above.Overlaps(Names(r, bottom, left, right)))
				return Split(Cut(top, r, left, right), Cut(r, bottom, left, right), above.Count < names.Count, across: false, right - left, right - left);

		for (var c = left + 1; c < right; c++)
			if (Names(top, bottom, left, c) is var before && before.Count > 0 && !before.Overlaps(Names(top, bottom, c, right)))
				return Split(Cut(top, bottom, left, c), Cut(top, bottom, c, right), before.Count < names.Count, across: true, c - left, right - c);

		return null;
	}

	/// <summary>The two parts of a cut joined; null when a part that holds a region could not itself be cut apart.</summary>
	private Block? Split(Block? first, Block? second, bool secondHasRegions, bool across, int firstColumns, int secondColumns) =>
		first is null || (secondHasRegions && second is null) ? null : Join(first, second, across, firstColumns, secondColumns);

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
