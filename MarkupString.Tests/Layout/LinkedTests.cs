using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;
using MarkupString.Mxp;
using MarkupString.Pueblo;
namespace MarkupString.Tests.Layout;

/// <summary>
/// A <see cref="Linked"/> section reaches only a reader whose client follows command links; everyone else gets its
/// <see cref="Linked.Otherwise"/>, or nothing, and a box keeps its shape either way.
/// </summary>
public class LinkedTests
{
	private static readonly MarkupRegistry Registry =
		MarkupRegistry.Empty.WithAnsi().WithHtml().WithMxp().WithPueblo();

	/// <summary>A reader whose client follows links.</summary>
	private static readonly LayoutContext Clicker = new() { Links = true };

	private static readonly MarkupText Actions = MarkupText.Concat([
		MarkupText.Wrap(AnsiMarkup.Create(linkUrl: "@mail/reply 1=", linkKind: LinkKind.Command), MarkupText.Plain("Reply")),
		MarkupText.Plain(" · "),
		MarkupText.Wrap(AnsiMarkup.Create(linkUrl: "@mail/clear 1", linkKind: LinkKind.Command), MarkupText.Plain("Clear")),
	]);

	private static Frame Message(Block section) =>
		new Frame(new Stack([MarkupText.Plain("Count me in."), section])) { Border = BorderStyle.Ascii };

	private static Linked ActionSection(Block? otherwise = null) =>
		new(new Stack([new Rule(), new TextBlock(Actions)])) { Otherwise = otherwise };

	private static string[] Plain(Block block, LayoutContext context, int width = 20) =>
		[.. BlockLayout.Lines(block, width, context).Select(line => line.ToPlainText())];

	[Test]
	public async Task AReaderWithoutLinksSeesTheBoxWithoutTheSection()
	{
		var lines = Plain(Message(ActionSection()), LayoutContext.Default);

		await Assert.That(lines).IsEquivalentTo(new[]
		{
			"+------------------+",
			"| Count me in.     |",
			"+------------------+",
		});
	}

	[Test]
	public async Task AReaderWithLinksSeesTheSectionAsPartOfTheBox()
	{
		var lines = Plain(Message(ActionSection()), Clicker);

		await Assert.That(lines).IsEquivalentTo(new[]
		{
			"+------------------+",
			"| Count me in.     |",
			"+------------------+",
			"| Reply · Clear    |",
			"+------------------+",
		});
	}

	[Test]
	public async Task AReaderWithoutLinksSeesOtherwise()
	{
		var lines = Plain(Message(ActionSection(MarkupText.Plain("Type help mail"))), LayoutContext.Default);

		await Assert.That(lines[2]).IsEqualTo("| Type help mail   |");
	}

	[Test]
	public async Task AScreenReaderWithLinksHearsTheContent()
	{
		var lines = Plain(ActionSection(MarkupText.Plain("No links")), Clicker with { Linear = true });

		await Assert.That(string.Join("/", lines).TrimEnd()).IsEqualTo("Reply · Clear");
	}

	[Test]
	public async Task ABoxIsLaidOutAgainForAReaderWithLinks()
	{
		var laid = BlockLayout.Build(Message(ActionSection()), 20, fluid: true);

		await Assert.That(laid.ToPlainText()).DoesNotContain("Reply");
		await Assert.That(BlockLayout.Relayout(laid, 20, Clicker).ToPlainText()).Contains("Reply · Clear");
	}

	[Test]
	public async Task TheSectionSurvivesTheStoredForm()
	{
		var laid = BlockLayout.Build(Message(ActionSection(MarkupText.Plain("No links"))), 20, fluid: true);

		var read = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(laid, Registry), Registry);

		await Assert.That(read.ToPlainText()).Contains("No links");
		await Assert.That(BlockLayout.Relayout(read, 20, Clicker).ToPlainText()).Contains("Reply · Clear");
	}

	[Test]
	public async Task ASectionOnItsOwnCarriesItsContentAndTakesItsLineForAReaderWithoutLinks()
	{
		var section = BlockLayout.Build(ActionSection(), 20, fluid: true);
		var text = MarkupText.Concat([MarkupText.Plain("Before\n"), section, MarkupText.Plain("\nAfter")]);

		await Assert.That(section.ToPlainText()).Contains("Reply · Clear");
		await Assert.That(BlockLayout.Relayout(text, 20, LayoutContext.Default).ToPlainText()).IsEqualTo("Before\nAfter");
		await Assert.That(BlockLayout.Relayout(text, 20, Clicker).ToPlainText()).Contains("Reply · Clear");
	}

	[Test]
	public async Task AnEmptySectionBuiltForAReaderWithLinksStillCarriesOtherwise()
	{
		var section = BlockLayout.Build(new Linked(new Stack([])) { Otherwise = MarkupText.Plain("No links") }, 20, fluid: true, Clicker);

		await Assert.That(section.ToPlainText().TrimEnd()).IsEqualTo("No links");
		await Assert.That(BlockLayout.Relayout(section, 20, LayoutContext.Default).ToPlainText().TrimEnd()).IsEqualTo("No links");
	}

	[Test]
	public async Task HtmlDrawsTheContent()
	{
		var html = BlockLayout.Build(Message(ActionSection(MarkupText.Plain("No links"))), 20).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("Reply");
		await Assert.That(html).DoesNotContain("No links");
	}

	[Test]
	public async Task MxpDrawsTheContentOnceLaidOutForItsReader()
	{
		var laid = BlockLayout.Relayout(BlockLayout.Build(Message(ActionSection()), 20), 20, Clicker);

		await Assert.That(laid.Render(MarkupFormat.Mxp, Registry)).Contains("@mail/clear 1");
	}
}
