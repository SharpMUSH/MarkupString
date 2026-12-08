using System.Collections.Immutable;
using System.Globalization;

namespace MarkupString.Layout;

/// <summary>
/// Where a reader is in a sequence of stages: chargen, an application, a job's workflow. The stages before
/// <paramref name="Current"/> are done, that one is under way, and the rest are still to come.
/// </summary>
/// <param name="Items">The stages' names, in order.</param>
/// <param name="Current">
/// The stage under way, counted from 1; 0 when none has started, and one past the last when all are done.
/// </param>
/// <remarks>
/// <para>A terminal gets <c>✓ Name ─ ● Concept ─ ○ Stats</c> on one line (<c>[x] Name - [&gt;] Concept - [ ] Stats</c>
/// without UTF-8), or <c>Step 2 of 3: Concept</c> where that line does not fit; <see cref="Vertical"/> puts one stage
/// on each line instead. A screen reader hears <c>Step 2 of 3: Concept. Done: Name.</c></para>
/// <para>A page draws the stages as circles along a line, the done ones ticked and the current one filled.</para>
/// </remarks>
public sealed record Steps(ImmutableArray<MarkupText> Items, int Current) : Block
{
	/// <summary>One stage to a line, rather than all of them along one.</summary>
	public bool Vertical { get; init; }

	private ImmutableArray<MarkupText> All => Items.IsDefault ? [] : Items;

	/// <summary>Whether stage <paramref name="index"/> (from 0) is done, under way, or still to come.</summary>
	public StepState State(int index) =>
		index < Current - 1 ? StepState.Done : index == Current - 1 ? StepState.Current : StepState.Pending;

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Items = [.. All.Select(map)] };

	private MarkupText Marker(int index, LayoutContext context) => (State(index), context.AsciiOnly) switch
	{
		(StepState.Done, false) => MarkupText.Plain("✓"),
		(StepState.Current, false) => MarkupText.Plain("●"),
		(StepState.Pending, false) => MarkupText.Plain("○"),
		(StepState.Done, true) => MarkupText.Plain("[x]"),
		(StepState.Current, true) => MarkupText.Plain("[>]"),
		_ => MarkupText.Plain("[ ]"),
	};

	private MarkupText Stage(int index, LayoutContext context) =>
		MarkupText.Concat([Marker(index, context), MarkupText.Space, All[index]]);

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(lines);
		if (All.IsEmpty) return;
		if (Vertical)
		{
			for (var i = 0; i < All.Length; i++) lines.AddRange(Stage(i, context).WrapLines(width));
			return;
		}

		var joint = context.PaintLine(theme => theme.SeparatorColor, MarkupText.Plain(context.AsciiOnly ? " - " : " ─ "));
		var line = MarkupText.Join(joint, Enumerable.Range(0, All.Length).Select(i => Stage(i, context)));
		if (line.DisplayWidth <= width && !line.ToPlainText().Contains('\n'))
		{
			lines.Add(line);
			return;
		}
		lines.AddRange(Summary().WrapLines(width));
	}

	/// <summary><c>Step 2 of 3: Concept</c>, or <c>All 3 steps done</c>, or <c>Step 1 of 3: Name, not started</c>.</summary>
	private MarkupText Summary()
	{
		var count = All.Length.ToString(CultureInfo.InvariantCulture);
		if (Current > All.Length) return MarkupText.Plain($"All {count} steps done");
		var at = Math.Max(1, Current);
		var name = MarkupText.Concat([MarkupText.Plain($"Step {at.ToString(CultureInfo.InvariantCulture)} of {count}: "), All[at - 1]]);
		return Current < 1 ? MarkupText.Concat([name, MarkupText.Plain(", not started")]) : name;
	}

	/// <inheritdoc/>
	/// <remarks><c>Step 2 of 3: Concept. Done: Name.</c> — words alone, no markers.</remarks>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		if (All.IsEmpty) return;
		var said = MarkupText.Concat([Summary(), MarkupText.Plain(".")]);
		var done = Enumerable.Range(0, All.Length).Where(i => State(i) == StepState.Done).Select(i => All[i]).ToList();
		if (done.Count > 0 && Current <= All.Length)
			said = MarkupText.Concat([said, MarkupText.Plain(" Done: "), MarkupText.Join(MarkupText.Plain(", "), done), MarkupText.Plain(".")]);
		lines.AddRange(said.WrapLines(width));
	}
}

/// <summary>Where a stage of <see cref="Steps"/> stands.</summary>
public enum StepState
{
	/// <summary>Finished.</summary>
	Done,

	/// <summary>Under way.</summary>
	Current,

	/// <summary>Still to come.</summary>
	Pending,
}
