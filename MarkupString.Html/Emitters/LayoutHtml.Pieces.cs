using System.Globalization;
using MarkupString.Layout;

namespace MarkupString.Html;

/// <summary>The HTML of the chart, graph, areas and video blocks, a table's first sort, and a tree drawn as a chart.</summary>
internal static partial class LayoutHtml
{
	/// <summary>
	/// A chart, sized to its container: a spark as one line of SVG, bars as a row each (label, a track filled to the
	/// value's share, the value), a line as SVG with a dot a value. Hovering a bar or a dot names its value. A screen
	/// reader is given each label and value, as a terminal's screen reader is.
	/// </summary>
	private static void Chart(Chart chart, HtmlLayoutWriter html)
	{
		if (chart.Values.IsDefaultOrEmpty) return;
		var spoken = Spoken(chart, html);
		var shares = chart.Shares();
		switch (chart.Kind)
		{
			case ChartKind.Bar:
				html.Write("<figure class=\"ms-chart ms-chart-bar\">");
				Caption(chart, html);
				html.Write("<div class=\"ms-chart-bars\">");
				for (var i = 0; i < chart.Values.Length; i++)
				{
					var label = chart.LabelAt(i);
					var value = Layout.Chart.Number(chart.Values[i]);
					html.Write("<div class=\"ms-chart-row\" title=\"");
					html.Attribute((label.ToPlainText() + " " + value).Trim());
					html.Write("\"><span class=\"ms-chart-label\">");
					html.Text(label);
					html.Write("</span><span class=\"ms-chart-track\"><span class=\"ms-chart-fill\" style=\"width:");
					html.Write(Percent(shares[i]));
					html.Write("\"></span></span><span class=\"ms-chart-value\">");
					html.Encode(value);
					html.Write("</span></div>");
				}
				html.Write("</div></figure>");
				return;

			case ChartKind.Line:
				{
					const double wide = 100, tall = 40;
					var (floor, ceiling) = chart.Scale();
					html.Write("<figure class=\"ms-chart ms-chart-line\">");
					Caption(chart, html);
					html.Write("<div class=\"ms-chart-plot\"><div class=\"ms-chart-axis\" aria-hidden=\"true\"><span>");
					html.Encode(Layout.Chart.Number(ceiling));
					html.Write("</span><span>");
					html.Encode(Layout.Chart.Number(floor));
					html.Write("</span></div><svg class=\"ms-chart-svg\" viewBox=\"-2 -2 104 44\" role=\"img\" aria-label=\"");
					html.Attribute(spoken);
					html.Write("\"><polyline class=\"ms-chart-stroke\" points=\"");
					var points = Enumerable.Range(0, chart.Values.Length).Select(i =>
						(X: chart.Values.Length == 1 ? wide / 2 : wide * i / (chart.Values.Length - 1), Y: tall * (1 - shares[i]))).ToArray();
					html.Write(string.Join(' ', points.Select(p => Decimal(p.X) + "," + Decimal(p.Y))));
					html.Write("\" vector-effect=\"non-scaling-stroke\"/>");
					for (var i = 0; i < points.Length; i++)
					{
						html.Write("<circle class=\"ms-chart-dot\" cx=\"");
						html.Write(Decimal(points[i].X));
						html.Write("\" cy=\"");
						html.Write(Decimal(points[i].Y));
						html.Write("\" r=\"1.6\"><title>");
						html.Encode((chart.LabelAt(i).ToPlainText() + " " + Layout.Chart.Number(chart.Values[i])).Trim());
						html.Write("</title></circle>");
					}
					html.Write("</svg></div>");
					var first = chart.LabelAt(0);
					var last = chart.LabelAt(chart.Values.Length - 1);
					if (first.Length > 0 || last.Length > 0)
					{
						html.Write("<div class=\"ms-chart-ends\" aria-hidden=\"true\"><span>");
						html.Text(first);
						html.Write("</span><span>");
						if (chart.Values.Length > 1) html.Text(last);
						html.Write("</span></div>");
					}
					html.Write("</figure>");
					return;
				}

			default:
				{
					var count = chart.Values.Length;
					html.Write("<span class=\"ms-chart ms-chart-spark\" style=\"--ms-spark:");
					html.Write(Number(Math.Max(8, count)));
					html.Write("ch\" role=\"img\" aria-label=\"");
					html.Attribute(spoken);
					html.Write("\"><svg viewBox=\"0 0 ");
					html.Write(Number(Math.Max(1, count - 1)));
					html.Write(" 10\" preserveAspectRatio=\"none\" aria-hidden=\"true\"><polyline class=\"ms-chart-stroke\" points=\"");
					html.Write(string.Join(' ', Enumerable.Range(0, count).Select(i =>
						Decimal(count == 1 ? 0.5 : i) + "," + Decimal(1 + 8 * (1 - shares[i])))));
					html.Write("\" vector-effect=\"non-scaling-stroke\"/></svg></span>");
					return;
				}
		}
	}

