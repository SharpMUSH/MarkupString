namespace MarkupString.Layout;

/// <summary>
/// Content shown only to a reader whose client follows command links, and <see cref="Otherwise"/> (or nothing) for
/// everyone else: a line of actions that are nothing but links, which a client without links would show as words that
/// do nothing.
/// </summary>
/// <param name="Content">What a reader whose client follows links sees.</param>
/// <remarks>
/// <para>A reader sees <see cref="Content"/> when <see cref="LayoutContext.Links"/> is set, a screen reader included,
/// since a browser's screen reader follows links too. HTML always draws the content.</para>
/// <para>As a <see cref="Frame"/>'s body, or a child of its <see cref="Stack"/> body, it is a section of the frame, as a
/// <see cref="Pictured"/> is: the branch shown takes its place, and a branch that is empty leaves no line behind.</para>
/// </remarks>
public sealed record Linked(Block Content) : Block
{
	/// <summary>What a reader whose client does not follow links sees instead; none when null.</summary>
	public Block? Otherwise { get; init; }

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Content = Content.MapText(map), Otherwise = Otherwise?.MapText(map) };

	/// <summary>The branch <paramref name="context"/> sees: <see cref="Content"/> or <see cref="Otherwise"/>.</summary>
	public Block? Shown(LayoutContext context)
	{
		ArgumentNullException.ThrowIfNull(context);
		return context.ShowSections || context.Links ? Content : Otherwise;
	}

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Shown(context) is { } shown) context.Draw(shown, width, lines);
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines) => Draw(context, width, lines);
}
