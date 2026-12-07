namespace MarkupString.Layout;

/// <summary>
/// Content shown only to a reader whose client draws its pictures where the layout puts them, and
/// <see cref="Otherwise"/> (or nothing) for everyone else: a box section holding a picture, which a client
/// that cannot draw it inside the box would otherwise break.
/// </summary>
/// <param name="Content">What a reader whose client draws the pictures sees.</param>
/// <remarks>
/// <para>A terminal reader sees <see cref="Content"/> when its client draws pictures in its cells
/// (<see cref="LayoutContext.Pictures"/>) and every <see cref="Figure"/> in the content is drawn as its picture
/// there; a figure with no address, or one the client is not drawing, shows <see cref="Otherwise"/> instead. A
/// screen reader (<see cref="LayoutContext.Linear"/>) hears <see cref="Otherwise"/>. HTML draws the content
/// when the page may load every figure's picture.</para>
/// <para>As a <see cref="Frame"/>'s body, or a child of its <see cref="Stack"/> body, it is a section of the
/// frame: the branch shown takes its place, so a <see cref="Rule"/> inside it divides the frame, and a branch
/// that is empty leaves no line behind.</para>
/// </remarks>
public sealed record Pictured(Block Content) : Block
{
	/// <summary>What a reader whose client does not draw the pictures sees instead; none when null.</summary>
	public Block? Otherwise { get; init; }

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Content = Content.MapText(map), Otherwise = Otherwise?.MapText(map) };

	/// <summary>The branch <paramref name="context"/> sees at <paramref name="width"/> cells: <see cref="Content"/> or <see cref="Otherwise"/>.</summary>
	public Block? Shown(LayoutContext context, int width) => Shows(context, width) ? Content : Otherwise;

	/// <summary>
	/// Whether <paramref name="context"/> sees <see cref="Content"/> at <paramref name="width"/> cells: its client draws
	/// pictures in its cells, and every figure in the content is drawn as its picture.
	/// </summary>
	public bool Shows(LayoutContext context, int width)
	{
		ArgumentNullException.ThrowIfNull(context);
		if (context.Linear) return false;
		if (context.ShowSections) return true;
		if (context.Pictures is null) return false;

		var missed = false;
		_ = (context with { Unpictured = () => missed = true }).Lines(Content, Math.Max(1, width));
		return !missed;
	}

	/// <summary>
	/// Whether <paramref name="root"/> is a section, under any modifiers: laid out as its content by
	/// <see cref="BlockLayout.Build"/> and laid out again for every reader by <see cref="BlockLayout.Relayout"/>.
	/// </summary>
	internal static bool Root(Block root) => root switch
	{
		Pictured => true,
		Themed themed => Root(themed.Content),
		Bounded bounded => Root(bounded.Content),
		Aligned aligned => Root(aligned.Content),
		Colored colored => Root(colored.Content),
		Shaded shaded => Root(shaded.Content),
		Sized sized => Root(sized.Content),
		_ => false,
	};

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Shown(context, width) is { } shown) context.Draw(shown, width, lines);
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Otherwise is { } otherwise) context.Draw(otherwise, width, lines);
	}

	/// <summary>
	/// <paramref name="parts"/> with each <see cref="Pictured"/> replaced by what <paramref name="context"/> sees at
	/// <paramref name="width"/>: its branch's own parts when that is a <see cref="Stack"/>, else the branch, and nothing
	/// for an empty one. How a frame takes a section's rules as its dividers.
	/// </summary>
	public static IEnumerable<Block> Sections(IEnumerable<Block> parts, LayoutContext context, int width)
	{
		ArgumentNullException.ThrowIfNull(parts);
		foreach (var part in parts)
		{
			if (part is not Pictured pictured)
			{
				yield return part;
				continue;
			}
			if (pictured.Shown(context, width) is not { } shown) continue;
			var inner = shown is Stack { Children.IsDefault: false } stack ? stack.Children.AsEnumerable() : [shown];
			foreach (var section in Sections(inner, context, width)) yield return section;
		}
	}
}
