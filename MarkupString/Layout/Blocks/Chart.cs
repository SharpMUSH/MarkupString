using System.Collections.Immutable;
using System.Globalization;

namespace MarkupString.Layout;

/// <summary>The kinds of <see cref="Chart"/>.</summary>
public enum ChartKind
{
	/// <summary>One line of rising blocks, no axes: fits beside a figure or in a table cell.</summary>
	Spark,

	/// <summary>One bar a value, each beside its label and followed by the value.</summary>
	Bar,

	/// <summary>The values as a line across a few rows, the highest and lowest at its side.</summary>
	Line,
}

/// <summary>
/// Numbers drawn as a picture: a page draws it in the theme's colours at the width it is given; a terminal draws it
/// in block characters (<c>#</c> without UTF-8); a screen reader hears each label and value. A bar or line chart given
/// fewer than <see cref="SparkBelow"/> cells is drawn as a spark.
/// </summary>
/// <param name="Kind">How it is drawn.</param>
/// <param name="Values">The numbers, in order.</param>
public sealed record Chart(ChartKind Kind, ImmutableArray<double> Values) : Block
{
	/// <summary>The width below which a bar or line chart is drawn as a spark.</summary>
	public const int SparkBelow = 20;

	/// <summary>How many rows a line chart takes.</summary>
	public const int LineRows = 5;

	/// <summary>A label for each value, in the same order; a value past the last label has none.</summary>
	public ImmutableArray<MarkupText> Labels { get; init; } = [];

	/// <summary>What the chart shows, said first to a screen reader and written as the page's picture name; none when null.</summary>
	public MarkupText? Caption { get; init; }

	/// <summary>The value at the top of the scale; unset, the largest value.</summary>
	public double? Max { get; init; }

