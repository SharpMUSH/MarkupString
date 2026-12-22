using System.Collections.Immutable;
using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;
using MarkupString.Mxp;
using MarkupString.Pueblo;
using TUnit.Assertions.Enums;

namespace MarkupString.Tests.Layout;

/// <summary>
/// The web page forms: <see cref="Card"/>, <see cref="Stat"/>, <see cref="Steps"/>, <see cref="Timeline"/>,
/// <see cref="Crumbs"/>, <see cref="Pager"/> and <see cref="Tabs"/>. Each is its web element on a page and a text
/// form everywhere else.
/// </summary>
public class FormBlockTests
{
	private static readonly MarkupRegistry Registry = MarkupRegistry.Empty.WithAnsi().WithHtml().WithMxp().WithPueblo();

	private static readonly LayoutContext Ascii = new() { AsciiOnly = true };

	private static MarkupText P(string text) => MarkupText.Plain(text);

	private static string[] Lines(Block block, int width, LayoutContext? context = null) =>
		[.. BlockLayout.Lines(block, width, context ?? LayoutContext.Default).Select(line => line.ToPlainText().TrimEnd())];

	private static string Html(Block block, int width = 40) => BlockLayout.Build(block, width).Render(MarkupFormat.Html, Registry);

	private static Block RoundTrip(Block block) =>
		BlockLayout.Blocks(MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(BlockLayout.Build(block, 40)))) switch
		{
			[Bounded { Content: var only }] => only,
			[var only] => only,
			_ => new Stack([]),
		};

	[Test]
	public async Task Card_IsABoxWithItsTitleInTheEdgeAndItsFooterUnderADivider()
		=> await Assert.That(Lines(new Card(P("A sword of House Venn.")) { Title = P("Raya"), Footer = P("Seen today"), Border = BorderStyle.Ascii }, 24))
			.IsEquivalentTo(new[]
			{
				"+-------< Raya >-------+",
				"| A sword of House     |",
				"| Venn.                |",
				"+----------------------+",
				"| Seen today           |",
				"+----------------------+",
			}, CollectionOrdering.Matching);

	[Test]
	public async Task Card_PaintsItsBackgroundOnEveryLine()
	{
		var tint = AnsiMarkup.Create(background: new AnsiColor.Rgb(20, 40, 20));
		var lines = BlockLayout.Lines(new Card(P("Hi")) { Background = tint }, 20, LayoutContext.Default);

		await Assert.That(lines.Count).IsEqualTo(3);
		foreach (var line in lines) await Assert.That(line.Runs.All(run => run.Markups.Contains(tint)) && line.Runs.Sum(run => run.Length) == line.Length).IsTrue();
	}

	[Test]
	public async Task Card_KeepsItsBackgroundWithoutUtf8()
	{
		var tint = AnsiMarkup.Create(background: new AnsiColor.Rgb(20, 40, 20));
		var lines = BlockLayout.Lines(new Card(P("Hi")) { Background = tint }, 20, Ascii);

		await Assert.That(lines[0].ToPlainText()).StartsWith("+");
		foreach (var line in lines) await Assert.That(line.Runs.All(run => run.Markups.Contains(tint)) && line.Runs.Sum(run => run.Length) == line.Length).IsTrue();
	}

	[Test]
	public async Task Card_IsAPanelOnAPage()
	{
		var html = Html(new Card(P("Body")) { Title = P("Raya"), Footer = P("Seen today") });

		await Assert.That(html).Contains("<section class=\"ms-card\"><div class=\"ms-card-inner\"><div class=\"ms-card-title\">Raya</div><div class=\"ms-card-body\">");
		await Assert.That(html).Contains("<div class=\"ms-card-footer\">");
	}

	[Test]
	public async Task Stat_CentresItsLines()
		=> await Assert.That(Lines(new Stat(P("42"), P("Players online")) { Note = P("up 3") }, 14))
			.IsEquivalentTo(new[] { "      42", "Players online", "     up 3" }, CollectionOrdering.Matching);

	[Test]
	public async Task Stat_IsATileOnAPage()
		=> await Assert.That(Html(new Stat(P("42"), P("Players online"))))
			.Contains("<div class=\"ms-stat\"><div class=\"ms-stat-value\">42</div><div class=\"ms-stat-label\">Players online</div></div>");

	[Test]
	public async Task Steps_MarkEachStageOnOneLine()
		=> await Assert.That(Lines(new Steps([P("Name"), P("Concept"), P("Stats")], 2), 40))
			.IsEquivalentTo(new[] { "✓ Name ─ ● Concept ─ ○ Stats" }, CollectionOrdering.Matching);

	[Test]
	public async Task Steps_UseBracketsWithoutUtf8()
		=> await Assert.That(Lines(new Steps([P("Name"), P("Concept"), P("Stats")], 2), 40, Ascii))
			.IsEquivalentTo(new[] { "[x] Name - [>] Concept - [ ] Stats" }, CollectionOrdering.Matching);

	[Test]
	[Arguments(2, "Step 2 of 3: Concept")]
	[Arguments(0, "Step 1 of 3: Name, not started")]
	[Arguments(4, "All 3 steps done")]
	public async Task Steps_SayWhereTheReaderIsWhenTheLineDoesNotFit(int current, string expected)
		=> await Assert.That(Lines(new Steps([P("Name"), P("Concept"), P("Statistics")], current), 31))
			.IsEquivalentTo(new[] { expected }, CollectionOrdering.Matching);

	[Test]
	public async Task Steps_PutOneStageToALineWhenVertical()
		=> await Assert.That(Lines(new Steps([P("Name"), P("Concept"), P("Stats")], 2) { Vertical = true }, 40))
			.IsEquivalentTo(new[] { "✓ Name", "● Concept", "○ Stats" }, CollectionOrdering.Matching);

	[Test]
	public async Task Steps_AreAnOrderedListOnAPage()
	{
		var html = Html(new Steps([P("Name"), P("Concept")], 2));

		await Assert.That(html).Contains("<ol class=\"ms-steps\"><li class=\"ms-step ms-step-done\">");
		await Assert.That(html).Contains("<li class=\"ms-step ms-step-current\" aria-current=\"step\">");
	}

	private static Timeline History => new([
		new TimelineEntry(P("Dec 1"), P("Raya joins House Venn")),
		new TimelineEntry(P("Dec 12"), P("The duel\nat dawn")),
		new TimelineEntry(P("Jan 3"), P("Exile\nto the coast")),
	]);

	[Test]
	public async Task Timeline_SpendsOneLineAnEntryWithItsLineBesideMoreLines()
		=> await Assert.That(Lines(History, 40))
			.IsEquivalentTo(new[]
			{
				"Dec 1  ● Raya joins House Venn",
				"Dec 12 ● The duel",
				"       │ at dawn",
				"Jan 3  ● Exile",
				"         to the coast",
			}, CollectionOrdering.Matching);

	[Test]
	public async Task Timeline_SpacedPutsALineBetweenEntries()
		=> await Assert.That(Lines(History with { Layout = TimelineLayout.Spaced }, 40, Ascii))
			.IsEquivalentTo(new[]
			{
				"Dec 1  o Raya joins House Venn",
				"       |",
				"Dec 12 o The duel",
				"       | at dawn",
				"       |",
				"Jan 3  o Exile",
				"         to the coast",
			}, CollectionOrdering.Matching);

	[Test]
	public async Task Timeline_DatesAboveTakeTheirOwnLine()
		=> await Assert.That(Lines(History with { Dates = TimelineDates.Above }, 40))
			.IsEquivalentTo(new[]
			{
				"Dec 1",
				"● Raya joins House Venn",
				"Dec 12",
				"● The duel",
				"│ at dawn",
				"Jan 3",
				"● Exile",
				"  to the coast",
			}, CollectionOrdering.Matching);

	[Test]
	public async Task Timeline_AcrossPutsEachEntryUnderItsDate()
		=> await Assert.That(Lines(History with { Layout = TimelineLayout.Across }, 40))
			.IsEquivalentTo(new[]
			{
				"Dec 1         Dec 12        Jan 3",
				"●─────────────●─────────────●",
				"Raya joins    The duel      Exile",
				"House Venn    at dawn       to the coast",
			}, CollectionOrdering.Matching);

	[Test]
	public async Task Timeline_AcrossFallsBackToRowsWhenItDoesNotFit()
		=> await Assert.That(Lines(History with { Layout = TimelineLayout.Across }, 24))
			.IsEquivalentTo(Lines(History, 24), CollectionOrdering.Matching);

	[Test]
	public async Task Timeline_ReadsDateThenEntryToAScreenReader()
		=> await Assert.That(Lines(History, 40, new LayoutContext { Linear = true }))
			.IsEquivalentTo(new[] { "Dec 1: Raya joins House Venn", "Dec 12: The duel", "at dawn", "Jan 3: Exile", "to the coast" }, CollectionOrdering.Matching);

	[Test]
	public async Task Timeline_WrapsADateAboveThatIsWiderThanTheWidth()
		=> await Assert.That(Lines(new Timeline([new TimelineEntry(P("December 2026"), P("Exile"))]) { Dates = TimelineDates.Above }, 8))
			.IsEquivalentTo(new[] { "December", "2026", "● Exile" }, CollectionOrdering.Matching);

	[Test]
	public async Task Timeline_TooNarrowForItsDotReadsAsItsWords()
		=> await Assert.That(Lines(new Timeline([new TimelineEntry(P("X"), P("Y"))]), 3))
			.IsEquivalentTo(Lines(new Timeline([new TimelineEntry(P("X"), P("Y"))]), 3, new LayoutContext { Linear = true }), CollectionOrdering.Matching);

	[Test]
	public async Task Timeline_InMarkdownWritesAnEntrysPicture()
	{
		var picture = new Figure(new ImageMarkup("https://example.com/cat.png", "A cat"), P("cat"));
		var markdown = BlockLayout.Build(new Timeline([new TimelineEntry(P("Dec 1"), picture)]), 40).Render(MarkupFormat.Markdown, Registry);

		await Assert.That(markdown).Contains("Dec 1");
		await Assert.That(markdown).Contains("![A cat](https://example.com/cat.png)");
	}

	[Test]
	public async Task Pager_InMarkdownIsTheSameAtAnyWidth()
	{
		var pager = new Pager(P("Page 3 of 7"));

		await Assert.That(BlockLayout.Build(pager, 8).Render(MarkupFormat.Markdown, Registry))
			.IsEqualTo(BlockLayout.Build(pager, 40).Render(MarkupFormat.Markdown, Registry));
	}

	[Test]
	public async Task Crumbs_JoinTheTrail()
		=> await Assert.That(Lines(new Crumbs([P("Wiki"), P("Rules"), P("Combat")]), 40))
			.IsEquivalentTo(new[] { "Wiki › Rules › Combat" }, CollectionOrdering.Matching);

	[Test]
	public async Task Crumbs_KeepTheEndsWhenTooWide()
		=> await Assert.That(Lines(new Crumbs([P("Wiki"), P("Rules"), P("Combat"), P("Grappling")]), 24, Ascii))
			.IsEquivalentTo(new[] { "Wiki > ... > Grappling" }, CollectionOrdering.Matching);

	[Test]
	public async Task Crumbs_AreABreadcrumbOnAPage()
		=> await Assert.That(Html(new Crumbs([P("Wiki"), P("Combat")])))
			.Contains("<nav class=\"ms-crumbs\" aria-label=\"Breadcrumb\"><ol><li class=\"ms-crumb\">Wiki</li><li class=\"ms-crumb ms-crumb-current\" aria-current=\"page\">Combat</li></ol></nav>");

	[Test]
	public async Task Pager_PutsTheCountBetweenItsLinks()
		=> await Assert.That(Lines(new Pager(P("Page 3 of 7")) { Previous = P("< Previous"), Next = P("Next >") }, 40))
			.IsEquivalentTo(new[] { "< Previous  Page 3 of 7  Next >" }, CollectionOrdering.Matching);

	[Test]
	public async Task Pager_LeavesOutAnEmptySide()
		=> await Assert.That(Lines(new Pager(P("Page 1 of 7")) { Previous = P(""), Next = P("Next >") }, 40))
			.IsEquivalentTo(new[] { "Page 1 of 7  Next >" }, CollectionOrdering.Matching);

	private static Tabs Sheet(Block? otherwise = null) =>
		new([new TabPane(P("Stats"), P("Str 3")), new TabPane(P("Gear"), P("Sword"))]) { Otherwise = otherwise, Selected = 1 };

	[Test]
	public async Task Tabs_StackEveryPaneUnderItsLabelWithoutOtherwise()
		=> await Assert.That(Lines(Sheet(), 20, Ascii))
			.IsEquivalentTo(new[] { "------< Stats >-----", "Str 3", "------< Gear >------", "Sword" }, CollectionOrdering.Matching);

	[Test]
	public async Task Tabs_ShowOtherwiseToATerminal()
		=> await Assert.That(Lines(Sheet(P("Type +sheet/gear")), 20))
			.IsEquivalentTo(new[] { "Type +sheet/gear" }, CollectionOrdering.Matching);

	[Test]
	public async Task Tabs_SwitchOnAPageWithTheSelectedPaneChecked()
	{
		var html = Html(Sheet(P("Type +sheet/gear")));

		await Assert.That(html).Contains("<div class=\"ms-tabs\"><input type=\"radio\" class=\"ms-tab-input\" name=\"ms-tabs-");
		await Assert.That(html).Contains("<label class=\"ms-tab\" for=\"");
		await Assert.That(html).Contains("<div class=\"ms-tab-panel\">");
		await Assert.That(html).DoesNotContain("Type +sheet/gear");
		await Assert.That(html.IndexOf(" checked>", StringComparison.Ordinal)).IsGreaterThan(html.IndexOf(">Stats</label>", StringComparison.Ordinal));
	}

	[Test]
	public async Task Tabs_DrawnTwiceOnOnePageAreTwoGroups()
	{
		var html = Html(new Stack([Sheet(), Sheet()]));
		var names = System.Text.RegularExpressions.Regex.Matches(html, "name=\"([^\"]+)\"").Select(match => match.Groups[1].Value).Distinct().ToList();

		await Assert.That(names.Count).IsEqualTo(2);
	}

	[Test]
	public async Task Tabs_ShowAnyPaneHoweverManyThereAre()
	{
		var tabs = new Tabs([.. Enumerable.Range(1, 20).Select(i => new TabPane(P($"T{i}"), P($"Pane {i}")))]) { Selected = 19 };
		var html = Html(tabs);

		await Assert.That(html).Contains(" checked><label class=\"ms-tab\" for=\"" + System.Text.RegularExpressions.Regex.Match(html, "id=\"([^\"]+-19)\"").Groups[1].Value + "\">T20</label><div class=\"ms-tab-panel\">");
		await Assert.That(LayoutCss.Fixed).Contains(".ms-tab-input:checked + .ms-tab + .ms-tab-panel { display: block; }");
		await Assert.That(LayoutCss.Fixed).DoesNotContain("nth-of-type");
	}

	public static IEnumerable<Func<Block>> Forms()
	{
		yield return () => new Card(P("Body")) { Title = P("T"), Footer = P("F"), Border = BorderStyle.Rounded };
		yield return () => new Stat(P("42"), P("Online")) { Note = P("up") };
		yield return () => new Steps([P("A"), P("B")], 1) { Vertical = true };
		yield return () => History with { Layout = TimelineLayout.Spaced, Dates = TimelineDates.Above };
		yield return () => new Crumbs([P("A"), P("B")]);
		yield return () => new Pager(P("Page 1 of 2")) { Next = P("Next") };
		yield return () => Sheet(P("Other"));
	}

	[Test]
	[MethodDataSource(nameof(Forms))]
	public async Task EachFormSurvivesTheSerializer(Block block)
	{
		var read = RoundTrip(block);

		await Assert.That(read.GetType()).IsEqualTo(block.GetType());
		foreach (var context in new[] { LayoutContext.Default, Ascii, new LayoutContext { Linear = true } })
			await Assert.That(Lines(read, 40, context)).IsEquivalentTo(Lines(block, 40, context), CollectionOrdering.Matching);
		await Assert.That(Html(read)).IsEqualTo(Html(block));
	}
}
