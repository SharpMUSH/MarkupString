using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;
using MarkupString.Mxp;
using MarkupString.Pueblo;
namespace MarkupString.Tests.Layout;

/// <summary>
/// A <see cref="Pictured"/> section reaches only a reader whose client draws its pictures where the layout puts
/// them; everyone else gets its <see cref="Pictured.Otherwise"/>, or nothing, and a box keeps its shape either way.
/// </summary>
public class PicturedTests
{
	private static readonly MarkupRegistry Registry =
		MarkupRegistry.Empty.WithAnsi().WithHtml().WithMxp().WithPueblo();

	private static readonly ImageMarkup Cat = new("https://example.test/img/cat.png", "A cat");

	private static readonly MarkupText Art = MarkupText.Plain("/\\_/\\\n( o.o )\n  ^ ^");

	/// <summary>A reader whose client draws every picture in four columns and two rows.</summary>
	private static readonly LayoutContext Drawer = new() { Pictures = (_, _) => new PictureCells(4, 2) };

	/// <summary>A reader whose client draws pictures, but not this one (not fetched, or refused).</summary>
	private static readonly LayoutContext Missing = new() { Pictures = (_, _) => null };

	private static Frame Card(Block section) =>
		new Frame(new Stack([MarkupText.Plain("Name: Ada"), section, MarkupText.Plain("Age: 30")])) { Border = BorderStyle.Ascii };

	private static Pictured PictureSection(Block? otherwise = null) =>
		new(new Stack([new Rule(MarkupText.Plain("Picture")), new Figure(Cat, Art)])) { Otherwise = otherwise };

	private static string[] Plain(Block block, LayoutContext context, int width = 20) =>
		[.. BlockLayout.Lines(block, width, context).Select(line => line.ToPlainText())];

	[Test]
	public async Task AReaderWithoutPicturesSeesTheBoxWithoutTheSection()
	{
		var lines = Plain(Card(PictureSection()), LayoutContext.Default);

		await Assert.That(lines).IsEquivalentTo(new[]
		{
			"+------------------+",
			"| Name: Ada        |",
			"| Age: 30          |",
			"+------------------+",
		});
	}

	[Test]
	public async Task AReaderWhoseClientDrawsThePictureSeesTheSectionAsPartOfTheBox()
	{
		var lines = Plain(Card(PictureSection()), Drawer);

		// The section's rule divides the box, meeting its sides, and the picture takes its rows inside it.
		await Assert.That(lines.Length).IsEqualTo(8);
		await Assert.That(lines[2]).IsEqualTo("+----< Picture >---+");
		await Assert.That(lines.All(line => line.Length == 20)).IsTrue();
		await Assert.That(lines.Skip(1).Take(7).All(line => line.StartsWith('|') || line.StartsWith('+'))).IsTrue();
	}

	[Test]
	public async Task APictureTheClientIsNotDrawingHidesTheSection()
	{
		var lines = Plain(Card(PictureSection()), Missing);

		await Assert.That(lines.Length).IsEqualTo(4);
		await Assert.That(string.Join('\n', lines)).DoesNotContain("Picture");
	}

	[Test]
	public async Task AFigureWithNoAddressHidesTheSection()
	{
		var section = new Pictured(new Figure(new ImageMarkup(string.Empty, "A cat"), Art));

		await Assert.That(Plain(Card(section), Drawer).Length).IsEqualTo(4);
	}

	[Test]
	public async Task OtherwiseStandsInForTheSection()
	{
		var section = PictureSection(MarkupText.Plain("Picture: cat.png"));

		await Assert.That(Plain(Card(section), LayoutContext.Default)).Contains("| Picture: cat.png |");
	}

	[Test]
	public async Task AScreenReaderHearsOtherwiseEvenWhenItsClientDrawsPictures()
	{
		var section = PictureSection(MarkupText.Plain("Picture of a cat"));

		var lines = Plain(Card(section), Drawer with { Linear = true });

		await Assert.That(lines).Contains("Picture of a cat");
		await Assert.That(string.Join('\n', lines)).DoesNotContain("Image:");
	}

	[Test]
	public async Task ANestedSectionDecidesForItself()
	{
		var inner = new Pictured(new Figure(new ImageMarkup(string.Empty, null), Art));
		var outer = new Pictured(new Stack([MarkupText.Plain("Gallery"), inner]));

		var lines = Plain(outer, Drawer);
		await Assert.That(string.Join("/", lines).TrimEnd()).IsEqualTo("Gallery");
	}

	[Test]
	public async Task TheSectionSurvivesTheStoredForm()
	{
		var laid = BlockLayout.Build(Card(PictureSection(MarkupText.Plain("No picture"))), 20, fluid: true);

		var read = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(laid));
		var relaid = BlockLayout.Relayout(read, 20, Drawer);

