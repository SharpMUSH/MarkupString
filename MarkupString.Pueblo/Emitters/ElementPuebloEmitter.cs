using System.Buffers;
using System.Globalization;
using MarkupString.Html;
namespace MarkupString.Pueblo;

/// <summary>
/// Writes the shared vocabulary in the Pueblo client's own HTML extensions.
/// </summary>
/// <remarks>
/// Names and attributes are the client's own (<c>api/ChHtmSym.cpp</c>, <c>api/ChPaneTag.cpp</c> and the
/// sound module in <see href="https://github.com/uecasm/pueblo">uecasm/pueblo</see>). Pueblo has two
/// players, one for wave files and one for MIDI, and chooses between them by the file; it has no channel
/// for music as such, and it plays a sound once or loops it, without a count.
/// <para>
/// Preformatted text has no element here: it is written as the rest of the stream is, a <c>&lt;BR&gt;</c>
/// and a newline at each line end. <c>&lt;xch_mudtext&gt;</c> would put the Pueblo client back on MUD text,
/// where a tag is text, and the clients in use read it differently: MUSHclient does not know the element
/// and, after <c>xch_mode=purehtml</c>, breaks a line only at <c>&lt;BR&gt;</c>, so every line of the region
/// ran into the next; BeipMU breaks at the newline and ignores both.
/// </para>
/// </remarks>
internal sealed class ElementPuebloEmitter(Type markupType) : IMarkupEmitter
{
	/// <summary>The markup types this emitter writes.</summary>
	internal static readonly Type[] Types =
	[
		typeof(SoundMarkup), typeof(SoundStopMarkup), typeof(ClearScreenMarkup), typeof(PrefetchMarkup),
		typeof(ImageMarkup), typeof(PaneMarkup), typeof(CommandMenuMarkup), typeof(FormMarkup),
	];

	/// <summary>The pane name Pueblo reads as "back to wherever text was going before".</summary>
	internal const string PreviousPane = "_previous";

	public Type MarkupType { get; } = markupType;

	public MarkupFormat Format => MarkupFormat.Pueblo;

	/// <summary>Writes Pueblo elements and their fallbacks, preserving the source cells reserved by image rows.</summary>
	public void Emit(IMarkup markup, ReadOnlySpan<char> body, in EmitContext context, IBufferWriter<char> output)
	{
		ArgumentNullException.ThrowIfNull(markup);
		ArgumentNullException.ThrowIfNull(output);

		switch (markup)
		{
			case SoundMarkup sound:
				Tag(output, "img",
					("xch_sound", sound.Loops ? "loop" : "play"),
					("href", sound.Source),
					("xch_volume", sound.Volume?.ToString(CultureInfo.InvariantCulture)));
				return;

			case SoundStopMarkup stop:
				Tag(output, "img",
					("xch_sound", "stop"),
					("xch_device", stop.Channel switch
					{
						SoundChannel.Effects => "wave",
						SoundChannel.Music => "midi",
						_ => null,
					}));
				return;

			case ClearScreenMarkup:
				Tag(output, "xch_page", ("clear", "text"));
				return;

			case PrefetchMarkup prefetch:
				// The client ignores a prefetch with no likelihood of being used.
				Tag(output, "xch_prefetch", ("href", prefetch.Source), ("xch_prob", "100"));
				return;

			case ImageMarkup image:
				if (image.StartsPicture(context))
				{
					Tag(output, "img",
						("src", image.Source),
						("alt", image.Description ?? string.Empty),
						("width", image.Width?.ToString(CultureInfo.InvariantCulture)),
						("height", image.Height?.ToString(CultureInfo.InvariantCulture)),
						("align", image.Align?.ToString().ToLowerInvariant()));
				}

				// A figure's rows keep their cells, so what is beside the picture stays where it was.
				if (image.Row is not null) output.Write(new string(' ', DisplayWidth.Of(body, context)));
				return;

			case PaneMarkup pane:
				if (context.StartsRegion(markup))
				{
					Tag(output, "xch_pane", ("action", "redirect"), ("name", pane.Name), ("panetitle", pane.Title));
				}

				output.Write(body);

				// The redirect stays in force until it is sent back, so it is turned round once, after
				// everything the pane covers — not around each run of it.
				if (context.EndsRegion(markup)) Tag(output, "xch_pane", ("action", "redirect"), ("name", PreviousPane));
				return;

			case CommandMenuMarkup menu:
				WriteMenu(menu, body, context, output);
				return;

			// The client draws the form and sends it back as PUEBLOFORM ?id=…&f1=…, never as a command.
			case FormMarkup form:
				FormHtml.Write(form, output, pueblo: true);
				return;

			default:
				output.Write(body);
				return;
		}
	}

	/// <summary>
	/// Pueblo has no menus, so a menu is a link to its first command, as <c>cmdlink()</c> writes one. Inside it, a
	/// <c>&lt;send&gt;</c> carries every choice the way MXP writes them, for BeipMU, which reads that element in Pueblo
	/// and offers the choices on a right-click; other Pueblo clients skip an element they do not know. BeipMU makes a
	/// link of <c>&lt;a xch_cmd&gt;</c> only when it has no other attribute, so the inner element is its link too. A
	/// menu that puts its command on the input line has no inner element: <c>&lt;send&gt;</c> there has no prompt.
	/// </summary>
	private static void WriteMenu(CommandMenuMarkup menu, ReadOnlySpan<char> body, in EmitContext context, IBufferWriter<char> output)
	{
		if (menu.Choices.FirstOrDefault(choice => choice.Command.Length > 0 && !choice.Command.Any(char.IsControl)) is not { } first)
		{
			output.Write(body);
			return;
		}

		var choices = menu.Choices.Where(choice => choice.Command.Length > 0 && !HasSeparatorOrControl(choice.Command)).ToArray();
		var send = !menu.Prompt && choices.Length > 0;

		// One link around the whole text, however many runs an inner layer splits it into.
		if (context.StartsRegion(menu))
		{
			Tag(output, "a", ("xch_cmd", first.Command), ("xch_hint", menu.Hint ?? (first.Label.Length > 0 ? first.Label : null)),
				("xch_mode", menu.Prompt ? "prompt" : null));
			if (send)
			{
				// A hint holding the separator would read as one more label, so it gives way to the first choice's.
				var head = menu.Hint is { } given && !HasSeparatorOrControl(given) ? given : Label(choices[0]);
				Tag(output, "send", ("href", string.Join("|", choices.Select(choice => choice.Command))),
					("hint", choices.Length == 1 ? head : string.Join("|", [head, .. choices.Select(Label)])));
			}
		}

		output.Write(body);
		if (!context.EndsRegion(menu)) return;
		if (send) output.Write("</send>");
		output.Write("</a>");
	}

	/// <summary>A choice's label in the menu; a label holding the separator gives way to the command.</summary>
	private static string Label(CommandChoice choice) =>
		choice.Label.Length > 0 && !HasSeparatorOrControl(choice.Label) ? choice.Label : choice.Command;

	private static bool HasSeparatorOrControl(string text)
	{
		foreach (var c in text)
			if (c == '|' || char.IsControl(c)) return true;
		return false;
	}

	private static void Tag(IBufferWriter<char> output, string name, params ReadOnlySpan<(string Name, string? Value)> attributes)
	{
		output.Write("<");
		output.Write(name);
		foreach (var (attribute, value) in attributes)
		{
			if (value is null) continue;
			output.Write(" ");
			output.Write(new HtmlAttribute(attribute, value).ToString());
		}
		output.Write(">");
	}
}
