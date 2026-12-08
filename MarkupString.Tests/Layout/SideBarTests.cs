using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;
namespace MarkupString.Tests.Layout;

/// <summary>
/// A box with no border but a left side (a bar down a callout) draws that side on a page as a bar in the side's own
/// colour, beside the box.
/// </summary>
public class SideBarTests
{
	private static readonly MarkupRegistry Registry = MarkupRegistry.Empty.WithAnsi().WithHtml();

	private static readonly MarkupText Bar =
		MarkupText.Wrap(AnsiMarkup.Create(foreground: new AnsiColor.Rgb(0, 128, 255)), MarkupText.Plain("┃"));

	private static string Page(Frame frame) =>
		BlockLayout.Build(frame, 30).Render(MarkupFormat.Html, Registry);

	[Test]
	public async Task ALeftSideOnABorderlessBoxIsABarInItsColour()
	{
		var html = Page(new Frame(new Stack([MarkupText.Plain("Mind the tide.")])) { Border = BorderStyle.None with { Left = Bar } });

		await Assert.That(html).Contains("<div class=\"ms-sided\"><span class=\"ms-side\">");
		var side = html[html.IndexOf("ms-side\">", StringComparison.Ordinal)..html.IndexOf("<fieldset", StringComparison.Ordinal)];
		await Assert.That(side).Contains("ms-side-bar");
		await Assert.That(side).Contains("0080ff").Or.Contains("0,128,255");
		await Assert.That(side).DoesNotContain("┃");
		await Assert.That(html).Contains("Mind the tide.");
	}

	[Test]
	public async Task ABorderlessBoxWithNoSideHasNoBar()
	{
		var html = Page(new Frame(new Stack([MarkupText.Plain("Mind the tide.")])) { Border = BorderStyle.None });

		await Assert.That(html).DoesNotContain("ms-sided");
	}

	[Test]
	public async Task ABorderedBoxDrawsItsOwnSides()
	{
		var html = Page(new Frame(new Stack([MarkupText.Plain("Mind the tide.")])) { Border = BorderStyle.Single });

		await Assert.That(html).DoesNotContain("ms-sided");
	}

	[Test]
	public async Task ATerminalKeepsTheGlyph()
	{
		var lines = BlockLayout.Lines(new Frame(new Stack([MarkupText.Plain("Mind the tide.")])) { Border = BorderStyle.None with { Left = Bar } }, 30, LayoutContext.Default)
			.Select(line => line.ToPlainText()).ToList();

		await Assert.That(lines.Any(line => line.StartsWith('┃'))).IsTrue();
	}
}
