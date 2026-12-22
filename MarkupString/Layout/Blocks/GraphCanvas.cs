namespace MarkupString.Layout;

/// <summary>
/// A small <see cref="Graph"/> drawn in a terminal's cells: each node a box, each edge a line that turns once between
/// two layers, joined where lines meet. Every line is kept as the directions it leaves its cell in, so where two meet
/// the right joining character falls out (<c>┬</c>, <c>┼</c>). Edge labels, and the edges that close a loop, are told
/// under the drawing.
/// </summary>
internal static class GraphCanvas
{
	private const int Up = 1, Down = 2, LeftSide = 4, RightSide = 8;

	/// <summary>The rows between two layers drawn down, and the columns between two drawn across.</summary>
	private const int RowGap = 3, ColumnGap = 5;

	/// <summary>The drawing, or null when the graph has no node to draw.</summary>
	public static List<MarkupText>? Draw(Graph graph, LayoutContext context)
	{
		if (graph.Nodes.IsDefaultOrEmpty) return null;
		var plan = graph.Plan();
		var labels = graph.Nodes.Select(node => node.Label.DisplayWidth > Graph.MaxLabelCells
			? node.Label.TruncateToWidth(Graph.MaxLabelCells, CutFrom.End)
			: node.Label).ToArray();
		var boxWidth = labels.Select(label => label.DisplayWidth + 4).ToArray();
		var across = graph.Direction is GraphDirection.Right or GraphDirection.Left;
		// A plain line (Mermaid's ---) reaches its node with no arrowhead.
		var (_, edges) = graph.Known();
		var headed = edges.Select(edge => edge.Line != GraphLine.Plain).ToArray();
		var canvas = across ? Across(plan, boxWidth, headed) : Downward(plan, boxWidth, headed);

		if (graph.Direction == GraphDirection.Up) canvas.FlipRows();
		if (graph.Direction == GraphDirection.Left) canvas.FlipColumns();

		var lines = canvas.Lines(graph, labels, context);
		while (lines.Count > 0 && lines[0].Length == 0) lines.RemoveAt(0);
		while (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);
		lines.AddRange(Told(graph, plan, context));
		return lines;
	}

	/// <summary>The edge labels and the loops, one line each: <c>WHIRL → RIPOSTE: needs</c>, <c>RIPOSTE links back to WHIRL</c>.</summary>
	private static IEnumerable<MarkupText> Told(Graph graph, GraphPlan plan, LayoutContext context)
	{
		var (pairs, edges) = graph.Known();
		foreach (var route in plan.Routes)
			if (edges[route.Edge].Label is { } word && word.ToPlainText().Trim().Length > 0)
				yield return MarkupText.Concat([graph.Nodes[pairs[route.Edge].From].Label, Graph.Joiner(edges[route.Edge], context.AsciiOnly), graph.Nodes[pairs[route.Edge].To].Label, MarkupText.Plain(": "), word]);
		foreach (var e in plan.Back)
		{
			var said = MarkupText.Concat([graph.Nodes[pairs[e].From].Label, MarkupText.Plain(" links back to "), graph.Nodes[pairs[e].To].Label]);
			yield return edges[e].Label is { } word && word.ToPlainText().Trim().Length > 0
				? MarkupText.Concat([said, MarkupText.Plain(" ("), word, MarkupText.Plain(")")])
				: said;
		}
	}

