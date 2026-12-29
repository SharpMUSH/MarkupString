using System.Collections.Immutable;

namespace MarkupString.Layout;

/// <summary>
/// Lays a <see cref="Block"/> tree out as lines of text at a given width, and wraps the result in the
/// <see cref="LayoutMarkup"/> a richer format draws instead.
/// </summary>
public static class BlockLayout
{
	/// <summary>
	/// Lays <paramref name="root"/> out at <paramref name="width"/> and returns the lines, joined by
	/// newlines, under a <see cref="LayoutMarkup"/> that carries the tree.
	/// </summary>
	/// <param name="root">The tree.</param>
	/// <param name="width">The width in display cells.</param>
	/// <param name="fluid">Whether a reader may lay it out again at a width of its own (<see cref="Relayout"/>).</param>
	/// <param name="context">How to draw it; <see cref="LayoutContext.Default"/> when null.</param>
	public static MarkupText Build(Block root, int width, bool fluid = false, LayoutContext? context = null)
	{
		ArgumentNullException.ThrowIfNull(root);
		// The tree stays as it was given; only the lines are folded, by Lines. A section at the root is laid out as its
		// content, so the text carries the tree even where the section has nothing for this reader; every reader has it
		// laid out again (Relayout).
		var section = Pictured.Root(root);
		var reader = context ?? LayoutContext.Default;
		if (section) context = reader with { ShowSections = true, Linear = false };
		var text = MarkupText.Join(MarkupText.NewLine, Lines(root, width, context));
		// Where the content is empty, the other branch carries the tree.
		if (section && text.Length == 0)
			text = MarkupText.Join(MarkupText.NewLine, Lines(root, width, reader with { Linear = false, Pictures = null, Links = false, Forms = false }));
		return text.Length == 0 ? text : MarkupText.Wrap(new LayoutMarkup(root, width, fluid, text.Text), text);
	}

	/// <summary>
	/// Lays <paramref name="block"/> out at <paramref name="width"/> display cells, one entry per line, its
	/// text folded first when the context has a <see cref="LayoutContext.Fold"/>, and its moments shown on the
	/// context's <see cref="LayoutContext.Clock"/> when it has one.
	/// </summary>
	public static IReadOnlyList<MarkupText> Lines(Block block, int width, LayoutContext? context = null)
	{
		ArgumentNullException.ThrowIfNull(block);
		context ??= LayoutContext.Default;
		if (context.Clock is { } clock) block = block.MapText(text => text.WithTimesIn(clock.Zone, clock.Now));
		// Before the fold, which would leave a chart in a sentence as a row of one character.
		if (RedrawsInline(context)) block = block.MapText(text => RelayoutInline(text, context));
		// After the redraw, which goes back to the colours the text was written in.
		if (context.Tones is { } tones) block = block.MapText(text => text.WithTones(tones));
		return context.Lines(context.Fold is { } fold ? block.MapText(fold.Fold) : block, width);
	}

	/// <summary>
	/// The tree <paramref name="content"/> was laid out from when the whole of it is one intact block,
	/// so a layout built from it nests that block rather than quoting its text; otherwise a
	/// <see cref="TextBlock"/> holding it.
	/// </summary>
	public static Block AsBlock(MarkupText content)
	{
		ArgumentNullException.ThrowIfNull(content);
		foreach (var region in BlockRegions.Find(content))
			if (region.Start == 0 && region.End == content.Length && region.Markup is LayoutMarkup layout && region.Intact)
				return layout.Root;
		return new TextBlock(content);
	}

	/// <summary>
	/// <paramref name="content"/> as a sequence of blocks: each intact block standing on lines of its own
	/// as the tree it was laid out from (<see cref="Nested"/>), and the text between blocks as <see cref="TextBlock"/>s, the line
	/// ending that separates text from a block dropped. How a builder that takes a body nests the
	/// blocks inside it — a box whose body holds columns, then a rule, then text.
	/// </summary>
	/// <param name="content">The text.</param>
	/// <param name="alignment">The alignment the text between blocks is given, or none of its own.</param>
	public static IReadOnlyList<Block> Blocks(MarkupText content, Alignment? alignment = null)
	{
		ArgumentNullException.ThrowIfNull(content);
		var blocks = new List<Block>();
		var position = 0;
		foreach (var region in BlockRegions.Find(content))
		{
			if (region.Markup is not LayoutMarkup layout || !region.Intact || !region.Standalone) continue;
			AddText(content, position, region.Start, alignment, blocks);
			blocks.Add(Nested(layout));
			position = region.End;
		}
		AddText(content, position, content.Length, alignment, blocks);
		return blocks;
	}

