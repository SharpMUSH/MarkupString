using System.Buffers;
using System.Net;
namespace MarkupString.Ansi;

/// <summary>
/// Renders a run as one HTML element: the folded style becomes a single
/// <c>&lt;span style="…" class="…"&gt;</c>, with colours as inline hex (they are open-ended, so a
/// stylesheet cannot enumerate them) and attributes as <c>ms-*</c> classes (a fixed set, which a
/// stylesheet can). A link becomes the anchor inside that span. The sixteen standard colours are
/// written as <c>var(--ms-ansi-N, #hex)</c>, and as a background <c>var(--ms-ansi-bg-N, var(--ms-ansi-N, #hex))</c>,
/// so a page can set its own as a terminal's colour scheme does (<see cref="AnsiCss"/>), and shows the usual
/// colour when it does not. A colour blended from theme colours (<see cref="AnsiColor.Rgb.Blend"/>) is written as
/// that blend of <c>--ms-tone-*</c> variables, and the span has the class <c>ms-toned</c>, so a page can set those.
/// </summary>
public sealed class AnsiHtmlEmitter : IMarkupSetEmitter
{
	/// <inheritdoc/>
	public MarkupFormat Format => MarkupFormat.Html;

	/// <inheritdoc/>
	public bool TryEmit(MarkupSet set, ReadOnlySpan<char> body, in EmitContext context, IBufferWriter<char> output)
	{
		ArgumentNullException.ThrowIfNull(set);
		ArgumentNullException.ThrowIfNull(output);

		AnsiEmitterSupport.EmitSegmented(set, body, context, output, WriteSpan);
		return true;
	}

	/// <summary>Writes one stretch of folded layers as a span, with the anchor inside it.</summary>
	private static void WriteSpan(in AnsiStyle style, ReadOnlySpan<char> body, in EmitContext context, IBufferWriter<char> output)
	{
		// Reverse video swaps the two colours rather than asking the browser to.
		var (foreground, background) = style.Inverted
			? (style.Background, style.Foreground)
			: (style.Foreground, style.Background);

		// The terminal default has no fixed value, so it contributes no declaration and the page's
		// own colour shows through.
		var foregroundHex = CssOf(foreground);
		var backgroundHex = CssOf(background);
		var foregroundSlot = SlotOf(foreground);
		var backgroundSlot = SlotOf(background);
		var hasStyle = foregroundHex.Length > 0 || backgroundHex.Length > 0;

		// Reverse video with one colour swaps it with the page's default on the other side, as a terminal
		// does: the default background becomes the text colour, or the default text colour the background.
		// These are the properties ms-invert swaps with, so both cases agree.
		if (hasStyle && style.Inverted)
		{
			if (foregroundHex.Length == 0) foregroundHex = InvertedForeground;
			if (backgroundHex.Length == 0) backgroundHex = InvertedBackground;
		}
		var toned = style.Foreground is AnsiColor.Rgb { Blend: not null } || style.Background is AnsiColor.Rgb { Blend: not null };
		var hasClasses = toned || HasClasses(style, hasStyle);

		if (!hasStyle && !hasClasses)
		{
			WriteAnchored(style, body, context.Registry.Links, output);
			return;
		}

		output.Write("<span");

		if (hasStyle)
		{
			output.Write(" style=\"");
			if (foregroundHex.Length > 0)
			{
				output.Write("color: ");
				WriteColor(foregroundSlot, foregroundHex, background: false, output);
			}
			if (foregroundHex.Length > 0 && backgroundHex.Length > 0) output.Write("; ");
			if (backgroundHex.Length > 0)
			{
				output.Write("background-color: ");
				WriteColor(backgroundSlot, backgroundHex, background: true, output);
			}
			output.Write("\"");
		}

		if (hasClasses)
		{
			output.Write(" class=\"");
			WriteClasses(style, hasStyle, toned, output);
			output.Write("\"");
		}

		output.Write(">");
		WriteAnchored(style, body, context.Registry.Links, output);
		output.Write("</span>");
	}

	/// <summary><paramref name="color"/> for a page: a blend of theme colours as the blend, any other as hex, the terminal's default as nothing.</summary>
	private static string CssOf(AnsiColor? color) =>
		color is AnsiColor.Rgb { Blend: { } blend } ? blend.ToCss() : color?.ToHex() ?? string.Empty;

	/// <summary>The text colour of reverse video whose background is the default: the page's background.</summary>
	private const string InvertedForeground = "var(--ms-bg, #000)";

	/// <summary>The background of reverse video whose text colour is the default: the page's text colour.</summary>
	private const string InvertedBackground = "var(--ms-fg, #fff)";

