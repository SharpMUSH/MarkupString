using System.Collections.Immutable;
using System.Globalization;
using MarkupString.Layout;

namespace MarkupString.Html;

/// <summary>The HTML of each built-in block.</summary>
internal static partial class LayoutHtml
{
	private static KeyValuePair<Type, Action<Block, HtmlLayoutWriter>> Of<T>(BlockHtmlRenderer<T> renderer) where T : Block =>
		new(typeof(T), (block, html) => renderer((T)block, html));

	public static readonly KeyValuePair<Type, Action<Block, HtmlLayoutWriter>>[] BuiltIns =
	[
		Of<TextBlock>(Text),
		Of<Stack>((stack, html) =>
		{
			html.Write("<div class=\"ms-stack\">");
			foreach (var child in stack.Children.IsDefault ? [] : stack.Children) html.Block(child);
			html.Write("</div>");
		}),
		Of<Rule>((rule, html) => Rule(rule, "ms-rule", rule.Border, html)),
		Of<Frame>(Frame),
		Of<Flex>(Flex),
		Of<Sized>((sized, html) => html.Block(sized.Content)),
		Of<Figure>(Figure),
		Of<Fields>(Fields),
		Of<Tree>((tree, html) =>
		{
			if (tree.Layout != TreeLayout.Outline)
			{
				OrgChart(tree, html);
				return;
			}
			html.Write("<ul class=\"ms-tree ms-guide-");
			html.Write(Css((tree.Guide ?? html.Context.Theme.Guide ?? TreeGuide.Line).Name));
			html.Write("\">");
			TreeItems(tree.Items, html);
			html.Write("</ul>");
		}),
		Of<Gauge>(Gauge),
		Of<Bullets>(Bullets),
		Of<Grid>(Grid),
		Of<Table>(Table),
		Of<Aligned>((aligned, html) =>
		{
			html.Write("<div class=\"ms-aligned\" style=\"text-align:");
			html.Write(aligned.Alignment switch { Alignment.Center => "center", Alignment.Right => "right", _ => "left" });
			html.Write("\">");
			html.Block(aligned.Content, html.Context with { TextAlignment = aligned.Alignment });
			html.Write("</div>");
		}),
		Of<Bounded>((bounded, html) =>
		{
			html.Write("<div class=\"ms-bounded\" style=\"max-width:");
			html.Write(Number(Math.Max(1, bounded.Width)));
			html.Write("ch\">");
			html.Block(bounded.Content);
			html.Write("</div>");
		}),
		Of<Shaded>(Shaded),
		Of<Colored>(Colored),
		Of<Themed>(Themed),
		Of<Disclosure>((disclosure, html) =>
		{
			html.Write(disclosure.Open ? "<details class=\"ms-disclosure\" open>" : "<details class=\"ms-disclosure\">");
			html.Write("<summary class=\"ms-summary\">");
			html.Text(disclosure.Summary);
			html.Write("</summary>");
			html.Block(disclosure.Content);
			html.Write("</details>");
		}),
		Of<Card>(Card),
		Of<Stat>(Stat),
		Of<Steps>(Steps),
		Of<Gallery>(Gallery),
		Of<Timeline>(Timeline),
		Of<Crumbs>(Crumbs),
		Of<Pager>(Pager),
		Of<Tabs>(Tabs),
		Of<Chart>(Chart),
		Of<Graph>(Graph),
		Of<Areas>(Areas),
		Of<Video>(Video),
		Of<Styled>(Styled),
		// A page fills in every form.
		Of<Fillable>((fillable, html) =>
		{
			var buffer = new System.Buffers.ArrayBufferWriter<char>();
			var (open, close) = fillable.Accent is { } accent ? Layer(accent, html) : (string.Empty, string.Empty);
			FormHtml.Write(fillable.Form, buffer, pueblo: false, open, close);
			html.Write(new string(buffer.WrittenSpan));
		}),
		// A page follows every link.
		Of<Linked>((linked, html) => html.Block(linked.Content)),
		Of<Pictured>((pictured, html) =>
		{
			if (pictured.Shown(PictureReader(html), html.Width) is { } shown) html.Block(shown);
		}),
	];

	/// <summary>
	/// The reader a page is, for a <see cref="Pictured"/>: one that draws every picture it may load, as a picture in its
	/// own right, wherever the layout puts it.
	/// </summary>
	private static LayoutContext PictureReader(HtmlLayoutWriter html) =>
		html.Context with { Linear = false, OpensDisclosures = true, Links = true, Pictures = (image, columns) => html.AllowsImage(image.Source) ? new PictureCells(Math.Max(1, columns), 1) : null };

	/// <summary>
	/// A card as a panel: title, body and footer in rows of their own. A background is the layer's own opening and closing
	/// round the panel, so the panel takes its colour (<c>currentColor</c>) for its tint and resets its text inside.
	/// </summary>
	private static void Card(Card card, HtmlLayoutWriter html)
	{
		var (open, close) = card.Background is { } background ? Layer(background, html) : (string.Empty, string.Empty);
		var tinted = open.Length > 0 || close.Length > 0;
		var backdrop = card.Backdrop is { Length: > 0 } source && html.AllowsImage(source) ? source : null;
		html.Write(open);
		html.Write(tinted ? "<section class=\"ms-card ms-card-tinted" : "<section class=\"ms-card");
		if (backdrop is not null) html.Write(" ms-backdropped");
		html.Write("\">");
		Backdrop(backdrop, html);
		html.Write("<div class=\"ms-card-inner\">");
		if (card.Title is { } title && title.ToPlainText().Trim().Length > 0)
		{
			html.Write("<div class=\"ms-card-title\">");
			html.Text(title);
			html.Write("</div>");
		}
		html.Write("<div class=\"ms-card-body\">");
		html.Block(card.Body);
		html.Write("</div>");
		if (card.Footer is { } footer)
		{
			html.Write("<div class=\"ms-card-footer\">");
			html.Block(footer);
			html.Write("</div>");
		}
		html.Write("</div></section>");
		html.Write(close);
	}

	/// <summary>
	/// The picture behind a card or a box: decoration, so it has no description and a screen reader skips it. The
	/// stylesheet covers the block with it and lays a veil over it, under the text.
	/// </summary>
	private static void Backdrop(string? source, HtmlLayoutWriter html)
	{
		if (source is null) return;
		html.Write("<img class=\"ms-backdrop\" src=\"");
		html.Attribute(source);
		html.Write("\" alt=\"\" aria-hidden=\"true\">");
	}

