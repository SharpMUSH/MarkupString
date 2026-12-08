namespace MarkupString.Layout;

/// <summary>
/// The line under a long listing that says which page it is and leads to the ones either side:
/// <c>&lt; Previous  Page 3 of 7  Next &gt;</c>.
/// </summary>
/// <param name="Count">Where the reader is: <c>Page 3 of 7</c>.</param>
/// <remarks>
/// Whatever <see cref="Previous"/> and <see cref="Next"/> hold is drawn as given: a link where the caller made one.
/// A screen reader hears the count first, then each of them on its own line; a page draws them as buttons either
/// side of the count.
/// </remarks>
public sealed record Pager(MarkupText Count) : Block
{
	/// <summary>What leads to the page before, or null on the first.</summary>
	public MarkupText? Previous { get; init; }

	/// <summary>What leads to the page after, or null on the last.</summary>
	public MarkupText? Next { get; init; }

	private static bool Shown(MarkupText? part) => part is { } text && text.ToPlainText().Trim().Length > 0;

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Count = map(Count), Previous = Previous is null ? null : map(Previous), Next = Next is null ? null : map(Next) };

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		var parts = new List<MarkupText>();
		if (Shown(Previous)) parts.Add(Previous!);
		parts.Add(Count);
		if (Shown(Next)) parts.Add(Next!);
		lines.AddRange(MarkupText.Join(BlockText.Blank(2), parts).WrapLines(width));
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		lines.AddRange(Count.WrapLines(width));
		if (Shown(Previous)) lines.AddRange(Previous!.WrapLines(width));
		if (Shown(Next)) lines.AddRange(Next!.WrapLines(width));
	}
}
