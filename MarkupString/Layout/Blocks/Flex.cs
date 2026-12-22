using System.Collections.Immutable;

namespace MarkupString.Layout;

/// <summary>Items side by side, sharing the width, stacked instead when they do not fit.</summary>
/// <param name="Items">The items; size one with <see cref="BlockExtensions.Sized"/>, or it shares out what the sized ones leave.</param>
public sealed record Flex(ImmutableArray<Block> Items) : Block
{
	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Items = BlockText.Map(Items, map) };

	/// <summary>Cells between two items, when there is no <see cref="Separator"/>.</summary>
	public int Gap { get; init; } = 2;

	/// <summary>Drawn on every line between two items, in place of the gap: <c>" | "</c>, say.</summary>
	public MarkupText? Separator { get; init; }

	/// <summary>Where the spare width goes when no item grows into it.</summary>
	public FlexJustify Justify { get; init; }

	/// <summary>Where a shorter item sits against the tallest.</summary>
	public FlexAlign Align { get; init; }

	/// <summary>Always one under the other.</summary>
	public bool Vertical { get; init; }

	/// <summary>
	/// When the items do not all fit side by side, as many as fit go on each row, the rows as even as they can be,
	/// rather than every item stacking: four 20-cell cards are four across, then two by two, then one under another.
	/// </summary>
	public bool Wrap { get; init; }

	/// <summary>
	/// Inside a <see cref="Frame"/>, the items are panes that share its edges: a line of the frame's side runs
	/// between each two, meeting the edges above and below and the dividers across them, and a <see cref="Rule"/>
	/// of an item's own divides that pane from side to side. Anywhere else the row is drawn as it would be without.
	/// </summary>
	public bool Join { get; init; }

	/// <summary>The cells between two items.</summary>
	internal int Spacing => Separator?.DisplayWidth ?? Math.Max(0, Gap);

	/// <summary>
	/// How an item asks to be sized: as its <see cref="Sized"/> says; a <see cref="Bounded"/> one at its width,
	/// taking no spare, as an item of that many cells does; any other sharing what is left.
	/// </summary>
	public static Sized SizeOf(Block item) => item switch
	{
		Sized sized => sized,
		// A name round a sized item keeps its size, and goes on round what is sized.
		Styled { Content: Sized or Bounded } styled when SizeOf(styled.Content) is var inner => inner with { Content = styled with { Content = inner.Content } },
		Bounded bounded => new Sized(bounded) { Basis = BlockSize.Cells(Math.Max(1, bounded.Width)), Grow = 0 },
		_ => new Sized(item),
	};

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Items.IsDefaultOrEmpty) return;
		var widths = Vertical ? null : Share(width, Spacing);
		if (widths is null && !Vertical && Wrap && Items.Length > 1 && Rows(width) is { } rows)
		{
			foreach (var row in rows) context.Draw(this with { Items = row, Wrap = false }, width, lines);
			return;
		}
		if (widths is null)
		{
			DrawLinear(context, width, lines);
			return;
		}

		var columns = new List<MarkupText>[Items.Length];
		var height = 0;
		for (var i = 0; i < Items.Length; i++)
		{
			columns[i] = context.Lines(Items[i], widths[i]);
			height = Math.Max(height, columns[i].Count);
		}

		var spare = width - widths.Sum() - Spacing * (Items.Length - 1);
		var (lead, between) = Justify switch
		{
			FlexJustify.End => (spare, 0),
			FlexJustify.Center => (spare / 2, 0),
			FlexJustify.Between when Items.Length > 1 => (0, spare / (Items.Length - 1)),
			_ => (0, 0),
		};

		var divider = Separator is { } drawn ? context.AsciiOnly ? BorderStyle.AsciiText(drawn) ?? drawn : drawn : BlockText.Blank(Spacing);
		var parts = new List<MarkupText>(Items.Length * 2 + 2);
		for (var row = 0; row < height; row++)
		{
			parts.Clear();
			if (lead > 0) parts.Add(BlockText.Blank(lead));
			for (var i = 0; i < Items.Length; i++)
			{
				if (i > 0)
				{
					if (between > 0) parts.Add(BlockText.Blank(between));
					parts.Add(divider);
				}
				var offset = Align switch
				{
					FlexAlign.Center => (height - columns[i].Count) / 2,
					FlexAlign.End => height - columns[i].Count,
					_ => 0,
				};
				var index = row - offset;
				parts.Add(index >= 0 && index < columns[i].Count ? BlockText.Fit(columns[i][index], widths[i]) : BlockText.Blank(widths[i]));
			}
			lines.Add(BlockText.Fit(MarkupText.Concat(parts.ToArray().AsSpan()), width));
		}
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Items.IsDefaultOrEmpty) return;
		foreach (var item in Items) context.Draw(item, width, lines);
	}

	/// <summary>
	/// The items in rows for <see cref="Wrap"/>: the most a row can hold side by side, then that many spread evenly over
	/// as few rows as it takes; null when not even two fit, so the items stack.
	/// </summary>
	private List<ImmutableArray<Block>>? Rows(int width)
	{
		var most = 1;
		for (var count = Items.Length - 1; count >= 2; count--)
			if (Enumerable.Range(0, Items.Length - count + 1).All(at => (this with { Items = Items.Slice(at, count) }).Share(width, Spacing) is not null))
			{
				most = count;
				break;
			}
		if (most < 2) return null;

		// Ten that fit four to a row are 4, 3 and 3: the rows differ by one at most, the longer ones first.
		var rowCount = (Items.Length + most - 1) / most;
		var rows = new List<ImmutableArray<Block>>(rowCount);
		for (int r = 0, at = 0; r < rowCount; r++)
		{
			var count = Items.Length / rowCount + (r < Items.Length % rowCount ? 1 : 0);
			rows.Add(Items.Slice(at, count));
			at += count;
		}
		return rows;
	}

	/// <summary>
	/// Takes up to <paramref name="over"/> cells from the <see cref="Bounded"/> items, whose width is the most they
	/// take rather than what they need, in proportion to their widths and none below its <see cref="Sized.Min"/>:
	/// so two 40-cell boxes sit side by side in 78. The cells still over, negated (zero when all were found).
	/// </summary>
	private int Narrow(int[] widths, Sized[] sizes, int over)
	{
		var bounded = Enumerable.Range(0, sizes.Length).Where(i => Items[i] is Bounded or Styled { Content: Bounded }).ToArray();
		var spare = bounded.Sum(i => widths[i] - Math.Max(1, sizes[i].Min));
		if (spare <= 0) return -over;
		var take = Math.Min(over, spare);
		var taken = 0;
		foreach (var i in bounded)
		{
			var share = take * (widths[i] - Math.Max(1, sizes[i].Min)) / spare;
			widths[i] -= share;
			taken += share;
		}
		for (var k = 0; taken < take; k = (k + 1) % bounded.Length)
		{
			if (widths[bounded[k]] <= Math.Max(1, sizes[bounded[k]].Min)) continue;
			widths[bounded[k]]--;
			taken++;
		}
		return take - over;
	}

	/// <summary>The width of each item, or null when they cannot sit side by side and must stack.</summary>
	internal int[]? Share(int width, int spacing)
	{
		var sizes = Items.Select(SizeOf).ToArray();
		var available = width - spacing * (sizes.Length - 1);
		if (available < sizes.Length) return null;

		var widths = new int[sizes.Length];
		var weights = new int[sizes.Length];
		var fixedSum = 0;
		for (var i = 0; i < sizes.Length; i++)
		{
			if (sizes[i].Basis.Resolve(available) is { } cells)
			{
				widths[i] = cells;
				fixedSum += cells;
				weights[i] = Math.Max(0, sizes[i].Grow);
			}
			else
			{
				weights[i] = Math.Max(1, sizes[i].Grow);
			}
		}

		var remaining = available - fixedSum;
		if (remaining < 0) remaining = Narrow(widths, sizes, -remaining);
		if (remaining < 0) return null;

		var autos = Enumerable.Range(0, sizes.Length).Where(i => sizes[i].Basis.Kind == BlockSizeKind.Auto).ToArray();
		var growers = autos.Length > 0 ? autos : Enumerable.Range(0, sizes.Length).Where(i => weights[i] > 0).ToArray();
		var total = growers.Sum(i => weights[i]);
		if (total > 0 && remaining > 0)
		{
			var given = 0;
			foreach (var i in growers)
			{
				var share = remaining * weights[i] / total;
				widths[i] += share;
				given += share;
			}
			for (var k = 0; given < remaining; k = (k + 1) % growers.Length, given++) widths[growers[k]]++;
		}

		for (var i = 0; i < sizes.Length; i++)
			if (widths[i] < Math.Max(1, sizes[i].Min)) return null;
		return widths;
	}
}