	/// <summary>The standard colour, 0-15, <paramref name="color"/> is, or -1 for any other.</summary>
	private static int SlotOf(AnsiColor? color) => color switch
	{
		AnsiColor.Standard standard => standard.Index + (standard.Bright ? 8 : 0),
		AnsiColor.Xterm { Index: < 16 } xterm => xterm.Index,
		_ => -1,
	};

	/// <summary>The custom property a page sets standard colour N with: <c>--ms-ansi-N</c>.</summary>
	private static readonly string[] SlotProperties = [.. Enumerable.Range(0, 16).Select(slot => $"var(--ms-ansi-{slot}, ")];

	/// <summary>The one it sets standard colour N as a background with, <c>--ms-ansi-bg-N</c>, falling back on <c>--ms-ansi-N</c>.</summary>
	private static readonly string[] BackgroundSlotProperties = [.. Enumerable.Range(0, 16).Select(slot => $"var(--ms-ansi-bg-{slot}, var(--ms-ansi-{slot}, ")];

	/// <summary>A colour: a standard one as its custom property with <paramref name="hex"/> to fall back on, any other as <paramref name="hex"/>.</summary>
	private static void WriteColor(int slot, string hex, bool background, IBufferWriter<char> output)
	{
		if (slot < 0)
		{
			output.Write(hex);
			return;
		}
		output.Write(background ? BackgroundSlotProperties[slot] : SlotProperties[slot]);
		output.Write(hex);
		output.Write(background ? "))" : ")");
	}

	/// <summary>
	/// Whether the run needs a class attribute at all. <see cref="AnsiStyle.Inverted"/> only earns
	/// one when there is no colour for it to swap — <c>ms-invert</c> takes over the swap itself,
	/// via the fixed colours the stylesheet declares for it, once the run has none of its own.
	/// </summary>
	private static bool HasClasses(in AnsiStyle style, bool hasColourStyle) =>
		style.Bold || style.Faint || style.Italic || style.Underlined
		|| style.StrikeThrough || style.Overlined || style.Blink || style.Concealed
		|| (style.Inverted && !hasColourStyle);

	private static void WriteClasses(in AnsiStyle style, bool hasColourStyle, bool toned, IBufferWriter<char> output)
	{
		var first = true;
		AppendClass(style.Bold, "ms-bold", ref first, output);
		AppendClass(style.Faint, "ms-faint", ref first, output);
		AppendClass(style.Italic, "ms-italic", ref first, output);
		AppendClass(style.Underlined, "ms-underline", ref first, output);
		AppendClass(style.StrikeThrough, "ms-strike", ref first, output);
		AppendClass(style.Overlined, "ms-overline", ref first, output);
		AppendClass(style.Blink, "ms-blink", ref first, output);
		AppendClass(style.Concealed, "ms-conceal", ref first, output);
		AppendClass(style.Inverted && !hasColourStyle, "ms-invert", ref first, output);
		AppendClass(toned, "ms-toned", ref first, output);
	}

	private static void AppendClass(bool on, string name, ref bool first, IBufferWriter<char> output)
	{
		if (!on) return;
		if (!first) output.Write(" ");
		first = false;
		output.Write(name);
	}

	/// <summary>
	/// Wraps the body in an anchor. A command link has no href — the terminal component intercepts
	/// <c>xch_cmd</c> — so it carries <c>role</c> and <c>tabindex</c> to stay keyboard-reachable. A
	/// URL link with a scheme <see cref="UrlSafety"/> rejects falls back to plain text.
	/// </summary>
	private static void WriteAnchored(in AnsiStyle style, ReadOnlySpan<char> body, IUrlPolicy links, IBufferWriter<char> output)
	{
		if (style.LinkUrl is not { Length: > 0 } url)
		{
			output.Write(body);
			return;
		}

		if (style.LinkKind == LinkKind.Command)
		{
			output.Write("<a class=\"ms-cmd-link\" role=\"button\" tabindex=\"0\" xch_cmd=\"");
			output.Write(WebUtility.HtmlEncode(url));
			output.Write("\"");
		}
		else if (links.IsAllowed(url))
		{
			output.Write("<a href=\"");
			output.Write(WebUtility.HtmlEncode(url));
			output.Write("\" target=\"_blank\" rel=\"noopener noreferrer\"");
		}
		else
		{
			output.Write(body);
			return;
		}

		if (style.LinkText is { Length: > 0 } hint)
		{
			output.Write(" title=\"");
			output.Write(WebUtility.HtmlEncode(hint));
			output.Write("\"");
		}

		output.Write(">");
		output.Write(body);
		output.Write("</a>");
	}
}
