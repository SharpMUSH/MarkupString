using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;

/// <summary>A layout is a layer of every colour inside it, and is written once however many colours that is.</summary>
public class SharedLayoutTests
{
	private static readonly MarkupRegistry Registry = MarkupRegistry.Empty.WithAnsi().WithHtml();

	/// <summary>A grid of <paramref name="rows"/> rows, each with seven colours no other row has.</summary>
	private static MarkupText Palette(int rows) => BlockLayout.Build(new Grid([.. Enumerable.Range(0, rows).Select(row =>
		MarkupText.Concat([
			.. Enumerable.Range(0, 7).Select(column => MarkupText.Wrap(
				AnsiMarkup.Create(background: new AnsiColor.Rgb((byte)column, (byte)row, 200)), MarkupText.Plain(" "))),
			MarkupText.Plain($" {row}"),
		]))]), 78);

	[Test]
	public async Task ManyColours_WriteTheLayoutOnce()
	{
		var json = MarkupTextSerializer.Serialize(Palette(110), Registry);

		await Assert.That(json.Split("\"k\":\"layout\"").Length - 1).IsEqualTo(1);
		await Assert.That(json.Length).IsLessThan(100_000);
	}

	[Test]
	public async Task ManyColours_ReadBackAsTheyWereWritten()
	{
		var text = Palette(110);
		var read = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(text, Registry), Registry);

		await Assert.That(read.Runs.Length).IsEqualTo(text.Runs.Length);
		await Assert.That(read.Render(MarkupFormat.Ansi, Registry)).IsEqualTo(text.Render(MarkupFormat.Ansi, Registry));
		await Assert.That(read.Render(MarkupFormat.Html, Registry)).IsEqualTo(text.Render(MarkupFormat.Html, Registry));
	}

	[Test]
	public async Task TwoLayouts_AreEachWrittenOnce_AndStayApart()
	{
		var text = MarkupText.Concat([Palette(2), MarkupText.Plain("\n"), Palette(2)]);
		var json = MarkupTextSerializer.Serialize(text, Registry);
		var read = MarkupTextSerializer.Deserialize(json, Registry);

		await Assert.That(json.Split("\"k\":\"layout\"").Length - 1).IsEqualTo(2);
		await Assert.That(read.Render(MarkupFormat.Html, Registry)).IsEqualTo(text.Render(MarkupFormat.Html, Registry));
	}

	[Test]
	public async Task OneColour_WritesTheLayoutInItsPaletteEntry()
		=> await Assert.That(MarkupTextSerializer.Serialize(BlockLayout.Build(new TextBlock(MarkupText.Plain("plain")), 20), Registry))
			.DoesNotContain("\"s\":[");
}
