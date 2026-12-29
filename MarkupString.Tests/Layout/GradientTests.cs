using System.Collections.Immutable;
using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;

namespace MarkupString.Tests.Layout;

public class GradientTests
{
	private static readonly MarkupRegistry Registry = MarkupRegistry.Empty.WithAnsi().WithHtml();

	private static IColorMarkup Stop(byte r, byte g, byte b) => AnsiMarkup.Create(foreground: new AnsiColor.Rgb(r, g, b));

	private static ColorGradient Gradient(GradientSpace space, params IColorMarkup[] stops) => new([.. stops], space);

	private static readonly IColorMarkup Red = Stop(255, 0, 0);
	private static readonly IColorMarkup Lime = Stop(0, 255, 0);
	private static readonly IColorMarkup Blue = Stop(0, 0, 255);

	[Test]
	[Arguments(GradientSpace.Oklch)]
	[Arguments(GradientSpace.Oklab)]
	[Arguments(GradientSpace.Hsl)]
	public async Task TheEnds_AreTheStops(GradientSpace space)
	{
		var gradient = Gradient(space, Stop(200, 40, 90), Stop(20, 160, 220));

		await Assert.That(gradient.At(0)).IsEqualTo(new RgbColor(200, 40, 90));
		await Assert.That(gradient.At(1)).IsEqualTo(new RgbColor(20, 160, 220));
	}

	/// <summary>sRGB's midpoint of red and green is a dark olive (128, 128, 0); in OKLCH it stays bright.</summary>
	[Test]
	public async Task Oklch_RedToGreen_PassesThroughABrightYellow()
	{
		var middle = Gradient(GradientSpace.Oklch, Red, Lime).At(0.5);

		await Assert.That((int)middle.R).IsGreaterThan(200);
		await Assert.That((int)middle.G).IsGreaterThan(150);
		await Assert.That((int)middle.B).IsLessThan(60);
	}

	[Test]
	public async Task Hsl_TakesTheShorterWayRound()
		=> await Assert.That(Gradient(GradientSpace.Hsl, Red, Blue).At(0.5)).IsEqualTo(new RgbColor(255, 0, 255));

	[Test]
	[Arguments(GradientSpace.Oklch)]
	[Arguments(GradientSpace.Hsl)]
	public async Task AGrey_TakesTheOtherColoursHue(GradientSpace space)
	{
		// White has no hue. Read as hue 0 (red), the way to blue would swing through magenta.
		var middle = Gradient(space, Stop(255, 255, 255), Blue).At(0.5);

		await Assert.That((int)middle.B).IsGreaterThan(middle.R + 30);
		await Assert.That((int)middle.B).IsGreaterThan(middle.G + 30);
		await Assert.That((int)middle.G).IsGreaterThanOrEqualTo(middle.R - 5);
	}

	[Test]
	public async Task BlackToWhite_StaysGrey()
	{
		var middle = Gradient(GradientSpace.Oklch, Stop(0, 0, 0), Stop(255, 255, 255)).At(0.5);

		await Assert.That((int)middle.R).IsEqualTo(middle.G).Within(1);
		await Assert.That((int)middle.G).IsEqualTo(middle.B).Within(1);
	}

	[Test]
	public async Task ThreeStops_MeetAtTheMiddle()
		=> await Assert.That(Gradient(GradientSpace.Oklch, Red, Lime, Blue).At(0.5)).IsEqualTo(new RgbColor(0, 255, 0));

	[Test]
	public async Task Css_NamesTheSpace()
		=> await Assert.That(Gradient(GradientSpace.Oklch, Red, Blue).ToCss()).IsEqualTo("linear-gradient(to right in oklch, #ff0000, #0000ff)");

	private static Gauge Gauge(GaugeShade shade, double value = 6) =>
		new(value, 12) { BarWidth = 4, Show = GaugeShow.None, Gradient = Gradient(GradientSpace.Oklch, Red, Lime), Shade = shade };