/// <summary>
/// How wide <paramref name="Content"/> asks to be in a <see cref="Flex"/>. Anywhere else it is drawn
/// as its content.
/// </summary>
/// <param name="Content">What is sized.</param>
public sealed record Sized(Block Content) : Block
{
	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Content = Content.MapText(map) };

	/// <summary>The width it asks for; <see cref="BlockSize.Auto"/> shares out what the others leave.</summary>
	public BlockSize Basis { get; init; }

	/// <summary>The fewest cells it can be drawn in; below this the items stack.</summary>
	public int Min { get; init; } = 1;

	/// <summary>Its share of the spare width, against the other items'. Zero takes none.</summary>
	public int Grow { get; init; } = 1;

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines) => context.Draw(Content, width, lines);
}

/// <summary>Where the spare width of a <see cref="Flex"/> goes.</summary>
public enum FlexJustify
{
	/// <summary>After the last item.</summary>
	Start,

	/// <summary>Before the first item.</summary>
	End,

	/// <summary>Half before, half after.</summary>
	Center,

	/// <summary>Between the items.</summary>
	Between,
}

/// <summary>Where a shorter item sits against the tallest in a <see cref="Flex"/>.</summary>
public enum FlexAlign
{
	/// <summary>At the top.</summary>
	Start,