	/// <summary>
	/// A gallery as a grid of equal tiles, each picture a link to itself at full size and its caption under it. A picture
	/// the page may not load is its description.
	/// </summary>
	private static void Gallery(Gallery gallery, HtmlLayoutWriter html)
	{
		html.Write("<div class=\"ms-gallery\" style=\"--ms-tile:");
		html.Write(Number(Math.Max(1, gallery.Tile)));
		html.Write("ch;column-gap:");
		html.Write(Number(Math.Max(0, gallery.Gap)));
		html.Write("ch\">");
		foreach (var item in gallery.Items.IsDefault ? [] : gallery.Items)
		{
			html.Write("<figure class=\"ms-gallery-item\">");
			var image = item.Image;
			if (html.AllowsImage(image.Source))
			{
				html.Write("<a class=\"ms-gallery-link\" href=\"");
				html.Attribute(image.Source);
				html.Write("\" target=\"_blank\" rel=\"noopener noreferrer\"><img class=\"ms-gallery-image\" src=\"");
				html.Attribute(image.Source);
				html.Write("\" alt=\"");
				// The picture is the link's only content, so it names the link: its description, else the caption, else its address.
				html.Attribute(image.Description?.Trim() is { Length: > 0 } description ? description
					: item.Caption.ToPlainText().Trim() is { Length: > 0 } caption ? caption
					: image.Source);
				html.Write("\" loading=\"lazy\"></a>");
			}
			else
			{
				html.Write("<div class=\"ms-text\">[");
				html.Encode(image.Description?.Trim() is { Length: > 0 } description ? description : image.Source);
				html.Write("]</div>");
			}
			if (item.Caption.ToPlainText().Trim().Length > 0)
			{
				html.Write("<figcaption class=\"ms-gallery-caption\">");
				html.Text(item.Caption);
				html.Write("</figcaption>");
			}
			html.Write("</figure>");
		}
		html.Write("</div>");
	}

	/// <summary><paramref name="markup"/>'s own opening and closing in HTML, taken from how it renders round a stand-in character.</summary>
	private static (string Open, string Close) Layer(IMarkup markup, HtmlLayoutWriter html)
	{
		const string standIn = "\uE000";
		var buffer = new System.Buffers.ArrayBufferWriter<char>();
		MarkupTextRenderer.RenderFragment(MarkupText.Wrap(markup, standIn), MarkupFormat.Html, html.Registry, buffer);
		var sample = new string(buffer.WrittenSpan);
		var at = sample.IndexOf(standIn, StringComparison.Ordinal);
		return at < 0 ? (string.Empty, string.Empty) : (sample[..at], sample[(at + standIn.Length)..]);
	}

	private static void Stat(Stat stat, HtmlLayoutWriter html)
	{
		html.Write("<div class=\"ms-stat\"><div class=\"ms-stat-value\">");
		html.Text(stat.Value);
		html.Write("</div><div class=\"ms-stat-label\">");
		html.Text(stat.Label);
		html.Write("</div>");
		if (stat.Note is { } note && note.ToPlainText().Trim().Length > 0)
		{
			html.Write("<div class=\"ms-stat-note\">");
			html.Text(note);
			html.Write("</div>");
		}
		html.Write("</div>");
	}

	private static void Steps(Steps steps, HtmlLayoutWriter html)
	{
		html.Write(steps.Vertical ? "<ol class=\"ms-steps ms-steps-vertical\">" : "<ol class=\"ms-steps\">");
		var items = steps.Items.IsDefault ? [] : steps.Items;
		for (var i = 0; i < items.Length; i++)
		{
			var state = steps.State(i);
			html.Write(state switch
			{
				StepState.Done => "<li class=\"ms-step ms-step-done\"><span class=\"ms-step-mark\" aria-hidden=\"true\"></span><span class=\"ms-step-name\"><span class=\"ms-unseen\">Done: </span>",
				StepState.Current => "<li class=\"ms-step ms-step-current\" aria-current=\"step\"><span class=\"ms-step-mark\" aria-hidden=\"true\"></span><span class=\"ms-step-name\">",
				_ => "<li class=\"ms-step\"><span class=\"ms-step-mark\" aria-hidden=\"true\"></span><span class=\"ms-step-name\">",
			});
			html.Text(items[i]);
			html.Write("</span></li>");
		}
		html.Write("</ol>");
	}

	private static void Timeline(Timeline timeline, HtmlLayoutWriter html)
	{
		html.Write("<ol class=\"ms-timeline ms-timeline-");
		html.Write(timeline.Layout.ToString().ToLowerInvariant());
		html.Write(timeline.Dates == TimelineDates.Above ? " ms-dates-above\">" : "\">");
		foreach (var entry in timeline.Entries.IsDefault ? [] : timeline.Entries)
		{
			html.Write("<li class=\"ms-moment\"><span class=\"ms-when\">");
			html.Text(entry.When);
			html.Write("</span><div class=\"ms-entry\">");
			html.Block(entry.Entry);
			html.Write("</div></li>");
		}
		html.Write("</ol>");
	}

	private static void Crumbs(Crumbs crumbs, HtmlLayoutWriter html)
	{
		html.Write("<nav class=\"ms-crumbs\" aria-label=\"Breadcrumb\"><ol>");
		var items = crumbs.Items.IsDefault ? [] : crumbs.Items;
		for (var i = 0; i < items.Length; i++)
		{
			html.Write(i == items.Length - 1 ? "<li class=\"ms-crumb ms-crumb-current\" aria-current=\"page\">" : "<li class=\"ms-crumb\">");
			html.Text(items[i]);
			html.Write("</li>");
		}
		html.Write("</ol></nav>");
	}

	private static void Pager(Pager pager, HtmlLayoutWriter html)
	{
		html.Write("<nav class=\"ms-pager\" aria-label=\"Pages\">");
		PagerPart("ms-pager-previous", pager.Previous, html);
		PagerPart("ms-pager-count", pager.Count, html);
		PagerPart("ms-pager-next", pager.Next, html);
		html.Write("</nav>");
	}

	private static void PagerPart(string css, MarkupText? part, HtmlLayoutWriter html)
	{
		html.Write("<span class=\"");
		html.Write(css);
		html.Write("\">");
		if (part is { } text) html.Text(text);
		html.Write("</span>");
	}

