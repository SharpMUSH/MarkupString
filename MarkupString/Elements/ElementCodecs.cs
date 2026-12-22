using System.Text.Json;
namespace MarkupString;

/// <summary>
/// The codecs for the shared vocabulary, which is core's and so needs no registration. The serializer
/// asks here before it asks a registry.
/// </summary>
internal static class ElementCodecs
{
	/// <summary>The kind the serializer writes for <see cref="NeutralMarkup"/>, which needs no codec.</summary>
	public const string NeutralKind = "neutral";

	private static readonly IMarkupCodec[] All =
	[
		new Codec<BellMarkup>("bell", static (_, _) => { }, static _ => BellMarkup.Instance),
		new Codec<ClearScreenMarkup>("clear", static (_, _) => { }, static _ => ClearScreenMarkup.Instance),
		new Codec<PreformattedMarkup>("pre", static (_, _) => { }, static _ => PreformattedMarkup.Instance),
		new Codec<SoundMarkup>("sound",
			static (w, m) =>
			{
				w.WriteString("s", m.Source);
				if (m.Channel == SoundChannel.Music) w.WriteString("c", "music");
				if (m.Volume is { } volume) w.WriteNumber("v", volume);
				if (m.Repeats is { } repeats) w.WriteNumber("r", repeats);
				if (m.Continues) w.WriteBoolean("co", true);
			},
			static e => new SoundMarkup(
				String(e, "s") ?? string.Empty,
				Channel(e) ?? SoundChannel.Effects,
				Int(e, "v"),
				Int(e, "r"),
				e.TryGetProperty("co", out var c) && c.ValueKind == JsonValueKind.True)),
		new Codec<SoundStopMarkup>("sound-stop",
			static (w, m) =>
			{
				if (m.Channel is { } channel) w.WriteString("c", channel == SoundChannel.Music ? "music" : "effects");
			},
			static e => new SoundStopMarkup(Channel(e))),
		new Codec<ImageMarkup>("image",
			static (w, m) =>
			{
				w.WriteString("s", m.Source);
				if (m.Description is not null) w.WriteString("d", m.Description);
				if (m.Width is { } width) w.WriteNumber("w", width);
				if (m.Height is { } height) w.WriteNumber("h", height);
				if (m.Align is { } align) w.WriteString("a", align.ToString().ToLowerInvariant());
				if (m.Classes is { } classes) w.WriteString("cl", classes);
				if (m.Id is { } id) w.WriteString("id", id);
				if (m.Occurrence != 0) w.WriteNumber("oc", m.Occurrence);
				if (m.Row is { } row)
				{
					w.WriteNumber("r", row.Row);
					w.WriteNumber("rs", row.Rows);
					w.WriteNumber("c", row.Columns);
					if (row.IsDescription) w.WriteBoolean("dsc", true);
					if (row.FirstColumn != 0) w.WriteNumber("fc", row.FirstColumn);
				}
			},
			static e => new ImageMarkup(
				String(e, "s") ?? string.Empty,
				String(e, "d"),
				Int(e, "w"),
				Int(e, "h"),
				Enum.TryParse<ImageAlign>(String(e, "a"), ignoreCase: true, out var align) ? align : null)
			{
				Row = Int(e, "r") is { } row && Int(e, "rs") is { } rows && Int(e, "c") is { } columns
					? new PictureRow(row, rows, columns)
					{
						IsDescription = e.TryGetProperty("dsc", out var described) && described.ValueKind == JsonValueKind.True,
						FirstColumn = Int(e, "fc") ?? 0,
					}
					: null,
				Classes = String(e, "cl"),
				Id = String(e, "id"),
				Occurrence = Int(e, "oc") is 1 ? 1 : 0,
			}),
		new Codec<PaneMarkup>("pane",
			static (w, m) =>
			{
				w.WriteString("n", m.Name);
				if (m.Title is not null) w.WriteString("ti", m.Title);
			},
			static e => new PaneMarkup(String(e, "n") ?? string.Empty, String(e, "ti"))),
		new Codec<ExpireLinksMarkup>("expire",
			static (w, m) =>
			{
				if (m.Group is not null) w.WriteString("g", m.Group);
			},
			static e => new ExpireLinksMarkup(String(e, "g"))),
		new Codec<PrefetchMarkup>("prefetch",
			static (w, m) => w.WriteString("s", m.Source),
			static e => new PrefetchMarkup(String(e, "s") ?? string.Empty)),
		new Codec<LoginPromptMarkup>("login",
			static (w, m) => w.WriteString("f", m.Field == LoginField.Password ? "password" : "user"),
			static e => new LoginPromptMarkup(String(e, "f") == "password" ? LoginField.Password : LoginField.User)),
		new Codec<RelocateMarkup>("relocate",
			static (w, m) =>
			{
				w.WriteString("ho", m.Host);
				w.WriteNumber("po", m.Port);
				if (m.Quiet) w.WriteBoolean("q", true);
			},
			static e => new RelocateMarkup(
				String(e, "ho") ?? string.Empty,
				Int(e, "po") ?? 0,
				e.TryGetProperty("q", out var q) && q.ValueKind == JsonValueKind.True)),
		new Codec<VariableMarkup>("var",
			static (w, m) => w.WriteString("n", m.Name),
			static e => new VariableMarkup(String(e, "n") ?? string.Empty)),
		new Codec<GaugeMarkup>("gauge",
			static (w, m) =>
			{
				w.WriteString("n", m.Variable);
				w.WriteString("m", m.Maximum);
				if (m.Caption is not null) w.WriteString("ca", m.Caption);
				if (m.Color is not null) w.WriteString("co", m.Color);
			},
			static e => new GaugeMarkup(String(e, "n") ?? string.Empty, String(e, "m") ?? string.Empty, String(e, "ca"), String(e, "co"))),
		new Codec<StatusMarkup>("status",
			static (w, m) =>
			{
				w.WriteString("n", m.Variable);
				if (m.Maximum is not null) w.WriteString("m", m.Maximum);
				if (m.Caption is not null) w.WriteString("ca", m.Caption);
			},
			static e => new StatusMarkup(String(e, "n") ?? string.Empty, String(e, "m"), String(e, "ca"))),
		new Codec<CommandMenuMarkup>("menu",
			static (w, m) =>
			{
				w.WriteStartArray("ch");
				foreach (var choice in m.Choices)
				{
					w.WriteStartArray();
					w.WriteStringValue(choice.Label);
					w.WriteStringValue(choice.Command);
					w.WriteEndArray();
				}
				w.WriteEndArray();
				if (m.Hint is not null) w.WriteString("hi", m.Hint);
				if (m.Prompt) w.WriteBoolean("p", true);
			},
			static e => new CommandMenuMarkup(
				Choices(e),
				String(e, "hi"),
				e.TryGetProperty("p", out var p) && p.ValueKind == JsonValueKind.True)),
		new Codec<FormMarkup>("form",
			static (w, m) =>
			{
				w.WriteString("id", m.Id);
				w.WriteString("b", m.Button);
				if (m.Hint is not null) w.WriteString("hi", m.Hint);
				if (m.LabelsBeside) w.WriteBoolean("lb", true);
				w.WriteStartArray("f");
				foreach (var field in m.Fields) WriteField(w, field);
				w.WriteEndArray();
			},
			static e => new FormMarkup(String(e, "id") ?? string.Empty, String(e, "b") ?? string.Empty, Fields(e)) {
				Hint = String(e, "hi"),
				LabelsBeside = e.TryGetProperty("lb", out var beside) && beside.ValueKind == JsonValueKind.True,
			}),
		new Codec<HighlightMarkup>("highlight",
			static (w, m) => w.WriteString("c", $"#{m.Color.R:x2}{m.Color.G:x2}{m.Color.B:x2}"),
			static e => new HighlightMarkup(Hex(String(e, "c")))),
		new Codec<LinkGroupMarkup>("link-group",
			static (w, m) => w.WriteString("g", m.Group),
			static e => new LinkGroupMarkup(String(e, "g") ?? string.Empty)),
		new Codec<ElementMarkup>("element",
			static (w, m) => w.WriteNumber("n", m.Number),
			static e => new ElementMarkup(Int(e, "n") ?? 0)),
		new Codec<TimeMarkup>("time",
			static (w, m) =>
			{
				w.WriteNumber("ms", m.Milliseconds);
				w.WriteString("z", m.Zone);
				w.WriteString("st", TimeMarkup.StyleName(m.Style));
				if (m.Pattern is not null) w.WriteString("p", m.Pattern);
				if (m.Ahead is not null) w.WriteString("ah", m.Ahead);
				if (m.Past is not null) w.WriteString("pa", m.Past);
			},
			static e => new TimeMarkup(
				e.TryGetProperty("ms", out var ms) && ms.ValueKind == JsonValueKind.Number && ms.TryGetInt64(out var value)
					? Math.Clamp(value, TimeMarkup.MinMilliseconds, TimeMarkup.MaxMilliseconds)
					: 0,
				String(e, "z") ?? "UTC",
				Enum.TryParse<TimeStyle>(String(e, "st"), ignoreCase: true, out var style) ? style : TimeStyle.Both)
			{
				Pattern = String(e, "p"),
				Ahead = String(e, "ah"),
				Past = String(e, "pa"),
			}),
		new Codec<TipMarkup>("tip",
			static (w, m) => w.WriteString("n", m.Note),
			static e => new TipMarkup(String(e, "n") ?? string.Empty)),
		new Codec<TipNoteMarkup>("tip-note",
			static (w, m) => w.WriteString("n", m.Note),
			static e => new TipNoteMarkup(String(e, "n") ?? string.Empty)),
		new Codec<TipBracketMarkup>("tip-bracket", static (_, _) => { }, static _ => TipBracketMarkup.Instance),
		new Codec<CopyMarkup>("copy",
			static (w, m) => w.WriteString("t", m.Text),
			static e => new CopyMarkup(String(e, "t") ?? string.Empty)),
		new Codec<StandInMarkup>("standin",
			static (w, m) => w.WriteString("t", m.Text),
			static e => new StandInMarkup(String(e, "t") ?? string.Empty)),
	];

