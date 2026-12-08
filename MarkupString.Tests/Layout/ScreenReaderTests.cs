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
		]).Bordered(P("Sheet"));
		var lines = Lines(sheet, 40, Reader with { AsciiOnly = ascii, Fold = ascii ? AsciiFold.Default : null });

		await Assert.That(lines).IsNotEmpty();
		foreach (var line in lines)
		{
			await Assert.That(line.Any(c => c is >= '─' and <= '▟' or '•')).IsFalse().Because(line);
			await Assert.That(line.Contains("---") || line.Contains("===") || line.Contains("***") || line.Contains("+-")).IsFalse().Because(line);
			await Assert.That(line.TrimStart().StartsWith("* ") || line.TrimStart().StartsWith("- ") || line.TrimStart().StartsWith('|')).IsFalse().Because(line);
		}
	}
}