	/// <summary>
	/// Tabs that switch with no script: for each pane a radio button, its label and the pane, which the stylesheet
	/// shows after the checked button's label and moves below every label. The group's name comes from what it holds
	/// and its place among the tabs in this render, so the same layout drawn twice in one document gets two groups.
	/// </summary>
	private static void Tabs(Tabs tabs, HtmlLayoutWriter html)
	{
		var panes = tabs.Panes.IsDefault ? [] : tabs.Panes;
		if (panes.IsEmpty)
		{
			if (tabs.Otherwise is { } otherwise) html.Block(otherwise);
			return;
		}
		var group = "ms-tabs-" + TabGroup(panes).ToString("x8", CultureInfo.InvariantCulture);
		var drawn = html.TabsDrawn++;
		if (drawn > 0) group += "-t" + Number(drawn);
		var selected = Math.Clamp(tabs.Selected, 0, panes.Length - 1);
		html.Write("<div class=\"ms-tabs\">");
		for (var i = 0; i < panes.Length; i++)
		{
			var id = group + "-" + Number(i);
			html.Write("<input type=\"radio\" class=\"ms-tab-input\" name=\"");
			html.Write(group);
			html.Write("\" id=\"");
			html.Write(id);
			html.Write(i == selected ? "\" checked>" : "\">");
			html.Write("<label class=\"ms-tab\" for=\"");
			html.Write(id);
			html.Write("\">");
			html.Text(panes[i].Label);
			html.Write("</label><div class=\"ms-tab-panel\">");
			html.Block(panes[i].Content);
			html.Write("</div>");
		}
		html.Write("</div>");
	}

	/// <summary>A number for a tab group that depends only on its labels and panes' text (FNV-1a), the same in every process.</summary>
	private static uint TabGroup(ImmutableArray<TabPane> panes)
	{
		var hash = 2166136261u;
		foreach (var pane in panes)
		{
			foreach (var c in pane.Label.ToPlainText() + "\u0001" + BlockLayout.Build(pane.Content, 40).ToPlainText() + "\u0002")
			{
				hash ^= c;
				hash *= 16777619u;
			}
		}
		return hash;
	}

	private static void Text(TextBlock text, HtmlLayoutWriter html)
	{
		html.Write("<div class=\"ms-text\"");
		if (text.Alignment is { } alignment and not (Alignment.Left or Alignment.Full or Alignment.Paragraph))
		{
			html.Write(" style=\"text-align:");
			html.Write(alignment == Alignment.Center ? "center" : "right");
			html.Write("\"");
		}
		html.Write(">");
		html.Text(text.Content);
		html.Write("</div>");
	}

	private static void Frame(Frame frame, HtmlLayoutWriter html)
	{
		var border = BorderOf(frame.Border, html);
		// A box with no border but a left side (a bar down a callout) draws that side as a bar in the side's own colour.
		var side = border.Name == BorderStyle.None.Name && border.Left.ToPlainText().Trim().Length > 0;
		if (side)
		{
			html.Write("<div class=\"ms-sided\"><span class=\"ms-side\">");
			SideBar(border.Left, html);
			html.Write("</span>");
		}
		// A background is the layer's own opening and closing round the box, as round a card.
		var (open, close) = frame.Background is { } background ? Layer(background, html) : (string.Empty, string.Empty);
		html.Write(open);
		FrameBox(frame, border, html, tinted: open.Length > 0 || close.Length > 0);
		html.Write(close);
		if (side) html.Write("</div>");
	}

	/// <summary>
	/// A bar in place of <paramref name="side"/>'s glyph, inside the markup the side carries, so it takes the side's colour.
	/// </summary>
	private static void SideBar(MarkupText side, HtmlLayoutWriter html)
	{
		const string bar = "<span class=\"ms-side-bar\"></span>";
		var buffer = new System.Buffers.ArrayBufferWriter<char>();
		MarkupTextRenderer.RenderFragment(side, MarkupFormat.Html, html.Registry, buffer);
		var rendered = new string(buffer.WrittenSpan);
		var encoded = new System.Buffers.ArrayBufferWriter<char>();
		MarkupTextRenderer.EncodeText(side.ToPlainText(), TextEncoding.Html, encoded);
		var glyph = new string(encoded.WrittenSpan);
		var at = rendered.IndexOf(glyph, StringComparison.Ordinal);
		html.Write(at < 0 ? bar : rendered[..at] + bar + rendered[(at + glyph.Length)..]);
	}

	private static void FrameBox(Frame frame, BorderStyle border, HtmlLayoutWriter html, bool tinted = false)
	{
		var children = Pictured.Sections(frame.Body is Stack { Children.IsDefault: false } body ? body.Children : [frame.Body], PictureReader(html), html.Width).ToList();
		var sectioned = Sectioned(border, children, html);
		html.Write("<fieldset class=\"ms-box ms-border-");
		html.Write(Css(border.Name));
		if (sectioned) html.Write(" ms-sectioned");
		// A border whose sides were taken away keeps its lines above, below and between.
		if (border.Name != BorderStyle.None.Name && !HasSides(border)) html.Write(" ms-open");
		if (tinted) html.Write(" ms-box-tinted");
		// A box round nothing but a picture fits it: no padding, and no wider than the picture.
		if (frame.Body is Figure { Float: FigureFloat.None, Beside: null } figure && html.AllowsImage(figure.Image.Source))
			html.Write(" ms-box-picture");
		var backdrop = frame.Backdrop is { Length: > 0 } source && html.AllowsImage(source) ? source : null;
		if (backdrop is not null) html.Write(" ms-backdropped");
		html.Write("\"");
		if (frame.Padding != 1)
		{
			html.Write(" style=\"--ms-pad:");
			html.Write(Number(Math.Max(0, frame.Padding)));
			html.Write("ch\"");
		}
		html.Write(">");
		var top = Titles(frame.Title, frame.TitleAlignment, frame.Titles);
		if (top.Count > 1)
		{
			// Several titles share the top edge: the legend spans it and draws the line between them.
			html.Write("<legend class=\"ms-box-title ms-titles ms-border-");
			html.Write(Css(BorderOf(frame.Border, html).Name));
			html.Write("\">");
			EdgeTitles(top, html);
			html.Write("</legend>");
		}
		else if (top.Count == 1)
		{
			html.Write("<legend class=\"ms-box-title\"");
			Align(top[0].Side, html);
			html.Write(">");
			html.Text(top[0].Text);
			html.Write("</legend>");
		}
		if (sectioned) Sections(children, border, html);
		else
			foreach (var child in children)
			{
				if (child is Rule divider) Rule(divider, "ms-divider", divider.Border ?? frame.Border, html);
				else if (child is Flex row && DrawsPanes(row, border))
					Flex(row, html, border);
				else html.Block(child);
			}
		var bottom = Titles(null, Alignment.Center, frame.BottomTitles);
		if (bottom.Count > 0)
		{
			// The bottom edge, drawn as a line with its titles in place of the box's own bottom border.
			html.Write("<div class=\"ms-box-bottom ms-titles ms-border-");
			html.Write(Css(BorderOf(frame.Border, html).Name));
			html.Write("\">");
			EdgeTitles(bottom, html);
			html.Write("</div>");
		}
		// After the legend, which a box's first child must be; the stylesheet lays it behind everything else.
		Backdrop(backdrop, html);
		html.Write("</fieldset>");
	}

