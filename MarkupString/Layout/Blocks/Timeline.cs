using System.Collections.Immutable;

namespace MarkupString.Layout;

/// <summary>
/// Dated entries in order along a line: a character's history, a job's log, an in-character calendar.
/// </summary>
/// <param name="Entries">The entries, in the order they are drawn.</param>
/// <remarks>
/// <para>A terminal gets one line to an entry, <c>Dec 1  ● Raya joins House Venn</c>, the dates in a column of their
/// own. An entry that runs to more lines keeps them in its text column with the line (<c>│</c>) beside them down to
/// the next dot; the last entry's have none. <see cref="Layout"/> and <see cref="Dates"/> trade lines for room.
/// Without UTF-8 the dot is <c>o</c> and the line <c>|</c>.</para>
/// <para>A screen reader hears <c>Dec 1: Raya joins House Venn</c>, each entry's further lines after it, whatever
/// the layout. A page draws the line and its dots, down the page or across it.</para>
/// </remarks>
public sealed record Timeline(ImmutableArray<TimelineEntry> Entries) : Block
{
	/// <summary>How the entries are spaced out.</summary>
	public TimelineLayout Layout { get; init; }

	/// <summary>Where each entry's date goes.</summary>
	public TimelineDates Dates { get; init; }

	/// <summary>The fewest cells a column of <see cref="TimelineLayout.Across"/> is drawn in before it falls back to rows.</summary>
	public const int AcrossMinimum = 8;

	private ImmutableArray<TimelineEntry> All => Entries.IsDefault ? [] : Entries;

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Entries = [.. All.Select(entry => new TimelineEntry(map(entry.When), entry.Entry.MapText(map)))] };

	private static MarkupText Dot(LayoutContext context) => context.PaintLine(theme => theme.GuideColor, MarkupText.Plain(context.AsciiOnly ? "o" : "●"));

	private static MarkupText Line(LayoutContext context) => context.PaintLine(theme => theme.GuideColor, MarkupText.Plain(context.AsciiOnly ? "|" : "│"));

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(lines);
		if (All.IsEmpty) return;
		if (Layout == TimelineLayout.Across && DrawAcross(context, width, lines)) return;

		var dated = Dates == TimelineDates.Beside;
		// A date is never broken: the column is as wide as the widest, unless that leaves the text no room at all.
		var dateWidth = dated ? Math.Min(All.Max(entry => entry.When.DisplayWidth), Math.Max(0, width - 5)) : 0;
		var lead = dated ? dateWidth + 1 : 0;
		// Too narrow for a dot and a cell of text beside it: the entries as a screen reader hears them, which fit.
		if (width - lead - 2 < 1)
		{
			DrawLinear(context, width, lines);
			return;
		}
		var textWidth = width - lead - 2;
		var dot = Dot(context);
		var bar = Line(context);
		for (var i = 0; i < All.Length; i++)
		{
			var entry = All[i];
			var last = i == All.Length - 1;
			if (!dated) lines.AddRange(entry.When.WrapLines(width));
			var drawn = context.Lines(entry.Entry, textWidth);
			if (drawn.Count == 0) drawn.Add(MarkupText.Empty);
			var date = dated ? MarkupText.Concat([BlockText.Fit(entry.When, dateWidth), MarkupText.Space]) : MarkupText.Empty;
			var indent = BlockText.Blank(lead);
			lines.Add(MarkupText.Concat([date, dot, MarkupText.Space, drawn[0]]));
			var beside = last ? MarkupText.Space : bar;
			for (var row = 1; row < drawn.Count; row++) lines.Add(MarkupText.Concat([indent, beside, MarkupText.Space, drawn[row]]));
			if (Layout == TimelineLayout.Spaced && !last) lines.Add(MarkupText.Concat([indent, bar]));
		}
	}

	/// <summary>The dates along one line over a line of dots, each entry in a column under its date; false where they do not fit.</summary>
	private bool DrawAcross(LayoutContext context, int width, IList<MarkupText> lines)
	{
		const int gap = 2;
		var count = All.Length;
		var column = (width - gap * (count - 1)) / count;
		if (column < AcrossMinimum || All.Any(entry => entry.When.DisplayWidth > column)) return false;

		var columns = All.Select(entry => context.Lines(entry.Entry, column)).ToList();
		var rows = columns.Max(drawn => drawn.Count);
		var space = BlockText.Blank(gap);
		lines.Add(MarkupText.Join(space, All.Select(entry => BlockText.Fit(entry.When, column))).Trim(TrimType.TrimEnd));
		var run = context.PaintLine(theme => theme.GuideColor, BlockText.Run(MarkupText.Plain(context.AsciiOnly ? "-" : "─"), column + gap - 1));
		var track = new List<MarkupText>();
		for (var i = 0; i < count; i++)
		{
			track.Add(Dot(context));
			if (i < count - 1) track.Add(run);
		}
		lines.Add(MarkupText.Concat(track));
		for (var row = 0; row < rows; row++)
			lines.Add(MarkupText.Join(space, columns.Select(drawn => BlockText.Fit(row < drawn.Count ? drawn[row] : MarkupText.Empty, column))).Trim(TrimType.TrimEnd));
		return true;
	}

	/// <inheritdoc/>
	/// <remarks><c>Dec 1: Raya joins House Venn</c>, then the entry's further lines; no dots and no line.</remarks>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(lines);
		foreach (var entry in All)
		{
			var drawn = context.Lines(entry.Entry, width);
			var first = drawn.Count == 0 ? MarkupText.Empty : drawn[0];
			var head = entry.When.ToPlainText().Trim().Length == 0 ? first : MarkupText.Concat([entry.When, MarkupText.Plain(": "), first]);
			lines.AddRange(head.WrapLines(width));
			for (var row = 1; row < drawn.Count; row++) lines.Add(drawn[row]);
		}
	}
}

/// <summary>One entry of a <see cref="Timeline"/>.</summary>
/// <param name="When">Its date or time, on one line.</param>
/// <param name="Entry">What happened: text, which may run to several lines, or a layout.</param>
public sealed record TimelineEntry(MarkupText When, Block Entry);

/// <summary>How a <see cref="Timeline"/> spends its lines.</summary>
public enum TimelineLayout
{
	/// <summary>One line to an entry.</summary>
	Rows,

	/// <summary>A line of the timeline between entries.</summary>
	Spaced,

	/// <summary>The dates along one line, each entry in a column under its date; as <see cref="Rows"/> where they do not fit.</summary>
	Across,
}

/// <summary>Where a <see cref="Timeline"/> puts each entry's date.</summary>
public enum TimelineDates
{
	/// <summary>In a column of their own, left of the line.</summary>
	Beside,

	/// <summary>On a line of its own, above its entry.</summary>
	Above,
}
