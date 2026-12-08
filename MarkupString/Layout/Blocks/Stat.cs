namespace MarkupString.Layout;

/// <summary>
/// One figure worth showing on its own: a value, what it counts, and an optional note under them. A page draws it as
/// a tile with the value large; every other reader gets its lines centred, value first.
/// </summary>
/// <param name="Value">The figure: <c>42</c>, <c>3.2 GB</c>.</param>
/// <param name="Label">What it counts: <c>Players online</c>.</param>
/// <remarks>The block adds no colour or weight of its own: style the value and note in the text you give it.</remarks>
public sealed record Stat(MarkupText Value, MarkupText Label) : Block
{
	/// <summary>A line under the label, such as a change since yesterday; none when null.</summary>
	public MarkupText? Note { get; init; }

	private IEnumerable<MarkupText> Parts()
	{
		yield return Value;
		yield return Label;
		if (Note is { } note) yield return note;
	}

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Value = map(Value), Label = map(Label), Note = Note is null ? null : map(Note) };

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		foreach (var part in Parts())
			lines.AddRange(part.FormatColumn(BlockText.Column(width, Alignment.Center)));
	}

	/// <inheritdoc/>
	/// <remarks>One line: <c>Players online: 42, up 3</c>.</remarks>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		var said = MarkupText.Concat([Label, MarkupText.Plain(": "), Value]);
		if (Note is { } note && note.ToPlainText().Trim().Length > 0) said = MarkupText.Concat([said, MarkupText.Plain(", "), note]);
		lines.AddRange(said.WrapLines(width));
	}

	/// <inheritdoc/>
	public override BlockMeasure Measure(LayoutContext context, int width)
	{
		var natural = Parts().Max(part => new TextBlock(part).Measure(context, width).Natural);
		return new BlockMeasure(1, Math.Max(1, natural));
	}
}