	[Test]
	public async Task Gauge_ByCell_EachCellTakesItsPlace()
	{
		var ansi = BlockLayout.Build(Gauge(GaugeShade.Cells, 12), 20).Render(MarkupFormat.Ansi, Registry);

		await Assert.That(ansi).Contains("\u001b[38;2;255;0;0m█");
		await Assert.That(ansi).Contains("\u001b[38;2;0;255;0m█");
		await Assert.That(BlockLayout.Build(Gauge(GaugeShade.Cells, 12), 20).ToPlainText().TrimEnd()).IsEqualTo("[████]");
	}

	[Test]
	public async Task Gauge_ByValue_IsOneColour()
	{
		var text = BlockLayout.Build(Gauge(GaugeShade.Value, 0), 20);
		var full = BlockLayout.Build(Gauge(GaugeShade.Value, 12), 20).Render(MarkupFormat.Ansi, Registry);

		await Assert.That(text.ToPlainText().TrimEnd()).IsEqualTo("[░░░░]");
		await Assert.That(full).Contains("\u001b[38;2;0;255;0m████");
	}

	[Test]
	public async Task Gauge_InHtml_ShowsAsMuchOfTheGradientAsTheValueReaches()
	{
		var html = BlockLayout.Build(Gauge(GaugeShade.Cells), 20).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("<div class=\"ms-gauge-bar\" role=\"meter\" aria-valuemin=\"0\" aria-valuemax=\"12\" aria-valuenow=\"6\" style=\"flex:0 1 4ch\"><div class=\"ms-gauge-fill\" style=\"width:50%;background-image:linear-gradient(to right, #ff0000, ");
		await Assert.That(html).Contains(";background-image:linear-gradient(to right in oklch, #ff0000, #00ff00);background-size:200% 100%\"></div></div>");
	}

	[Test]
	public async Task Gauge_ByValue_InHtml_IsOneColour()
		=> await Assert.That(BlockLayout.Build(Gauge(GaugeShade.Value, 12), 20).Render(MarkupFormat.Html, Registry))
			.Contains("<div class=\"ms-gauge-fill\" style=\"width:100%;background-color:#00ff00\"></div>");

	[Test]
	public async Task Gauge_Gradient_SurvivesTheSerializer()
	{
		var text = BlockLayout.Build(Gauge(GaugeShade.Value) with { Gradient = Gradient(GradientSpace.Hsl, Red, Blue) }, 20);

		var read = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(text, Registry), Registry);