	/// <summary>Layers as rows, top to bottom.</summary>
	private static Canvas Downward(GraphPlan plan, int[] boxWidth, bool[] headed)
	{
		int Breadth(GraphPlan.Slot slot) => slot.IsNode ? boxWidth[slot.Node] : 1;
		var centres = plan.Centres(slot => Breadth(slot), 2);
		// The column a slot's line runs down: the middle of the cells it starts at, so a box's edges land on whole cells.
		int Column(int layer, int position)
		{
			var breadth = Breadth(plan.Layers[layer][position]);
			return (int)Math.Round(centres[layer][position] - breadth / 2.0, MidpointRounding.AwayFromZero) + breadth / 2;
		}
		int Top(int layer) => layer * (3 + RowGap);

		var width = 0;
		for (var l = 0; l < plan.Layers.Count; l++)
			for (var p = 0; p < plan.Layers[l].Count; p++)
				width = Math.Max(width, Column(l, p) + (plan.Layers[l][p].IsNode ? boxWidth[plan.Layers[l][p].Node] - boxWidth[plan.Layers[l][p].Node] / 2 : 1));
		var canvas = new Canvas(Top(plan.Layers.Count - 1) + 3, width + 1);

		for (var l = 0; l < plan.Layers.Count; l++)
			for (var p = 0; p < plan.Layers[l].Count; p++)
			{
				var slot = plan.Layers[l][p];
				var x = Column(l, p);
				if (slot.IsNode) canvas.Box(slot.Node, Top(l), x - boxWidth[slot.Node] / 2, 3, boxWidth[slot.Node]);
				else canvas.Line(Top(l), x, Top(l) + 2, x);
			}

		foreach (var route in plan.Routes)
			for (var i = 0; i + 1 < route.Points.Count; i++)
			{
				var (la, pa) = route.Points[i];
				var (lb, pb) = route.Points[i + 1];
				var xa = Column(la, pa);
				var xb = Column(lb, pb);
				// A line that would bend only to land a cell or two along the box it reaches runs straight into it instead.
				if (plan.Layers[lb][pb] is { IsNode: true } target && xa != xb)
				{
					var left = xb - boxWidth[target.Node] / 2;
					if (xa > left && xa < left + boxWidth[target.Node] - 1) xb = xa;
				}
				var middle = Top(la) + 4;
				canvas.Line(Top(la) + 2, xa, middle, xa);
				canvas.Line(middle, xa, middle, xb);
				var reachesNode = i + 1 == route.Points.Count - 1;
				canvas.Line(middle, xb, reachesNode ? Top(lb) - 1 : Top(lb), xb);
				if (reachesNode && headed[route.Edge]) canvas.Arrow(Top(lb) - 1, xb, Down);
			}
		return canvas;
	}

	/// <summary>Layers as columns, left to right.</summary>
	private static Canvas Across(GraphPlan plan, int[] boxWidth, bool[] headed)
	{
		var centres = plan.Centres(slot => slot.IsNode ? 3 : 1, 1);
		int Row(int layer, int position)
		{
			var breadth = plan.Layers[layer][position].IsNode ? 3 : 1;
			return (int)Math.Round(centres[layer][position] - breadth / 2.0, MidpointRounding.AwayFromZero) + breadth / 2;
		}
		var thickness = plan.Layers.Select(layer => layer.Count == 0 ? 1 : layer.Max(slot => slot.IsNode ? boxWidth[slot.Node] : 1)).ToArray();
		var left = new int[plan.Layers.Count];
		for (var l = 1; l < left.Length; l++) left[l] = left[l - 1] + thickness[l - 1] + ColumnGap;

		var height = 0;
		for (var l = 0; l < plan.Layers.Count; l++)
			for (var p = 0; p < plan.Layers[l].Count; p++) height = Math.Max(height, Row(l, p) + 2);
		var canvas = new Canvas(height, left[^1] + thickness[^1]);

		for (var l = 0; l < plan.Layers.Count; l++)
			for (var p = 0; p < plan.Layers[l].Count; p++)
			{
				var slot = plan.Layers[l][p];
				var y = Row(l, p);
				if (slot.IsNode) canvas.Box(slot.Node, y - 1, left[l], 3, boxWidth[slot.Node]);
				else canvas.Line(y, left[l], y, left[l] + thickness[l] - 1);
			}

		foreach (var route in plan.Routes)
			for (var i = 0; i + 1 < route.Points.Count; i++)
			{
				var (la, pa) = route.Points[i];
				var (lb, pb) = route.Points[i + 1];
				var ya = Row(la, pa);
				var yb = Row(lb, pb);
				var from = plan.Layers[la][pa];
				var start = from.IsNode ? left[la] + boxWidth[from.Node] - 1 : left[la] + thickness[la] - 1;
				var end = left[la] + thickness[la] - 1;
				var turn = end + 2;
				canvas.Line(ya, start, ya, turn);
				canvas.Line(ya, turn, yb, turn);
				var reachesNode = i + 1 == route.Points.Count - 1;
				canvas.Line(yb, turn, yb, reachesNode ? left[lb] - 1 : left[lb]);
				if (reachesNode && headed[route.Edge]) canvas.Arrow(yb, left[lb] - 1, RightSide);
			}
		return canvas;
	}

