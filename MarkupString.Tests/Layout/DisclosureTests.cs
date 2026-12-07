using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;
using MarkupString.Mxp;
using MarkupString.Pueblo;
namespace MarkupString.Tests.Layout;

/// <summary>
/// A <see cref="Disclosure"/> is a show/hide control on a page, and its closed form everywhere else: its content
/// never reaches a terminal, a screen reader, Markdown or a layout's plain text.
/// </summary>
public class DisclosureTests
{
	private static readonly MarkupRegistry Registry =
		MarkupRegistry.Empty.WithAnsi().WithHtml().WithMxp().WithPueblo();

	private static Disclosure Spoiler(Block? otherwise = null) =>
		new(MarkupText.Plain("Spoiler: Act 3"), new Stack([MarkupText.Plain("The keeper was the ghost.")])) { Otherwise = otherwise };

	private static Frame Card(Block section) =>
		new Frame(new Stack([MarkupText.Plain("Lore"), section, MarkupText.Plain("End")])) { Border = BorderStyle.Ascii };

	private static string[] Plain(Block block, LayoutContext context, int width = 30) =>
		[.. BlockLayout.Lines(block, width, context).Select(line => line.ToPlainText())];

	[Test]
	public async Task ATerminalSeesTheSummaryLineAndNotTheContent()
	{
		var lines = Plain(Card(Spoiler()), LayoutContext.Default);

		await Assert.That(lines).IsEquivalentTo(new[]
		{
			"+----------------------------+",
			"| Lore                       |",
			"| Spoiler: Act 3             |",
			"| End                        |",
			"+----------------------------+",
		});
	}

	[Test]
	public async Task OtherwiseStandsInForTheSummary()
	{
		var lines = Plain(Spoiler(MarkupText.Plain("> Spoiler 1: Act 3")), LayoutContext.Default);

		await Assert.That(string.Join('\n', lines).TrimEnd()).IsEqualTo("> Spoiler 1: Act 3");
	}

	[Test]
	public async Task AScreenReaderHearsTheClosedForm()
	{
		var lines = Plain(Card(Spoiler()), new LayoutContext { Linear = true });

		await Assert.That(lines).Contains("Spoiler: Act 3");
		await Assert.That(string.Join('\n', lines)).DoesNotContain("ghost");
	}

	[Test]
	public async Task TheLaidOutTextHoldsNoContent()
	{
		var laid = BlockLayout.Build(Card(Spoiler()), 30);

		await Assert.That(laid.ToPlainText()).Contains("Spoiler: Act 3");
		await Assert.That(laid.ToPlainText()).DoesNotContain("ghost");
		await Assert.That(laid.Render(MarkupFormat.Ansi, Registry)).DoesNotContain("ghost");
		await Assert.That(laid.Render(MarkupFormat.Mxp, Registry)).DoesNotContain("ghost");
		await Assert.That(laid.Render(MarkupFormat.Pueblo, Registry)).DoesNotContain("ghost");
	}

	[Test]
	public async Task HtmlDrawsADetailsElementClosed()
	{
		var html = BlockLayout.Build(Card(Spoiler(MarkupText.Plain("> Spoiler 1: Act 3"))), 30).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("<details class=\"ms-disclosure\"><summary class=\"ms-summary\">Spoiler: Act 3</summary>");
		await Assert.That(html).Contains("The keeper was the ghost.");
		await Assert.That(html).Contains("</details>");
		await Assert.That(html).DoesNotContain("&gt; Spoiler 1");
	}

	[Test]
	public async Task HtmlDrawsItOpenWhenAsked()
	{
		var html = BlockLayout.Build(Spoiler() with { Open = true }, 30).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("<details class=\"ms-disclosure\" open>");
	}

	[Test]
	public async Task MarkdownWritesTheClosedForm()
	{
		var markdown = BlockLayout.Build(Card(Spoiler()), 30).Render(MarkupFormat.Markdown, Registry);

		await Assert.That(markdown).Contains("Spoiler: Act 3");
		await Assert.That(markdown).DoesNotContain("ghost");
	}

	[Test]
	public async Task ItSurvivesTheStoredForm()
	{
		var block = Spoiler(MarkupText.Plain("closed")) with { Open = true };
		var laid = BlockLayout.Build(block, 30);

		var read = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(laid));

		await Assert.That(read.ToPlainText().TrimEnd()).IsEqualTo("closed");
		await Assert.That(read.Render(MarkupFormat.Html, Registry)).Contains("<details class=\"ms-disclosure\" open><summary class=\"ms-summary\">Spoiler: Act 3</summary>");
		await Assert.That(read.Render(MarkupFormat.Html, Registry)).Contains("The keeper was the ghost.");
	}

	[Test]
	public async Task MapTextReachesTheSummaryTheContentAndTheClosedForm()
	{
		var mapped = (Disclosure)Spoiler(MarkupText.Plain("closed")).MapText(text => MarkupText.Plain(text.ToPlainText().ToUpperInvariant()));

		await Assert.That(mapped.Summary.ToPlainText()).IsEqualTo("SPOILER: ACT 3");
		await Assert.That(Plain(mapped.Content, LayoutContext.Default)[0].TrimEnd()).IsEqualTo("THE KEEPER WAS THE GHOST.");
		await Assert.That(Plain(mapped, LayoutContext.Default)[0].TrimEnd()).IsEqualTo("CLOSED");
	}

	[Test]
	public async Task AReaderThatOpensDisclosuresDrawsTheSummaryAndContent()
	{
		var lines = Plain(Spoiler(MarkupText.Plain("closed")), new LayoutContext { OpensDisclosures = true });

		await Assert.That(lines[0].TrimEnd()).IsEqualTo("Spoiler: Act 3");
		await Assert.That(lines[1].TrimEnd()).IsEqualTo("The keeper was the ghost.");
	}

	[Test]
	public async Task APagesPicturedSectionJudgesTheDisclosuresContent()
	{
		var hidden = new Disclosure(MarkupText.Plain("Spoiler"), new Figure(new ImageMarkup(string.Empty, "A cat"), MarkupText.Plain("cat art")));
		var section = new Pictured(hidden) { Otherwise = MarkupText.Plain("No picture") };

		var html = BlockLayout.Build(Card(section), 30).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("No picture");
		await Assert.That(html).DoesNotContain("ms-disclosure");
	}
}
