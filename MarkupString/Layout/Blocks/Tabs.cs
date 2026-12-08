using System.Collections.Immutable;

namespace MarkupString.Layout;

/// <summary>
/// Panes a page shows one at a time under a strip of their labels: a character sheet's Stats, Skills and Gear.
/// </summary>
/// <param name="Panes">The panes, in the order their labels are drawn.</param>
/// <remarks>
/// <para>Only a page switches panes in place. Every other reader gets <see cref="Otherwise"/>, or, without one, every
/// pane one after another under a rule bearing its label. A screen reader hears each label as a line of its own
/// before its pane.</para>
/// <para>Every pane travels with the layout, as a <see cref="Disclosure"/>'s content does: keep out of it what the
/// reader may not have.</para>
/// </remarks>
public sealed record Tabs(ImmutableArray<TabPane> Panes) : Block
{
	/// <summary>The pane a page shows first, counted from 0.</summary>
	public int Selected { get; init; }

	/// <summary>What a reader whose client cannot switch panes sees instead; every pane stacked when null.</summary>
	public Block? Otherwise { get; init; }

	private ImmutableArray<TabPane> All => Panes.IsDefault ? [] : Panes;

	/// <summary>Every pane one after another, each under a rule bearing its label.</summary>
	public Block Stacked => new Stack([.. All.SelectMany(pane => new Block[] { new Rule(pane.Label), pane.Content })]);

	/// <summary>What a reader whose client cannot switch panes sees: <see cref="Otherwise"/>, else <see cref="Stacked"/>.</summary>
	public Block Closed => Otherwise ?? Stacked;

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Panes = [.. All.Select(pane => new TabPane(map(pane.Label), pane.Content.MapText(map)))], Otherwise = Otherwise?.MapText(map) };

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		context.Draw(context.OpensDisclosures ? Stacked : Closed, width, lines);
	}
}

/// <summary>One pane of <see cref="Tabs"/>.</summary>
/// <param name="Label">The label on its tab.</param>
/// <param name="Content">What it shows.</param>
public sealed record TabPane(MarkupText Label, Block Content);
