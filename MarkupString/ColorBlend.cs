using System.Globalization;

namespace MarkupString;

/// <summary>
/// A colour blended from two others, at least one of them a theme colour. A character that a
/// <see cref="ColorGradient"/> coloured carries it beside the colour worked out for it, so the colour can be worked out
/// again for a reader with another theme (<see cref="MarkupText.WithTones"/>), or by the browser on a page.
/// </summary>
/// <param name="From">The first colour.</param>
/// <param name="To">The second colour.</param>
/// <param name="Amount">How much of the way from <paramref name="From"/> to <paramref name="To"/>, 0 to 1.</param>
/// <param name="Space">The space the two are blended in.</param>
public sealed record ColorBlend(RgbColor From, RgbColor To, double Amount, GradientSpace Space = GradientSpace.Oklch)
{
	/// <summary>The theme colour <see cref="From"/> stands for, or null when it is only itself.</summary>
	public ThemeRole? FromRole { get; init; }

	/// <summary>The theme colour <see cref="To"/> stands for, or null when it is only itself.</summary>
	public ThemeRole? ToRole { get; init; }

	/// <summary>The theme colour of the nearer end, or null when that end stands for none.</summary>
	public ThemeRole? NearestRole => Amount < 0.5 ? FromRole : ToRole;

	/// <summary>The blended colour.</summary>
	public RgbColor Color => ColorGradient.Blend(From, To, Amount, Space);

	/// <summary>
	/// The same blend with each end that stands for a theme colour in the colour <paramref name="tones"/> gives it; an
	/// end it gives no colour keeps its own.
	/// </summary>
	public ColorBlend Toned(Func<ThemeRole, IColorMarkup?> tones)
	{
		ArgumentNullException.ThrowIfNull(tones);
		return this with
		{
			From = FromRole is { } from && tones(from)?.Foreground is { } fromColor ? fromColor : From,
			To = ToRole is { } to && tones(to)?.Foreground is { } toColor ? toColor : To,
		};
	}

	/// <summary>
	/// The blend as a CSS colour, <c>color-mix(in oklch, var(--ms-tone-primary, #ff0000), #0000ff 25%)</c>: an end that
	/// stands for a theme colour as its CSS variable, with its own colour as the fallback.
	/// </summary>
	public string ToCss()
	{
		var percent = Math.Round(Amount * 100, 1);
		return percent <= 0 ? Css(From, FromRole)
			: percent >= 100 ? Css(To, ToRole)
			: string.Create(CultureInfo.InvariantCulture,
				$"color-mix(in {Space.ToString().ToLowerInvariant()}, {Css(From, FromRole)}, {Css(To, ToRole)} {percent:0.#}%)");
	}

	/// <summary><paramref name="color"/> for a page: as the CSS variable of <paramref name="role"/> when it stands for one.</summary>
	internal static string Css(RgbColor color, ThemeRole? role) => role is { } named
		? $"var(--ms-tone-{ThemePalette.RoleName(named)}, {color.ToHex()})"
		: color.ToHex();
}
