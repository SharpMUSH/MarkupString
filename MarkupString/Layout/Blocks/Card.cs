namespace MarkupString.Layout;

/// <summary>
/// A card: a panel holding <paramref name="Body"/>, with an optional title and footer. A page draws it as a rounded
/// panel, a picture at the start of the body across its full width; every other reader gets a box with the title in
/// its top edge and the footer under a divider.
/// </summary>
/// <param name="Body">What the card holds: text, a picture, a layout.</param>
public sealed record Card(Block Body) : Block
{
	/// <summary>The title, set into the top edge; none when null.</summary>
	public MarkupText? Title { get; init; }

	/// <summary>What sits under the body, under a divider: a date, an author, links. None when null.</summary>
	public Block? Footer { get; init; }

	/// <summary>The box's border; the theme's when null.</summary>
	public BorderStyle? Border { get; init; }

	/// <summary>
	/// A layer that paints behind the whole card, sides and padding included: a background colour. A page lays it
	/// round the panel. Left off for a screen reader.
	/// </summary>
	public IMarkup? Background { get; init; }

	/// <summary>
	/// The address of a picture a page lays behind the whole card, under a veil that keeps the text readable. Only a page
	/// draws it, and only when it may load the picture: it is decoration, with no description, so every other reader gets
	/// the card without it. None when null.
	/// </summary>
	public string? Backdrop { get; init; }

	/// <summary>The box every reader but a page is drawn: a frame, the footer under a divider in it.</summary>
	public Frame Boxed => new(Footer is null ? Body : new Stack([Body, new Rule(), Footer])) { Title = Title, Border = Border };

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Body = Body.MapText(map), Title = Title is null ? null : map(Title), Footer = Footer?.MapText(map) };

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(lines);
		if (Body is Fillable fillable && context.Forms && !context.Linear)
		{
			DrawAroundForm(context, fillable, width, lines);
			return;
		}
		if (Background is null)
		{
			context.Draw(Boxed, width, lines);
			return;
		}
		foreach (var line in context.Lines(Boxed, width)) lines.Add(MarkupText.Wrap(Background, line));
	}

	/// <summary>
	/// A card holding a form, for a client that draws the form itself: the title, the form and the footer with no box,
	/// since the client lays the form out at a width of its own that a drawn edge could not follow.
	/// </summary>
	private void DrawAroundForm(LayoutContext context, Fillable fillable, int width, IList<MarkupText> lines)
	{
		if (Title is { } title) lines.Add(title);
		context.Draw(fillable, width, lines);
		if (Footer is { } footer) context.Draw(footer, width, lines);
	}

	/// <inheritdoc/>
	/// <remarks>The title, the body and the footer, one after another, with no box and no colour behind them.</remarks>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines) =>
		Boxed.DrawLinear(context, width, lines);

	/// <inheritdoc/>
	public override BlockMeasure Measure(LayoutContext context, int width) => Boxed.Measure(context, width);
}