	/// <summary>Whether <paramref name="border"/> has a line down its sides.</summary>
	private static bool HasSides(BorderStyle border) => border.Left.Length > 0 || border.Right.Length > 0;

	/// <summary>
	/// Whether <paramref name="row"/> is drawn as panes, as the text draws it: joined, side by side, and in a frame whose
	/// sides can be the lines between them.
	/// </summary>
	private static bool DrawsPanes(Flex row, BorderStyle border) =>
		row is { Join: true, Vertical: false } && border.Name != BorderStyle.None.Name && HasSides(border);

	/// <summary>
	/// Whether a box in <paramref name="border"/> is drawn as sections: a double line cannot cross another, so the box
	/// draws its outer line and each run of content between its dividers, and each pane of a joined row, frames itself
	/// with the inner one. Where two frames meet, their lines and the gap between them make the divider. Only where every
	/// divider and pane is drawn in that same line.
	/// </summary>
	private static bool Sectioned(BorderStyle border, IEnumerable<Block> children, HtmlLayoutWriter html) =>
		border.Name == BorderStyle.Double.Name && children.All(child => child switch
		{
			Rule rule => BorderOf(rule.Border ?? border, html).Name == border.Name,
			Flex row when DrawsPanes(row, border) => (row.Items.IsDefault ? [] : row.Items)
				.All(item => Layout.Flex.SizeOf(item).Content is not Stack { Children.IsDefault: false } stack
					|| stack.Children.All(inner => inner is not Rule rule || BorderOf(rule.Border ?? border, html).Name == border.Name)),
			_ => true,
		});

	/// <summary>
	/// <paramref name="children"/> of a sectioned box or pane: each run of content between dividers in a section of its
	/// own, the dividers between them, and a joined row as panes that are sectioned the same way.
	/// </summary>
	private static void Sections(IEnumerable<Block> children, BorderStyle border, HtmlLayoutWriter html)
	{
		var open = false;
		foreach (var child in children)
		{
			var panes = child is Flex joined && DrawsPanes(joined, border);
			var content = child is not Layout.Rule && !panes;
			if (content && !open) html.Write("<div class=\"ms-section\">");
			if (!content && open) html.Write("</div>");
			open = content;
			if (child is Rule divider) Rule(divider, "ms-divider", divider.Border ?? border, html);
			else if (panes) Flex((Flex)child, html, border, sectioned: true);
			else html.Block(child);
		}
		if (open) html.Write("</div>");
	}

	/// <summary><paramref name="title"/> at <paramref name="alignment"/>, then <paramref name="more"/>; the empty ones left out.</summary>
	private static List<EdgeTitle> Titles(MarkupText? title, Alignment alignment, ImmutableArray<EdgeTitle> more)
	{
		var titles = new List<EdgeTitle>();
		if (title is { Length: > 0 }) titles.Add(new EdgeTitle(title, alignment));
		titles.AddRange((more.IsDefault ? [] : more).Where(extra => extra is { Text.Length: > 0 }));
		return titles;
	}

	private static Alignment Side(Alignment side) => side is Alignment.Left or Alignment.Right ? side : Alignment.Center;

	/// <summary>
	/// The titles in place along an edge: left ones against the start, middle ones centred, right ones against the end,
	/// a short line between neighbours on a side and a stretching line between the sides. A terminal leaves out what does
	/// not fit; a page wraps it instead.
	/// </summary>
	private static void EdgeTitles(List<EdgeTitle> titles, HtmlLayoutWriter html)
	{
		var groups = new[] { Alignment.Left, Alignment.Center, Alignment.Right }
			.Select(side => (Side: side, Titles: titles.Where(title => Side(title.Side) == side).ToList()))
			.Where(group => group.Titles.Count > 0)
			.ToList();
		html.Write(groups[0].Side == Alignment.Left ? "<span class=\"ms-line ms-end\"></span>" : "<span class=\"ms-line\"></span>");
		for (var g = 0; g < groups.Count; g++)
		{
			if (g > 0) html.Write("<span class=\"ms-line\"></span>");
			for (var t = 0; t < groups[g].Titles.Count; t++)
			{
				if (t > 0) html.Write("<span class=\"ms-line ms-end\"></span>");
				html.Write("<span class=\"ms-rule-title\">");
				html.Text(groups[g].Titles[t].Text);
				html.Write("</span>");
			}
		}
		html.Write(groups[^1].Side == Alignment.Right ? "<span class=\"ms-line ms-end\"></span>" : "<span class=\"ms-line\"></span>");
	}

	private static BorderStyle BorderOf(BorderStyle? border, HtmlLayoutWriter html) => border ?? html.Context.Theme.Border ?? BorderStyle.Single;

	private static void Rule(Rule rule, string kind, BorderStyle? border, HtmlLayoutWriter html)
	{
		var titles = Titles(rule.Title, rule.TitleAlignment, rule.Titles);
		html.Write("<div class=\"");
		html.Write(kind);
		if (titles.Count > 1) html.Write(" ms-titles");
		html.Write(" ms-border-");
		html.Write(Css(BorderOf(border, html).Name));
		html.Write("\" role=\"separator\"");
		if (titles.Count > 1)
		{
			html.Write(">");
			EdgeTitles(titles, html);
		}
		else
		{
			Align(titles.Count == 1 ? titles[0].Side : rule.TitleAlignment, html);
			html.Write(">");
			if (titles.Count == 1)
			{
				html.Write("<span class=\"ms-rule-title\">");
				html.Text(titles[0].Text);
				html.Write("</span>");
			}
		}
		html.Write("</div>");
	}

	private static void Flex(Flex flex, HtmlLayoutWriter html) => Flex(flex, html, null);