		await Assert.That(relaid.ToPlainText()).Contains("Picture");
		await Assert.That(read.ToPlainText()).Contains("No picture");
	}

	[Test]
	public async Task HtmlDrawsTheSectionWhenThePageMayLoadThePicture()
	{
		var html = BlockLayout.Build(Card(PictureSection(MarkupText.Plain("No picture"))), 20).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("<img class=\"ms-figure-image\" src=\"https://example.test/img/cat.png\"");
		await Assert.That(html).Contains("ms-divider");
		await Assert.That(html).DoesNotContain("No picture");
	}

	[Test]
	public async Task HtmlDrawsOtherwiseWhenThePictureHasNoAddress()
	{
		var section = new Pictured(new Figure(new ImageMarkup(string.Empty, "A cat"), Art)) { Otherwise = MarkupText.Plain("No picture") };

		var html = BlockLayout.Build(Card(section), 20).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("No picture");
		await Assert.That(html).DoesNotContain("ms-figure");
	}

	[Test]
	public async Task MarkdownWritesTheSectionsPicture()
	{
		var markdown = BlockLayout.Build(Card(PictureSection(MarkupText.Plain("No picture"))), 20).Render(MarkupFormat.Markdown, Registry);

		await Assert.That(markdown).Contains("![A cat](https://example.test/img/cat.png)");
		await Assert.That(markdown).DoesNotContain("No picture");
	}

	[Test]
	public async Task ASectionOnItsOwnCarriesItsContentAndIsLaidOutAgainForEveryReader()
	{
		var section = BlockLayout.Build(new Pictured(new Figure(Cat, Art)), 20, fluid: true);
		var text = MarkupText.Concat([MarkupText.Plain("Before\n"), section, MarkupText.Plain("\nAfter")]);

		await Assert.That(section.ToPlainText()).Contains("( o.o )");
		await Assert.That(BlockLayout.Relayout(text, 20, LayoutContext.Default).ToPlainText()).IsEqualTo("Before\nAfter");
		await Assert.That(BlockLayout.Relayout(text, 20, Drawer).ToPlainText()).Contains("( o.o )");
	}

	[Test]
	public async Task ASectionOnItsOwnShowsOtherwiseToAReaderWithoutPictures()
	{
		var section = BlockLayout.Build(new Pictured(new Figure(Cat, Art)) { Otherwise = MarkupText.Plain("cat.png") }, 20);

		var relaid = BlockLayout.Relayout(section, 20, LayoutContext.Default);

		await Assert.That(relaid.ToPlainText().TrimEnd()).IsEqualTo("cat.png");
		// Still the section, for a reader further on.
		await Assert.That(BlockLayout.Relayout(relaid, 20, Drawer).ToPlainText()).Contains("( o.o )");
	}

	[Test]
	public async Task DeeplyNestedSectionsDrawTheirFigureAFewTimesNotOnceForEveryPath()
	{
		var calls = 0;
		var counting = new LayoutContext { Pictures = (_, _) => { calls++; return new PictureCells(4, 2); } };
		Block bare = new Figure(Cat, Art);
		Block boxed = new Figure(Cat, Art);
		for (var i = 0; i < 20; i++)
		{
			bare = new Pictured(bare);
			boxed = Card(new Pictured(boxed));
		}

		var bareLines = BlockLayout.Lines(bare, 80, counting);
		var bareCalls = calls;
		calls = 0;
		var boxedLines = BlockLayout.Lines(boxed, 80, counting);

		await Assert.That(string.Join('\n', bareLines.Select(line => line.ToPlainText()))).Contains("( o.o )");
		await Assert.That(bareCalls).IsLessThan(100);
		await Assert.That(boxedLines.Count).IsGreaterThan(40);
		await Assert.That(calls).IsLessThan(2_000);
	}

	[Test]
	public async Task ASectionBuiltForAScreenReaderStillCarriesItsContent()
	{
		var section = BlockLayout.Build(new Pictured(new Figure(Cat, Art)), 20, context: new LayoutContext { Linear = true });

		await Assert.That(BlockLayout.Relayout(section, 20, Drawer).ToPlainText()).Contains("( o.o )");
	}

	[Test]
	public async Task ASectionWithEmptyContentStillCarriesItsOtherText()
	{
		var section = BlockLayout.Build(new Pictured(new Stack([])) { Otherwise = MarkupText.Plain("No picture") }, 20);

		await Assert.That(BlockLayout.Relayout(section, 20, LayoutContext.Default).ToPlainText().TrimEnd()).IsEqualTo("No picture");
		await Assert.That(BlockLayout.Relayout(section, 20, Drawer).ToPlainText()).IsEqualTo(string.Empty);
	}

	[Test]
	public async Task MarkdownWritesOtherwiseForAPictureAddressItCannotWrite()
	{
		var section = new Pictured(new Figure(new ImageMarkup("javascript:alert(1)", "A cat"), Art)) { Otherwise = MarkupText.Plain("No picture") };
		var markdown = BlockLayout.Build(Card(section), 20).Render(MarkupFormat.Markdown, Registry);

		await Assert.That(markdown).Contains("No picture");
	}

	[Test]
	public async Task ASectionWithASharedFallbackGraphIsJudgedWithoutWalkingIt()
	{
		Block fallback = MarkupText.Plain("No picture");
		for (var i = 0; i < 40; i++) fallback = new Pictured(fallback) { Otherwise = fallback };
		var section = new Pictured(new Figure(Cat, Art)) { Otherwise = fallback };

		var lines = Plain(Card(section), Drawer);

		await Assert.That(string.Join('\n', lines)).Contains("( o.o )");
	}
}
