namespace MarkupString.Ansi;

/// <summary>
/// A markup layer carrying terminal formatting. Value-equal through <see cref="Style"/>, so two
/// identically styled spans coalesce.
/// </summary>
public sealed record AnsiMarkup(AnsiStyle Style) : IColorMarkup, IAnsiStyleSource
{
	/// <summary>
	/// <see cref="Style"/>'s hash, worked out on first use. A layer is hashed each time a
	/// <see cref="MarkupSet"/> holding it is built or looked up, and a style is twenty fields.
	/// Zero means not yet known.
	/// </summary>
	private int _hash;

	/// <summary>The formatting this layer applies.</summary>
	/// <remarks>Setting it, as a <c>with</c> expression does after copying the layer, forgets the hash.</remarks>
	public AnsiStyle Style
	{
		get;
		init
		{
			field = value;
			_hash = 0;
		}
	} = Style;

	/// <summary>Value equality through <see cref="Style"/>, the hashes compared first.</summary>
	public bool Equals(AnsiMarkup? other) =>
		ReferenceEquals(this, other)
		|| (other is not null && GetHashCode() == other.GetHashCode() && Style.Equals(other.Style));

	/// <inheritdoc/>
	public override int GetHashCode()
	{
		var hash = _hash;
		if (hash != 0) return hash;
		hash = Style.GetHashCode();
		if (hash == 0) hash = 1;
		_hash = hash;
		return hash;
	}

	/// <inheritdoc/>
	/// <remarks>A palette colour is resolved to its usual RGB value; the terminal's default has none.</remarks>
	public RgbColor? Foreground => Style.Foreground?.ToRgb() is { } rgb ? new RgbColor(rgb.R, rgb.G, rgb.B) : null;

	/// <inheritdoc/>
	/// <remarks>A palette colour is resolved to its usual RGB value; the terminal's default has none.</remarks>
	public RgbColor? Background => Style.Background?.ToRgb() is { } rgb ? new RgbColor(rgb.R, rgb.G, rgb.B) : null;

	/// <inheritdoc/>
	/// <remarks>
	/// Everything else about the style is kept, and the colour this layer had is what a client with only
	/// the sixteen standard colours is sent (<see cref="AnsiStyle.StandardForeground"/>).
	/// </remarks>
	public IColorMarkup WithForeground(RgbColor color) => WithForeground(new AnsiColor.Rgb(color.R, color.G, color.B));

	/// <inheritdoc/>
	/// <remarks>The blend is kept on the colour (<see cref="AnsiColor.Rgb.Blend"/>).</remarks>
	public IColorMarkup WithForeground(ColorBlend blend)
	{
		ArgumentNullException.ThrowIfNull(blend);
		return WithForeground(Blended(blend));
	}

	private AnsiMarkup WithForeground(AnsiColor.Rgb color) =>
		this with
		{
			Style = Style with
			{
				Foreground = color,
				StandardForeground = Style.StandardForeground ?? Style.Foreground,
			}
		};

	/// <inheritdoc/>
	/// <remarks>
	/// The colour a client with only the sixteen standard colours is sent becomes the theme's for the nearer end of the
	/// blend.
	/// </remarks>
	public IColorMarkup Toned(Func<ThemeRole, IColorMarkup?> tones)
	{
		ArgumentNullException.ThrowIfNull(tones);
		if (Style.Foreground is not AnsiColor.Rgb { Blend: { } blend }) return this;
		var nearest = blend.NearestRole is { } role ? (tones(role) as AnsiMarkup)?.Style : null;
		return this with
		{
			Style = Style with
			{
				Foreground = Blended(blend.Toned(tones)),
				StandardForeground = nearest?.StandardForeground ?? nearest?.Foreground ?? Style.StandardForeground,
			}
		};
	}

	private static AnsiColor.Rgb Blended(ColorBlend blend)
	{
		var color = blend.Color;
		return new AnsiColor.Rgb(color.R, color.G, color.B) { Blend = blend };
	}

	/// <inheritdoc/>
	/// <remarks>This layer is terminal formatting and nothing else, so it folds in every format.</remarks>
	public bool TryGetAnsiStyle(MarkupFormat format, out AnsiStyle style)
	{
		style = Style;
		return true;
	}

	/// <summary>
	/// Builds a markup from individual attributes. A <see langword="null"/> colour means the span
	/// does not set that colour.
	/// </summary>
	public static AnsiMarkup Create(
		AnsiColor? foreground = null,
		AnsiColor? background = null,
		string? linkText = null,
		string? linkUrl = null,
		LinkKind linkKind = LinkKind.Url,
		bool blink = false,
		bool bold = false,
		bool clear = false,
		bool faint = false,
		bool inverted = false,
		bool italic = false,
		bool overlined = false,
		bool underlined = false,
		bool strikeThrough = false) =>
		new(new AnsiStyle
		{
			Foreground = foreground,
			Background = background,
			LinkText = linkText,
			LinkUrl = linkUrl,
			LinkKind = linkKind,
			Blink = blink,
			Bold = bold,
			Clear = clear,
			Faint = faint,
			Inverted = inverted,
			Italic = italic,
			Overlined = overlined,
			Underlined = underlined,
			StrikeThrough = strikeThrough
		});
}