	/// <summary>
	/// The tree of <paramref name="layout"/> as a block nested in another: one laid out at a width of its own
	/// (not <see cref="LayoutMarkup.Fluid"/>) <see cref="Bounded"/> by it, so a 30-cell box stays 30 cells in a
	/// wider one. A <see cref="Rule"/> spans what holds it whatever width it was laid out at, so a frame still
	/// draws it as a divider.
	/// </summary>
	private static Block Nested(LayoutMarkup layout) =>
		layout.Fluid || Spans(layout.Root) ? layout.Root : new Bounded(layout.Root, layout.Width);

	private static bool Spans(Block block) => block switch
	{
		Rule => true,
		Themed themed => Spans(themed.Content),
		Colored colored => Spans(colored.Content),
		Shaded shaded => Spans(shaded.Content),
		Aligned aligned => Spans(aligned.Content),
		_ => false,
	};

	private static void AddText(MarkupText content, int start, int end, Alignment? alignment, List<Block> blocks)
	{
		var text = content.Text;
		if (start > 0 && start < end && text[start] == '\r') start++;
		if (start > 0 && start < end && text[start] == '\n') start++;
		// What is left after a block is whole lines, each ending in a line ending; the one before the next block is
		// the last line's, so an empty line between two blocks ("\n\n") is a line of its own, not nothing.
		var between = start > 0 && start < end;
		if (end < text.Length && end > start && text[end - 1] == '\n') end--;
		if (end < text.Length && end > start && text[end - 1] == '\r') end--;
		if (end <= start)
		{
			if (between) blocks.Add(new TextBlock(MarkupText.Empty) { Alignment = alignment });
			return;
		}
		blocks.Add(new TextBlock(content.Substring(start, end - start)) { Alignment = alignment });
	}

	/// <summary>
	/// <paramref name="text"/> with every intact block laid out again under <paramref name="context"/>:
	/// a <see cref="LayoutMarkup.Fluid"/> block at <paramref name="width"/>, and any block read in order
	/// (<see cref="LayoutContext.Linear"/>) too; any other at its own width.
	/// A block of one line that shares it with other text is laid out again at its own width for a reader without
	/// UTF-8 or a screen reader, so a chart in a sentence keeps its shape or is read as words. A block that was cut or
	/// edited, or one of several lines that shares one, is left as it is.
	/// </summary>
	/// <param name="text">The text.</param>
	/// <param name="width">The reader's width, or zero or less to keep every block's own.</param>
	/// <param name="context">The reader: ASCII only, a screen reader, a look.</param>
	public static MarkupText Relayout(MarkupText text, int width, LayoutContext context)
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(context);

		var edits = new List<(int Start, int Length, MarkupText Replacement)>();
		foreach (var region in BlockRegions.Find(text))
		{
			if (region.Markup is not LayoutMarkup layout || !region.Intact) continue;
			if (!region.Standalone)
			{
				if (RedrawsInline(context) && InlineLine(text, region, layout, context) is { } line)
					edits.Add((region.Start, region.End - region.Start, line));
				continue;
			}
			// A screen reader hears a fixed-width block in reading order, so its lines wrap at the reader's
			// width, not at the width its columns took: one row of a table stays one line.
			var target = (layout.Fluid || context.Linear) && width > 0 ? width : layout.Width;
			var section = Pictured.Root(layout.Root);
			if (target == layout.Width && context == LayoutContext.Default && !section) continue;
			var laid = section ? Section(layout.Root, target, layout.Fluid, context) : Build(layout.Root, target, layout.Fluid, context);
			var (start, end) = (region.Start, region.End);
			// A block with nothing for this reader takes its line with it.
			if (laid.Length == 0) (start, end) = LineOf(text.Text, start, end);
			edits.Add((start, end - start, laid));
		}

