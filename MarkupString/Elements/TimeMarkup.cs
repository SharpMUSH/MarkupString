using System.Globalization;
using System.Text;

namespace MarkupString;

/// <summary>How a <see cref="TimeMarkup"/> shows its moment.</summary>
public enum TimeStyle
{
	/// <summary>The day: <c>Thu 24 Dec 2026</c>.</summary>
	Date,

	/// <summary>The time of day and the zone: <c>20:00 UTC-6</c>.</summary>
	Time,

	/// <summary>The day, the time and the zone: <c>Thu 24 Dec 2026 20:00 UTC-6</c>.</summary>
	Both,

	/// <summary>How far off it is, in one unit: <c>in 3 days</c>, <c>5 minutes ago</c>.</summary>
	Relative,

	/// <summary>How long until it, in two units, which a page keeps counting down: <c>in 2 hours 5 minutes</c>.</summary>
	Countdown,
}

/// <summary>
/// Marks the text it wraps as a moment, so each reader can be shown it in their own time zone. The text is the
/// moment as the author's zone shows it (<see cref="Describe"/>), which every reader that does nothing more sees.
/// <see cref="MarkupText.When(TimeMarkup, DateTimeOffset)"/> builds one.
/// </summary>
/// <remarks>
/// HTML writes a <c>&lt;time&gt;</c> element whose <c>datetime</c> is the moment in UTC, for the page to show in the
/// reader's zone and to count down. A renderer that knows a reader's zone shows it there with
/// <see cref="MarkupText.WithTimesIn"/> (and <see cref="Layout.LayoutContext.Clock"/> inside a layout).
/// </remarks>
/// <param name="Milliseconds">The moment, in milliseconds since 1970-01-01 UTC.</param>
/// <param name="Zone">The zone the text shows it in: an IANA name (<c>America/Chicago</c>) or an offset (<c>+02:00</c>).</param>
/// <param name="Style">How the text shows it.</param>
public sealed record TimeMarkup(long Milliseconds, string Zone, TimeStyle Style) : IMarkup
{
	/// <summary>
	/// For <see cref="TimeStyle.Date"/>, <see cref="TimeStyle.Time"/> and <see cref="TimeStyle.Both"/>, the shape to
	/// write the moment in instead of the style's own: a <c>timefmt()</c> pattern of <c>$</c>-codes (<c>$H:$M</c>), or a
	/// named form, <c>iso</c>, <c>rfc</c>, <c>short</c> or <c>long</c> (<see cref="Forms"/>). Null for the style's own.
	/// </summary>
	public string? Pattern { get; init; }

	/// <summary>For a relative time or a countdown still to come, the words before it in place of <c>in</c>: <c>due in</c>, <c>starts in</c>.</summary>
	public string? Ahead { get; init; }

	/// <summary>
	/// For a relative time or a countdown past its moment, the words before it in place of the words after it
	/// (<c>ago</c>, and <c>started … ago</c> for a countdown): <c>overdue by</c>, <c>ended</c>.
	/// </summary>
	public string? Past { get; init; }

	/// <summary>The named forms a <see cref="Pattern"/> may be, each as its <c>timefmt()</c> pattern.</summary>
	public static IReadOnlyDictionary<string, string> Forms { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["iso"] = "$Y-$m-$dT$H:$M:$S$Z",
		["rfc"] = "$a, $d $b $Y $H:$M:$S $z",
		["short"] = "$Y-$m-$d $H:$M",
		["long"] = "$A $e $B $Y, $H:$M $N",
	};

	/// <summary>The <c>$</c>-codes a <see cref="Pattern"/> may use: <c>timefmt()</c>'s, and <c>$e</c> (the day without its 0), <c>$z</c> (<c>-0600</c>) and <c>$N</c> (<c>UTC-6</c>).</summary>
	public const string Codes = "$aAbBcdeHIjmMNpPSUwWxXyYzZ";

