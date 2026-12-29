using System.Text.Json;
namespace MarkupString.Ansi;

/// <summary>
/// Reads and writes <see cref="AnsiMarkup"/> in the serializer's envelope, under kind
/// <c>"ansi"</c>.
/// </summary>
/// <remarks>
/// <para>
/// Keys are two characters because a game database holds one of these objects per distinct style
/// per attribute: <c>f</c>/<c>g</c> are the foreground and background, <c>fs</c> the foreground a sixteen-colour client is sent instead,
/// <c>fb</c> the blend of theme colours the foreground is the colour of, <c>lt</c>/<c>lu</c>/<c>lk</c>
/// the link's hint, target and kind, and the remaining flags (<c>bl bo cl fa in it ov un st</c>)
/// are written as <c>1</c> only when set and read back by presence.
/// </para>
/// <para>
/// A colour is <c>"d"</c> (the terminal default), an integer 0-255 (a palette index: 0-15 is the
/// standard palette, its bright half offset by 8) or <c>"#rrggbb"</c>. Rows written before the
/// colour model became semantic carry the raw SGR bytes as an array instead — <c>[31]</c>,
/// <c>[1,34]</c>, <c>[38,5,200]</c> and friends — and are still read.
/// </para>
/// </remarks>
public sealed class AnsiMarkupCodec : IMarkupCodec
{
	/// <inheritdoc/>
	public string Kind => "ansi";

	/// <inheritdoc/>
	public Type MarkupType => typeof(AnsiMarkup);

	/// <inheritdoc/>
	public void Write(Utf8JsonWriter writer, IMarkup markup)
	{
		ArgumentNullException.ThrowIfNull(writer);
		ArgumentNullException.ThrowIfNull(markup);

		var style = ((AnsiMarkup)markup).Style;

		WriteColor(writer, "f", style.Foreground);
		WriteColor(writer, "g", style.Background);
		WriteColor(writer, "fs", style.StandardForeground);

		if (style.Foreground is AnsiColor.Rgb { Blend: { } blend }) WriteBlend(writer, blend);

		if (style.LinkText is { Length: > 0 }) writer.WriteString("lt", style.LinkText);
		if (style.LinkUrl is { Length: > 0 }) writer.WriteString("lu", style.LinkUrl);
		if (style.LinkKind != LinkKind.Url) writer.WriteNumber("lk", (int)style.LinkKind);

		if (style.Blink) writer.WriteNumber("bl", 1);
		if (style.Bold) writer.WriteNumber("bo", 1);
		if (style.Clear) writer.WriteNumber("cl", 1);
		if (style.Faint) writer.WriteNumber("fa", 1);
		if (style.Inverted) writer.WriteNumber("in", 1);
		if (style.Italic) writer.WriteNumber("it", 1);
		if (style.Overlined) writer.WriteNumber("ov", 1);
		if (style.Underlined) writer.WriteNumber("un", 1);
		if (style.StrikeThrough) writer.WriteNumber("st", 1);
		if (style.Concealed) writer.WriteNumber("cn", 1);
		if (style.BlinkOff) writer.WriteNumber("nbl", 1);
		if (style.BoldOff) writer.WriteNumber("nbo", 1);
		if (style.InvertedOff) writer.WriteNumber("nin", 1);
		if (style.UnderlinedOff) writer.WriteNumber("nun", 1);
	}