	/// <summary>
	/// <paramref name="flex"/>; given the border of the frame it is joined to, as panes sharing that frame's edges,
	/// a pane's rules drawn as dividers in that border.
	/// </summary>
	private static void Flex(Flex flex, HtmlLayoutWriter html, BorderStyle? frame, bool sectioned = false)
	{
		var items = flex.Items.IsDefault ? [] : flex.Items;
		var spacing = flex.Separator is { } separator ? separator.DisplayWidth : Math.Max(0, flex.Gap);
		var reserved = flex.Vertical ? 0 : spacing * Math.Max(0, items.Length - 1);
		html.Write("<div class=\"ms-flex");
		if (flex.Separator is not null) html.Write(" ms-divided");
		if (flex.Vertical) html.Write(" ms-vertical");
		if (flex.Wrap) html.Write(" ms-wrap");
		if (frame is not null) html.Write(" ms-joined");
		html.Write("\" style=\"column-gap:");
		html.Write(Number(spacing));
		html.Write("ch");
		if (flex.Justify != FlexJustify.Start)
		{
			html.Write(";justify-content:");
			html.Write(flex.Justify switch
			{
				FlexJustify.End => "flex-end",
				FlexJustify.Center => "center",
				_ => "space-between",
			});
		}
		if (flex.Align != FlexAlign.Start)
		{
			html.Write(";align-items:");
			html.Write(flex.Align == FlexAlign.Center ? "center" : "flex-end");
		}
		html.Write("\">");

		// As in a terminal, a row with an item of no set width gives all its spare width to those items.
		var hasAuto = items.Any(block => Layout.Flex.SizeOf(block).Basis.Kind == BlockSizeKind.Auto);
		foreach (var block in items)
		{
			// Each item asks for its terminal width and grows to fill its row, so items that do not fit
			// side by side wrap onto rows of their own. Spare width is left alone only when the layout
			// asked for it to be placed somewhere.
			var item = Layout.Flex.SizeOf(block);
			// A Bounded item keeps its width, as in a terminal: the spare goes after it, not into it. So
			// does an item with a set width beside one without: the spare goes to the one without.
			var grow = item.Basis.Kind == BlockSizeKind.Auto ? Math.Max(1, item.Grow)
				: hasAuto ? 0
				: block is not Bounded && flex.Justify == FlexJustify.Start ? Math.Max(1, item.Grow)
				: item.Grow;
			html.Write("<div class=\"ms-item\" style=\"flex:");
			html.Write(Number(grow));
			html.Write(" 1 ");
			html.Write(item.Basis.Kind switch
			{
				BlockSizeKind.Cells => Number(item.Basis.Value) + "ch",
				BlockSizeKind.Percent when reserved > 0 && item.Basis.Value > 0 =>
					"calc(" + Number(item.Basis.Value) + "% - " + Decimal(reserved * item.Basis.Value / 100.0) + "ch)",
				BlockSizeKind.Percent => Number(item.Basis.Value) + "%",
				_ => item.Min > 1 ? Number(item.Min) + "ch" : "0",
			});
			html.Write("\">");
			if (frame is not null && sectioned) Sections(item.Content is Stack { Children.IsDefault: false } pane ? pane.Children : [item.Content], frame, html);
			else if (frame is not null) Pane(item.Content, frame, html);
			else html.Block(item.Content);
			html.Write("</div>");
		}
		html.Write("</div>");
	}

	/// <summary>A pane of a joined row: its own rules drawn as dividers that meet its sides, as a frame's do.</summary>
	private static void Pane(Block content, BorderStyle frame, HtmlLayoutWriter html)
	{
		if (content is not Stack { Children.IsDefault: false } stack || !stack.Children.Any(child => child is Rule))
		{
			html.Block(content);
			return;
		}
		html.Write("<div class=\"ms-stack\">");
		foreach (var child in stack.Children)
		{
			if (child is Rule divider) Rule(divider, "ms-divider", divider.Border ?? frame, html);
			else html.Block(child);
		}
		html.Write("</div>");
	}

	/// <summary>The widest line of <paramref name="art"/> in cells, or 0 for none.</summary>
	private static int ArtColumns(MarkupText art) =>
		art.Length == 0 ? 0 : art.Split("\n").Max(line => line.DisplayWidth);

	/// <summary>How many lines <paramref name="art"/> has.</summary>
	private static int ArtRows(MarkupText art) => art.Split("\n").Length;

	private static void Figure(Figure figure, HtmlLayoutWriter html)
	{
		html.Write("<div class=\"ms-figure ms-float-");
		html.Write(figure.Float.ToString().ToLowerInvariant());
		html.Write("\">");

		var image = figure.Image;
		if (html.AllowsImage(image.Source))
		{
			html.Write("<img class=\"ms-figure-image\" src=\"");
			html.Attribute(image.Source);
			html.Write("\" alt=\"");
			html.Attribute(image.Description ?? string.Empty);
			html.Write("\"");
			if (image.Width is { } width)
			{
				html.Write(" width=\"");
				html.Write(Number(width));
				html.Write("\"");
			}
			if (image.Height is { } height)
			{
				html.Write(" height=\"");
				html.Write(Number(height));
				html.Write("\"");
			}
			if (image is { Width: null, Height: null } && ArtColumns(figure.Art) is > 0 and var columns)
			{
				// Kept to its art's cells, the area a terminal draws it in, rather than the picture's own size:
				// as wide as the art, no taller than its lines, and shrunk to fit without stretching.
				html.Write(" style=\"width:");
				html.Write(Number(columns));
				html.Write("ch;max-height:");
				html.Write(Number(ArtRows(figure.Art)));
				html.Write("lh;object-fit:contain;object-position:");
				html.Write(figure.Float switch { FigureFloat.Left => "left", FigureFloat.Right => "right", _ => "center" });
				html.Write(" top\"");
			}
			html.Write(">");
		}
		else if (figure.Art.Length > 0)
		{
			html.Write("<pre class=\"ms-figure-art\" role=\"img\" aria-label=\"");
			html.Attribute(image.Description ?? string.Empty);
			html.Write("\">");
			html.Text(figure.Art);
			html.Write("</pre>");
		}
		else if (image.Description is { Length: > 0 } description)
		{
			html.Write("<div class=\"ms-text\">[");
			html.Encode(description);
			html.Write("]</div>");
		}

		if (figure.Beside is { } beside) html.Block(beside);
		html.Write("</div>");
	}

	private static void Fields(Fields fields, HtmlLayoutWriter html)
	{
		var all = fields.Items.IsDefault ? [] : fields.Items;
		var separator = fields.Separator ?? html.Context.Theme.FieldSeparator ?? LayoutTheme.Defaults.FieldSeparator!;
		if (fields.Columns > 1 && all.Length > 1)
		{
			// The same dealing as the terminal's, as a row that wraps: a column per item.
			var per = (all.Length + Math.Min(fields.Columns, all.Length) - 1) / Math.Min(fields.Columns, all.Length);
			html.Write("<div class=\"ms-flex\" style=\"column-gap:");
			html.Write(Number(Math.Max(0, fields.Gap)));
			html.Write("ch\">");
			foreach (var chunk in all.Chunk(per))
			{
				html.Write("<div class=\"ms-item\" style=\"flex:1 1 ");
				html.Write(Number(chunk.Max(field => field.Label.DisplayWidth) + separator.DisplayWidth + 10));
				html.Write("ch\">");
				FieldList(chunk, fields, separator, html);
				html.Write("</div>");
			}
			html.Write("</div>");
			return;
		}
		FieldList(all.AsSpan(), fields, separator, html);
	}

