using System.Buffers;
using System.Globalization;
namespace MarkupString.Html;

/// <summary>
/// Writes the shared vocabulary for a browser: the elements HTML has — <c>&lt;audio&gt;</c>,
/// <c>&lt;img&gt;</c>, <c>&lt;link rel="prefetch"&gt;</c> — and, for what it has no element for, an
/// empty or wrapping element whose class and <c>data-</c> attributes the page acts on: <c>ms-clear</c>,
/// <c>ms-pane</c>, <c>ms-gauge</c>.
/// </summary>
/// <remarks>
/// Addresses are written as given. Whether a page fetches, plays or shows them — and whether a
/// relative file name means anything to it — is the page's decision, made with a
/// <c>Content-Security-Policy</c>, with an <see cref="HtmlTagPolicy"/>, or by handling the element
/// itself. With a policy, every element here is held to it as it is written, and one it refuses is
/// written as a format that cannot express it writes it: nothing for a point, the text for the rest.
/// </remarks>
internal sealed class ElementHtmlEmitter(Type markupType, HtmlTagPolicy? policy = null) : IMarkupEmitter
{
	/// <summary>The markup types this emitter writes.</summary>
	internal static readonly Type[] Types =
	[
		typeof(SoundMarkup), typeof(SoundStopMarkup), typeof(ClearScreenMarkup), typeof(ExpireLinksMarkup),
		typeof(PrefetchMarkup), typeof(ImageMarkup), typeof(PaneMarkup), typeof(VariableMarkup),
		typeof(GaugeMarkup), typeof(StatusMarkup), typeof(PreformattedMarkup), typeof(CommandMenuMarkup),
		typeof(HighlightMarkup), typeof(LinkGroupMarkup), typeof(RelocateMarkup), typeof(LoginPromptMarkup),
		typeof(TimeMarkup), typeof(TipMarkup), typeof(TipNoteMarkup), typeof(TipBracketMarkup), typeof(CopyMarkup),
	];

	/// <summary>How an element is closed.</summary>
	private enum Shape
	{
		/// <summary>A void element: <c>&lt;img&gt;</c>, <c>&lt;link&gt;</c>.</summary>
		Void,

		/// <summary>An element with no content of its own: <c>&lt;audio&gt;&lt;/audio&gt;</c>, an empty span.</summary>
		Empty,

		/// <summary>An element around the text it marks.</summary>
		Wrapping,
	}

	public Type MarkupType { get; } = markupType;

	public MarkupFormat Format => MarkupFormat.Html;