	/// <summary>Whether <paramref name="pattern"/> is a named form, or a pattern whose every <c>$</c> starts a known code.</summary>
	public static bool IsPattern(string? pattern)
	{
		if (string.IsNullOrEmpty(pattern)) return false;
		if (Forms.ContainsKey(pattern)) return true;
		for (var i = 0; i < pattern.Length; i++)
		{
			if (pattern[i] != '$') continue;
			if (i + 1 >= pattern.Length || !Codes.Contains(pattern[i + 1], StringComparison.Ordinal)) return false;
			i++;
		}
		return true;
	}

	/// <summary><paramref name="local"/> written in <paramref name="pattern"/>, a named form or <c>$</c>-codes; an unknown code is left as it is.</summary>
	public static string Format(DateTimeOffset local, string pattern)
	{
		ArgumentNullException.ThrowIfNull(pattern);
		if (Forms.TryGetValue(pattern, out var named)) pattern = named;
		var builder = new StringBuilder(pattern.Length * 2);
		for (var i = 0; i < pattern.Length; i++)
		{
			if (pattern[i] != '$' || i + 1 >= pattern.Length)
			{
				builder.Append(pattern[i]);
				continue;
			}
			var code = pattern[++i];
			builder.Append(code switch
			{
				'$' => "$",
				'a' => local.ToString("ddd", CultureInfo.InvariantCulture),
				'A' => local.ToString("dddd", CultureInfo.InvariantCulture),
				'b' => local.ToString("MMM", CultureInfo.InvariantCulture),
				'B' => local.ToString("MMMM", CultureInfo.InvariantCulture),
				'c' => local.ToString("f", CultureInfo.InvariantCulture),
				'd' => local.ToString("dd", CultureInfo.InvariantCulture),
				'e' => local.Day.ToString(CultureInfo.InvariantCulture),
				'H' => local.ToString("HH", CultureInfo.InvariantCulture),
				'I' => local.ToString("hh", CultureInfo.InvariantCulture),
				'j' => local.DayOfYear.ToString("D3", CultureInfo.InvariantCulture),
				'm' => local.ToString("MM", CultureInfo.InvariantCulture),
				'M' => local.ToString("mm", CultureInfo.InvariantCulture),
				'N' => OffsetName(local.Offset),
				'p' or 'P' => local.ToString("tt", CultureInfo.InvariantCulture),
				'S' => local.ToString("ss", CultureInfo.InvariantCulture),
				'U' => Week(local, DayOfWeek.Sunday),
				'w' => ((int)local.DayOfWeek).ToString(CultureInfo.InvariantCulture),
				'W' => Week(local, DayOfWeek.Monday),
				'x' => local.ToString("d", CultureInfo.InvariantCulture),
				'X' => local.ToString("T", CultureInfo.InvariantCulture),
				'y' => local.ToString("yy", CultureInfo.InvariantCulture),
				'Y' => local.ToString("yyyy", CultureInfo.InvariantCulture),
				'z' => local.ToString("zzz", CultureInfo.InvariantCulture).Replace(":", string.Empty, StringComparison.Ordinal),
				'Z' => local.ToString("zzz", CultureInfo.InvariantCulture),
				_ => "$" + code,
			});
		}
		return builder.ToString();
	}

	/// <summary>The week of the year, as <c>timefmt()</c>'s <c>$U</c> (weeks from the first Sunday) and <c>$W</c> (from the first Monday) count it.</summary>
	private static string Week(DateTimeOffset local, DayOfWeek first)
	{
		var start = new DateTimeOffset(local.Year, 1, 1, 0, 0, 0, local.Offset);
		var firstDay = start.AddDays(((int)first - (int)start.DayOfWeek + 7) % 7);
		var week = local < firstDay ? 0 : (int)((local - firstDay).TotalDays / 7) + 1;
		return week.ToString("D2", CultureInfo.InvariantCulture);
	}