		return Apply(text, edits);
	}

	/// <summary>Whether <paramref name="context"/>'s reader is shown a block other than as its text, even inside a line.</summary>
	private static bool RedrawsInline(LayoutContext context) => context.AsciiOnly || context.Linear;

	/// <summary><paramref name="text"/>, a piece of a block, with each block of one line in it as <paramref name="context"/>'s reader sees it.</summary>
	private static MarkupText RelayoutInline(MarkupText text, LayoutContext context)
	{
		var edits = new List<(int Start, int Length, MarkupText Replacement)>();
		foreach (var region in BlockRegions.Find(text))
			if (region.Markup is LayoutMarkup layout && region.Intact && InlineLine(text, region, layout, context) is { } line)
				edits.Add((region.Start, region.End - region.Start, line));
		return Apply(text, edits);
	}

	/// <summary>The width a screen reader's line in a sentence is laid out at: room for its words unbroken.</summary>
	private const int Unbroken = 10_000;

	/// <summary>
	/// The one line <paramref name="layout"/> takes for <paramref name="context"/>'s reader in the place of
	/// <paramref name="region"/>, or null to leave it as it is: when it was not one line, or would not be. What a screen
	/// reader hears over several lines is joined into one. A section keeps the branch it was given, and the look is the
	/// one the block was laid out in, as it is for every other reader of a block in a sentence.
	/// </summary>
	private static MarkupText? InlineLine(MarkupText text, BlockRegions.Region region, LayoutMarkup layout, LayoutContext context)
	{
		if (text.Text.AsSpan(region.Start, region.End - region.Start).Contains('\n') || Pictured.Root(layout.Root)) return null;
		var lines = Lines(layout.Root, context.Linear ? Math.Max(Unbroken, layout.Width) : layout.Width, context with { Theme = LayoutTheme.Default, Tones = null });
		if (lines.Count == 0 || (lines.Count > 1 && !context.Linear)) return null;
		var line = context.Linear ? MarkupText.Join(MarkupText.Space, lines.Select(spoken => spoken.Trim(TrimType.TrimBoth))) : lines[0];
		if (line.Length == 0) return null;
		line = MarkupText.Wrap(new LayoutMarkup(layout.Root, layout.Width, layout.Fluid, line.Text), line);
		return Around(text, region).Aggregate(line, (inner, outer) => MarkupText.Wrap(outer, inner));
	}

	/// <summary>The layers over the whole of <paramref name="region"/>'s block, such as a link or a colour round it, innermost first.</summary>
	private static IEnumerable<IMarkup> Around(MarkupText text, BlockRegions.Region region)
	{
		var sets = text.Runs.Where(run => run.Start < region.End && run.End > region.Start).Select(run => run.Markups).ToArray();
		return sets[0].SkipWhile(markup => !Equals(markup, region.Markup)).Skip(1)
			.Where(markup => sets.All(set => BlockRegions.Contains(set, markup)));
	}

	private static MarkupText Apply(MarkupText text, List<(int Start, int Length, MarkupText Replacement)> edits)
	{
		for (var i = edits.Count - 1; i >= 0; i--)
			text = text.Replace(edits[i].Start, edits[i].Length, edits[i].Replacement);
		return text;
	}

	/// <summary>
	/// A section at the root laid out for <paramref name="context"/> as that reader sees it, under the layer that carries
	/// the tree, so it can be laid out again; empty where it has nothing for them.
	/// </summary>
	private static MarkupText Section(Block root, int width, bool fluid, LayoutContext context)
	{
		var text = MarkupText.Join(MarkupText.NewLine, Lines(root, width, context));
		return text.Length == 0 ? text : MarkupText.Wrap(new LayoutMarkup(root, width, fluid, text.Text), text);
	}

	/// <summary>The stretch from <paramref name="start"/> to <paramref name="end"/>, with the line ending after it, or else the one before it.</summary>
	private static (int Start, int End) LineOf(string text, int start, int end)
	{
		if (end < text.Length && text[end] == '\r') end++;
		if (end < text.Length && text[end] == '\n') return (start, end + 1);
		if (start > 0 && text[start - 1] == '\n') start--;
		if (start > 0 && text[start - 1] == '\r') start--;
		return (start, end);
	}
}

/// <summary>Finds the stretches of a text each block layer covers.</summary>
internal static class BlockRegions
{
	internal readonly record struct Region(int Start, int End, IBlockMarkup Markup, bool Intact, bool Standalone);

	/// <summary>
	/// Every block region in <paramref name="text"/>, outermost layers first where two start together,
	/// in order. A region is the run of adjacent runs that carry an equal layer.
	/// </summary>
	internal static IEnumerable<Region> Find(MarkupText text)
	{
		var runs = text.Runs;
		for (var i = 0; i < runs.Length; i++)
		{
			if (Outermost(runs[i].Markups) is not { } block) continue;
			if (i > 0 && runs[i - 1].End == runs[i].Start && Contains(runs[i - 1].Markups, block)) continue;
			var last = Extent(runs, i, block);
			yield return Describe(text, runs[i].Start, runs[last].End, block);
			i = last;
		}
	}

	/// <summary>The index of the last run of the region <paramref name="block"/> starts at run <paramref name="first"/>.</summary>
	internal static int Extent(ImmutableArray<Run> runs, int first, IMarkup block)
	{
		var last = first;
		while (last + 1 < runs.Length && runs[last + 1].Start == runs[last].End && Contains(runs[last + 1].Markups, block)) last++;
		return last;
	}

	internal static Region Describe(MarkupText text, int start, int end, IBlockMarkup block)
	{
		var content = text.Text.AsSpan();
		var standalone = (start == 0 || content[start - 1] == '\n')
			&& (end == content.Length || content[end] is '\n' or '\r');
		return new Region(start, end, block, block.Covers(content[start..end]), standalone);
	}

	internal static bool Contains(MarkupSet markups, IMarkup markup)
	{
		foreach (var item in markups)
			if (Equals(item, markup)) return true;
		return false;
	}

	private static IBlockMarkup? Outermost(MarkupSet markups)
	{
		for (var i = markups.Count - 1; i >= 0; i--)
			if (markups[i] is IBlockMarkup block) return block;
		return null;
	}
}
