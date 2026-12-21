using System.Collections.Immutable;

namespace MarkupString.Layout;

/// <summary>One picture in a <see cref="Gallery"/> and the caption under it.</summary>
/// <param name="Image">The picture: its address and description.</param>
/// <param name="Caption">The words under the picture; empty for none.</param>
public sealed record GalleryItem(ImageMarkup Image, MarkupText Caption);

/// <summary>
/// Pictures side by side, each with a caption under it. A page draws a grid of equal tiles; a terminal that draws
/// pictures puts as many tiles on a row as fit; every other reader gets each picture, or its description, with its
/// caption under it, one after another.
/// </summary>
/// <param name="Items">The pictures, in order.</param>
public sealed record Gallery(ImmutableArray<GalleryItem> Items) : Block
{
	/// <summary>How many cells wide a tile is.</summary>
	public int Tile { get; init; } = 20;

	/// <summary>Cells between two tiles on a row.</summary>
	public int Gap { get; init; } = 2;

	private ImmutableArray<GalleryItem> All => Items.IsDefault ? [] : Items;

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Items = [.. All.Select(item => item with { Caption = map(item.Caption) })] };

	/// <summary>One item as a figure with its caption under it.</summary>
	private static Block Piece(GalleryItem item) =>
		item.Caption.Length == 0
			? new Figure(item.Image, MarkupText.Empty)
			: new Stack([new Figure(item.Image, MarkupText.Empty), new TextBlock(item.Caption)]);

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(lines);
		var tile = Math.Clamp(Tile, 1, Math.Max(1, width));
		var gap = Math.Max(0, Gap);
		if (context.Pictures is null)
		{
			OneAfterAnother(context, width, lines);
			return;
		}

		// Tiles only when every picture is drawn: a reader that turns one down gets each item one after another,
		// at the full width, as a reader without pictures does.
		var missed = false;
		var probe = context with { Unpictured = () => missed = true };
		var tiles = All.Select(item => probe.Lines(Piece(item), tile)).ToArray();
		if (missed)
		{
			OneAfterAnother(context, width, lines);
			return;
		}

		var across = Math.Max(1, (width + gap) / (tile + gap));
		var space = BlockText.Blank(gap);
		var blank = BlockText.Blank(tile);
		foreach (var row in tiles.Chunk(across))
		{
			var height = row.Max(lines => lines.Count);
			for (var at = 0; at < height; at++)
			{
				var cells = new List<MarkupText>(row.Length * 2);
				for (var column = 0; column < row.Length; column++)
				{
					if (column > 0) cells.Add(space);
					cells.Add(at < row[column].Count ? BlockText.Fit(row[column][at], tile) : blank);
				}
				lines.Add(MarkupText.Concat(cells));
			}
		}
	}

	/// <summary>Each item, its picture or description and its caption, under the one before, at the full width.</summary>
	private void OneAfterAnother(LayoutContext context, int width, IList<MarkupText> lines)
	{
		foreach (var item in All) context.Draw(Piece(item), width, lines);
	}

	/// <inheritdoc/>
	/// <remarks>Each caption, then the picture's description, words only.</remarks>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(lines);
		foreach (var item in All)
		{
			if (item.Caption.ToPlainText().Trim().Length > 0) lines.AddRange(item.Caption.WrapLines(width));
			new Figure(item.Image, MarkupText.Empty).DrawLinear(context, width, lines);
		}
	}

	/// <inheritdoc/>
	public override BlockMeasure Measure(LayoutContext context, int width) =>
		new(Math.Min(Math.Max(1, Tile), Math.Max(1, width)), Math.Max(1, width));
}