	private static void Caption(Chart chart, HtmlLayoutWriter html)
	{
		if (chart.Caption is not { } caption || caption.ToPlainText().Trim().Length == 0) return;
		html.Write("<figcaption class=\"ms-chart-caption\">");
		html.Text(caption);
		html.Write("</figcaption>");
	}

	/// <summary>The chart as a screen reader hears it: <c>Strength: Str 14, Dex 12, Con 16</c>.</summary>
	private static string Spoken(Chart chart, HtmlLayoutWriter html)
	{
		var lines = new List<MarkupText>();
		chart.DrawLinear(html.Context with { Linear = true }, 4096, lines);
		return string.Join(' ', lines.Select(line => line.ToPlainText()));
	}

	private static string Percent(double share) => Decimal(Math.Round(share * 100, 2)) + "%";

	/// <summary>The space between two nodes of a layer, and between two layers, in <c>ch</c> across and <c>em</c> down.</summary>
	private const double NodeGapCh = 3, LayerGapEm = 2.5, NodeHeightEm = 2.2, LayerGapCh = 6, RowGapEm = 1;

	/// <summary>
	/// A graph as boxes over curves: each node a box placed where the plan puts it, sized in <c>ch</c> for its label,
	/// the edges an SVG under them, stretched to the same box. Its loops are said under it, and a screen reader is
	/// given the whole graph as one sentence a node.
	/// </summary>
	private static void Graph(Graph graph, HtmlLayoutWriter html)
	{
		if (graph.Nodes.IsDefaultOrEmpty) return;
		var plan = graph.Plan();
		var (pairs, edges) = graph.Known();
		var width = graph.Nodes.Select(node => Math.Max(4, Math.Min(Layout.Graph.MaxLabelCells * 2, node.Label.DisplayWidth)) + 4.0).ToArray();
		var across = graph.Direction is GraphDirection.Right or GraphDirection.Left;

		// Where each slot sits: its centre across (ch) and down (em).
		var x = new double[plan.Layers.Count][];
		var y = new double[plan.Layers.Count][];
		double totalX, totalY;
		var layerLeft = new double[plan.Layers.Count];
		var thickness = new double[plan.Layers.Count];
		if (!across)
		{
			var centres = plan.Centres(slot => slot.IsNode ? width[slot.Node] : 1, NodeGapCh);
			for (var l = 0; l < plan.Layers.Count; l++)
			{
				x[l] = centres[l];
				y[l] = [.. Enumerable.Repeat(l * (NodeHeightEm + LayerGapEm) + NodeHeightEm / 2, plan.Layers[l].Count)];
			}
			totalX = Extent(plan, x, slot => slot.IsNode ? width[slot.Node] : 1);
			totalY = plan.Layers.Count * (NodeHeightEm + LayerGapEm) - LayerGapEm;
		}
		else
		{
			var centres = plan.Centres(slot => slot.IsNode ? NodeHeightEm : 0.5, RowGapEm);
			for (var l = 0; l < plan.Layers.Count; l++)
			{
				thickness[l] = plan.Layers[l].Count == 0 ? 1 : plan.Layers[l].Max(slot => slot.IsNode ? width[slot.Node] : 1);
				layerLeft[l] = l == 0 ? 0 : layerLeft[l - 1] + thickness[l - 1] + LayerGapCh;
				y[l] = centres[l];
				x[l] = [.. plan.Layers[l].Select(slot => slot.IsNode ? layerLeft[l] + width[slot.Node] / 2 : layerLeft[l] + thickness[l] / 2)];
			}
			totalX = layerLeft[^1] + thickness[^1];
			totalY = Extent(plan, y, slot => slot.IsNode ? NodeHeightEm : 0.5);
		}

		var flipX = graph.Direction == GraphDirection.Left;
		var flipY = graph.Direction == GraphDirection.Up;
		double X(double value) => flipX ? totalX - value : value;
		double Y(double value) => flipY ? totalY - value : value;

		html.Write("<figure class=\"ms-graph ms-graph-");
		html.Write(graph.Direction.ToString().ToLowerInvariant());
		html.Write("\"><div class=\"ms-graph-scroll\"><div class=\"ms-graph-canvas\" aria-hidden=\"true\" style=\"width:");
		html.Write(Decimal(totalX));
		html.Write("ch;height:");
		html.Write(Decimal(totalY));
		html.Write("em\"><svg class=\"ms-graph-edges\" viewBox=\"0 0 ");
		html.Write(Decimal(Math.Max(1, totalX)));
		html.Write(" ");
		html.Write(Decimal(Math.Max(1, totalY)));
		html.Write("\" preserveAspectRatio=\"none\">");

		var labels = new List<(double X, double Y, MarkupText Label)>();
		foreach (var route in plan.Routes)
		{
			var edge = edges[route.Edge];
			var points = new List<(double X, double Y)>();
			for (var i = 0; i < route.Points.Count; i++)
			{
				var (l, p) = route.Points[i];
				var slot = plan.Layers[l][p];
				var (cx, cy) = (x[l][p], y[l][p]);
				if (!slot.IsNode) points.Add((cx, cy));
				else if (i == 0) points.Add(across ? (cx + width[slot.Node] / 2, cy) : (cx, cy + NodeHeightEm / 2));
				else points.Add(across ? (cx - width[slot.Node] / 2, cy) : (cx, cy - NodeHeightEm / 2));
			}

			var arrow = edge.Line != GraphLine.Plain;
			// Room for the arrowhead before the node it reaches.
			var (endX, endY) = points[^1];
			if (arrow) points[^1] = across ? (endX - 1, endY) : (endX, endY - 0.45);

			html.Write("<path class=\"ms-graph-edge");
			if (edge.Line != GraphLine.Arrow) html.Write(" ms-line-" + edge.Line.ToString().ToLowerInvariant());
			html.Write("\" d=\"M");
			html.Write(Decimal(X(points[0].X)) + " " + Decimal(Y(points[0].Y)));
			for (var i = 1; i < points.Count; i++)
			{
				var (ax, ay) = points[i - 1];
				var (bx, by) = points[i];
				var (c1, c2) = across ? ((ax + bx) / 2, ay) : (ax, (ay + by) / 2);
				var (d1, d2) = across ? ((ax + bx) / 2, by) : (bx, (ay + by) / 2);
				html.Write(" C" + Decimal(X(c1)) + " " + Decimal(Y(c2)) + " " + Decimal(X(d1)) + " " + Decimal(Y(d2)) + " " + Decimal(X(bx)) + " " + Decimal(Y(by)));
			}
			html.Write("\" vector-effect=\"non-scaling-stroke\"/>");
			if (arrow)
			{
				(double, double)[] head = across
					? [(endX, endY), (endX - 1, endY - 0.35), (endX - 1, endY + 0.35)]
					: [(endX, endY), (endX - 0.6, endY - 0.45), (endX + 0.6, endY - 0.45)];
				html.Write("<path class=\"ms-graph-arrow\" d=\"M" + string.Join(" L", head.Select(point => Decimal(X(point.Item1)) + " " + Decimal(Y(point.Item2)))) + " Z\"/>");
			}
			if (edge.Label is { } word && word.ToPlainText().Trim().Length > 0)
				labels.Add((X((points[0].X + points[1].X) / 2), Y((points[0].Y + points[1].Y) / 2), word));
		}
		html.Write("</svg>");

		for (var l = 0; l < plan.Layers.Count; l++)
			for (var p = 0; p < plan.Layers[l].Count; p++)
			{
				var slot = plan.Layers[l][p];
				if (!slot.IsNode) continue;
				var node = graph.Nodes[slot.Node];
				html.Write("<div class=\"ms-graph-node ms-shape-");
				html.Write(node.Shape.ToString().ToLowerInvariant());
				if (node.Highlight) html.Write(" ms-graph-highlight");
				html.Write("\" style=\"left:");
				html.Write(Decimal(X(x[l][p]) - width[slot.Node] / 2));
				html.Write("ch;top:");
				html.Write(Decimal(Y(y[l][p]) - NodeHeightEm / 2));
				html.Write("em;width:");
				html.Write(Decimal(width[slot.Node]));
				html.Write("ch\"><span class=\"ms-graph-label\">");
				html.Text(node.Label);
				html.Write("</span></div>");
			}
		foreach (var (lx, ly, word) in labels)
		{
			html.Write("<span class=\"ms-graph-edge-label\" style=\"left:");
			html.Write(Decimal(lx));
			html.Write("ch;top:");
			html.Write(Decimal(ly));
			html.Write("em\"><span class=\"ms-graph-edge-word\">");
			html.Text(word);
			html.Write("</span></span>");
		}
		html.Write("</div></div>");

		if (plan.Back.Count > 0)
		{
			html.Write("<ul class=\"ms-graph-loops\" aria-hidden=\"true\">");
			foreach (var e in plan.Back)
			{
				html.Write("<li>");
				html.Text(graph.Nodes[pairs[e].From].Label);
				html.Write(" links back to ");
				html.Text(graph.Nodes[pairs[e].To].Label);
				if (edges[e].Label is { } word && word.ToPlainText().Trim().Length > 0)
				{
					html.Write(" (");
					html.Text(word);
					html.Write(")");
				}
				html.Write("</li>");
			}
			html.Write("</ul>");
		}

		html.Write("<ul class=\"ms-unseen\">");
		foreach (var line in graph.Listed(html.Context, spoken: true))
		{
			html.Write("<li>");
			html.Text(line);
			html.Write("</li>");
		}
		html.Write("</ul></figure>");
	}