	/// <inheritdoc/>
	/// <remarks>
	/// One pass over the object's properties, rather than a lookup for each key the style can carry: an object holds
	/// two or three of the twenty. A key written more than once reads as its last value, as a lookup by name does.
	/// </remarks>
	public IMarkup Read(JsonElement element)
	{
		// The values are kept and read after the loop, so only the one that counts is read: an earlier value of a key
		// written twice is never read, as a lookup by name never reads it.
		JsonElement? f = null, g = null, fs = null, fb = null, lt = null, lu = null, lk = null;
		bool blink = false, bold = false, clear = false, faint = false, inverted = false, italic = false, overlined = false,
			underlined = false, strikeThrough = false, concealed = false, blinkOff = false, boldOff = false, invertedOff = false,
			underlinedOff = false;

		foreach (var property in element.EnumerateObject())
		{
			var value = property.Value;
			if (property.NameEquals("f"u8)) f = value;
			else if (property.NameEquals("g"u8)) g = value;
			else if (property.NameEquals("bo"u8)) bold = true;
			else if (property.NameEquals("un"u8)) underlined = true;
			else if (property.NameEquals("fs"u8)) fs = value;
			else if (property.NameEquals("fb"u8)) fb = value;
			else if (property.NameEquals("lu"u8)) lu = value;
			else if (property.NameEquals("lt"u8)) lt = value;
			else if (property.NameEquals("lk"u8)) lk = value;
			else if (property.NameEquals("it"u8)) italic = true;
			else if (property.NameEquals("bl"u8)) blink = true;
			else if (property.NameEquals("cl"u8)) clear = true;
			else if (property.NameEquals("fa"u8)) faint = true;
			else if (property.NameEquals("in"u8)) inverted = true;
			else if (property.NameEquals("ov"u8)) overlined = true;
			else if (property.NameEquals("st"u8)) strikeThrough = true;
			else if (property.NameEquals("cn"u8)) concealed = true;
			else if (property.NameEquals("nbl"u8)) blinkOff = true;
			else if (property.NameEquals("nbo"u8)) boldOff = true;
			else if (property.NameEquals("nin"u8)) invertedOff = true;
			else if (property.NameEquals("nun"u8)) underlinedOff = true;
		}

		var foreground = f is { } fValue ? ReadColor(fValue) : null;
		if (foreground is AnsiColor.Rgb rgb && fb is { } fbValue && ReadBlend(fbValue) is { } blend) foreground = rgb with { Blend = blend };
		var background = g is { } gValue ? ReadColor(gValue) : null;
		var standardForeground = fs is { } fsValue ? ReadColor(fsValue) : null;
		var linkText = lt is { } ltValue ? ReadString(ltValue) : null;
		var linkUrl = lu is { } luValue ? ReadString(luValue) : null;
		var linkKind = lk is { ValueKind: JsonValueKind.Number } lkValue && lkValue.TryGetInt32(out var kind) && kind == (int)LinkKind.Command
			? LinkKind.Command
			: LinkKind.Url;

		return new AnsiMarkup(new AnsiStyle
		{
			Foreground = foreground,
			Background = background,
			StandardForeground = standardForeground,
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
			StrikeThrough = strikeThrough,
			Concealed = concealed,
			BlinkOff = blinkOff,
			BoldOff = boldOff,
			InvertedOff = invertedOff,
			UnderlinedOff = underlinedOff,
		});
	}

	/// <summary>
	/// A blend as <c>["#ff0000","primary","#0000ff",null,0.25]</c>: each colour and the theme colour it stands for, how
	/// far from the first to the second, and then the space when it is not Oklch.
	/// </summary>
	private static void WriteBlend(Utf8JsonWriter writer, ColorBlend blend)
	{
		writer.WriteStartArray("fb");
		End(blend.From, blend.FromRole);
		End(blend.To, blend.ToRole);
		writer.WriteNumberValue(blend.Amount);
		if (blend.Space != GradientSpace.Oklch) writer.WriteStringValue(blend.Space.ToString().ToLowerInvariant());
		writer.WriteEndArray();

		void End(RgbColor color, ThemeRole? role)
		{
			writer.WriteStringValue(color.ToHex());
			if (role is { } named) writer.WriteStringValue(ThemePalette.RoleName(named));
			else writer.WriteNullValue();
		}
	}

