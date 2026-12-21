using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;
using MarkupString.Mxp;
using MarkupString.Pueblo;
using TUnit.Assertions.Enums;

namespace MarkupString.Tests.Layout;

/// <summary>
/// A picture behind a <see cref="Card"/> or a <see cref="Frame"/>, drawn only on a page, and the <see cref="Gallery"/>.
/// </summary>
public class GalleryAndBackdropTests
{
	private static readonly MarkupRegistry Registry = MarkupRegistry.Empty.WithAnsi().WithHtml().WithMxp().WithPueblo();

	private const string Coast = "https://example.test/img/coast.png";

	private static MarkupText P(string text) => MarkupText.Plain(text);

	private static string[] Lines(Block block, int width, LayoutContext? context = null) =>
		[.. BlockLayout.Lines(block, width, context ?? LayoutContext.Default).Select(line => line.ToPlainText().TrimEnd())];

	private static string Html(Block block, int width = 40) => BlockLayout.Build(block, width).Render(MarkupFormat.Html, Registry);

	private static Block RoundTrip(Block block) =>
		BlockLayout.Blocks(MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(BlockLayout.Build(block, 40), Registry), Registry)) switch
		{
			[Bounded { Content: var only }] => only,
			[var only] => only,
			_ => new Stack([]),
		};

	private static readonly LayoutContext Drawn = new() { Pictures = (_, columns) => new PictureCells(columns, 2) };

	private static Gallery Portraits => new([
		new GalleryItem(new ImageMarkup("https://example.test/img/wren.png", "Wren at the lamp"), P("Wren")),
		new GalleryItem(new ImageMarkup("https://example.test/img/tam.png", "Tam on the pier"), P("Tam")),
		new GalleryItem(new ImageMarkup("https://example.test/img/ivo.png", "Ivo with a camera"), MarkupText.Empty),
	])
	{ Tile = 10 };

	[Test]
	public async Task Card_DrawsItsBackdropOnAPage()
	{
		var html = Html(new Card(P("The tide is in.")) { Title = P("Harbour"), Backdrop = Coast });

		await Assert.That(html).Contains("<section class=\"ms-card ms-backdropped\"><img class=\"ms-backdrop\" src=\"https://example.test/img/coast.png\" alt=\"\" aria-hidden=\"true\">");
	}

	[Test]
	public async Task Card_KeepsItsTintUnderABackdrop()
		=> await Assert.That(Html(new Card(P("Hi")) { Background = AnsiMarkup.Create(foreground: new AnsiColor.Rgb(0x30, 0x60, 0x90)), Backdrop = Coast }))
			.Contains("<section class=\"ms-card ms-card-tinted ms-backdropped\">");

	[Test]
	public async Task Card_LeavesOutABackdropThePageMayNotLoad()
	{
		var html = Html(new Card(P("Hi")) { Backdrop = "javascript:alert(1)" });

		await Assert.That(html).DoesNotContain("ms-backdrop");
		await Assert.That(html).DoesNotContain("javascript");
	}

	[Test]
	public async Task Card_BackdropChangesNothingInATerminalOrForAScreenReader()
	{
		var plain = new Card(P("The tide is in.")) { Title = P("Harbour"), Border = BorderStyle.Ascii };
		var backdropped = plain with { Backdrop = Coast };

		foreach (var context in new[] { LayoutContext.Default, new LayoutContext { Linear = true } })
			await Assert.That(Lines(backdropped, 30, context)).IsEquivalentTo(Lines(plain, 30, context), CollectionOrdering.Matching);
	}

	[Test]
	public async Task Frame_DrawsItsBackdropAfterItsLegend()
	{
		var html = Html(new Frame(P("The tide is in.")) { Title = P("Harbour"), Backdrop = Coast });

		await Assert.That(html).Contains("ms-backdropped");
		await Assert.That(html.IndexOf("<img class=\"ms-backdrop\"", StringComparison.Ordinal))
			.IsGreaterThan(html.IndexOf("</legend>", StringComparison.Ordinal));
	}

	[Test]
	public async Task Frame_PaintsItsBackgroundOnEveryLine()
	{
		var tint = AnsiMarkup.Create(background: new AnsiColor.Rgb(20, 40, 20));
		var lines = BlockLayout.Lines(new Frame(P("Hi")) { Background = tint }, 20, LayoutContext.Default);

		await Assert.That(lines.Count).IsEqualTo(3);
		foreach (var line in lines) await Assert.That(line.Runs.All(run => run.Markups.Contains(tint)) && line.Runs.Sum(run => run.Length) == line.Length).IsTrue();
	}

	[Test]
	public async Task Frame_LeavesItsBackgroundOutForAScreenReader()
	{
		var tint = AnsiMarkup.Create(background: new AnsiColor.Rgb(20, 40, 20));
		var lines = BlockLayout.Lines(new Frame(P("Hi")) { Background = tint }, 20, new LayoutContext { Linear = true });

		await Assert.That(lines.SelectMany(line => line.Runs).SelectMany(run => run.Markups)).DoesNotContain(tint);
	}

	[Test]
	public async Task Frame_IsATintedBoxOnAPage()
		=> await Assert.That(Html(new Frame(P("Hi")) { Background = AnsiMarkup.Create(foreground: new AnsiColor.Rgb(0x30, 0x60, 0x90)) }))
			.Contains("ms-box-tinted");

	[Test]
	public async Task Gallery_WithoutPicturesIsEachDescriptionAndCaptionInTurn()
		=> await Assert.That(Lines(Portraits, 30))
			.IsEquivalentTo(new[] { "[Wren at the lamp]", "Wren", "[Tam on the pier]", "Tam", "[Ivo with a camera]" }, CollectionOrdering.Matching);

	[Test]
	public async Task Gallery_MarksEachDescriptionAsItsPicture()
	{
		var line = BlockLayout.Lines(Portraits, 30, LayoutContext.Default)[0];

		await Assert.That(line.Runs.SelectMany(run => run.Markups).OfType<ImageMarkup>().Select(image => image.Source).Distinct())
			.IsEquivalentTo(new[] { "https://example.test/img/wren.png" });
	}

	[Test]
	public async Task Gallery_PutsAsManyTilesOnARowAsFitWhereTheReaderDrawsPictures()
	{
		var lines = BlockLayout.Lines(Portraits, 30, Drawn);

		// Two tiles of 10 and a gap of 2 fit in 30; the third starts a row of its own.
		await Assert.That(lines.Count).IsEqualTo(5);
		await Assert.That(lines[2].ToPlainText().TrimEnd()).IsEqualTo("Wren" + new string(' ', 8) + "Tam");
		await Assert.That(lines[0].Runs.SelectMany(run => run.Markups).OfType<ImageMarkup>().Select(image => image.Source).Distinct())
			.IsEquivalentTo(new[] { "https://example.test/img/wren.png", "https://example.test/img/tam.png" });
	}

	[Test]
	public async Task Gallery_KeepsItsTileWidthWhenOneTileFillsARow()
	{
		var lines = BlockLayout.Lines(Portraits, 15, Drawn);

		// One tile of 10 fits in 15: each picture and caption keeps the tile's width, one under the other.
		await Assert.That(lines.Max(line => line.DisplayWidth)).IsEqualTo(10);
		await Assert.That(lines[2].ToPlainText().TrimEnd()).IsEqualTo("Wren");
	}

	[Test]
	public async Task Gallery_IsEachItemInTurnWhereTheReaderTurnsAPictureDown()
		=> await Assert.That(Lines(Portraits, 30, new LayoutContext { Pictures = (_, _) => null }))
			.IsEquivalentTo(new[] { "[Wren at the lamp]", "Wren", "[Tam on the pier]", "Tam", "[Ivo with a camera]" }, CollectionOrdering.Matching);

	[Test]
	public async Task Gallery_ReadsAloudAsCaptionsAndDescriptions()
		=> await Assert.That(Lines(Portraits, 30, new LayoutContext { Linear = true }))
			.IsEquivalentTo(new[] { "Wren", "Image: Wren at the lamp", "Tam", "Image: Tam on the pier", "Image: Ivo with a camera" }, CollectionOrdering.Matching);

	[Test]
	public async Task Gallery_IsAGridOfLinkedTilesOnAPage()
	{
		var html = Html(Portraits);

		await Assert.That(html).Contains("<div class=\"ms-gallery\" style=\"--ms-tile:10ch;column-gap:2ch\">");
		await Assert.That(html).Contains("<figure class=\"ms-gallery-item\"><a class=\"ms-gallery-link\" href=\"https://example.test/img/wren.png\" target=\"_blank\" rel=\"noopener noreferrer\"><img class=\"ms-gallery-image\" src=\"https://example.test/img/wren.png\" alt=\"Wren at the lamp\" loading=\"lazy\"></a><figcaption class=\"ms-gallery-caption\">");
		await Assert.That(html.Split("<figcaption").Length - 1).IsEqualTo(2);
	}

	[Test]
	[Arguments(null)]
	[Arguments("   ")]
	public async Task Gallery_NamesALinkByItsCaptionWhenThePictureHasNoDescription(string? description)
		=> await Assert.That(Html(new Gallery([new GalleryItem(new ImageMarkup("https://example.test/img/gull.png", description), P("Gull"))])))
			.Contains("<img class=\"ms-gallery-image\" src=\"https://example.test/img/gull.png\" alt=\"Gull\" loading=\"lazy\">");

	[Test]
	public async Task Gallery_ShowsTheDescriptionOfAPictureThePageMayNotLoad()
	{
		var html = Html(new Gallery([new GalleryItem(new ImageMarkup("ftp://example.test/a.png", "A gull"), P("Gull"))]));

		await Assert.That(html).Contains("[A gull]");
		await Assert.That(html).DoesNotContain("<img");
	}

	[Test]
	public async Task Gallery_IsEachPictureAndItsCaptionInMarkdown()
	{
		var markdown = BlockLayout.Build(Portraits, 30).Render(MarkupFormat.Markdown, Registry);

		await Assert.That(markdown).Contains("![Wren at the lamp](https://example.test/img/wren.png)");
		// The caption follows its picture.
		await Assert.That(markdown.LastIndexOf("Tam", StringComparison.Ordinal))
			.IsGreaterThan(markdown.IndexOf("tam.png)", StringComparison.Ordinal));
	}

	public static IEnumerable<Func<Block>> Blocks()
	{
		yield return () => Portraits;
		yield return () => new Card(P("Body")) { Title = P("T"), Backdrop = Coast };
		yield return () => new Frame(P("Body")) { Title = P("T"), Backdrop = Coast, Background = AnsiMarkup.Create(background: new AnsiColor.Rgb(20, 40, 20)) };
	}

	[Test]
	[MethodDataSource(nameof(Blocks))]
	public async Task EachSurvivesTheSerializer(Block block)
	{
		var read = RoundTrip(block);

		await Assert.That(read.GetType()).IsEqualTo(block.GetType());
		foreach (var context in new[] { LayoutContext.Default, Drawn, new LayoutContext { Linear = true } })
			await Assert.That(Lines(read, 40, context)).IsEquivalentTo(Lines(block, 40, context), CollectionOrdering.Matching);
		await Assert.That(Html(read)).IsEqualTo(Html(block));
	}
}