	/// <summary>The earliest moment one may name: 0001-01-01 UTC.</summary>
	public static long MinMilliseconds { get; } = DateTimeOffset.MinValue.ToUnixTimeMilliseconds();

	/// <summary>The latest moment one may name: 9999-12-31 UTC.</summary>
	public static long MaxMilliseconds { get; } = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

	/// <summary>The moment.</summary>
	public DateTimeOffset Instant => DateTimeOffset.FromUnixTimeMilliseconds(Math.Clamp(Milliseconds, MinMilliseconds, MaxMilliseconds));

	/// <summary>
	/// Reads a zone: an IANA name (<c>America/Chicago</c>), <c>UTC</c> or <c>Z</c>, or an offset from UTC —
	/// <c>+02:00</c>, <c>-0530</c>, <c>+2</c>, <c>UTC-6</c>.
	/// </summary>
	public static bool TryParseZone(string? text, out TimeZoneInfo zone)
	{
		zone = TimeZoneInfo.Utc;
		var name = text?.Trim();
		if (string.IsNullOrEmpty(name)) return false;
		if (name.Equals("UTC", StringComparison.OrdinalIgnoreCase) || name.Equals("Z", StringComparison.OrdinalIgnoreCase)
			|| name.Equals("GMT", StringComparison.OrdinalIgnoreCase)) return true;

		var offsetText = name.StartsWith("UTC", StringComparison.OrdinalIgnoreCase) || name.StartsWith("GMT", StringComparison.OrdinalIgnoreCase)
			? name[3..]
			: name;
		if (offsetText.Length > 0 && offsetText[0] is '+' or '-')
		{
			if (!TryParseOffset(offsetText, out var offset)) return false;
			zone = offset == TimeSpan.Zero
				? TimeZoneInfo.Utc
				: TimeZoneInfo.CreateCustomTimeZone(OffsetName(offset), offset, OffsetName(offset), OffsetName(offset));
			return true;
		}

		// Only names that look like a zone's, so a stray word is never read as a file path.
		foreach (var c in name)
			if (!(char.IsAsciiLetterOrDigit(c) || c is '/' or '_' or '-' or '+')) return false;
		try
		{
			zone = TimeZoneInfo.FindSystemTimeZoneById(name);
			return true;
		}
		catch (TimeZoneNotFoundException)
		{
			return false;
		}
		catch (InvalidTimeZoneException)
		{
			return false;
		}
	}

