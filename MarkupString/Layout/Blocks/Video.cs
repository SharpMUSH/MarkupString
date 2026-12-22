namespace MarkupString.Layout;

/// <summary>
/// A clip. A page plays it in place with its controls, never on its own; every other reader is sent its caption and
/// its address, which a client can open; a screen reader hears the caption.
/// </summary>
/// <param name="Source">The clip's address.</param>
public sealed record Video(string Source) : Block
{
	/// <summary>What the clip is; none when null.</summary>
	public MarkupText? Caption { get; init; }

	/// <summary>A picture shown before the clip plays; none when null.</summary>
	public string? Poster { get; init; }

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) => this with { Caption = Caption is null ? null : map(Caption) };

	private MarkupText Named => Caption is { } caption && caption.ToPlainText().Trim().Length > 0 ? caption : MarkupText.Plain("Video");

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		lines.AddRange(MarkupText.Concat([MarkupText.Plain(context.AsciiOnly ? "> " : "▶ "), Named, MarkupText.Plain(": " + Source)]).WrapLines(width));
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		lines.AddRange(MarkupText.Concat([MarkupText.Plain("Video: "), Named]).WrapLines(width));
	}
}