	/// <summary>How far the slots reach along their layers, the widest layer's end.</summary>
	private static double Extent(GraphPlan plan, double[][] centres, Func<GraphPlan.Slot, double> breadth)
	{
		var most = 0.0;
		for (var l = 0; l < plan.Layers.Count; l++)
			for (var p = 0; p < plan.Layers[l].Count; p++) most = Math.Max(most, centres[l][p] + breadth(plan.Layers[l][p]) / 2);
		return most;
	}

	/// <summary>
	/// A named block: its classes and id go on the first element its content writes, so the block's own styles still
	/// reach it as they would without; content that starts with text is put in a <c>div</c> of its own first.
	/// </summary>
	private static void Styled(Styled styled, HtmlLayoutWriter html)
	{
		var classes = string.Join(' ', (styled.Classes.IsDefault ? [] : styled.Classes).Where(Layout.Styled.IsName).Distinct(StringComparer.Ordinal).Select(name => "ms-c-" + name));
		var id = Layout.Styled.IsName(styled.Id) ? "ms-id-" + styled.Id : null;
		var inner = html.Capture(styled.Content);
		if (classes.Length == 0 && id is null)
		{
			html.Write(inner);
			return;
		}

		var match = FirstTag().Match(inner);
		if (!match.Success)
		{
			html.Write("<div");
			if (classes.Length > 0) html.Write(" class=\"" + classes + "\"");
			if (id is not null) html.Write(" id=\"" + id + "\"");
			html.Write(">" + inner + "</div>");
			return;
		}

		var attributes = match.Groups["attributes"].Value;
		if (classes.Length > 0)
		{
			var existing = ClassAttribute().Match(attributes);
			attributes = existing.Success
				? attributes[..existing.Groups["value"].Index] + existing.Groups["value"].Value + " " + classes + attributes[(existing.Groups["value"].Index + existing.Groups["value"].Length)..]
				: " class=\"" + classes + "\"" + attributes;
		}
		if (id is not null && !IdAttribute().IsMatch(attributes)) attributes = " id=\"" + id + "\"" + attributes;
		html.Write("<" + match.Groups["name"].Value + attributes + ">" + inner[match.Length..]);
	}

