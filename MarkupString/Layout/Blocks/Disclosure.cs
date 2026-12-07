namespace MarkupString.Layout;

/// <summary>
/// Content a reader opens and closes in place, under a summary line that stays in view: a spoiler, or details a
/// reader asks for. A page draws it as its own show/hide control; a client that has none sees
/// <see cref="Otherwise"/>, the summary line unless set, and never the content.
/// </summary>
/// <param name="Summary">The line a page shows above the content, which opens and closes it.</param>
/// <param name="Content">What opening it shows. Only a page draws it.</param>
/// <remarks>
/// <para>HTML writes a <c>&lt;details&gt;</c> element, closed unless <see cref="Open"/>, with
/// <see cref="Summary"/> as its <c>&lt;summary&gt;</c>. A terminal, a screen reader and Markdown get
/// <see cref="Otherwise"/>: none of them can open it, so the content stays out of their text and out of a layout's
/// plain text. Only a layout built for a reader that opens disclosures itself
/// (<see cref="LayoutContext.OpensDisclosures"/>) draws the content as text.</para>
/// <para>The content still travels with the layout, in its tree and its stored form, so a page that reads the
/// layout later can draw it. Keep out of it what the reader may not have.</para>
/// <para>A layout's text carries its tree, so a disclosure whose closed form is empty, at the root of a layout, lays
/// out as nothing and is gone for a page too: give it an <see cref="Otherwise"/> with something in it there.</para>
/// </remarks>
public sealed record Disclosure(MarkupText Summary, Block Content) : Block
{
	/// <summary>
	/// What a reader whose client cannot open it sees instead, such as the summary with a command that shows the
	/// content; the <see cref="Summary"/> line when null.
	/// </summary>
	public Block? Otherwise { get; init; }

	/// <summary>Whether a page draws it open to begin with.</summary>
	public bool Open { get; init; }

	/// <summary>What a reader whose client cannot open it sees: <see cref="Otherwise"/>, else the summary line.</summary>
	public Block Closed => Otherwise ?? new TextBlock(Summary);

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Summary = map(Summary), Content = Content.MapText(map), Otherwise = Otherwise?.MapText(map) };

	/// <summary>What <paramref name="context"/> is shown: the summary and content where it opens it itself, else <see cref="Closed"/>.</summary>
	public Block Shown(LayoutContext context)
	{
		ArgumentNullException.ThrowIfNull(context);
		return context.OpensDisclosures ? new Stack([new TextBlock(Summary), Content]) : Closed;
	}

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines) =>
		context.Draw(Shown(context), width, lines);
}
