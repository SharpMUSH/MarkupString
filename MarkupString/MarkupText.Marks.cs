using System.Collections.Immutable;

namespace MarkupString;

public sealed partial class MarkupText
{
	/// <summary>
	/// <paramref name="milliseconds"/> (since 1970-01-01 UTC) as <paramref name="zone"/> shows it in
	/// <paramref name="style"/>, marked so each reader can be shown it in their own zone. See <see cref="TimeMarkup"/>.
	/// </summary>
	/// <param name="milliseconds">The moment.</param>
	/// <param name="zone">An IANA zone name or an offset (<see cref="TimeMarkup.TryParseZone"/>).</param>
	/// <param name="style">How it is shown.</param>
	/// <param name="now">The moment a relative style counts from.</param>
	/// <exception cref="ArgumentException"><paramref name="zone"/> is not a zone.</exception>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="milliseconds"/> is before year 1 or after year 9999.</exception>
	public static MarkupText When(long milliseconds, string zone, TimeStyle style, DateTimeOffset now) =>
		When(new TimeMarkup(milliseconds, zone?.Trim() ?? string.Empty, style), now);

	/// <summary>
	/// The moment <paramref name="markup"/> names, as its zone shows it in its style, pattern and words, marked so each
	/// reader can be shown it in their own zone.
	/// </summary>
	/// <exception cref="ArgumentException">Its zone is not a zone, or its pattern has an unknown code.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Its moment is before year 1 or after year 9999.</exception>
	public static MarkupText When(TimeMarkup markup, DateTimeOffset now)
	{
		ArgumentNullException.ThrowIfNull(markup);
		var zone = markup.Zone;
		var milliseconds = markup.Milliseconds;
		if (markup.Pattern is not null && !TimeMarkup.IsPattern(markup.Pattern)) throw new ArgumentException("Not a time pattern.", nameof(markup));
		ArgumentException.ThrowIfNullOrEmpty(zone, nameof(markup));
		ArgumentOutOfRangeException.ThrowIfLessThan(milliseconds, TimeMarkup.MinMilliseconds);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(milliseconds, TimeMarkup.MaxMilliseconds);
		if (!TimeMarkup.TryParseZone(zone, out var found)) throw new ArgumentException("Not a time zone.", nameof(markup));
		return Wrap(markup, Plain(markup.Describe(found, now)));
	}

	/// <summary>
	/// <paramref name="text"/> with <paramref name="explanation"/> for a reader to ask for: a page's hover card, and
	/// <c>text (explanation)</c> for everyone else. See <see cref="TipMarkup"/>.
	/// </summary>
	public static MarkupText Tip(MarkupText text, MarkupText explanation)
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(explanation);
		if (explanation.Length == 0) return text;
		var note = explanation.ToPlainText();
		var bracketed = Concat([Wrap(TipBracketMarkup.Instance, " ("), explanation, Wrap(TipBracketMarkup.Instance, ")")]);
		return Wrap(new TipMarkup(note), Concat(text, Wrap(new TipNoteMarkup(note), bracketed)));
	}

	/// <summary><paramref name="text"/> with a copy button after it on a page. See <see cref="CopyMarkup"/>.</summary>
	public static MarkupText Copyable(MarkupText text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return text.Length == 0 ? text : Wrap(new CopyMarkup(text.ToPlainText()), text);
	}

	/// <summary>
	/// The text in a reader's theme: every colour blended from theme colours (<see cref="ColorBlend"/>), as text a
	/// <see cref="ColorGradient"/> with <see cref="ColorGradient.Roles"/> shaded is, worked out again with the colours
	/// <paramref name="tones"/> gives. A theme colour it gives none for keeps the colour it was written with. Layout
	/// blocks are laid out with it through <see cref="Layout.LayoutContext.Tones"/>.
	/// </summary>
	public MarkupText WithTones(Func<ThemeRole, IColorMarkup?> tones)
	{
		ArgumentNullException.ThrowIfNull(tones);
		if (Runs.IsDefaultOrEmpty) return this;

		ImmutableArray<Run>.Builder? toned = null;
		for (var i = 0; i < Runs.Length; i++)
		{
			if (Toned(Runs[i].Markups, tones) is not { } markups) continue;
			if (toned is null)
			{
				toned = ImmutableArray.CreateBuilder<Run>(Runs.Length);
				toned.AddRange(Runs);
			}
			toned[i] = Runs[i] with { Markups = markups };
		}
		return toned is null ? this : new MarkupText(Text, toned.ToImmutable());

		static MarkupSet? Toned(MarkupSet markups, Func<ThemeRole, IColorMarkup?> tones)
		{
			IMarkup[]? layers = null;
			for (var i = 0; i < markups.Count; i++)
			{
				if (markups[i] is not IColorMarkup layer || layer.Toned(tones) is var toned && ReferenceEquals(toned, layer)) continue;
				layers ??= [.. markups];
				layers[i] = toned;
			}
			return layers is null ? null : MarkupSet.Of(layers.AsSpan());
		}
	}

	/// <summary>
	/// The text with every moment (<see cref="TimeMarkup"/>) shown again in <paramref name="zone"/> as seen at
	/// <paramref name="now"/>, keeping its markup: how a renderer that knows its reader's zone shows them their own
	/// time. Layout blocks are laid out with it through <see cref="Layout.LayoutContext.Clock"/>.
	/// </summary>
	public MarkupText WithTimesIn(TimeZoneInfo zone, DateTimeOffset now)
	{
		ArgumentNullException.ThrowIfNull(zone);
		if (Runs.IsDefaultOrEmpty) return this;

		List<Edit>? edits = null;
		for (var i = 0; i < Runs.Length; i++)
		{
			if (Find(Runs[i].Markups) is not { } time) continue;
			var start = Runs[i].Start;
			var end = Runs[i].End;
			var outer = Runs[i].Markups;
			// One moment may span several runs (a colour inside it); they are one stretch, shown once.
			while (i + 1 < Runs.Length && Runs[i + 1].Start == end && Equals(Find(Runs[i + 1].Markups), time))
			{
				i++;
				end = Runs[i].End;
			}

			var shown = time.Describe(zone, now);
			if (string.Equals(Text[start..end], shown, StringComparison.Ordinal)) continue;
			(edits ??= []).Add(new Edit(start, end - start, Wrap(outer, shown)));
		}

		return edits is null ? this : Splice(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(edits));

		static TimeMarkup? Find(MarkupSet markups)
		{
			for (var i = 0; i < markups.Count; i++)
				if (markups[i] is TimeMarkup time) return time;
			return null;
		}
	}
}
