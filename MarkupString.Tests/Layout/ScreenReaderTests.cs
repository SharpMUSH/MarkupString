using MarkupString.Layout;
using TUnit.Assertions.Enums;

namespace MarkupString.Tests.Layout;

/// <summary>
/// What a screen reader is sent: words, and nothing drawn for the eye. A line of box-drawing characters or a run of
/// dashes is read aloud as symbol after symbol.
/// </summary>
public class ScreenReaderTests
{
	private static readonly LayoutContext Reader = new() { Linear = true };

	private static MarkupText P(string text) => MarkupText.Plain(text);

	private static string[] Lines(Block block, int width, LayoutContext context) =>
		[.. BlockLayout.Lines(block, width, context).Select(line => line.ToPlainText().TrimEnd())];

	[Test]
	[Arguments(BulletStyle.Bullet)]
	[Arguments(BulletStyle.Dash)]
	[Arguments(BulletStyle.Star)]
	[Arguments(BulletStyle.None)]
	public async Task Bullets_ReadEachItemWithoutItsMarker(BulletStyle style)
		=> await Assert.That(Lines(new Bullets([P("Sword"), P("Shield")]) { Style = style }, 40, Reader))
			.IsEquivalentTo(new[] { "Sword", "Shield" }, CollectionOrdering.Matching);

	[Test]
	public async Task Bullets_ReadACustomMarkerListWithoutItsMarker()
		=> await Assert.That(Lines(new Bullets([P("Sword")]) { Style = BulletStyle.Custom, Marker = P("→") }, 40, Reader))
			.IsEquivalentTo(new[] { "Sword" }, CollectionOrdering.Matching);

	[Test]
	public async Task NumberedBullets_KeepTheirNumbers()
		=> await Assert.That(Lines(new Bullets([P("Draw"), P("Roll")]) { Style = BulletStyle.Number }, 40, Reader))
			.IsEquivalentTo(new[] { "1. Draw", "2. Roll" }, CollectionOrdering.Matching);

	[Test]
	public async Task NumberedBullets_KeepTheNumberOfAnEmptyItem()
		=> await Assert.That(Lines(new Bullets([P("Draw"), new TextBlock(MarkupText.Empty), P("Roll")]) { Style = BulletStyle.Number }, 40, Reader))
			.IsEquivalentTo(new[] { "1. Draw", "2.", "3. Roll" }, CollectionOrdering.Matching);

	[Test]
	public async Task Bullets_WrapAnItemOntoLinesOfItsOwn()
		=> await Assert.That(Lines(new Bullets([P("one two three")]), 8, Reader))
			.IsEquivalentTo(new[] { "one two", "three" }, CollectionOrdering.Matching);

	/// <summary>Every block a layout can hold, read by a screen reader: no line holds a drawn edge, rule or bullet.</summary>
	[Test]
	[Arguments(true)]
	[Arguments(false)]
	public async Task NothingDrawnReachesAScreenReader(bool ascii)
	{
		var sheet = new Stack([
			new Rule(P("Kit")),
			new Bullets([P("Sword"), P("Shield")]),
			new Rule(),
			new Fields([new Field(P("Name"), (Block)P("Ann"))]),
			new Table([new TableColumn(P("Name")), new TableColumn(P("Idle"))], [[new TextBlock(P("Ann")), new TextBlock(P("5s"))]]),
			new Tree([new TreeItem(P("Root")) { Children = [new TreeItem(P("Leaf"))] }]),
			new Grid([P("a"), P("b"), P("c")]),
			new Flex([P("Left").ToBlock(), P("Right").ToBlock()]),
			new Gauge(3, 6),
			new Card(P("Raya of House Venn")) { Title = P("Raya"), Footer = P("Seen today") },
			new Stat(P("42"), P("Players online")) { Note = P("up 3") },
			new Steps([P("Name"), P("Concept"), P("Stats")], 2),
			new Steps([P("Name"), P("Concept"), P("Stats")], 2) { Vertical = true },
			new Timeline([new TimelineEntry(P("Dec 1"), P("Raya joins\nHouse Venn")), new TimelineEntry(P("Dec 4"), P("The duel"))]),
			new Timeline([new TimelineEntry(P("Dec 1"), P("Raya joins")), new TimelineEntry(P("Dec 4"), P("The duel"))]) { Layout = TimelineLayout.Across },
			new Crumbs([P("Wiki"), P("Rules"), P("Combat")]),
			new Pager(P("Page 3 of 7")) { Previous = P("Previous"), Next = P("Next") },
			new Tabs([new TabPane(P("Stats"), P("Str 3")), new TabPane(P("Gear"), P("Sword"))]),
		]).Bordered(P("Sheet"));
		var lines = Lines(sheet, 40, Reader with { AsciiOnly = ascii, Fold = ascii ? AsciiFold.Default : null });

		await Assert.That(lines).IsNotEmpty();
		await Assert.That(lines).Contains("Step 2 of 3: Concept. Done: Name.");
		await Assert.That(lines).Contains("Dec 1: Raya joins");
		await Assert.That(lines).Contains("Players online: 42, up 3");
		await Assert.That(lines).Contains("Wiki, Rules, Combat, current page");
		foreach (var line in lines)
		{
			await Assert.That(line.Any(c => c is >= '─' and <= '▟' or '•' or '●' or '○' or '✓' or '›' or '…')).IsFalse().Because(line);
			await Assert.That(line.Contains("[x]") || line.Contains("[>]") || line.Contains("[ ]") || line.Contains(" > ") || line.Contains("...")).IsFalse().Because(line);
			await Assert.That(line.Contains("---") || line.Contains("===") || line.Contains("***") || line.Contains("+-")).IsFalse().Because(line);
			await Assert.That(line.TrimStart().StartsWith("* ") || line.TrimStart().StartsWith("- ") || line.TrimStart().StartsWith('|')).IsFalse().Because(line);
		}
	}
}