	private static readonly Dictionary<Type, IMarkupCodec> ByType = All.ToDictionary(c => c.MarkupType);
	private static readonly Dictionary<string, IMarkupCodec> ByKind = All.ToDictionary(c => c.Kind, StringComparer.Ordinal);

	public static IMarkupCodec? Find(Type markupType) => ByType.GetValueOrDefault(markupType);

	public static IMarkupCodec? Find(string kind) => ByKind.GetValueOrDefault(kind);

	/// <summary>Whether <paramref name="kind"/> is one core writes itself, and so not one to register.</summary>
	public static bool IsReserved(string kind) => kind == NeutralKind || kind == Layout.LayoutJson.Kind || ByKind.ContainsKey(kind);

	private static string? String(JsonElement element, string name) =>
		element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

	private static int? Int(JsonElement element, string name) =>
		element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
			? number
			: null;

	private static CommandChoice[] Choices(JsonElement element)
	{
		if (!element.TryGetProperty("ch", out var array) || array.ValueKind != JsonValueKind.Array) return [];
		var choices = new List<CommandChoice>(array.GetArrayLength());
		foreach (var item in array.EnumerateArray())
		{
			if (item.ValueKind != JsonValueKind.Array || item.GetArrayLength() != 2) continue;
			var label = item[0].ValueKind == JsonValueKind.String ? item[0].GetString() : null;
			var command = item[1].ValueKind == JsonValueKind.String ? item[1].GetString() : null;
			if (label is not null && command is not null) choices.Add(new CommandChoice(label, command));
		}

		return [.. choices];
	}