	/// <summary>The value at the bottom of the scale; unset, zero, or the smallest value when that is below zero.</summary>
	public double? Min { get; init; }

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Labels = Labels.IsDefault ? [] : [.. Labels.Select(map)], Caption = Caption is null ? null : map(Caption) };

	/// <summary>The bars, the spark and the line take the theme's filled-gauge colour.</summary>
	private static IMarkup? Ink(LayoutTheme theme) => theme.GaugeFilledColor;

	private static readonly string[] Eighths = ["", "▏", "▎", "▍", "▌", "▋", "▊", "▉"];
	private const string Rising = "▁▂▃▄▅▆▇█";
	private const string AsciiRising = "_.,-=+*#";

	/// <summary>The scale: the bottom and the top, never the same.</summary>
	public (double Floor, double Ceiling) Scale()
	{
		var values = Values.IsDefaultOrEmpty ? [0] : Values;
		var floor = Min ?? Math.Min(0, values.Min());
		var ceiling = Max ?? values.Max();
		// Far from zero, floor + 1 is floor again: the step grows with the floor so the two stay apart.
		if (ceiling <= floor) ceiling = floor + Math.Max(1, Math.Abs(floor) * 1e-9);
		return (floor, ceiling);
	}

	/// <summary>Where <paramref name="value"/> sits on the scale, from 0 to 1.</summary>
	public double Share(double value) => Share(value, Scale());

	/// <summary>Each value's <see cref="Share(double)"/>, in order, from one reading of the scale.</summary>
	public double[] Shares()
	{
		var scale = Scale();
		return [.. Values.Select(value => Share(value, scale))];
	}

	/// <summary>Where <paramref name="value"/> sits on <paramref name="scale"/>, from 0 to 1; a value the scale cannot place is at the bottom.</summary>
	private static double Share(double value, (double Floor, double Ceiling) scale)
	{
		var share = (value - scale.Floor) / (scale.Ceiling - scale.Floor);
		return double.IsNaN(share) ? 0 : Math.Clamp(share, 0, 1);
	}

	/// <summary>How wide a line chart's axis numbers are: the wider of its top and bottom.</summary>
	private static int AxisWidth((double Floor, double Ceiling) scale) =>
		Math.Max(Number(scale.Ceiling).Length, Number(scale.Floor).Length);

	/// <summary>A value as it is written: no more decimals than it has, up to two.</summary>
	public static string Number(double value) =>
		Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

	/// <summary>The label of value <paramref name="index"/>, or empty.</summary>
	public MarkupText LabelAt(int index) => !Labels.IsDefault && index < Labels.Length ? Labels[index] : MarkupText.Empty;

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(lines);
		if (Values.IsDefaultOrEmpty) return;
		// A line whose axis numbers leave it no room to run is drawn as a spark too.
		var kind = width < SparkBelow || (Kind == ChartKind.Line && width < AxisWidth(Scale()) + 1 + SparkBelow / 2) ? ChartKind.Spark : Kind;
		switch (kind)
		{
			case ChartKind.Bar:
				DrawBars(context, width, lines);
				break;
			case ChartKind.Line:
				DrawLine(context, width, lines);
				break;
			default:
				lines.Add(context.Paint(Ink, MarkupText.Plain(Spark(context.AsciiOnly, width))));
				break;
		}
	}

	/// <summary>One character a value, as tall as its share of the scale; more values than cells are averaged into them.</summary>
	private string Spark(bool ascii, int width)
	{
		var ladder = ascii ? AsciiRising : Rising;
		var values = Resample(Math.Max(1, width));
		var scale = Scale();
		return string.Concat(values.Select(value => ladder[(int)Math.Round(Share(value, scale) * (ladder.Length - 1))]));
	}

	/// <summary>The values fitted into <paramref name="cells"/>: as they are when they fit, else averaged in equal buckets.</summary>
	private double[] Resample(int cells)
	{
		if (Values.Length <= cells) return [.. Values];
		var result = new double[cells];
		for (var i = 0; i < cells; i++)
		{
			var from = i * Values.Length / cells;
			var to = Math.Max(from + 1, (i + 1) * Values.Length / cells);
			var sum = 0.0;
			for (var j = from; j < to; j++) sum += Values[j];
			result[i] = sum / (to - from);
		}
		return result;
	}

	private void DrawBars(LayoutContext context, int width, IList<MarkupText> lines)
	{
		var labels = Enumerable.Range(0, Values.Length).Select(LabelAt).ToArray();
		var labelWidth = Math.Min(labels.Max(label => label.DisplayWidth), width / 3);
		var numbers = Values.Select(Number).ToArray();
		var numberWidth = numbers.Max(number => number.Length);
		var room = Math.Max(1, width - (labelWidth > 0 ? labelWidth + 1 : 0) - numberWidth - 1);
		var scale = Scale();
		for (var i = 0; i < Values.Length; i++)
		{
			var label = labelWidth > 0 ? MarkupText.Concat(BlockText.Fit(labels[i], labelWidth), MarkupText.Plain(" ")) : MarkupText.Empty;
			var bar = context.Paint(Ink, MarkupText.Plain(Bar(Share(Values[i], scale) * room, context.AsciiOnly)));
			lines.Add(BlockText.Fit(MarkupText.Concat([label, bar, MarkupText.Plain(" " + numbers[i])]), width));
		}
	}

	/// <summary>A bar <paramref name="cells"/> long, to the eighth of a cell where the reader shows block characters.</summary>
	private static string Bar(double cells, bool ascii)
	{
		if (ascii) return new string('#', (int)Math.Round(cells));
		var eighths = (int)Math.Round(cells * 8);
		return new string('█', eighths / 8) + Eighths[eighths % 8];
	}

	private void DrawLine(LayoutContext context, int width, IList<MarkupText> lines)
	{
		var scale = Scale();
		var (floor, ceiling) = scale;
		var top = Number(ceiling);
		var bottom = Number(floor);
		var axis = AxisWidth(scale);
		var plot = Math.Max(1, width - axis - 1);
		var values = Resample(plot);
		var rows = new char[LineRows][];
		for (var r = 0; r < LineRows; r++) rows[r] = Enumerable.Repeat(' ', plot).ToArray();
		var dot = context.AsciiOnly ? '*' : '•';
		// The values spread across the whole plot, first at its left edge and last at its right.
		for (var i = 0; i < values.Length; i++)
		{
			var column = values.Length == 1 ? 0 : (int)Math.Round(i * (plot - 1.0) / (values.Length - 1));
			var row = LineRows - 1 - (int)Math.Round(Share(values[i], scale) * (LineRows - 1));
			rows[row][column] = dot;
		}

		var edge = context.AsciiOnly ? "|" : "│";
		for (var r = 0; r < LineRows; r++)
		{
			var label = r == 0 ? top : r == LineRows - 1 ? bottom : string.Empty;
			lines.Add(MarkupText.Concat([
				context.PaintLine(static theme => theme.BorderColor, MarkupText.Plain(label.PadLeft(axis) + edge)),
				context.Paint(Ink, MarkupText.Plain(new string(rows[r]).TrimEnd())),
			]));
		}

		// The first and last labels under the ends of the line, so a reader knows what it runs across.
		var first = LabelAt(0);
		var last = LabelAt(Values.Length - 1);
		if (first.Length == 0 && last.Length == 0) return;
		var under = MarkupText.Concat([BlockText.Blank(axis + 1), first]);
		var gap = width - under.DisplayWidth - last.DisplayWidth;
		lines.Add(BlockText.Fit(Values.Length > 1 && gap > 0 ? MarkupText.Concat([under, BlockText.Blank(gap), last]) : under, width));
	}

	/// <inheritdoc/>
	/// <remarks><c>Strength: Str 14, Dex 12, Con 16</c>: the caption, then each label and value.</remarks>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		ArgumentNullException.ThrowIfNull(lines);
		if (Values.IsDefaultOrEmpty) return;
		var said = MarkupText.Join(MarkupText.Plain(", "), Enumerable.Range(0, Values.Length).Select(i =>
			LabelAt(i) is { Length: > 0 } label ? MarkupText.Concat([label, MarkupText.Plain(" " + Number(Values[i]))]) : MarkupText.Plain(Number(Values[i]))));
		if (Caption is { } caption && caption.ToPlainText().Trim().Length > 0) said = MarkupText.Concat([caption, MarkupText.Plain(": "), said]);
		lines.AddRange(said.WrapLines(width));
	}

	/// <inheritdoc/>
	public override BlockMeasure Measure(LayoutContext context, int width)
	{
		if (Values.IsDefaultOrEmpty) return new BlockMeasure(1, 1);
		var natural = Kind switch
		{
			ChartKind.Spark => Values.Length,
			ChartKind.Line => Math.Max(SparkBelow, Values.Length + 6),
			_ => Math.Max(SparkBelow, 40),
		};
		return new BlockMeasure(Math.Min(Values.Length, SparkBelow), Math.Min(width, natural));
	}
}