	[System.Text.RegularExpressions.GeneratedRegex("^<(?<name>[a-zA-Z][a-zA-Z0-9-]*)(?<attributes>[^>]*)>")]
	private static partial System.Text.RegularExpressions.Regex FirstTag();

	[System.Text.RegularExpressions.GeneratedRegex("(?<=\\s)class=\"(?<value>[^\"]*)\"")]
	private static partial System.Text.RegularExpressions.Regex ClassAttribute();

	[System.Text.RegularExpressions.GeneratedRegex("(?<=\\s)id=\"")]
	private static partial System.Text.RegularExpressions.Regex IdAttribute();

	/// <summary>A tree laid out as a chart is drawn as the graph it is, each item a node.</summary>
	private static void OrgChart(Tree tree, HtmlLayoutWriter html)
	{
		if (tree.AsGraph(html.Context, int.MaxValue) is { } graph) Graph(graph, html);
	}

	/// <summary>
	/// Regions in a CSS grid named from the template. A narrow page lays them out one under another in template order,
	/// the order they are written in. Each region keeps its author's name, as its grid area and an <c>ms-area-</c>
	/// class, where the name can be one; the template is the <c>--ms-areas</c> property, so a stylesheet can lay the same
	/// regions out another way with a <c>grid-template-areas</c> of its own.
	/// </summary>
	private static void Areas(Areas areas, HtmlLayoutWriter html)
	{
		var order = areas.Order();
		if (order.Count == 0) return;
		var names = order.Select((name, index) => (name, css: AreaName(name) ?? "a" + Number(index))).ToDictionary(pair => pair.name, pair => pair.css, StringComparer.Ordinal);
		var template = string.Join(' ', areas.Template.Select(row =>
			"'" + string.Join(' ', Enumerable.Range(0, areas.ColumnCount).Select(c =>
				!row.IsDefault && c < row.Length && names.TryGetValue(row[c], out var css) ? css : ".")) + "'"));
		html.Write(areas.Joined ? "<div class=\"ms-areas-host\"><div class=\"ms-areas ms-joined\" style=\"--ms-areas:" : "<div class=\"ms-areas-host\"><div class=\"ms-areas\" style=\"--ms-areas:");
		html.Attribute(template);
		html.Write(";--ms-area-columns:");
		html.Write(Number(areas.ColumnCount));
		if (!areas.Joined)
		{
			html.Write(";--ms-areas-gap:");
			html.Write(Number(Math.Max(0, areas.Gap)));
			html.Write("ch");
		}
		html.Write("\">");
		foreach (var name in order)
		{
			if ((areas.Regions.IsDefault ? [] : areas.Regions).FirstOrDefault(region => string.Equals(region.Name, name, StringComparison.Ordinal)) is not { } region) continue;
			html.Write("<div class=\"ms-area");
			if (AreaName(name) is { } own)
			{
				html.Write(" ms-area-");
				html.Write(own);
			}
			html.Write("\" style=\"grid-area:");
			html.Write(names[name]);
			html.Write("\">");
			html.Block(region.Content);
			html.Write("</div>");
		}
		html.Write("</div></div>");
	}