	/// <summary>The cells of a drawing: the directions a line leaves each in, the arrowheads, and where each box is.</summary>
	private sealed class Canvas(int rows, int columns)
	{
		private int[,] _bits = new int[rows, columns];
		private int[,] _arrows = new int[rows, columns];
		private readonly List<(int Node, int Top, int Left, int Height, int Width)> _boxes = [];

		public int Rows { get; } = rows;

		public int Columns { get; } = columns;

		/// <summary>A straight line from one cell to another, along a row or a column.</summary>
		public void Line(int r1, int c1, int r2, int c2)
		{
			if (r1 == r2)
			{
				var (from, to) = c1 <= c2 ? (c1, c2) : (c2, c1);
				for (var c = from; c <= to; c++)
				{
					if (!Inside(r1, c)) continue;
					if (c > from) _bits[r1, c] |= LeftSide;
					if (c < to) _bits[r1, c] |= RightSide;
				}
				return;
			}

			var (top, bottom) = r1 <= r2 ? (r1, r2) : (r2, r1);
			for (var r = top; r <= bottom; r++)
			{
				if (!Inside(r, c1)) continue;
				if (r > top) _bits[r, c1] |= Up;
				if (r < bottom) _bits[r, c1] |= Down;
			}
		}

		public void Arrow(int row, int column, int pointing)
		{
			if (Inside(row, column)) _arrows[row, column] = pointing;
		}

		public void Box(int node, int top, int left, int height, int width)
		{
			_boxes.Add((node, top, left, height, width));
			Line(top, left, top, left + width - 1);
			Line(top + height - 1, left, top + height - 1, left + width - 1);
			Line(top, left, top + height - 1, left);
			Line(top, left + width - 1, top + height - 1, left + width - 1);
		}

		private bool Inside(int row, int column) => row >= 0 && row < Rows && column >= 0 && column < Columns;

		public void FlipRows()
		{
			var bits = new int[Rows, Columns];
			var arrows = new int[Rows, Columns];
			for (var r = 0; r < Rows; r++)
				for (var c = 0; c < Columns; c++)
				{
					bits[Rows - 1 - r, c] = Swap(_bits[r, c], Up, Down);
					arrows[Rows - 1 - r, c] = _arrows[r, c] == Down ? Up : _arrows[r, c];
				}
			_bits = bits;
			_arrows = arrows;
			for (var i = 0; i < _boxes.Count; i++)
				_boxes[i] = _boxes[i] with { Top = Rows - _boxes[i].Top - _boxes[i].Height };
		}

		public void FlipColumns()
		{
			var bits = new int[Rows, Columns];
			var arrows = new int[Rows, Columns];
			for (var r = 0; r < Rows; r++)
				for (var c = 0; c < Columns; c++)
				{
					bits[r, Columns - 1 - c] = Swap(_bits[r, c], LeftSide, RightSide);
					arrows[r, Columns - 1 - c] = _arrows[r, c] == RightSide ? LeftSide : _arrows[r, c];
				}
			_bits = bits;
			_arrows = arrows;
			for (var i = 0; i < _boxes.Count; i++)
				_boxes[i] = _boxes[i] with { Left = Columns - _boxes[i].Left - _boxes[i].Width };
		}

		private static int Swap(int bits, int a, int b) =>
			(bits & ~(a | b)) | ((bits & a) != 0 ? b : 0) | ((bits & b) != 0 ? a : 0);

