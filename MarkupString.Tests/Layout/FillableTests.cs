using MarkupString.Ansi;
using MarkupString.Html;
using MarkupString.Layout;
using MarkupString.Mxp;
using MarkupString.Pueblo;

namespace MarkupString.Tests.Layout;

/// <summary>A <see cref="Fillable"/> form: drawn by a page and by Pueblo, words for everyone else.</summary>
public class FillableTests
{
	private static readonly MarkupRegistry Registry = MarkupRegistry.Empty.WithAnsi().WithHtml().WithMxp().WithPueblo();

	private static FormMarkup Apply => new("7f3a", "Apply", [
		new FormField(FormFieldKind.Text, "Character name") { Required = true, Max = 30, Placeholder = "Wren" },
		new FormField(FormFieldKind.Number, "Age") { Min = 16, Max = 99 },
		new FormField(FormFieldKind.Choice, "Faction") { Choices = ["Crown", "Guild", "Free"], Value = "Guild" },
		new FormField(FormFieldKind.Check, "I have read the theme") { Value = "1" },
		new FormField(FormFieldKind.Long, "Background"),
	])
	{ Hint = "+apps/submit" };

	private static Fillable Form => new(Apply) { Otherwise = new TextBlock(MarkupText.Plain("Type @form 7f3a to fill it in.")) };

	private static string[] Lines(Block block, LayoutContext context) =>
		[.. BlockLayout.Lines(block, 40, context).Select(line => line.ToPlainText().TrimEnd())];

	[Test]
	public async Task AClientWithoutForms_GetsTheOtherwise()
		=> await Assert.That(Lines(Form, LayoutContext.Default)).IsEquivalentTo(["Type @form 7f3a to fill it in."]);

	[Test]
	public async Task AScreenReader_HearsTheOtherwise_EvenWithForms()
		=> await Assert.That(Lines(Form, new LayoutContext { Linear = true, Forms = true })).IsEquivalentTo(["Type @form 7f3a to fill it in."]);

	[Test]
	public async Task Pueblo_WritesAFormItSendsBackItself()
	{
		var text = BlockLayout.Relayout(BlockLayout.Build(Form, 40), 40, new LayoutContext { Forms = true });
		var pueblo = text.Render(MarkupFormat.Pueblo, Registry);

		await Assert.That(pueblo).StartsWith("<form method=\"xch_cmd\"><input type=\"hidden\" name=\"id\" value=\"7f3a\">");
		await Assert.That(pueblo).Contains("Character name *<br><input type=\"text\" name=\"f1\" size=\"40\" maxlength=\"30\"><br>");
		await Assert.That(pueblo).Contains("<input type=\"text\" name=\"f2\">");
		await Assert.That(pueblo).Contains("<select name=\"f3\"><option value=\"\"></option><option value=\"Crown\">Crown</option><option value=\"Guild\" selected=\"selected\">Guild</option>");
		await Assert.That(pueblo).Contains("<input type=\"checkbox\" name=\"f4\" value=\"1\" checked=\"checked\"> I have read the theme<br>");
		await Assert.That(pueblo).Contains("<textarea name=\"f5\" rows=\"4\" cols=\"60\"></textarea>");
		await Assert.That(pueblo).Contains("<input type=\"submit\" value=\"Apply\"></form>");
		await Assert.That(pueblo).DoesNotContain("@form 7f3a");
	}

	[Test]
	public async Task Pueblo_GetsACardsFormWithoutItsEdges()
	{
		var card = new Card(Form) { Title = MarkupText.Plain("Apply") };
		var text = BlockLayout.Relayout(BlockLayout.Build(card, 40), 40, new LayoutContext { Forms = true });
		var pueblo = text.Render(MarkupFormat.Pueblo, Registry).Replace("\n", "", StringComparison.Ordinal).TrimEnd();

		await Assert.That(pueblo).StartsWith("Apply<BR><form method=\"xch_cmd\">");
		await Assert.That(pueblo).EndsWith("</form>");
		await Assert.That(pueblo).DoesNotContain("+");
	}

	[Test]
	public async Task ATerminal_GetsACardsOtherwiseInsideItsEdges()
	{
		var card = new Card(Form) { Title = MarkupText.Plain("Apply") };
		var lines = Lines(card, LayoutContext.Default with { AsciiOnly = true });

		await Assert.That(lines[0]).StartsWith("+").And.Contains("Apply");
		await Assert.That(lines[1]).Contains("Type @form 7f3a to fill it in.").And.StartsWith("|");
	}

	[Test]
	public async Task Mxp_GetsTheOtherwise()
	{
		var mxp = BlockLayout.Relayout(BlockLayout.Build(Form, 40), 40, LayoutContext.Default).Render(MarkupFormat.Mxp, Registry);

		await Assert.That(mxp).Contains("Type @form 7f3a to fill it in.");
		await Assert.That(mxp).DoesNotContain("<form");
	}