	private static readonly string[] FieldKinds = ["text", "number", "choice", "check", "long"];

	private static void WriteField(Utf8JsonWriter w, FormField field)
	{
		w.WriteStartObject();
		w.WriteString("k", FieldKinds[(int)field.Kind]);
		w.WriteString("l", field.Label);
		if (!field.Choices.IsDefaultOrEmpty)
		{
			w.WriteStartArray("ch");
			foreach (var choice in field.Choices) w.WriteStringValue(choice);
			w.WriteEndArray();
		}
		if (field.Required) w.WriteBoolean("r", true);
		if (field.Min is { } min) w.WriteNumber("mn", min);
		if (field.Max is { } max) w.WriteNumber("mx", max);
		if (field.Placeholder is not null) w.WriteString("p", field.Placeholder);
		if (field.Value is not null) w.WriteString("v", field.Value);
		if (field.Hint is not null) w.WriteString("h", field.Hint);
		if (field.Width is { } width) w.WriteNumber("w", width);
		w.WriteEndObject();
	}

	private static System.Collections.Immutable.ImmutableArray<FormField> Fields(JsonElement element)
	{
		if (!element.TryGetProperty("f", out var array) || array.ValueKind != JsonValueKind.Array) return [];
		var fields = System.Collections.Immutable.ImmutableArray.CreateBuilder<FormField>(array.GetArrayLength());
		foreach (var item in array.EnumerateArray())
		{
			if (item.ValueKind != JsonValueKind.Object) continue;
			var kind = Array.IndexOf(FieldKinds, String(item, "k"));
			fields.Add(new FormField(kind < 0 ? FormFieldKind.Text : (FormFieldKind)kind, String(item, "l") ?? string.Empty)
			{
				Choices = item.TryGetProperty("ch", out var choices) && choices.ValueKind == JsonValueKind.Array
					? [.. choices.EnumerateArray().Where(c => c.ValueKind == JsonValueKind.String).Select(c => c.GetString()!)]
					: [],
				Required = item.TryGetProperty("r", out var required) && required.ValueKind == JsonValueKind.True,
				Min = Int(item, "mn"),
				Max = Int(item, "mx"),
				Placeholder = String(item, "p"),
				Value = String(item, "v"),
				Hint = String(item, "h"),
				Width = Int(item, "w"),
			});
		}
		return fields.ToImmutable();
	}

	private static RgbColor Hex(string? text) =>
		text is { Length: 7 } && text[0] == '#'
		&& int.TryParse(text.AsSpan(1), System.Globalization.NumberStyles.AllowHexSpecifier, System.Globalization.CultureInfo.InvariantCulture, out var value)
			? new RgbColor((byte)(value >> 16), (byte)(value >> 8), (byte)value)
			: default;

	private static SoundChannel? Channel(JsonElement element) => String(element, "c") switch
	{
		"music" => SoundChannel.Music,
		"effects" => SoundChannel.Effects,
		_ => null,
	};

	private sealed class Codec<T>(string kind, Action<Utf8JsonWriter, T> write, Func<JsonElement, T> read) : IMarkupCodec
		where T : IMarkup
	{
		public string Kind => kind;

		public Type MarkupType => typeof(T);

		public void Write(Utf8JsonWriter writer, IMarkup markup) => write(writer, (T)markup);

		public IMarkup Read(JsonElement element) => read(element);
	}
}