	/// <summary>The blend <see cref="WriteBlend"/> wrote, or null when any of it cannot be read, which leaves the colour alone.</summary>
	private static ColorBlend? ReadBlend(JsonElement value)
	{
		if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() is not (5 or 6)) return null;
		if (!ColorMath.TryParseHex(ReadString(value[0]) ?? string.Empty, out var from) || !ColorMath.TryParseHex(ReadString(value[2]) ?? string.Empty, out var to)) return null;
		if (!TryReadRole(value[1], out var fromRole) || !TryReadRole(value[3], out var toRole)) return null;
		if (value[4].ValueKind != JsonValueKind.Number || !value[4].TryGetDouble(out var amount) || amount is not (>= 0 and <= 1)) return null;
		var space = GradientSpace.Oklch;
		if (value.GetArrayLength() == 6 && (!Enum.TryParse(ReadString(value[5]), ignoreCase: true, out space) || !Enum.IsDefined(space))) return null;
		return new ColorBlend(from, to, amount, space) { FromRole = fromRole, ToRole = toRole };
	}

	private static bool TryReadRole(JsonElement value, out ThemeRole? role)
	{
		role = null;
		if (value.ValueKind == JsonValueKind.Null) return true;
		if (ReadString(value) is not { } name || !ThemePalette.TryParseRole(name, out var named)) return false;
		role = named;
		return true;
	}

	private static string? ReadString(JsonElement value) =>
		value.ValueKind == JsonValueKind.String ? value.GetString() : null;

	private static void WriteColor(Utf8JsonWriter writer, string name, AnsiColor? color)
	{
		switch (color)
		{
			case null:
				break;
			case AnsiColor.Default:
				writer.WriteString(name, "d");
				break;
			case AnsiColor.Standard standard:
				writer.WriteNumber(name, standard.Bright ? standard.Index + 8 : standard.Index);
				break;
			case AnsiColor.Xterm xterm:
				writer.WriteNumber(name, xterm.Index);
				break;
			case AnsiColor.Rgb rgb:
				writer.WriteString(name, rgb.ToHex());
				break;
		}
	}

	/// <summary>
	/// Reads a colour in any form the wire has ever carried. Anything unrecognised reads as unset
	/// rather than throwing: losing a colour on one corrupt row beats failing the read that carries
	/// it.
	/// </summary>
	private static AnsiColor? ReadColor(JsonElement value) =>
		value.ValueKind switch
		{
			JsonValueKind.String => FromHex(value.GetString()),
			JsonValueKind.Number => value.TryGetInt32(out var index) ? FromPaletteIndex(index) : null,
			JsonValueKind.Array => FromLegacyCodes(value),
			_ => null
		};

	private static AnsiColor? FromHex(string? text)
	{
		if (string.IsNullOrEmpty(text)) return null;
		if (text == "d") return AnsiColor.Default.Instance;

		// Legacy "#rrggbbaa": the alpha channel had no terminal meaning and is dropped.
		var hex = text.Length == 9 && text[0] == '#' ? text.AsSpan(0, 7) : text.AsSpan();

		return AnsiColor.TryParseHex(hex, out var rgb) ? rgb : null;
	}

	/// <summary>
	/// 0-15 names a standard colour (8-15 being its bright half), which keeps the sixteen colours
	/// every client agrees on out of the <c>38;5;n</c> form; everything above is an xterm index.
	/// </summary>
	private static AnsiColor? FromPaletteIndex(int index) => index switch
	{
		< 0 or > 255 => null,
		< 8 => new AnsiColor.Standard((byte)index, false),
		< 16 => new AnsiColor.Standard((byte)(index - 8), true),
		_ => new AnsiColor.Xterm((byte)index)
	};

	private static AnsiColor? FromLegacyCodes(JsonElement array)
	{
		Span<int> codes = stackalloc int[5];
		var count = 0;

		foreach (var entry in array.EnumerateArray())
		{
			if (count == codes.Length) return null;
			if (entry.ValueKind != JsonValueKind.Number || !entry.TryGetInt32(out var code)) return null;
			codes[count++] = code;
		}

		return count switch
		{
			1 => FromSgrCode(codes[0], bright: false),

			// [1,n]: a PennMUSH highlight riding on the colour that follows it.
			2 when codes[0] == 1 => FromSgrCode(codes[1], bright: true),

			3 when codes[0] is 38 or 48 && codes[1] == 5 && codes[2] is >= 0 and <= 255 =>
				new AnsiColor.Xterm((byte)codes[2]),

			5 when codes[0] is 38 or 48 && codes[1] == 2
				&& codes[2] is >= 0 and <= 255 && codes[3] is >= 0 and <= 255 && codes[4] is >= 0 and <= 255 =>
				new AnsiColor.Rgb((byte)codes[2], (byte)codes[3], (byte)codes[4]),

			_ => null
		};
	}

	private static AnsiColor? FromSgrCode(int code, bool bright) => code switch
	{
		>= 30 and <= 37 => new AnsiColor.Standard((byte)(code - 30), bright),
		>= 40 and <= 47 => new AnsiColor.Standard((byte)(code - 40), bright),
		>= 90 and <= 97 when !bright => new AnsiColor.Standard((byte)(code - 90), true),
		>= 100 and <= 107 when !bright => new AnsiColor.Standard((byte)(code - 100), true),
		39 or 49 when !bright => AnsiColor.Default.Instance,
		_ => null
	};
}