	private static bool TryParseOffset(string text, out TimeSpan offset)
	{
		offset = TimeSpan.Zero;
		var sign = text[0] == '-' ? -1 : 1;
		var rest = text[1..];
		int hours, minutes = 0;
		var colon = rest.IndexOf(':');
		if (colon >= 0)
		{
			if (!int.TryParse(rest[..colon], NumberStyles.None, CultureInfo.InvariantCulture, out hours)
				|| !int.TryParse(rest[(colon + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out minutes)) return false;
		}
		else if (rest.Length is 3 or 4)
		{
			if (!int.TryParse(rest[..^2], NumberStyles.None, CultureInfo.InvariantCulture, out hours)
				|| !int.TryParse(rest[^2..], NumberStyles.None, CultureInfo.InvariantCulture, out minutes)) return false;
		}
		else if (!int.TryParse(rest, NumberStyles.None, CultureInfo.InvariantCulture, out hours)) return false;

		if (hours > 14 || minutes > 59 || (hours == 14 && minutes > 0)) return false;
		offset = TimeSpan.FromMinutes(sign * (hours * 60 + minutes));
		return true;
	}

	/// <summary>An offset as the text names it: <c>UTC</c>, <c>UTC-6</c>, <c>UTC+5:30</c>.</summary>
	public static string OffsetName(TimeSpan offset)
	{
		if (offset == TimeSpan.Zero) return "UTC";
		var sign = offset < TimeSpan.Zero ? '-' : '+';
		var whole = offset.Duration();
		return whole.Minutes == 0
			? string.Create(CultureInfo.InvariantCulture, $"UTC{sign}{whole.Hours}")
			: string.Create(CultureInfo.InvariantCulture, $"UTC{sign}{whole.Hours}:{whole.Minutes:00}");
	}

	/// <summary>
	/// The moment in <paramref name="zone"/>, in this markup's <see cref="Style"/>, as seen at <paramref name="now"/>
	/// (which only <see cref="TimeStyle.Relative"/> and <see cref="TimeStyle.Countdown"/> read). Always in English,
	/// in one fixed shape, so a listen pattern or a log reads it the same way everywhere.
	/// </summary>
	public string Describe(TimeZoneInfo zone, DateTimeOffset now)
	{
		ArgumentNullException.ThrowIfNull(zone);
		var local = TimeZoneInfo.ConvertTime(Instant, zone);
		var named = OffsetName(local.Offset);
		if (Pattern is { Length: > 0 } pattern && Style is TimeStyle.Date or TimeStyle.Time or TimeStyle.Both) return Format(local, pattern);
		return Style switch
		{
			TimeStyle.Date => local.ToString("ddd d MMM yyyy", CultureInfo.InvariantCulture),
			TimeStyle.Time => local.ToString("HH:mm", CultureInfo.InvariantCulture) + " " + named,
			TimeStyle.Relative => Relative(Instant - now, units: 1),
			TimeStyle.Countdown => Relative(Instant - now, units: 2),
			_ => local.ToString("ddd d MMM yyyy HH:mm", CultureInfo.InvariantCulture) + " " + named,
		};
	}

	/// <summary><c>in 3 days</c>, <c>5 minutes ago</c>, <c>now</c>; a countdown past its moment <c>started 5 minutes ago</c>.</summary>
	private string Relative(TimeSpan until, int units)
	{
		var whole = until.Duration();
		if (whole < TimeSpan.FromMinutes(1)) return "now";

		var parts = new List<string>(units);
		var left = whole;
		foreach (var (size, name) in Units)
		{
			if (left < size && parts.Count == 0) continue;
			var count = (long)(left.Ticks / size.Ticks);
			if (count > 0) parts.Add(string.Create(CultureInfo.InvariantCulture, $"{count} {name}{(count == 1 ? string.Empty : "s")}"));
			left -= TimeSpan.FromTicks(size.Ticks * count);
			if (parts.Count == units || count == 0 && parts.Count > 0) break;
		}

		var said = string.Join(' ', parts);
		if (until > TimeSpan.Zero) return (string.IsNullOrWhiteSpace(Ahead) ? "in" : Ahead.Trim()) + " " + said;
		if (!string.IsNullOrWhiteSpace(Past)) return Past.Trim() + " " + said;
		return Style == TimeStyle.Countdown ? "started " + said + " ago" : said + " ago";
	}

	private static readonly (TimeSpan Size, string Name)[] Units =
	[
		(TimeSpan.FromDays(365), "year"),
		(TimeSpan.FromDays(30), "month"),
		(TimeSpan.FromDays(7), "week"),
		(TimeSpan.FromDays(1), "day"),
		(TimeSpan.FromHours(1), "hour"),
		(TimeSpan.FromMinutes(1), "minute"),
	];

	/// <summary>The style's name as written in a page's <c>data-style</c> and the JSON form.</summary>
	public static string StyleName(TimeStyle style) => style.ToString().ToLowerInvariant();

	/// <summary>The moment in UTC as ISO 8601, for HTML's <c>datetime</c>.</summary>
	public string IsoInstant()
	{
		var builder = new StringBuilder(24);
		builder.Append(Instant.UtcDateTime.ToString(Instant.Millisecond == 0 ? "yyyy-MM-dd'T'HH:mm:ss" : "yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture));
		builder.Append('Z');
		return builder.ToString();
	}
}