	/// <summary>
	/// <paramref name="name"/> as a grid area and class may carry it: a letter, then letters, digits, <c>-</c> and
	/// <c>_</c>, and no word CSS keeps for itself. Null when it cannot be one, and the region is numbered instead.
	/// </summary>
	private static string? AreaName(string name)
		=> name.Length is > 0 and <= 40 && char.IsAsciiLetter(name[0]) && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
			&& !ReservedAreaNames.Contains(name)
				? name
				: null;

	private static readonly HashSet<string> ReservedAreaNames = new(StringComparer.OrdinalIgnoreCase)
	{
		"auto", "span", "none", "inherit", "initial", "unset", "revert", "revert-layer", "default",
	};

	/// <summary>A clip with its controls, never playing on its own; its caption under it. One the page may not load is its caption and address.</summary>
	private static void Video(Video video, HtmlLayoutWriter html)
	{
		var caption = video.Caption is { } named && named.ToPlainText().Trim().Length > 0 ? named : null;
		if (!html.AllowsImage(video.Source))
		{
			html.Write("<div class=\"ms-text\">");
			if (caption is not null)
			{
				html.Text(caption);
				html.Write(": ");
			}
			html.Encode(video.Source);
			html.Write("</div>");
			return;
		}

		html.Write("<figure class=\"ms-video\"><video class=\"ms-video-player\" controls preload=\"metadata\" src=\"");
		html.Attribute(video.Source);
		html.Write("\"");
		if (video.Poster is { Length: > 0 } poster && html.AllowsImage(poster))
		{
			html.Write(" poster=\"");
			html.Attribute(poster);
			html.Write("\"");
		}
		if (caption is not null)
		{
			html.Write(" aria-label=\"");
			html.Attribute(caption.ToPlainText());
			html.Write("\"");
		}
		html.Write("></video>");
		if (caption is not null)
		{
			html.Write("<figcaption class=\"ms-video-caption\">");
			html.Text(caption);
			html.Write("</figcaption>");
		}
		html.Write("</figure>");
	}

