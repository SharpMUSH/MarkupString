using System.Collections.Immutable;
using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;
using MarkupString.Mxp;
using MarkupString.Pueblo;

namespace MarkupString.Tests.Layout;

/// <summary>
/// The pieces modern pages have that a layout composes: moments in the reader's zone, tips, copy buttons, charts,
/// graphs, trees as charts, wrapping rows, named areas, sortable tables, clips, and names for a page's stylesheet.
/// </summary>
public class WebPieceTests
{
	private static readonly MarkupRegistry Registry = MarkupRegistry.Empty.WithAnsi().WithHtml().WithMxp().WithPueblo();

	private static readonly LayoutContext Ascii = new() { AsciiOnly = true };

	private static readonly LayoutContext Reader = new() { Linear = true };

	private static MarkupText P(string text) => MarkupText.Plain(text);

	private static string[] Lines(Block block, int width, LayoutContext? context = null) =>
		[.. BlockLayout.Lines(block, width, context ?? LayoutContext.Default).Select(line => line.ToPlainText().TrimEnd())];

	private static string Html(Block block, int width = 60) => BlockLayout.Build(block, width).Render(MarkupFormat.Html, Registry);

	private static T RoundTrip<T>(T block) where T : Block =>
		BlockLayout.Blocks(MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(BlockLayout.Build(block, 60)))) switch
		{
			[Bounded { Content: T only }] => only,
			[T only] => only,
			var other => throw new InvalidOperationException($"Read back as {other}"),
		};

	/// <summary>Thu 24 Dec 2026, 20:00 in Chicago.</summary>
	private const long ChristmasEve = 1798164000000;

	private static readonly DateTimeOffset ThreeDaysBefore = DateTimeOffset.FromUnixTimeSeconds(1797900000);

	[Test]
	public async Task When_WritesTheMomentInItsZoneWithTheZoneNamed()
		=> await Assert.That(MarkupText.When(ChristmasEve, "America/Chicago", TimeStyle.Both, ThreeDaysBefore).ToPlainText())
			.IsEqualTo("Thu 24 Dec 2026 20:00 UTC-6");

	[Test]
	public async Task When_TakesAnOffsetAsAZone()
		=> await Assert.That(MarkupText.When(ChristmasEve, "+02:00", TimeStyle.Time, ThreeDaysBefore).ToPlainText())
			.IsEqualTo("04:00 UTC+2");

	[Test]
	public async Task When_ATimefmtPatternOrANamedFormReplacesTheStylesShape()
	{
		var at = new TimeMarkup(ChristmasEve, "UTC", TimeStyle.Both);
		await Assert.That(MarkupText.When(at with { Pattern = "$H:$M on $a" }, ThreeDaysBefore).ToPlainText()).IsEqualTo("02:00 on Fri");
		await Assert.That(MarkupText.When(at with { Pattern = "long" }, ThreeDaysBefore).ToPlainText()).IsEqualTo("Friday 25 December 2026, 02:00 UTC");
		await Assert.That(MarkupText.When(at with { Pattern = "iso" }, ThreeDaysBefore).ToPlainText()).IsEqualTo("2026-12-25T02:00:00+00:00");
	}

	[Test]
	public async Task When_AnUnknownCodeIsNotAPattern()
	{
		await Assert.That(TimeMarkup.IsPattern("$H:$Q")).IsFalse();
		await Assert.That(() => MarkupText.When(new TimeMarkup(ChristmasEve, "UTC", TimeStyle.Both) { Pattern = "$Q" }, ThreeDaysBefore)).Throws<ArgumentException>();
	}

	[Test]
	public async Task When_RelativeAndCountdownCountFromNowInTheirOwnWords()
	{
		var at = new TimeMarkup(ChristmasEve, "UTC", TimeStyle.Countdown);
		await Assert.That(MarkupText.When(at, ThreeDaysBefore).ToPlainText()).IsEqualTo("in 3 days 1 hour");
		await Assert.That(MarkupText.When(at with { Ahead = "due in" }, ThreeDaysBefore).ToPlainText()).IsEqualTo("due in 3 days 1 hour");
		await Assert.That(MarkupText.When(at, ThreeDaysBefore.AddDays(4)).ToPlainText()).IsEqualTo("started 22 hours 40 minutes ago");
		await Assert.That(MarkupText.When(at with { Style = TimeStyle.Relative, Past = "overdue by" }, ThreeDaysBefore.AddDays(20)).ToPlainText()).IsEqualTo("overdue by 2 weeks");
		await Assert.That(MarkupText.When(at, DateTimeOffset.FromUnixTimeMilliseconds(ChristmasEve + 20_000)).ToPlainText()).IsEqualTo("now");
	}

	[Test]
	public async Task When_AnUnknownZoneIsRefused()
		=> await Assert.That(() => MarkupText.When(ChristmasEve, "Mars/Olympus", TimeStyle.Both, ThreeDaysBefore)).Throws<ArgumentException>();

	[Test]
	public async Task When_IsAPageTimeElementInUtc()
		=> await Assert.That(MarkupText.When(new TimeMarkup(ChristmasEve, "America/Chicago", TimeStyle.Countdown) { Ahead = "starts in" }, ThreeDaysBefore).Render(MarkupFormat.Html, Registry))
			.IsEqualTo("<time class=\"ms-time\" datetime=\"2026-12-25T02:00:00Z\" data-style=\"countdown\" data-zone=\"America/Chicago\" data-ahead=\"starts in\" aria-live=\"off\">starts in 3 days 1 hour</time>");

	[Test]
	public async Task WithTimesIn_ShowsEachMomentInTheReadersZoneKeepingItsMarkup()
	{
		var text = MarkupText.Concat([P("Opens "), MarkupText.When(ChristmasEve, "America/Chicago", TimeStyle.Both, ThreeDaysBefore), P(".")]);
		var berlin = text.WithTimesIn(TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin"), ThreeDaysBefore);
		await Assert.That(berlin.ToPlainText()).IsEqualTo("Opens Fri 25 Dec 2026 03:00 UTC+1.");
		await Assert.That(berlin.Runs.Any(run => run.Markups.Any(markup => markup is TimeMarkup))).IsTrue();
	}

	[Test]
	public async Task WithTimesIn_ReachesMomentsInsideALayout()
	{
		var card = new Card(MarkupText.When(ChristmasEve, "America/Chicago", TimeStyle.Time, ThreeDaysBefore)) { Border = BorderStyle.Ascii };
		var clock = new ReaderClock(TimeZoneInfo.Utc, ThreeDaysBefore);
		await Assert.That(Lines(card, 20, new LayoutContext { Clock = clock })[1]).IsEqualTo("| 02:00 UTC        |");
	}

	[Test]
	public async Task Tip_IsTheTextAndItsExplanationInBracketsForATerminal()
	{
		var tip = MarkupText.Tip(P("AC"), MarkupText.Concat([P("Armour "), MarkupText.Wrap(AnsiMarkup.Create(foreground: new AnsiColor.Standard(1, false)), P("Class"))]));
		await Assert.That(tip.ToPlainText()).IsEqualTo("AC (Armour Class)");
		await Assert.That(tip.Render(MarkupFormat.Ansi, Registry)).Contains("\u001b[");
	}

	[Test]
	public async Task Tip_IsAHoverCardOnAPageWithoutTheBrackets()
		=> await Assert.That(MarkupText.Tip(P("AC"), P("Armour Class")).Render(MarkupFormat.Html, Registry))
			.IsEqualTo("<span class=\"ms-tip\" tabindex=\"0\" data-hover-host=\"\" data-tip=\"Armour Class\">AC<span class=\"ms-tip-note\" role=\"tooltip\" popover=\"manual\" data-hover-card=\"below\">Armour Class</span></span>");

	[Test]
	public async Task Copy_IsTheTextAloneForATerminalAndHasAButtonOnAPage()
	{
		var copy = MarkupText.Copyable(P("connect guest guest"));
		await Assert.That(copy.Render(MarkupFormat.Ansi, Registry)).IsEqualTo("connect guest guest");
		await Assert.That(copy.Render(MarkupFormat.Html, Registry))
			.IsEqualTo("<span class=\"ms-copy\">connect guest guest<button type=\"button\" class=\"ms-copy-button\" data-copy=\"connect guest guest\" aria-label=\"Copy\"></button><span class=\"ms-copy-status\" role=\"status\"></span></span>");
	}

	[Test]
	public async Task Marks_SurviveTheSerializer()
	{
		var text = MarkupText.Concat([
			MarkupText.When(new TimeMarkup(ChristmasEve, "UTC", TimeStyle.Relative) { Ahead = "due in", Past = "late by", Pattern = "short" }, ThreeDaysBefore),
			MarkupText.Tip(P("AC"), P("Armour Class")),
			MarkupText.Copyable(P("x")),
		]);
		var back = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(text));
		await Assert.That(back).IsEqualTo(text);
	}

	private static readonly Chart Abilities = new(ChartKind.Bar, [14, 12, 16, 9]) { Labels = [P("Str"), P("Dex"), P("Con"), P("Int")], Caption = P("Abilities") };

	[Test]
	public async Task Chart_BarsAreARowEachInBlockCharactersOrHashes()
	{
		await Assert.That(Lines(Abilities, 40, Ascii)).IsEquivalentTo(new[]
		{
			"Str ############################# 14",
			"Dex ######################### 12",
			"Con ################################# 16",
			"Int ################### 9",
		});
		await Assert.That(Lines(Abilities, 40)[0]).IsEqualTo("Str ████████████████████████████▉ 14");
	}

	private static readonly Chart Week = new(ChartKind.Spark, [3, 5, 9, 4, 7, 12, 6]);

	private static readonly LayoutContext Folded = new() { AsciiOnly = true, Fold = AsciiFold.Default };

	private static MarkupText Sentence(Block block) =>
		MarkupText.Concat([P("Trade "), BlockLayout.Build(block, 78, fluid: true), P(" this week")]);

	[Test]
	public async Task Chart_InASentenceKeepsItsShapeWithoutUtf8()
	{
		await Assert.That(BlockLayout.Relayout(Sentence(Week), 78, Folded).ToPlainText()).IsEqualTo("Trade ,-+,=#= this week");
		await Assert.That(BlockLayout.Relayout(Sentence(Week), 78, LayoutContext.Default).ToPlainText()).IsEqualTo("Trade ▃▄▆▃▅█▅ this week");
	}

	[Test]
	public async Task Chart_InASentenceIsReadAsWords()
	{
		await Assert.That(BlockLayout.Relayout(Sentence(Week), 78, Reader).ToPlainText()).IsEqualTo("Trade 3, 5, 9, 4, 7, 12, 6 this week");

		// Words that take more than one line are still one stretch of the sentence.
		var labelled = Week with { Labels = [.. Enumerable.Range(0, 7).Select(day => P($"Day number {day}"))] };
		var read = BlockLayout.Relayout(Sentence(labelled), 78, Reader).ToPlainText();
		await Assert.That(read).StartsWith("Trade Day number 0 3, ").And.EndsWith(" Day number 6 6 this week").And.DoesNotContain("\n");
	}

	[Test]
	public async Task Chart_InASentenceInABoxKeepsItsShapeOrIsRead()
	{
		var box = BlockLayout.Build(new TextBlock(Sentence(Week)).Bordered(), 40);

		await Assert.That(BlockLayout.Relayout(box, 40, Folded).ToPlainText()).Contains("Trade ,-+,=#= this week").And.DoesNotContain("####");
		await Assert.That(BlockLayout.Relayout(box, 40, Reader).ToPlainText()).IsEqualTo("Trade 3, 5, 9, 4, 7, 12, 6 this week");
	}

	[Test]
	public async Task Chart_TwoInASentenceEachKeepTheirShape()
	{
		var text = MarkupText.Concat([Sentence(Week), P(", was "), BlockLayout.Build(new Chart(ChartKind.Spark, [0, 4, 8]), 78, fluid: true)]);

		await Assert.That(BlockLayout.Relayout(text, 78, Folded).ToPlainText()).IsEqualTo("Trade ,-+,=#= this week, was _=#");
	}

	[Test]
	public async Task Chart_InASentenceIsReadWithItsNumbersWhole()
	{
		var text = MarkupText.Concat([P("Sold "), BlockLayout.Build(new Chart(ChartKind.Spark, [12345]), 1), P(" today")]);

		await Assert.That(BlockLayout.Relayout(text, 78, Reader).ToPlainText()).IsEqualTo("Sold 12345 today");
	}

	[Test]
	public async Task Chart_InASentenceKeepsTheMarkupRoundIt()
	{
		var link = AnsiMarkup.Create(linkUrl: "+trade", linkKind: LinkKind.Command);
		var text = MarkupText.Concat([P("Trade "), MarkupText.Wrap(link, BlockLayout.Build(Week, 78, fluid: true)), P(" this week")]);

		foreach (var context in new[] { Folded, Reader })
		{
			var laid = BlockLayout.Relayout(text, 78, context);
			var linked = laid.Runs.Where(run => run.Markups.Contains(link)).ToArray();
			await Assert.That(string.Concat(linked.Select(run => laid.Text.Substring(run.Start, run.Length))))
				.IsEqualTo(context.Linear ? "3, 5, 9, 4, 7, 12, 6" : ",-+,=#=");
		}
	}

	[Test]
	public async Task Chart_InASentenceKeepsItsOwnColourUnderAReadersTheme()
	{
		var red = AnsiCodeParser.Parse("r");
		var chart = Week.Themed(new LayoutTheme { GaugeFilledColor = red });
		var context = Folded with { Theme = new LayoutTheme { GaugeFilledColor = AnsiCodeParser.Parse("b") } };

		foreach (var text in new[] { Sentence(chart), BlockLayout.Build(new TextBlock(Sentence(chart)), 40) })
		{
			var laid = BlockLayout.Relayout(text, 78, context);
			var spark = laid.Runs.Single(run => laid.Text.Substring(run.Start, run.Length) == ",-+,=#=");
			await Assert.That(spark.Markups.Contains(red)).IsTrue();
		}
	}

	[Test]
	public async Task Block_OfSeveralLinesSharingOneIsLeftAsItIs()
	{
		var text = Sentence(new Chart(ChartKind.Bar, [1, 2]));

		await Assert.That(BlockLayout.Relayout(text, 78, Folded).ToPlainText()).IsEqualTo(text.ToPlainText());
	}

	[Test]
	public async Task Chart_NarrowerThanTwentyCellsIsASpark()
		=> await Assert.That(Lines(Abilities, 15)).IsEquivalentTo(new[] { "▇▆█▅" });

	[Test]
	public async Task Chart_AScreenReaderHearsTheCaptionThenEachLabelAndValue()
		=> await Assert.That(Lines(Abilities, 60, Reader)).IsEquivalentTo(new[] { "Abilities: Str 14, Dex 12, Con 16, Int 9" });

	[Test]
	public async Task Chart_LineSpreadsItsValuesAcrossThePlot()
	{
		var lines = Lines(new Chart(ChartKind.Line, [0, 4, 8]) { Labels = [P("Mon"), P(""), P("Wed")] }, 21);
		await Assert.That(lines).IsEquivalentTo(new[]
		{
			"8│                  •",
			" │",
			" │         •",
			" │",
			"0│•",
			"  Mon             Wed",
		});
	}

	[Test]
	public async Task Chart_OnAPageIsBarsWithTheirValuesAndTheCaption()
	{
		var html = Html(Abilities);
		await Assert.That(html).Contains("<figure class=\"ms-chart ms-chart-bar\"><figcaption class=\"ms-chart-caption\">Abilities</figcaption>");
		await Assert.That(html).Contains("<div class=\"ms-chart-row\" title=\"Con 16\"><span class=\"ms-chart-label\">Con</span><span class=\"ms-chart-track\"><span class=\"ms-chart-fill\" style=\"width:100%\"></span></span><span class=\"ms-chart-value\">16</span></div>");
	}

	[Test]
	public async Task Chart_SurvivesTheSerializer()
		=> await Assert.That(RoundTrip(Abilities with { Max = 20 }) is { Kind: ChartKind.Bar, Max: 20 } back && back.Values.SequenceEqual(Abilities.Values) && back.Labels.Length == 4).IsTrue();

	private static readonly Graph Skills = new(
		[new GraphNode("WHIRL", P("Whirlwind")) { Highlight = true }, new GraphNode("DUAL", P("Dual")), new GraphNode("RIPOSTE", P("Riposte"))],
		[new GraphEdge("WHIRL", "DUAL"), new GraphEdge("WHIRL", "RIPOSTE") { Label = P("needs") }, new GraphEdge("RIPOSTE", "WHIRL")]);

	[Test]
	public async Task Graph_EveryRootIsReadBeforeWhatOneLeadsTo()
	{
		// Roots 0 and 1, and 0 leads to 2: both roots come first.
		var plan = GraphPlan.Of(3, [(0, 2)], []);
		await Assert.That(string.Join(",", plan.Order)).IsEqualTo("0,1,2");
	}

	[Test]
	public async Task Graph_ASmallOneIsBoxesAndLinesWithItsLabelsAndLoopsToldUnder()
		=> await Assert.That(Lines(Skills, 60)).IsEquivalentTo(new[]
		{
			"   ╔═══════════╗",
			"   ║ Whirlwind ║",
			"   ╚═════╤═════╝",
			"         │",
			"    ┌────┴─────┐",
			"    ▼          ▼",
			"┌──────┐  ┌─────────┐",
			"│ Dual │  │ Riposte │",
			"└──────┘  └─────────┘",
			"Whirlwind → Riposte: needs",
			"Riposte links back to Whirlwind",
		}, TUnit.Assertions.Enums.CollectionOrdering.Matching);

	[Test]
	public async Task Graph_TooWideIsALineANode()
		=> await Assert.That(Lines(Skills, 18, Ascii)).IsEquivalentTo(new[] { "Whirlwind -> Dual,", "Riposte (needs)", "Dual", "Riposte ->", "Whirlwind" });

	[Test]
	public async Task Graph_AScreenReaderHearsEachNodeAndEachLoop()
		=> await Assert.That(Lines(Skills, 78, Reader)).IsEquivalentTo(new[]
		{
			"Whirlwind leads to Dual and Riposte (needs)",
			"Riposte links back to Whirlwind",
		});

	[Test]
	public async Task Graph_OnAPageIsBoxesOverCurvesWithTheListForAScreenReader()
	{
		var html = Html(Skills);
		await Assert.That(html).Contains("<figure class=\"ms-graph ms-graph-down\">");
		await Assert.That(html).Contains("class=\"ms-graph-node ms-shape-box ms-graph-highlight\"");
		await Assert.That(html).Contains("<span class=\"ms-graph-edge-label\"");
		await Assert.That(html).Contains("<ul class=\"ms-unseen\"><li>Whirlwind leads to Dual and Riposte (needs)</li><li>Riposte links back to Whirlwind</li></ul>");
	}

	[Test]
	public async Task Graph_AnEdgeLabelIsPlacedInTheCanvasUnitsAndShrinksOnlyItsWord()
	{
		var html = Html(Skills);
		await Assert.That(System.Text.RegularExpressions.Regex.IsMatch(html,
			"<span class=\"ms-graph-edge-label\" style=\"left:[0-9.]+ch;top:[0-9.]+em\"><span class=\"ms-graph-edge-word\">needs</span></span>")).IsTrue();
		var rule = LayoutCss.Fixed.Split('\n').Single(line => line.StartsWith(".ms-graph-edge-label "));
		await Assert.That(rule).DoesNotContain("font-size");
	}

	[Test]
	public async Task Graph_ANodeWithNoLabelIsAnEmptyBox()
	{
		var graph = new Graph([new GraphNode("A", P("")), new GraphNode("B", P("Bee"))], [new GraphEdge("A", "B")]);
		var lines = Lines(graph, 40);
		await Assert.That(lines).Contains("│ Bee │");
		await Assert.That(lines.Length).IsLessThan(20);
	}

	[Test]
	public async Task Graph_APlainLineReachesItsNodeWithNoArrowhead()
	{
		var graph = new Graph([new GraphNode("A", P("Ant")), new GraphNode("B", P("Bee"))], [new GraphEdge("A", "B") { Line = GraphLine.Plain }]);
		await Assert.That(string.Join("\n", Lines(graph, 40))).DoesNotContain("▼");
		await Assert.That(string.Join("\n", Lines(graph with { Direction = GraphDirection.Right }, 40))).DoesNotContain("▶");
		await Assert.That(graph.Listed(Ascii, spoken: false).Select(line => line.ToPlainText())).IsEquivalentTo(new[] { "Ant - Bee", "Bee" }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
		await Assert.That(graph.Listed(Reader, spoken: true).Select(line => line.ToPlainText())).IsEquivalentTo(new[] { "Ant is joined to Bee" }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
	}

	[Test]
	public async Task Graph_EveryStartNodeIsReadBeforeWhatTheyLeadTo()
	{
		var graph = new Graph([new GraphNode("A", P("A")), new GraphNode("B", P("B")), new GraphNode("C", P("C"))],
			[new GraphEdge("A", "C"), new GraphEdge("C", "B")])
		{ Start = ["A", "B"] };
		await Assert.That(graph.Plan().Order).IsEquivalentTo(new[] { 0, 1, 2 }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
	}

	[Test]
	public async Task Chart_AScaleFarFromZeroStillPlacesItsValues()
	{
		var chart = new Chart(ChartKind.Bar, [-1e20, -1e20]);
		await Assert.That(chart.Share(-1e20)).IsEqualTo(0);
		await Assert.That(Lines(chart, 40).Length).IsEqualTo(2);
		await Assert.That(Lines(chart with { Kind = ChartKind.Spark }, 40)).IsEquivalentTo(new[] { "▁▁" });
	}

	[Test]
	public async Task Chart_ALineWhoseAxisLeavesItNoRoomIsASpark()
	{
		var lines = Lines(new Chart(ChartKind.Line, [0, 1e20]), 25);
		await Assert.That(lines).IsEquivalentTo(new[] { "▁█" });
	}

	[Test]
	public async Task Graph_SurvivesTheSerializer()
	{
		var back = RoundTrip(Skills with { Direction = GraphDirection.Right, Start = ["DUAL"] });
		await Assert.That(back.Direction).IsEqualTo(GraphDirection.Right);
		await Assert.That(back.Start.Single()).IsEqualTo("DUAL");
		await Assert.That(back.Nodes[0].Highlight).IsTrue();
		await Assert.That(back.Edges[1].Label!.ToPlainText()).IsEqualTo("needs");
	}

	private static readonly Tree Guild = new([new TreeItem(P("Guild"), [new TreeItem(P("Council")), new TreeItem(P("Members"))])]);

	[Test]
	public async Task Tree_DownIsAnOrgChartThatFits()
		=> await Assert.That(Lines(Guild with { Layout = TreeLayout.Down }, 40)).IsEquivalentTo(new[]
		{
			"        ┌───────┐",
			"        │ Guild │",
			"        └───┬───┘",
			"            │",
			"     ┌──────┴─────┐",
			"     │            │",
			"┌─────────┐  ┌─────────┐",
			"│ Council │  │ Members │",
			"└─────────┘  └─────────┘",
		}, TUnit.Assertions.Enums.CollectionOrdering.Matching);

	[Test]
	public async Task Tree_DownThatDoesNotFitIsTheOutline()
		=> await Assert.That(Lines(Guild with { Layout = TreeLayout.Down }, 16)).IsEquivalentTo(Lines(Guild, 16));

	[Test]
	public async Task Tree_LayoutSurvivesTheSerializer()
		=> await Assert.That(RoundTrip(Guild with { Layout = TreeLayout.Right }).Layout).IsEqualTo(TreeLayout.Right);

	private static Block Tile(string name) => new Sized(new Card(P(name)) { Title = P(name), Border = BorderStyle.Ascii }) { Min = 18 };

	private static readonly Flex Four = new([Tile("One"), Tile("Two"), Tile("Three"), Tile("Four")]) { Wrap = true };

	[Test]
	public async Task Flex_WrapPutsAsManyAsFitOnEachRowEvenly()
	{
		await Assert.That(Lines(Four, 80).Length).IsEqualTo(3);
		await Assert.That(Lines(Four, 44).Length).IsEqualTo(6);
		await Assert.That(Lines(Four, 30).Length).IsEqualTo(12);
	}

	[Test]
	public async Task Flex_WrapRowsDifferByOneAtMost()
	{
		var ten = new Flex([.. new[] { "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten" }.Select(Tile)]) { Wrap = true };
		var lines = Lines(ten, 80);
		await Assert.That(lines.Any(line => line.Contains("Eight") && line.Contains("Ten"))).IsTrue();
		await Assert.That(lines.Any(line => line.Contains("Five") && line.Contains("Seven") && !line.Contains("Eight"))).IsTrue();
	}

	[Test]
	public async Task Flex_ANamedBoxNarrowsLikeAnUnnamedOne()
	{
		Block Box(string name) => new Bounded(new Card(P(name)) { Border = BorderStyle.Ascii }, 40);
		var plain = new Flex([Box("Left"), Box("Right")]);
		var named = new Flex([new Styled(Box("Left")) { Classes = ["a"] }, Box("Right")]);
		await Assert.That(Lines(named, 78)).IsEquivalentTo(Lines(plain, 78), TUnit.Assertions.Enums.CollectionOrdering.Matching);
		await Assert.That(Lines(plain, 78)[0].Contains("+", StringComparison.Ordinal) && Lines(plain, 78).Length < 6).IsTrue();
	}

	[Test]
	public async Task Flex_WrapIsAClassOnAPageAndSurvivesTheSerializer()
	{
		await Assert.That(Html(Four)).Contains("class=\"ms-flex ms-wrap\"");
		await Assert.That(RoundTrip(Four).Wrap).IsTrue();
	}

	private static readonly Areas Sheet = new(
		[["head", "head"], ["side", "main"]],
		[new AreaItem("main", P("Main")), new AreaItem("head", P("Head")), new AreaItem("side", P("Side"))]);

	[Test]
	public async Task Areas_LaysRegionsOutAsTheTemplateCutsThem()
		=> await Assert.That(Lines(Sheet, 40)).IsEquivalentTo(new[] { "Head", "Side                 Main" }, TUnit.Assertions.Enums.CollectionOrdering.Matching);

	[Test]
	public async Task Areas_TooNarrowOrReadAloudIsTheRegionsInTemplateOrder()
	{
		await Assert.That(Lines(Sheet, 20)).IsEquivalentTo(new[] { "Head", "Side", "Main" }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
		await Assert.That(Lines(Sheet, 60, Reader)).IsEquivalentTo(new[] { "Head", "Side", "Main" }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
	}

	[Test]
	public async Task Areas_OnAPageIsAGridNamedFromTheTemplate()
	{
		var html = Html(Sheet);
		await Assert.That(html).Contains("--ms-areas:&#39;head head&#39; &#39;side main&#39;;--ms-area-columns:2");
		await Assert.That(html).Contains("<div class=\"ms-area ms-area-head\" style=\"grid-area:head\">");
		await Assert.That(html.IndexOf("grid-area:head", StringComparison.Ordinal)).IsLessThan(html.IndexOf("grid-area:main", StringComparison.Ordinal));
	}

	[Test]
	public async Task Areas_ANameAStylesheetCannotUseIsNumbered()
	{
		var html = Html(new Areas([["auto", "2x"]], [new AreaItem("auto", P("A")), new AreaItem("2x", P("B"))]));
		await Assert.That(html).Contains("--ms-areas:&#39;a0 a1&#39;");
		await Assert.That(html).Contains("<div class=\"ms-area\" style=\"grid-area:a0\">");
	}

	[Test]
	public async Task Areas_ARegionOnBothSidesOfEveryCutIsNeverDrawnTwice()
	{
		var crossed = new Areas([["a", "b"], ["b", "a"]], [new AreaItem("a", P("Ay")), new AreaItem("b", P("Bee"))]);
		await Assert.That(Lines(crossed, 40)).IsEquivalentTo(new[] { "Ay", "Bee" }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
	}

	private static Table SkillTable(int sets) => new(
		[new TableColumn(P("Skill")), new TableColumn(P("Bonus")) { Alignment = Alignment.Right }],
		[[P("Acrobatics"), P("+2")], [P("Arcana"), P("+5")], [P("Athletics"), P("+4")], [P("History"), P("+5")], [P("Insight"), P("+1")]])
	{ Sets = sets };

	[Test]
	public async Task Table_SetsSitSideBySideUnderTheirOwnHeadings()
	{
		var lines = Lines(SkillTable(2), 60);
		await Assert.That(lines[0]).IsEqualTo("Skill       Bonus    Skill       Bonus");
		await Assert.That(lines[2]).IsEqualTo("Acrobatics     +2    History        +5");
		await Assert.That(lines.Length).IsEqualTo(5);
		// Too narrow for two, one set as before.
		await Assert.That(Lines(SkillTable(2), 30)).IsEquivalentTo(Lines(SkillTable(1), 30), TUnit.Assertions.Enums.CollectionOrdering.Matching);
		await Assert.That(Html(SkillTable(2))).Contains("class=\"ms-table-wrap ms-sets\" style=\"--ms-set-width:");
		await Assert.That(Html(SkillTable(1))).DoesNotContain("ms-sets");
	}

	[Test]
	public async Task Areas_JoinedPartsSideBySideInsideAPaneLoseTheirBoxes()
	{
		var sheet = new Areas(
			[["a", "b", "c"], ["d", "b", "e"], ["t", "t", "e"]],
			[
				new AreaItem("a", new Card(P("STR 15")) { Title = P("Abilities") }),
				new AreaItem("b", new Card(P("Athletics +4")) { Title = P("Skills") }),
				new AreaItem("c", new Card(P("HP 24")) { Title = P("Combat") }),
				new AreaItem("d", new Card(P("STR +4")) { Title = P("Saves") }),
				new AreaItem("e", new Card(P("Second Wind")) { Title = P("Features") }),
				new AreaItem("t", new Card(P("Longsword")) { Title = P("Attacks") }),
			])
		{ Joined = true, Border = BorderStyle.Single };
		await Assert.That(Lines(sheet, 50)).IsEquivalentTo(new[]
		{
			"┌────────────────────────────────┬───────────────┐",
			"│ Abilities       Skills         │ Combat        │",
			"│ STR 15          Athletics +4   │ HP 24         │",
			"│ Saves                          ├─┤ Features ├──┤",
			"│ STR +4                         │ Second Wind   │",
			"├─┤ Attacks ├────────────────────┤               │",
			"│ Longsword                      │               │",
			"└────────────────────────────────┴───────────────┘",
		}, TUnit.Assertions.Enums.CollectionOrdering.Matching);
	}

	[Test]
	public async Task Areas_JoinedShareOneFrameWithTitlesInTheEdges()
	{
		var sheet = new Areas(
			[["head", "head"], ["side", "main"], ["side", "note"]],
			[
				new AreaItem("head", new Card(P("Raya Venn")) { Title = P("Sheet"), Footer = P("Fighter 3") }),
				new AreaItem("side", new Themed(new Card(new Stack([new TextBlock(P("STR 15")), new TextBlock(P("DEX 14")), new TextBlock(P("CON 14"))])) { Title = P("Abilities") }, new LayoutTheme())),
				// A card keeps its place through the wrappers a layout function puts round it.
				new AreaItem("main", new Bounded(new Card(P("Athletics +4")) { Title = P("Skills") }, 30)),
				new AreaItem("note", new Styled(new Card(P("Brave")) { Title = P("Notes") }) { Classes = ["note"] }),
			])
		{ Joined = true, Border = BorderStyle.Single };
		await Assert.That(Lines(sheet, 40)).IsEquivalentTo(new[]
		{
			"┌─┤ Sheet ├────────────────────────────┐",
			"│ Raya Venn                            │",
			"├──────────────────────────────────────┤",
			"│ Fighter 3                            │",
			"├───────────────────┬──────────────────┤",
			"│ Abilities         │ Skills           │",
			"│ STR 15            │ Athletics +4     │",
			"│ DEX 14            ├─┤ Notes ├────────┤",
			"│ CON 14            │ Brave            │",
			"└───────────────────┴──────────────────┘",
		}, TUnit.Assertions.Enums.CollectionOrdering.Matching);
		// Too narrow for two panes, each region is a part of the frame of its own, its title in the line above.
		await Assert.That(Lines(sheet, 20)).IsEquivalentTo(new[]
		{
			"┌─┤ Sheet ├────────┐",
			"│ Raya Venn        │",
			"├──────────────────┤",
			"│ Fighter 3        │",
			"├─┤ Abilities ├────┤",
			"│ STR 15           │",
			"│ DEX 14           │",
			"│ CON 14           │",
			"├─┤ Skills ├───────┤",
			"│ Athletics +4     │",
			"├─┤ Notes ├────────┤",
			"│ Brave            │",
			"└──────────────────┘",
		}, TUnit.Assertions.Enums.CollectionOrdering.Matching);
		await Assert.That(Html(sheet)).Contains("class=\"ms-areas ms-joined\"");
		await Assert.That(RoundTrip(sheet) is { Joined: true, Border.Name: "single" }).IsTrue();
	}

	[Test]
	public async Task Areas_SurviveTheSerializer()
		=> await Assert.That(RoundTrip(Sheet).Order()).IsEquivalentTo(new[] { "head", "side", "main" });

	private static readonly Table Roster = new(
		[new TableColumn(P("Name")), new TableColumn(P("Level"))],
		[[P("Ann"), P("3")], [P("Bo"), P("12")], [P("Cy"), P("7")]])
	{ Sortable = true, SortedBy = 2, Descending = true, Filterable = true };

	[Test]
	public async Task Table_SortAndFilterArePageOnly()
	{
		await Assert.That(Lines(Roster, 30)).IsEquivalentTo(Lines(Roster with { Sortable = false, SortedBy = 0, Filterable = false }, 30));
		var html = Html(Roster);
		await Assert.That(html).Contains("<input type=\"search\" class=\"ms-filter\"");
		await Assert.That(html).Contains("<th scope=\"col\" aria-sort=\"descending\"><button type=\"button\" class=\"ms-sort\">Level</button></th>");
		// Numbers as numbers, largest first: 12, 7, 3.
		await Assert.That(html.IndexOf(">Bo<", StringComparison.Ordinal)).IsLessThan(html.IndexOf(">Cy<", StringComparison.Ordinal));
		await Assert.That(html.IndexOf(">Cy<", StringComparison.Ordinal)).IsLessThan(html.IndexOf(">Ann<", StringComparison.Ordinal));
	}

	[Test]
	public async Task Table_SortsAMomentByWhenItIsNotByItsWords()
	{
		// In UTC the duel is on Thursday the 24th and the feast on Friday the 25th: "Fri" comes before "Thu" as words.
		var table = new Table(
			[new TableColumn(P("Event")), new TableColumn(P("When"))],
			[[P("Feast"), new TextBlock(MarkupText.When(ChristmasEve, "UTC", TimeStyle.Date, ThreeDaysBefore))],
				[P("Duel"), new TextBlock(MarkupText.When(ChristmasEve - 86_400_000, "UTC", TimeStyle.Date, ThreeDaysBefore))]])
		{ Sortable = true, SortedBy = 2 };
		var html = Html(table);
		await Assert.That(html.IndexOf(">Duel<", StringComparison.Ordinal)).IsLessThan(html.IndexOf(">Feast<", StringComparison.Ordinal));
	}

	[Test]
	public async Task Table_SortAndFilterSurviveTheSerializer()
		=> await Assert.That(RoundTrip(Roster) is { Sortable: true, SortedBy: 2, Descending: true, Filterable: true }).IsTrue();

	private static readonly Video Trailer = new("https://example.com/trailer.mp4") { Caption = P("Trailer") };

	[Test]
	public async Task Video_IsItsCaptionAndAddressForATerminalAndItsCaptionReadAloud()
	{
		await Assert.That(Lines(Trailer, 60, Ascii)).IsEquivalentTo(new[] { "> Trailer: https://example.com/trailer.mp4" });
		await Assert.That(Lines(Trailer, 60, Reader)).IsEquivalentTo(new[] { "Video: Trailer" });
	}

	[Test]
	public async Task Video_OnAPageHasControlsAndNeverPlaysOnItsOwn()
		=> await Assert.That(Html(Trailer)).Contains("<video class=\"ms-video-player\" controls preload=\"metadata\" src=\"https://example.com/trailer.mp4\" aria-label=\"Trailer\"></video>");

	[Test]
	public async Task Styled_PutsItsPrefixedNamesOnTheContentsOwnElement()
	{
		var html = Html(new Styled(new Card(P("x"))) { Classes = ["sheet", "dark-mode"], Id = "main" });
		await Assert.That(html).Contains("<section id=\"ms-id-main\" class=\"ms-card ms-c-sheet ms-c-dark-mode\">");
	}

	[Test]
	public async Task Styled_ABadNameIsLeftOut()
		=> await Assert.That(Html(new Styled(new TextBlock(P("x"))) { Classes = ["ok", "no good", "\"x"] }))
			.Contains("<div class=\"ms-text ms-c-ok\">x</div>");

	[Test]
	public async Task Styled_ChangesNothingForATerminalAndSurvivesTheSerializer()
	{
		var styled = new Styled(new Card(P("x")) { Border = BorderStyle.Ascii }) { Classes = ["sheet"], Id = "main" };
		await Assert.That(Lines(styled, 20)).IsEquivalentTo(Lines(styled.Content, 20));
		await Assert.That(RoundTrip(styled) is { Id: "main", Classes: ["sheet"] }).IsTrue();
	}

	[Test]
	public async Task Styled_RoundASizedItemKeepsItsSizeInARow()
	{
		var row = new Flex([new Styled(new Sized(P("a")) { Basis = BlockSize.Cells(5), Grow = 0 }) { Classes = ["x"] }, P("b")]) { Gap = 1 };
		await Assert.That(Lines(row, 20)).IsEquivalentTo(new[] { "a     b" });
	}
}