	/// <summary>
	/// The fields as a definition list. The separator is kept after each label, trimmed, unless a
	/// leader draws a dotted line to the value instead.
	/// </summary>
	private static void FieldList(ReadOnlySpan<Field> items, Fields fields, MarkupText separator, HtmlLayoutWriter html)
	{
		var leader = fields.Leader is { Length: > 0 };
		html.Write("<dl class=\"ms-fields");
		if (fields.LabelAlignment == Alignment.Right) html.Write(" ms-label-right");
		if (leader) html.Write(" ms-leader");
		if (fields.Striped) html.Write(" ms-striped");
		html.Write("\">");
		var head = separator.Trim(TrimType.TrimEnd);
		foreach (var field in items)
		{
			html.Write("<div class=\"ms-field\"><dt class=\"ms-field-label\">");
			if (field.Label.Length > 0)
			{
				html.Text(field.Label);
				if (!leader) html.Text(head);
			}
			html.Write("</dt><dd class=\"ms-field-value\">");
			html.Block(field.Value);
			html.Write("</dd></div>");
		}
		html.Write("</dl>");
	}

	private static void TreeItems(ImmutableArray<TreeItem> items, HtmlLayoutWriter html)
	{
		if (items.IsDefault) return;
		foreach (var item in items)
		{
			html.Write("<li class=\"ms-tree-item\">");
			html.Block(item.Content);
			if (!item.Children.IsDefaultOrEmpty)
			{
				html.Write("<ul class=\"ms-tree-branch\">");
				TreeItems(item.Children, html);
				html.Write("</ul>");
			}
			html.Write("</li>");
		}
	}

	private static void Gauge(Gauge gauge, HtmlLayoutWriter html)
	{
		var maximum = gauge.Maximum > 0 ? gauge.Maximum : 0;
		var value = double.IsFinite(gauge.Value) ? Math.Clamp(gauge.Value, 0, maximum) : 0;
		html.Write("<div class=\"ms-gauge\">");
		if (gauge.Label is { Length: > 0 } label)
		{
			html.Write("<span class=\"ms-gauge-label\">");
			html.Text(label);
			html.Write("</span>");
		}
		if (gauge.Gradient is { IsEmpty: false } gradient)
		{
			GaugeBar(gauge, gradient, maximum, value, html);
		}
		else
		{
			html.Write("<meter min=\"0\" max=\"");
			html.Write(Decimal(maximum));
			html.Write("\" value=\"");
			html.Write(Decimal(value));
			html.Write("\"");
			BarWidth(gauge, html);
			html.Write("></meter>");
		}
		var figures = gauge.Show switch
		{
			GaugeShow.Value => $"{Decimal(gauge.Value)}/{Decimal(gauge.Maximum)}",
			GaugeShow.Percent => Decimal(Math.Round(gauge.Maximum > 0 ? gauge.Value / gauge.Maximum * 100 : 0)) + "%",
			_ => null,
		};
		if (figures is not null)
		{
			html.Write("<span class=\"ms-gauge-value\">");
			html.Encode(figures);
			html.Write("</span>");
		}
		html.Write("</div>");
	}

	private static void BarWidth(Gauge gauge, HtmlLayoutWriter html)
	{
		if (gauge.BarWidth <= 0) return;
		html.Write(" style=\"flex:0 1 ");
		html.Write(Number(gauge.BarWidth));
		html.Write("ch\"");
	}

	/// <summary>
	/// A shaded gauge: a bar with a filled part, since a <c>&lt;meter&gt;</c> cannot be given a gradient
	/// from an inline style. Shaded by cell, the gradient spans the whole bar and the filled part shows
	/// as much of it as the value reaches; shaded by value, the filled part is one colour.
	/// </summary>
	private static void GaugeBar(Gauge gauge, ColorGradient gradient, double maximum, double value, HtmlLayoutWriter html)
	{
		var ratio = maximum > 0 ? value / maximum : 0;
		html.Write("<div class=\"ms-gauge-bar\" role=\"meter\" aria-valuemin=\"0\" aria-valuemax=\"");
		html.Write(Decimal(maximum));
		html.Write("\" aria-valuenow=\"");
		html.Write(Decimal(value));
		html.Write("\"");
		BarWidth(gauge, html);
		var toned = gauge.Shade != GaugeShade.Value && gradient.HasRoles;
		html.Write(toned ? "><div class=\"ms-gauge-fill ms-toned\" style=\"width:" : "><div class=\"ms-gauge-fill\" style=\"width:");
		html.Write(Decimal(Math.Round(ratio * 100, 2)));
		html.Write("%;");
		if (gauge.Shade == GaugeShade.Value)
		{
			html.Write("background-color:");
			html.Write(gradient.At(ratio).ToHex());
		}
		else if (ratio > 0)
		{
			html.Write("background-image:");
			html.Write(gradient.ToCss(9));
			// A theme colour's var() would leave the declaration invalid, not dropped, in a browser that cannot blend in
			// the space; the stylesheet puts it in place only where it can (as for a shaded block).
			html.Write(toned ? ";--ms-shade-toned:" : ";background-image:");
			html.Write(gradient.ToCss());
			html.Write(";background-size:");
			html.Write(Decimal(Math.Round(100 / ratio, 2)));
			html.Write("% 100%");
		}
		html.Write("\"></div></div>");
	}

	private static void Bullets(Bullets bullets, HtmlLayoutWriter html)
	{
		var ordered = bullets.Ordered;
		html.Write(ordered ? "<ol" : "<ul");
		html.Write(" class=\"ms-bullets ms-bullet-");
		html.Write(bullets.Style.ToString().ToLowerInvariant());
		html.Write("\"");
		if (ordered)
		{
			html.Write(" type=\"");
			html.Write(bullets.Style switch { BulletStyle.Alpha => "a", BulletStyle.Roman => "i", _ => "1" });
			html.Write("\"");
			if (bullets.Start != 1)
			{
				html.Write(" start=\"");
				html.Write(Number(bullets.Start));
				html.Write("\"");
			}
		}
		html.Write(">");
		foreach (var item in bullets.Items.IsDefault ? [] : bullets.Items)
		{
			html.Write("<li class=\"ms-bullet-item\">");
			if (bullets.Style == BulletStyle.Custom && bullets.Marker is { Length: > 0 } marker)
			{
				// A marker of the game's own is text, not CSS, so it keeps its colour and needs no escaping into a stylesheet.
				html.Write("<span class=\"ms-marker\" aria-hidden=\"true\">");
				html.Text(marker);
				html.Write("</span>");
			}
			html.Block(item);
			html.Write("</li>");
		}
		html.Write(ordered ? "</ol>" : "</ul>");
	}