	/// <summary>Writes the shared element under the HTML tag policy, preserving fallback text and the source cells reserved by image rows.</summary>
	public void Emit(IMarkup markup, ReadOnlySpan<char> body, in EmitContext context, IBufferWriter<char> output)
	{
		ArgumentNullException.ThrowIfNull(markup);
		ArgumentNullException.ThrowIfNull(output);

		switch (markup)
		{
			case SoundMarkup sound:
				Write(markup, output, "audio", Shape.Empty, body, context,
					("class", "ms-sound"),
					("data-channel", sound.Channel == SoundChannel.Music ? "music" : "effects"),
					("src", sound.Source),
					("preload", "none"),
					("loop", sound.Loops ? string.Empty : null),
					("data-volume", Number(sound.Volume)),
					("data-repeats", sound.Loops ? null : Number(sound.Repeats)),
					("data-continues", sound.Continues ? "true" : null));
				return;

			case SoundStopMarkup stop:
				Write(markup, output, "span", Shape.Empty, body, context,
					("class", "ms-sound-stop"),
					("data-channel", stop.Channel switch
					{
						SoundChannel.Effects => "effects",
						SoundChannel.Music => "music",
						_ => null,
					}));
				return;

			case ClearScreenMarkup:
				Write(markup, output, "span", Shape.Empty, body, context, ("class", "ms-clear"));
				return;

			case ExpireLinksMarkup expire:
				Write(markup, output, "span", Shape.Empty, body, context, ("class", "ms-expire"), ("data-group", expire.Group));
				return;

			case PrefetchMarkup prefetch:
				Write(markup, output, "link", Shape.Void, body, context, ("rel", "prefetch"), ("href", prefetch.Source));
				return;

			case ImageMarkup image:
				{
					ReadOnlySpan<(string, string?)> attributes =
					[
						("class", ImageClasses(image)),
						("id", Layout.Styled.IsName(image.Id) ? "ms-id-" + image.Id : null),
						("src", image.Source),
						("alt", image.Description ?? string.Empty),
						("width", Number(image.Width)),
						("height", Number(image.Height)),
						("data-align", image.Align?.ToString().ToLowerInvariant()),
					];

					// A picture the policy refuses is its text on every run, the rows of a figure's art included.
					if (Held("img", attributes) is null)
					{
						output.Write(body);
						return;
					}

					if (image.StartsPicture(context)) Write(markup, output, "img", Shape.Void, body, context, attributes);

					// A figure's rows keep their cells, so what is beside the picture stays where it was.
					if (image.Row is not null) output.Write(new string(' ', DisplayWidth.Of(body, context)));
					return;
				}

			case PreformattedMarkup:
				Write(markup, output, "pre", Shape.Wrapping, body, context, ("class", "ms-preformatted"));
				return;

			case PaneMarkup pane:
				Write(markup, output, "span", Shape.Wrapping, body, context,
					("class", "ms-pane"), ("data-pane", pane.Name), ("data-title", pane.Title));
				return;

			case VariableMarkup variable:
				Write(markup, output, "span", Shape.Wrapping, body, context, ("class", "ms-variable"), ("data-name", variable.Name));
				return;

			case GaugeMarkup gauge:
				Write(markup, output, "span", Shape.Wrapping, body, context,
					("class", "ms-gauge"), ("data-variable", gauge.Variable), ("data-maximum", gauge.Maximum),
					("data-caption", gauge.Caption), ("data-color", gauge.Color));
				return;

			case StatusMarkup status:
				Write(markup, output, "span", Shape.Wrapping, body, context,
					("class", "ms-status"), ("data-variable", status.Variable),
					("data-maximum", status.Maximum), ("data-caption", status.Caption));
				return;

			case CommandMenuMarkup menu:
				Write(markup, output, "span", Shape.Wrapping, body, context,
					("class", menu.Prompt ? "ms-menu ms-prompt" : "ms-menu"), ("role", "button"), ("tabindex", "0"),
					("aria-haspopup", menu.Choices.Count > 1 ? "menu" : null), ("title", menu.Hint),
					("data-commands", Choices(menu.Choices)));
				return;

			case HighlightMarkup highlight:
				Write(markup, output, "span", Shape.Wrapping, body, context,
					("class", "ms-highlight"),
					("style", string.Create(CultureInfo.InvariantCulture,
						$"background-color: #{highlight.Color.R:x2}{highlight.Color.G:x2}{highlight.Color.B:x2}")));
				return;

			case LinkGroupMarkup group:
				Write(markup, output, "span", Shape.Wrapping, body, context, ("class", "ms-link-group"), ("data-group", group.Group));
				return;

			case RelocateMarkup relocate:
				Write(markup, output, "span", Shape.Empty, body, context,
					("class", "ms-relocate"), ("data-host", relocate.Host),
					("data-port", Number(relocate.Port)), ("data-quiet", relocate.Quiet ? "true" : null));
				return;

			case LoginPromptMarkup login:
				Write(markup, output, "span", Shape.Empty, body, context,
					("class", "ms-login"), ("data-field", login.Field == LoginField.Password ? "password" : "user"));
				return;

			case TimeMarkup time:
				Write(markup, output, "time", Shape.Wrapping, body, context,
					("class", "ms-time"), ("datetime", time.IsoInstant()),
					("data-style", TimeMarkup.StyleName(time.Style)), ("data-zone", time.Zone),
					("data-format", time.Pattern is { } pattern && TimeMarkup.Forms.TryGetValue(pattern, out var named) ? named : time.Pattern),
					("data-ahead", time.Ahead), ("data-past", time.Past),
					// A page keeps a relative time current; inside a live log, each change would be read out again.
					("aria-live", time.Style is TimeStyle.Relative or TimeStyle.Countdown ? "off" : null));
				return;

			// The text and its explanation share one host, so the card opens from either and stays while the pointer crosses.
			case TipMarkup tip:
				Write(markup, output, "span", Shape.Wrapping, body, context,
					("class", "ms-tip"), ("tabindex", "0"), ("data-hover-host", string.Empty), ("data-tip", tip.Note));
				return;

			case TipNoteMarkup:
				Write(markup, output, "span", Shape.Wrapping, body, context,
					("class", "ms-tip-note"), ("role", "tooltip"), ("popover", "manual"), ("data-hover-card", "below"));
				return;

			// A page shows the explanation in its card, where brackets would only be in the way.
			case TipBracketMarkup:
				if (Held("span", [("class", "ms-tip-bracket")]) is null) output.Write(body);
				return;

			case CopyMarkup copy:
				{
					if (Held("span", [("class", "ms-copy")]) is not { } span || Held("button", CopyButton(copy)) is not { } button)
					{
						output.Write(body);
						return;
					}

					if (context.StartsRegion(markup)) Open(span, output);
					output.Write(body);
					if (!context.EndsRegion(markup)) return;

					// The button comes last, after the whole stretch it copies, so the text copied by hand is the text alone.
					// The status says the copy aloud: a button's changing label is not announced.
					Open(button, output);
					output.Write("</button>");
					if (Held("span", [("class", "ms-copy-status"), ("role", "status")]) is { } status)
					{
						Open(status, output);
						output.Write("</span>");
					}
					output.Write("</span>");
					return;
				}

			default:
				output.Write(body);
				return;
		}
	}