	[Test]
	public async Task APage_DrawsTheFormWithItsChecks()
	{
		var html = BlockLayout.Build(Form, 40).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("<form class=\"ms-form\" data-form=\"7f3a\"><input type=\"hidden\" name=\"id\" value=\"7f3a\">");
		await Assert.That(html).Contains("<label class=\"ms-form-field ms-form-text\"><span class=\"ms-form-label\">Character name</span><span class=\"ms-form-control\"><input type=\"text\" name=\"f1\" maxlength=\"30\" placeholder=\"Wren\" required=\"required\"></span></label>");
		await Assert.That(html).Contains("<input type=\"number\" name=\"f2\" min=\"16\" max=\"99\">");
		await Assert.That(html).Contains("<label class=\"ms-form-field ms-form-check\"><span class=\"ms-form-control\"><input type=\"checkbox\" name=\"f4\" value=\"1\" checked=\"checked\"></span><span class=\"ms-form-label\">I have read the theme</span></label>");
		await Assert.That(html).Contains("<button type=\"submit\" class=\"ms-form-send\" data-form-send=\"7f3a\" title=\"+apps/submit\">Apply</button></form>");
		await Assert.That(html).DoesNotContain("@form 7f3a");
	}

	[Test]
	public async Task APage_EscapesWhatTheGameWrote()
	{
		var form = new Fillable(new FormMarkup("1", "<b>Go</b>", [new FormField(FormFieldKind.Text, "\"><script>") { Value = "\" onfocus=\"x" }]));
		var html = BlockLayout.Build(form, 40).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).DoesNotContain("<script>");
		await Assert.That(html).DoesNotContain("<b>Go</b>");
		await Assert.That(html).DoesNotContain("\" onfocus=\"x\"");
	}

	[Test]
	public async Task ATerminal_GetsTheOtherwise()
		=> await Assert.That(BlockLayout.Relayout(BlockLayout.Build(Form, 40), 40, LayoutContext.Default).Render(MarkupFormat.Ansi, Registry))
			.Contains("Type @form 7f3a to fill it in.");

	[Test]
	public async Task TheForm_SurvivesTheSerializer()
	{
		var text = BlockLayout.Build(Form, 40);
		var back = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(text, Registry), Registry);

		await Assert.That(BlockLayout.AsBlock(back)).IsEqualTo(Form);
	}

	[Test]
	public async Task AFormPoint_SurvivesTheSerializer()
	{
		var point = MarkupText.Point(Apply);
		var back = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(point, Registry), Registry);

		await Assert.That(back.Runs[0].Markups.OfType<FormMarkup>().Single()).IsEqualTo(Apply);
	}

	[Test]
	public async Task AStatus_MarksThePageForm_AndRoundTrips()
	{
		var form = Apply with { Status = "Completed!" };
		var html = BlockLayout.Build(new Fillable(form), 40).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("<form class=\"ms-form ms-form-status-completed\" data-form=\"7f3a\" data-form-status=\"completed\">");
		var point = MarkupText.Point(form);
		var back = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(point, Registry), Registry);
		await Assert.That(back.Runs[0].Markups.OfType<FormMarkup>().Single().Status).IsEqualTo("Completed!");
	}

	private static Fillable Styled => new(new FormMarkup("9c1d", "Order", [
		new FormField(FormFieldKind.Text, "Code") { Width = 4, Hint = "Two letters, such as LO." },
		new FormField(FormFieldKind.Number, "How many") { Width = 3 },
	])
	{ LabelsBeside = true })
	{ Accent = AnsiMarkup.Create(foreground: new AnsiColor.Rgb(255, 0, 0)) };

	[Test]
	public async Task APage_DrawsHintsWidthsLabelsBesideAndTheButtonsColour()
	{
		var html = BlockLayout.Build(Styled, 40).Render(MarkupFormat.Html, Registry);

		await Assert.That(html).Contains("<form class=\"ms-form ms-form-beside\" data-form=\"9c1d\">");
		await Assert.That(html).Contains("<input type=\"text\" name=\"f1\" style=\"max-width:calc(4ch + 1.6ch + 2px)\"></span><span class=\"ms-form-hint\">Two letters, such as LO.</span></label>");
		await Assert.That(html).Contains("name=\"f2\" style=\"max-width:calc(3ch + 1.6ch + 2px)\">");
		var button = html.IndexOf("<button", StringComparison.Ordinal);
		var colour = html.LastIndexOf("ff0000", button, StringComparison.OrdinalIgnoreCase);
		await Assert.That(colour).IsGreaterThan(html.IndexOf("name=\"f2\"", StringComparison.Ordinal))
			.Because("the colour layer opens round the button alone");
	}

	[Test]
	public async Task Pueblo_GetsAHintInItalicsAndNoWidth()
	{
		var text = BlockLayout.Relayout(BlockLayout.Build(Styled, 40), 40, new LayoutContext { Forms = true });
		var pueblo = text.Render(MarkupFormat.Pueblo, Registry);

		await Assert.That(pueblo).Contains("<input type=\"text\" name=\"f1\" size=\"40\"><br><i>Two letters, such as LO.</i><br>");
		await Assert.That(pueblo).DoesNotContain("max-width");
	}

	[Test]
	public async Task AStyledForm_SurvivesTheSerializer()
	{
		var text = BlockLayout.Build(Styled, 40);
		var back = MarkupTextSerializer.Deserialize(MarkupTextSerializer.Serialize(text, Registry), Registry);

		await Assert.That(BlockLayout.AsBlock(back)).IsEqualTo(Styled);
	}

	[Test]
	public async Task InAFrame_TheFormIsASection()
	{
		var box = new Frame(new Stack([new TextBlock(MarkupText.Plain("Apply to join")), Form]));
		var lines = Lines(box, LayoutContext.Default);

		await Assert.That(lines).Contains(line => line.Contains("Type @form 7f3a to fill it in."));
	}
}
