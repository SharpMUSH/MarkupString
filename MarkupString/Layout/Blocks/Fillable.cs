namespace MarkupString.Layout;

/// <summary>
/// A form, for a reader whose client draws forms and sends them back itself, and <see cref="Otherwise"/> (or nothing)
/// for everyone else: the fields as words and a way to fill them in another way, such as a command that asks for each.
/// </summary>
/// <param name="Form">The form.</param>
/// <remarks>
/// <para>A reader sees the form when <see cref="LayoutContext.Forms"/> is set (Pueblo), as one line holding the
/// <see cref="FormMarkup"/> point. A screen reader hears <see cref="Otherwise"/>. A page always draws the form.</para>
/// <para>As a <see cref="Frame"/>'s body, or a child of its <see cref="Stack"/> body, it is a section of the frame, as a
/// <see cref="Linked"/> is.</para>
/// </remarks>
public sealed record Fillable(FormMarkup Form) : Block
{
	/// <summary>What a reader whose client does not draw forms sees instead; none when null.</summary>
	public Block? Otherwise { get; init; }

	/// <summary>
	/// A colour for the form's button, as a markup layer (a tone, a colour) whose foreground the button takes for its
	/// text, edge and tint on a page; the page's own colour when null.
	/// </summary>
	public IMarkup? Accent { get; init; }

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) => this with { Otherwise = Otherwise?.MapText(map) };

	/// <summary>The branch <paramref name="context"/> sees: the form, or <see cref="Otherwise"/>.</summary>
	public Block? Shown(LayoutContext context)
	{
		ArgumentNullException.ThrowIfNull(context);
		return (context.ShowSections || context.Forms) && !context.Linear ? new TextBlock(MarkupText.Point(Form)) : Otherwise;
	}

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Shown(context) is { } shown) context.Draw(shown, width, lines);
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Otherwise is { } otherwise) context.Draw(otherwise, width, lines);
	}
}