	/// <summary>
	/// A menu's choices as a JSON array of <c>{"label", "command"}</c> objects, the default first, for the page
	/// to build its menu from.
	/// </summary>
	private static string Choices(IReadOnlyList<CommandChoice> choices)
	{
		var buffer = new ArrayBufferWriter<byte>();
		using (var json = new System.Text.Json.Utf8JsonWriter(buffer))
		{
			json.WriteStartArray();
			foreach (var choice in choices)
			{
				json.WriteStartObject();
				json.WriteString("label", choice.Label);
				json.WriteString("command", choice.Command);
				json.WriteEndObject();
			}
			json.WriteEndArray();
		}

		return System.Text.Encoding.UTF8.GetString(buffer.WrittenSpan);
	}

	/// <summary>
	/// Writes one element, held to the policy when there is one. The tag is built as an
	/// <see cref="HtmlMarkup"/> so that it is the same thing a policy sees anywhere else. A tag the
	/// policy refuses leaves what a format that cannot express the element leaves: nothing for a point,
	/// and the text for everything else — a refused picture still leaves its description.
	/// </summary>
	private void Write(
		IMarkup markup,
		IBufferWriter<char> output,
		string name,
		Shape shape,
		ReadOnlySpan<char> body,
		in EmitContext context,
		params ReadOnlySpan<(string Name, string? Value)> attributes)
	{
		if (Held(name, attributes) is not { } tag)
		{
			if (markup is not IPointMarkup) output.Write(body);
			return;
		}

		// One element around the whole stretch this layer covers, however many runs its content is in.
		var opens = shape != Shape.Wrapping || context.StartsRegion(markup);
		var closes = shape != Shape.Wrapping || context.EndsRegion(markup);

		if (opens)
		{
			output.Write("<");
			output.Write(tag.TagName);
			if (tag.Attributes is { Length: > 0 } rendered)
			{
				output.Write(" ");
				output.Write(rendered);
			}
			output.Write(">");

			// A parser drops the line ending that sits immediately after <pre> — any of CR, LF or CRLF,
			// which it normalises first — so text that begins with one loses a line unless it is given
			// another.
			if (shape == Shape.Wrapping && body.Length > 0 && (body[0] == '\n' || body[0] == '\r')
				&& tag.TagName.Equals("pre", StringComparison.OrdinalIgnoreCase))
			{
				output.Write("\n");
			}
		}

		if (shape == Shape.Void) return;

		if (shape == Shape.Wrapping) output.Write(body);

		if (!closes) return;

		output.Write("</");
		output.Write(tag.TagName);
		output.Write(">");
	}

	private static (string Name, string? Value)[] CopyButton(CopyMarkup copy) =>
		[("type", "button"), ("class", "ms-copy-button"), ("data-copy", copy.Text), ("aria-label", "Copy")];

	private static void Open(HtmlMarkup tag, IBufferWriter<char> output)
	{
		output.Write("<");
		output.Write(tag.TagName);
		if (tag.Attributes is { Length: > 0 } rendered)
		{
			output.Write(" ");
			output.Write(rendered);
		}
		output.Write(">");
	}

	/// <summary>The element as the policy lets it be written, or null for one it refuses.</summary>
	private HtmlMarkup? Held(string name, ReadOnlySpan<(string Name, string? Value)> attributes)
	{
		var written = new HtmlAttribute[Count(attributes)];
		var next = 0;
		foreach (var (attribute, value) in attributes)
		{
			if (value is not null) written[next++] = new HtmlAttribute(attribute, value);
		}

		var tag = HtmlMarkup.Tag(name, written);
		return policy is null ? tag : policy.Apply(tag);
	}

	private static int Count(ReadOnlySpan<(string Name, string? Value)> attributes)
	{
		var count = 0;
		foreach (var (_, value) in attributes)
		{
			if (value is not null) count++;
		}

		return count;
	}

	private static string? Number(int? value) => value?.ToString(CultureInfo.InvariantCulture);

	/// <summary><c>ms-image</c>, then the picture's own class names as <c>ms-c-&lt;name&gt;</c>, each once.</summary>
	private static string ImageClasses(ImageMarkup image) =>
		image.Classes is not { Length: > 0 } classes
			? "ms-image"
			: string.Join(' ', ["ms-image", .. classes.Split(' ', StringSplitOptions.RemoveEmptyEntries)
				.Where(Layout.Styled.IsName).Distinct(StringComparer.Ordinal).Select(name => "ms-c-" + name)]);
}