	private static void Grid(Grid grid, HtmlLayoutWriter html)
	{
		html.Write("<ul class=\"ms-grid");
		html.Write(grid.Across ? "\" style=\"grid-template-columns:repeat(auto-fill,minmax(" : " ms-down\" style=\"columns:");
		var cell = grid.Items.IsDefaultOrEmpty ? 1 : Math.Max(1, grid.Items.Max(item => item.DisplayWidth));
		html.Write(Number(cell));
		html.Write(grid.Across ? "ch,1fr));column-gap:" : "ch;column-gap:");
		html.Write(Number(Math.Max(0, grid.Gap)));
		html.Write("ch\">");
		foreach (var item in grid.Items.IsDefault ? [] : grid.Items)
		{
			html.Write("<li class=\"ms-grid-item\">");
			html.Text(item);
			html.Write("</li>");
		}
		html.Write("</ul>");
	}

	private static void Table(Table table, HtmlLayoutWriter html)
	{
		var columns = table.Columns.IsDefault ? [] : table.Columns;
		var fills = table.FillsWidth;
		var sorted = table.SortedBy is > 0 and var by && by <= columns.Length ? by - 1 : -1;
		var rows = sorted >= 0 ? SortRows(table, sorted).ToList() : table.Rows.IsDefault ? [] : table.Rows.ToList();
		var sets = Math.Clamp(table.Sets, 1, Math.Max(1, rows.Count));
		html.Write("<div class=\"ms-table-wrap");
		if (sets > 1)
		{
			// A table for each set, each under the headings; the sets wrap under one another when the page is narrow.
			// Sorting and filtering read the rows of every set and share them out again.
			html.Write(" ms-sets\" style=\"--ms-set-width:");
			html.Write(Number(Math.Max(1, (table with { Sets = 1 }).Measure(html.Context, html.Width).Natural)));
			html.Write("ch");
		}
		html.Write("\">");
		// The status says how many rows a filter leaves, so a reader knows when it leaves none.
		if (table.Filterable) html.Write("<input type=\"search\" class=\"ms-filter\" placeholder=\"Filter\" aria-label=\"Filter rows\"><span class=\"ms-filter-status\" role=\"status\"></span>");
		var each = (rows.Count + sets - 1) / sets;
		for (var set = 0; set < sets; set++)
			TableSet(table, columns, fills, sorted, rows.Skip(set * each).Take(each), html);
		html.Write("</div>");
	}

	private static void TableSet(Table table, ImmutableArray<TableColumn> columns, bool fills, int sorted, IEnumerable<ImmutableArray<Block>> rows, HtmlLayoutWriter html)
	{
		html.Write("<table class=\"ms-table");
		if (table.Striped) html.Write(" ms-striped");
		if (fills) html.Write(" ms-fill");
		if (table.Sortable) html.Write(" ms-sortable");
		if (table.Filterable) html.Write(" ms-filterable");
		html.Write("\">");
		if (fills) Proportions(columns, table.ColumnWidths(html.Context, html.Width), html);
		html.Write("<thead><tr>");
		for (var c = 0; c < columns.Length; c++)
		{
			var column = columns[c];
			html.Write("<th scope=\"col\"");
			Cell(column, html);
			if (table.Sortable)
			{
				html.Write(" aria-sort=\"");
				html.Write(c != sorted ? "none" : table.Descending ? "descending" : "ascending");
				html.Write("\"><button type=\"button\" class=\"ms-sort\">");
				html.Text(column.Header);
				html.Write("</button></th>");
				continue;
			}
			html.Write(">");
			html.Text(column.Header);
			html.Write("</th>");
		}
		html.Write("</tr></thead><tbody>");
		foreach (var row in rows)
		{
			html.Write("<tr>");
			for (var c = 0; c < columns.Length; c++)
			{
				html.Write("<td");
				Cell(columns[c], html);
				html.Write(">");
				if (!row.IsDefault && c < row.Length) html.Block(row[c]);
				html.Write("</td>");
			}
			html.Write("</tr>");
		}
		html.Write("</tbody></table>");
	}

	/// <summary>
	/// A cell's alignment and its classes: <c>ms-p2</c>/<c>ms-p3</c> for a column that may be left out on
	/// a narrow page, <c>ms-nowrap</c> for one whose cells stay on one line.
	/// </summary>
	private static void Cell(TableColumn column, HtmlLayoutWriter html)
	{
		if (column.Priority >= 2 || !column.Wrap)
		{
			html.Write(" class=\"");
			if (column.Priority >= 2)
			{
				html.Write("ms-p");
				html.Write(Number(Math.Min(column.Priority, 3)));
				if (!column.Wrap) html.Write(" ");
			}
			if (!column.Wrap) html.Write("ms-nowrap");
			html.Write("\"");
		}
		if (column.Alignment is Alignment.Right or Alignment.Center)
		{
			html.Write(" style=\"text-align:");
			html.Write(column.Alignment == Alignment.Right ? "right" : "center");
			html.Write("\"");
		}
	}

	/// <summary>
	/// A filling table's column widths. A column that does not grow keeps the cells the text layout gives it, in
	/// <c>ch</c> with its padding, so a value that fits on one line in a terminal fits on one line on the page. A
	/// growing column takes the rest of the table, so a page narrower than the layout squeezes it and leaves the
	/// others whole; several share the rest in the proportions the text layout draws them at. A column the text layout
	/// leaves out, or a table it draws as cards, gets no width. Where a narrow page hides the less important columns,
	/// <see cref="LayoutCss"/> lets the rest share the width as the browser sees fit, so a hidden column's share is
	/// not left empty.
	/// </summary>
	/// <remarks>
	/// A cell's padding (<c>1ch</c> each side) is inside the width a browser gives its column, and a table of
	/// <c>n</c> columns has <c>n</c> paddings where its text has <c>n - 1</c> gaps: the two cells that makes over the
	/// table's width come out of the growing columns. A browser meets a share of the table before a width in
	/// <c>ch</c>, so a lone growing column has no width of its own, and shares are rounded down: a share too wide
	/// takes cells from a column whose text then wraps.
	/// </remarks>
	private static void Proportions(ImmutableArray<TableColumn> columns, ImmutableArray<int> widths, HtmlLayoutWriter html)
	{
		var shown = Enumerable.Range(0, widths.Length).Where(c => widths[c] > 0).ToList();
		if (shown.Count == 0) return;
		// A table that fills with no column named to grow shares the width among them all.
		var even = !columns.Any(column => column.Grow > 0);
		bool Grows(int c) => c < columns.Length && (even || columns[c].Grow > 0);
		var table = shown.Sum(c => widths[c]) + CellPadding * (shown.Count - 1);
		var kept = shown.Where(c => !Grows(c)).Sum(c => widths[c] + CellPadding);
		var growing = shown.Where(Grows).ToList();
		var grown = growing.Sum(c => widths[c] + CellPadding);
		html.Write("<colgroup>");
		for (var c = 0; c < widths.Length; c++)
		{
			if (widths[c] == 0 || (Grows(c) && growing.Count == 1))
			{
				html.Write("<col>");
				continue;
			}
			html.Write("<col style=\"width:");
			if (Grows(c))
			{
				var share = (widths[c] + CellPadding) * (double)Math.Max(0, table - kept) / grown / table;
				html.Write(Decimal(Math.Floor(share * 10000) / 100));
				html.Write("%\">");
			}
			else
			{
				html.Write(Number(widths[c] + CellPadding));
				html.Write("ch\">");
			}
		}
		html.Write("</colgroup>");
	}

