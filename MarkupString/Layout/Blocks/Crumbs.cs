using System.Collections.Immutable;

namespace MarkupString.Layout;

/// <summary>
/// Where a reader is, as the path to it: <c>Wiki › Rules › Combat</c>, the last crumb the page they are on.
/// </summary>
/// <param name="Items">The crumbs, outermost first; any of them may be a link.</param>
/// <remarks>
/// A trail too wide for the reader keeps its first and last crumbs and draws the ones between as <c>…</c>. Without
/// UTF-8 the separator is <c>&gt;</c> and the gap <c>...</c>. A screen reader hears <c>Wiki, Rules, Combat, current
/// page</c>; a page draws a breadcrumb navigation.
/// </remarks>
public sealed record Crumbs(ImmutableArray<MarkupText> Items) : Block
{
	private ImmutableArray<MarkupText> All => Items.IsDefault ? [] : Items;

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Items = [.. All.Select(map)] };

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(lines);
		if (All.IsEmpty) return;
		var separator = context.Paint(theme => theme.SeparatorColor, MarkupText.Plain(context.AsciiOnly ? " > " : " › "));
		var full = MarkupText.Join(separator, All);
		if (full.DisplayWidth <= width || All.Length <= 2)
		{
			lines.AddRange(full.WrapLines(width));
			return;
		}
		var gap = MarkupText.Plain(context.AsciiOnly ? "..." : "…");
		lines.AddRange(MarkupText.Join(separator, [All[0], gap, All[^1]]).WrapLines(width));
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		if (All.IsEmpty) return;
		lines.AddRange(MarkupText.Concat([MarkupText.Join(MarkupText.Plain(", "), All), MarkupText.Plain(", current page")]).WrapLines(width));
	}
}