	/// <summary>The rows sorted by <paramref name="column"/>: numbers as numbers and before words, words by their letters, ties as given.</summary>
	private static IEnumerable<System.Collections.Immutable.ImmutableArray<Block>> SortRows(Table table, int column)
	{
		var rows = table.Rows.IsDefault ? [] : table.Rows;
		var keyed = rows.Select((row, index) => (Row: row, Key: SortKey(!row.IsDefault && column < row.Length ? row[column] : null), Index: index)).ToList();
		keyed.Sort((a, b) =>
		{
			var order = Compare(a.Key, b.Key);
			if (table.Descending) order = -order;
			return order != 0 ? order : a.Index.CompareTo(b.Index);
		});
		return keyed.Select(item => item.Row);

		static int Compare((double? Number, string Text) a, (double? Number, string Text) b) =>
			(a.Number, b.Number) switch
			{
				({ } x, { } y) => x.CompareTo(y),
				(not null, null) => -1,
				(null, not null) => 1,
				_ => string.Compare(a.Text, b.Text, StringComparison.OrdinalIgnoreCase),
			};
	}

	private static (double? Number, string Text) SortKey(Block? cell)
	{
		if (cell is null) return (null, string.Empty);
		var lines = BlockLayout.Lines(cell, 4096);
		var text = string.Join(' ', lines.Select(line => line.ToPlainText().Trim())).Trim();
		// A cell holding a moment sorts by the moment, not by the words it is written in ("overdue by 2 hours").
		if (lines.SelectMany(line => line.Runs).SelectMany(run => run.Markups).OfType<TimeMarkup>().FirstOrDefault() is { } moment)
			return (moment.Milliseconds, text);
		var number = double.TryParse(text.Replace(",", string.Empty, StringComparison.Ordinal), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : (double?)null;
		return (number, text);
	}
}