		await Assert.That(BlockLayout.Relayout(read, 0, LayoutContext.Default).Render(MarkupFormat.Ansi, Registry))
			.IsEqualTo(text.Render(MarkupFormat.Ansi, Registry));
		await Assert.That(read.Render(MarkupFormat.Html, Registry)).IsEqualTo(text.Render(MarkupFormat.Html, Registry));
	}

	[Test]
	public async Task Paint_KeepsTheRestOfTheNearestStopsStyle()
	{
		var bold = AnsiMarkup.Create(foreground: new AnsiColor.Rgb(255, 0, 0), bold: true);
		var gradient = new ColorGradient([Blue, bold]);

		await Assert.That(gradient.Paint(MarkupText.Plain("x"), 1).Render(MarkupFormat.Ansi, Registry)).Contains("\u001b[1;38;2;255;0;0mx");
		await Assert.That(gradient.Paint(MarkupText.Plain("x"), 0).Render(MarkupFormat.Ansi, Registry)).Contains("\u001b[38;2;0;0;255mx");
	}

	/// <summary>
	/// A sixteen-colour client cannot show a blend, and the nearest standard colour of each blended
	/// character jumps about; it is sent bands of the stops the gradient was written with instead.
	/// </summary>
	[Test]
	public async Task SixteenColours_FallBackToBandsOfTheStops()
	{
		var red = AnsiMarkup.Create(foreground: new AnsiColor.Standard(1, true));
		var blue = AnsiMarkup.Create(foreground: new AnsiColor.Standard(4, true));
		var shaded = new ColorGradient([red, blue]).Shade(MarkupText.Plain("abcdef"));
		var sixteen = MarkupRegistry.Empty.WithAnsiOutput(AnsiColorDepth.Standard);

		var output = shaded.Render(MarkupFormat.Ansi, sixteen);

		await Assert.That(output).IsEqualTo("\u001b[1;31mabc\u001b[34mdef\u001b[0m");
	}

	[Test]
	public async Task The256ColourPalette_StillBlends()
	{
		var shaded = new ColorGradient([Red, Blue]).Shade(MarkupText.Plain("abcdef"));
		var output = shaded.Render(MarkupFormat.Ansi, MarkupRegistry.Empty.WithAnsiOutput(AnsiColorDepth.Xterm256));

		await Assert.That(output.Split("38;5;").Length - 1).IsEqualTo(6);
	}

	[Test]
	public async Task TheFallback_SurvivesSerialization()
	{
		var shaded = new ColorGradient([AnsiMarkup.Create(foreground: new AnsiColor.Standard(2, false)), Blue]).Shade(MarkupText.Plain("ab"));
		var json = MarkupTextSerializer.Serialize(shaded, Registry);
		var read = MarkupTextSerializer.Deserialize(json, Registry);

		await Assert.That(json).Contains("\"fs\":2");
		await Assert.That(MarkupTextSerializer.Serialize(read, Registry)).IsEqualTo(json);
	}

	/// <summary>A gradient from the theme's primary colour (red when written) to blue, in a box.</summary>
	private static MarkupText TonedBox() =>
		BlockLayout.Build(new TextBlock(MarkupText.Plain("abc")).Bordered()
			.Shaded(new ColorGradient([Red, Blue]) { Roles = [ThemeRole.Primary, null] }, GradientFlow.Characters), 0);

	[Test]
	public async Task AStopNamingAThemeColour_TakesTheReadersColour_AfterTheSerializer()
	{
		var read = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(TonedBox(), Registry), Registry);
		var context = LayoutContext.Default with { Tones = role => role == ThemeRole.Primary ? Lime : null };

		var output = BlockLayout.Relayout(read, 0, context).Render(MarkupFormat.Ansi, Registry);

		await Assert.That(output).Contains("38;2;0;255;0m");
		await Assert.That(output).DoesNotContain("38;2;255;0;0m");
		await Assert.That(output).Contains("38;2;0;0;255m");
	}

	[Test]
	public async Task AStopNamingAThemeColour_KeepsItsOwn_ForAReaderWithoutATheme()
	{
		var read = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(TonedBox(), Registry), Registry);

		await Assert.That(BlockLayout.Relayout(read, 0, LayoutContext.Default).Render(MarkupFormat.Ansi, Registry))
			.IsEqualTo(TonedBox().Render(MarkupFormat.Ansi, Registry));
	}

	[Test]
	public async Task AStopNamingAThemeColour_IsItsVariable_OnAPage()
	{
		var gradient = new ColorGradient([Red, Blue]) { Roles = [ThemeRole.Primary, null] };

		await Assert.That(gradient.ToCss()).IsEqualTo("linear-gradient(to right in oklch, var(--ms-tone-primary, #ff0000), #0000ff)");
	}

	[Test]
	public async Task AStopThatCannotBeRead_TakesItsThemeColourWithIt()
	{
		var json = MarkupTextSerializer.Serialize(TonedBox(), Registry);
		var unreadable = new System.Text.RegularExpressions.Regex("\"st\":\\[\\{\"t\":\"#\",\"p\":\\[null,\\[\\{\"k\":\"ansi\"")
			.Replace(json, "\"st\":[{\"t\":\"#\",\"p\":[null,[{\"k\":\"nosuch\"");
		var read = MarkupTextSerializer.Deserialize(unreadable, Registry);
		var context = LayoutContext.Default with { Tones = role => role == ThemeRole.Primary ? Lime : null };

		await Assert.That(unreadable).IsNotEqualTo(json);
		await Assert.That(BlockLayout.Relayout(read, 0, context).Render(MarkupFormat.Ansi, Registry)).DoesNotContain("38;2;0;255;0m");
	}

	[Test]
	public async Task AStopNamingAThemeColour_IsUsedOnAPage_OnlyWhereTheBrowserCanBlendIt()
	{
		var html = TonedBox().Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("class=\"ms-shaded ms-toned\" style=\"--ms-shade:linear-gradient(to right, #");
		await Assert.That(html).Contains(";--ms-shade-toned:linear-gradient(to right in oklch, var(--ms-tone-primary, #ff0000), #0000ff)");
		await Assert.That(html).DoesNotContain("background-image:");
	}

	/// <summary>Plain text in a gradient from the theme's primary colour (red when written) to blue.</summary>
	private static MarkupText TonedText(GradientSpace space = GradientSpace.Oklch) =>
		new ColorGradient([Red, Blue], space) { Roles = [ThemeRole.Primary, null] }.Shade(MarkupText.Plain("abc"));

	private static IColorMarkup? LimePrimary(ThemeRole role) => role == ThemeRole.Primary ? Lime : null;

	[Test]
	public async Task TextShadedWithAThemeColour_IsBlendedFromItsVariable_OnAPage()
	{
		await Assert.That(TonedText().Render(MarkupFormat.Html, Registry)).IsEqualTo(
			"<span style=\"color: var(--ms-tone-primary, #ff0000)\" class=\"ms-toned\">a</span>"
			+ "<span style=\"color: color-mix(in oklch, var(--ms-tone-primary, #ff0000), #0000ff 50%)\" class=\"ms-toned\">b</span>"
			+ "<span style=\"color: #0000ff\">c</span>");
		await Assert.That(TonedText(GradientSpace.Hsl).Render(MarkupFormat.Html, Registry)).Contains("color-mix(in hsl, ");
	}

	[Test]
	public async Task TextShadedWithNoThemeColour_IsPlainColour_OnAPage()
	{
		var html = Gradient(GradientSpace.Oklch, Red, Blue).Shade(MarkupText.Plain("abc")).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).DoesNotContain("color-mix").And.DoesNotContain("ms-toned");
	}

	[Test]
	public async Task ReverseVideo_PutsTheBlendBehindTheText()
	{
		var inverted = MarkupText.Wrap(AnsiMarkup.Create(inverted: true), TonedText());

		await Assert.That(inverted.Render(MarkupFormat.Html, Registry)).Contains("background-color: var(--ms-tone-primary, #ff0000)\" class=\"ms-toned\"");
	}

	/// <summary>Stored and read back, text for a reader whose theme has a green primary is what a green to blue gradient draws.</summary>
	[Test]
	[Arguments(AnsiColorDepth.TrueColor)]
	[Arguments(AnsiColorDepth.Xterm256)]
	[Arguments(AnsiColorDepth.Standard)]
	public async Task WithTones_ShadesTextInTheReadersTheme(AnsiColorDepth depth)
	{
		var client = Registry.WithAnsiOutput(depth, hyperlinks: false);
		foreach (var space in Enum.GetValues<GradientSpace>())
		{
			var read = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(TonedText(space), Registry), Registry);
			var green = Gradient(space, Lime, Blue).Shade(MarkupText.Plain("abc"));

			await Assert.That(read.Render(MarkupFormat.Html, Registry)).IsEqualTo(TonedText(space).Render(MarkupFormat.Html, Registry));
			await Assert.That(read.WithTones(_ => null).Render(MarkupFormat.Ansi, client)).IsEqualTo(TonedText(space).Render(MarkupFormat.Ansi, client));
			// The middle character is as near to either end; which one a sixteen-colour client is sent for it does not matter here.
			await Assert.That(Ends(read.WithTones(LimePrimary))).IsEqualTo(Ends(green));
		}

		string Ends(MarkupText text) => depth == AnsiColorDepth.Standard
			? text.Substring(0, 1).Render(MarkupFormat.Ansi, client) + text.Substring(2, 1).Render(MarkupFormat.Ansi, client)
			: text.Render(MarkupFormat.Ansi, client);
	}

	[Test]
	public async Task WithTones_LeavesColourTheTextSetsItself()
	{
		var gradient = new ColorGradient([Red, Blue]) { Roles = [ThemeRole.Primary, ThemeRole.Info] };
		var text = gradient.Shade(MarkupText.Concat(MarkupText.Plain("a"), MarkupText.Wrap(Red, "b")));

		var output = text.WithTones(_ => Lime).Render(MarkupFormat.Ansi, Registry);

		await Assert.That(output).Contains("38;2;0;255;0ma").And.Contains("38;2;255;0;0mb");
	}

	[Test]
	public async Task ShadedTextInsideALayout_FollowsTheReadersTones()
	{
		var box = BlockLayout.Build(new TextBlock(TonedText()).Bordered(), 10);

		var output = BlockLayout.Relayout(box, 0, LayoutContext.Default with { Tones = LimePrimary }).Render(MarkupFormat.Ansi, Registry);

		await Assert.That(output).Contains("38;2;0;255;0ma").And.DoesNotContain("38;2;255;0;0m");
	}

	[Test]
	[Arguments(false)]
	[Arguments(true)]
	public async Task ShadedTextInALayoutWithinASentence_FollowsTheReadersTones(bool ascii)
	{
		var inline = MarkupText.Concat(MarkupText.Plain("x "), BlockLayout.Build(new TextBlock(TonedText()), 10));
		var box = BlockLayout.Build(new TextBlock(inline).Bordered(), 20);

		var context = LayoutContext.Default with { Tones = LimePrimary, AsciiOnly = ascii };
		var output = BlockLayout.Relayout(box, 0, context).Render(MarkupFormat.Ansi, Registry);

		await Assert.That(output).Contains("38;2;0;255;0ma").And.DoesNotContain("38;2;255;0;0m");
	}

	[Test]
	[Arguments("""["#ff0000","nosuch","#0000ff",null,0.5]""")]
	[Arguments("""["red","primary","#0000ff",null,0.5]""")]
	[Arguments("""["#ff0000","primary","#0000ff",null,7]""")]
	[Arguments("""["#ff0000","primary","#0000ff",null,0.5,"nosuch"]""")]
	[Arguments("""["#ff0000",4,null,null,"x"]""")]
	[Arguments("""[]""")]
	[Arguments("4")]
	public async Task ABlendThatCannotBeRead_LeavesTheColour(string blend)
	{
		var read = MarkupTextSerializer.Deserialize("""{"t":"a","p":[null,[{"k":"ansi","f":"#ff0000","fb":""" + blend + """}]],"r":[1,1]}""", Registry);

		await Assert.That(read.WithTones(LimePrimary).Render(MarkupFormat.Html, Registry)).IsEqualTo("<span style=\"color: #ff0000\">a</span>");
	}

	/// <summary>
	/// Text inside a gradient is transparent and shows the gradient behind the block, so a piece that covers what is
	/// under it hides its own words unless it paints the gradient above its cover.
	/// </summary>
	[Test]
	public async Task APieceThatCoversWhatIsUnderIt_PaintsTheGradientAboveItsCover()
	{
		// A tip's note keeps its own text colour, so the gradient never reaches it.
		var covers = LayoutCss.Fixed.Split('\n')
			.Where(rule => rule.Contains("background:") && rule.Contains("var(--ms-canvas") && !rule.StartsWith(".ms-tip-note"))
			.ToArray();

		await Assert.That(covers).IsNotEmpty();
		foreach (var rule in covers) await Assert.That(rule).Contains("background: var(--ms-shade-fill,) ");
		await Assert.That(LayoutCss.Fixed).Contains(
			".ms-shaded:not(.ms-shade-borders) :is(.ms-box-title, .ms-rule-title, .ms-graph-node, .ms-graph-edge-word) { --ms-shade-fill: var(--ms-shade) ");
	}

	[Test]
	public async Task ABottomTitle_StaysInsideTheGradientsBackground()
		=> await Assert.That(LayoutCss.Fixed).Contains(".ms-shaded:has(.ms-box-bottom) { display: flow-root; }");
}