	/// <summary>In the middle.</summary>
	Center,

	/// <summary>At the bottom.</summary>
	End,
}

/// <summary>How wide something asks to be: shared out, a number of cells, or a share of the width.</summary>
public readonly record struct BlockSize
{
	private BlockSize(BlockSizeKind kind, int value)
	{
		Kind = kind;
		Value = value;
	}

	/// <summary>Whatever is left.</summary>
	public static BlockSize Auto => default;

	/// <summary>Exactly <paramref name="cells"/> display cells.</summary>
	public static BlockSize Cells(int cells) => new(BlockSizeKind.Cells, Math.Max(0, cells));

	/// <summary><paramref name="percent"/> per cent of the width.</summary>
	public static BlockSize Percent(int percent) => new(BlockSizeKind.Percent, Math.Clamp(percent, 0, 100));

	/// <summary>What kind of size this is.</summary>
	public BlockSizeKind Kind { get; }

	/// <summary>The cells or the percentage; zero for <see cref="BlockSizeKind.Auto"/>.</summary>
	public int Value { get; }

	/// <summary>The cells this asks for out of <paramref name="available"/>, or null for auto.</summary>
	public int? Resolve(int available) => Kind switch
	{
		BlockSizeKind.Cells => Value,
		BlockSizeKind.Percent => available * Value / 100,
		_ => null,
	};

	/// <summary>
	/// Reads <c>auto</c>, a number of cells (<c>35</c>) or a percentage (<c>40%</c>).
	/// </summary>
	public static bool TryParse(ReadOnlySpan<char> text, out BlockSize size)
	{
		text = text.Trim();
		size = Auto;
		if (text.IsEmpty || text.Equals("auto", StringComparison.OrdinalIgnoreCase)) return true;
		if (text[^1] == '%')
		{
			if (!int.TryParse(text[..^1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var percent) || percent > 100) return false;
			size = Percent(percent);
			return true;
		}
		if (!int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var cells)) return false;
		size = Cells(cells);
		return true;
	}

	/// <inheritdoc/>
	public override string ToString() => Kind switch
	{
		BlockSizeKind.Cells => Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
		BlockSizeKind.Percent => Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "%",
		_ => "auto",
	};
}

/// <summary>The kinds of <see cref="BlockSize"/>.</summary>
public enum BlockSizeKind
{
	/// <summary>Whatever is left.</summary>
	Auto,

	/// <summary>A number of display cells.</summary>
	Cells,

	/// <summary>A percentage of the width.</summary>
	Percent,
}