		/// <summary>The drawing as lines: the lines in the theme's border colour, each label inside its box.</summary>
		public List<MarkupText> Lines(Graph graph, MarkupText[] labels, LayoutContext context)
		{
			var chars = new char[Rows, Columns];
			for (var r = 0; r < Rows; r++)
				for (var c = 0; c < Columns; c++)
					chars[r, c] = _arrows[r, c] != 0 ? ArrowChar(_arrows[r, c], context.AsciiOnly) : LineChar(_bits[r, c], context.AsciiOnly);

			// A highlighted node's box in double lines, keeping each edge that meets it.
			var labelAt = new Dictionary<(int Row, int Column), MarkupText>();
			foreach (var (node, top, left, height, width) in _boxes)
			{
				if (graph.Nodes[node].Highlight) Double(chars, top, left, height, width, context.AsciiOnly);
				labelAt[(top + height / 2, left + 2)] = labels[node];
				for (var c = left + 1; c < left + width - 1; c++) chars[top + height / 2, c] = ' ';
			}

			var lines = new List<MarkupText>(Rows);
			for (var r = 0; r < Rows; r++)
			{
				var parts = new List<MarkupText>();
				var drawn = new System.Text.StringBuilder();
				void Flush()
				{
					if (drawn.Length == 0) return;
					parts.Add(context.PaintLine(static theme => theme.BorderColor, MarkupText.Plain(drawn.ToString())));
					drawn.Clear();
				}

				for (var c = 0; c < Columns; c++)
				{
					// An empty label takes no cells: the line under it is drawn instead.
					if (labelAt.TryGetValue((r, c), out var label) && label.DisplayWidth > 0)
					{
						Flush();
						parts.Add(label);
						c += label.DisplayWidth - 1;
						continue;
					}
					drawn.Append(chars[r, c]);
				}
				Flush();
				lines.Add(MarkupText.Concat(parts.ToArray().AsSpan()).Trim(TrimType.TrimEnd));
			}
			return lines;
		}

		private void Double(char[,] chars, int top, int left, int height, int width, bool ascii)
		{
			var bottom = top + height - 1;
			var right = left + width - 1;
			for (var c = left; c <= right; c++)
			{
				chars[top, c] = c == left ? Pick('╔', '+') : c == right ? Pick('╗', '+') : (_bits[top, c] & Up) != 0 ? Pick('╧', '=') : Pick('═', '=');
				chars[bottom, c] = c == left ? Pick('╚', '+') : c == right ? Pick('╝', '+') : (_bits[bottom, c] & Down) != 0 ? Pick('╤', '=') : Pick('═', '=');
			}
			for (var r = top + 1; r < bottom; r++)
			{
				chars[r, left] = (_bits[r, left] & LeftSide) != 0 ? Pick('╢', '|') : Pick('║', '|');
				chars[r, right] = (_bits[r, right] & RightSide) != 0 ? Pick('╟', '|') : Pick('║', '|');
			}

			char Pick(char unicode, char plain) => ascii ? plain : unicode;
		}

		private static char ArrowChar(int pointing, bool ascii) => pointing switch
		{
			Down => ascii ? 'v' : '▼',
			Up => ascii ? '^' : '▲',
			RightSide => ascii ? '>' : '▶',
			_ => ascii ? '<' : '◀',
		};

		private static char LineChar(int bits, bool ascii)
		{
			if (bits == 0) return ' ';
			var vertical = (bits & (Up | Down)) != 0;
			var horizontal = (bits & (LeftSide | RightSide)) != 0;
			if (ascii) return vertical && horizontal ? '+' : vertical ? '|' : '-';
			return bits switch
			{
				Up or Down or (Up | Down) => '│',
				LeftSide or RightSide or (LeftSide | RightSide) => '─',
				Down | RightSide => '┌',
				Down | LeftSide => '┐',
				Up | RightSide => '└',
				Up | LeftSide => '┘',
				Up | Down | RightSide => '├',
				Up | Down | LeftSide => '┤',
				Down | LeftSide | RightSide => '┬',
				Up | LeftSide | RightSide => '┴',
				_ => '┼',
			};
		}
	}
}