	/// <summary>The cells of padding <see cref="LayoutCss"/> puts round a table cell's text, one each side.</summary>
	private const int CellPadding = 2;

	/// <summary>
	/// A shaded block: its text clipped to the gradient, and its borders and rules drawn in it. A
	/// browser has no way to run a gradient along characters or words, so those run across.
	/// </summary>
	private static void Shaded(Shaded shaded, HtmlLayoutWriter html)
	{
		if (shaded.Gradient.IsEmpty)
		{
			html.Block(shaded.Content);
			return;
		}
		var direction = shaded.Flow switch
		{
			GradientFlow.Down => "to bottom",
			GradientFlow.Diagonal => "to bottom right",
			_ => "to right",
		};
		var toned = shaded.Gradient.HasRoles;
		html.Write(shaded.Target switch
		{
			GradientTarget.Borders => "<div class=\"ms-shaded ms-shade-borders",
			GradientTarget.Text => "<div class=\"ms-shaded ms-shade-text",
			_ => "<div class=\"ms-shaded",
		});
		html.Write(toned ? " ms-toned\" style=\"--ms-shade:" : "\" style=\"--ms-shade:");
		html.Write(shaded.Gradient.ToCss(9, direction));
		if (toned)
		{
			// A stop that names a theme colour is written as its variable, which only the unsampled gradient keeps. Its
			// var() would leave the declaration invalid in a browser that cannot blend in the space, rather than dropped,
			// so the stylesheet uses it only where the space is supported, and the sampled colours elsewhere.
			html.Write(";--ms-shade-toned:");
			html.Write(shaded.Gradient.ToCss(direction));
		}
		// Shading the box drawing alone, the text is not clipped to the gradient, so nothing is painted behind it.
		else if (shaded.Target != GradientTarget.Borders)
		{
			html.Write(";background-image:var(--ms-shade);background-image:");
			html.Write(shaded.Gradient.ToCss(direction));
		}
		html.Write("\">");
		html.Block(shaded.Content);
		html.Write("</div>");
	}

	/// <summary>The CSS custom property each part's colour is written to, and read from by <see cref="LayoutCss"/>.</summary>
	private static readonly (string Property, Func<LayoutTheme, IMarkup?> Part)[] ThemeProperties =
	[
		("--ms-border", theme => theme.BorderColor),
		("--ms-title", theme => theme.TitleColor),
		("--ms-heading", theme => theme.HeadingColor),
		("--ms-label", theme => theme.LabelColor),
		("--ms-separator", theme => theme.SeparatorColor),
		("--ms-bullet", theme => theme.BulletColor),
		("--ms-guide", theme => theme.GuideColor),
		("--ms-header-rule", theme => theme.HeaderRuleColor),
		("--ms-gauge", theme => theme.GaugeFilledColor),
		("--ms-gauge-empty", theme => theme.GaugeEmptyColor),
		("--ms-stripe", theme => theme.StripeColor),
	];

	/// <summary>
	/// A themed block. The colours it sets are written as custom properties, so a page can set the same
	/// ones to theme every layout; a fallback theme writes them as <c>-default</c>, under any the page sets.
	/// </summary>
	private static void Themed(Themed themed, HtmlLayoutWriter html)
	{
		var colors = ThemeProperties
			.Select(entry => (entry.Property, Color: (entry.Part(themed.Theme) as IColorMarkup) switch
			{
				// The stripe is a background; every other part is a colour of text or lines.
				{ Background: { } back } when entry.Property == "--ms-stripe" => back.ToHex(),
				{ Foreground: { } fore } when entry.Property != "--ms-stripe" => fore.ToHex(),
				_ => null,
			}))
			.Where(entry => entry.Color is not null)
			.ToArray();
		if (colors.Length == 0)
		{
			html.Block(themed.Content, html.Context with { Theme = themed.Within(html.Context.Theme) });
			return;
		}

		html.Write("<div class=\"ms-themed\" style=\"");
		foreach (var (property, color) in colors)
		{
			html.Write(property);
			if (themed.Fallback) html.Write("-default");
			html.Write(":");
			html.Write(color!);
			html.Write(";");
		}
		html.Write("\">");
		html.Block(themed.Content, html.Context with { Theme = themed.Within(html.Context.Theme) });
		html.Write("</div>");
	}

	/// <summary>A coloured block: a colour as the block's own, any other layer opened round it as it renders.</summary>
	private static void Colored(Colored colored, HtmlLayoutWriter html)
	{
		if (colored.Markup is IColorMarkup { Foreground: { } color })
		{
			html.Write("<div class=\"ms-colored\" style=\"color:");
			html.Write(color.ToHex());
			html.Write("\">");
			html.Block(colored.Content);
			html.Write("</div>");
			return;
		}

		// The layer's own opening and closing, taken from how it renders round a stand-in character.
		const string standIn = "";
		var buffer = new System.Buffers.ArrayBufferWriter<char>();
		MarkupTextRenderer.RenderFragment(MarkupText.Wrap(colored.Markup, standIn), MarkupFormat.Html, html.Registry, buffer);
		var sample = new string(buffer.WrittenSpan);
		var at = sample.IndexOf(standIn, StringComparison.Ordinal);
		if (at < 0)
		{
			html.Block(colored.Content);
			return;
		}
		html.Write(sample[..at]);
		html.Block(colored.Content);
		html.Write(sample[(at + standIn.Length)..]);
	}

	private static void Align(Alignment alignment, HtmlLayoutWriter html)
	{
		if (alignment is Alignment.Left or Alignment.Right)
		{
			html.Write(" data-align=\"");
			html.Write(alignment == Alignment.Left ? "left" : "right");
			html.Write("\"");
		}
	}

	/// <summary>A preset name as a class suffix: letters, digits and dashes only.</summary>
	private static string Css(string name)
	{
		foreach (var c in name)
			if (!(char.IsAsciiLetterOrDigit(c) || c == '-')) return "custom";
		return name.Length == 0 ? "custom" : name.ToLowerInvariant();
	}

	private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

	private static string Decimal(double value) =>
		double.IsFinite(value) ? value.ToString("0.##", CultureInfo.InvariantCulture) : "0";
}
