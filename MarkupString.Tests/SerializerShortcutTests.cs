using System.Text;
using System.Text.Json;
using MarkupString.Ansi;

/// <summary>
/// Plain payloads are read without building a document, and <see cref="MarkupTextSerializer.Serialize(MarkupText)"/>
/// keeps its buffer for the thread's next call. Neither may change what a payload reads as or what a text writes as:
/// every payload here must read the same through the string and UTF-8 overloads and through
/// <see cref="MarkupTextSerializer.Inspect(string)"/>, which reads every payload the general way.
/// </summary>
public class SerializerShortcutTests
{
	private static readonly MarkupRegistry Registry = MarkupRegistry.Empty.WithAnsi();

	public static IEnumerable<Func<string>> Readable() =>
	[
		() => """{"t":"plain text"}""",
		() => "{}",
		() => """{"t":""}""",
		() => """ {"t":"spaced"} """,
		() => "\n{\"t\":\"lines\"}\r\n",
		() => """{"t":"a\"b\\cé😀"}""",
		() => """{"t":"escaped name"}""",
		() => """{"t":"x","t":"y"}""",
		() => """{"t":"x","p":null}""",
		() => """{"t":"x","r":[1,0]}""",
		() => """{"u":"x"}""",
		() => """{"t":"one","v":1}""",
		() => """{"t":"new","v":2}""",
		() => """{"t":null}""",
		() => """{"t":5}""",
		() => """{"t":"Hello world!","p":[null,[{"k":"ansi","f":9}]],"r":[6,0,5,1,1,0]}""",
	];

	public static IEnumerable<Func<string>> Broken() =>
	[
		() => """{"t":"x"}x""",
		() => """{"t":"x"} {}""",
		() => """{"t":"x""",
		() => """{"t":"x",}""",
		() => """{"t":"x"/*c*/}""",
		() => "{",
		() => " ",
	];

	[Test]
	[MethodDataSource(nameof(Readable))]
	public async Task Readable_ReadsTheSameEveryWay(string json)
	{
		var general = MarkupTextSerializer.Inspect(json, Registry).Value!;
		var fromString = MarkupTextSerializer.Deserialize(json, Registry);
		var fromUtf8 = MarkupTextSerializer.Deserialize(Encoding.UTF8.GetBytes(json), Registry);

		await Assert.That(MarkupTextSerializer.Serialize(fromString, Registry)).IsEqualTo(MarkupTextSerializer.Serialize(general, Registry));
		await Assert.That(MarkupTextSerializer.Serialize(fromUtf8, Registry)).IsEqualTo(MarkupTextSerializer.Serialize(general, Registry));
		await Assert.That(fromString.Text).IsEqualTo(general.Text);
		await Assert.That(fromUtf8.Text).IsEqualTo(general.Text);
	}

	[Test]
	[MethodDataSource(nameof(Broken))]
	public async Task Broken_FailsAsADocumentDoes(string json)
	{
		await Assert.That(() => MarkupTextSerializer.Deserialize(json, Registry)).Throws<JsonException>();
		await Assert.That(() => MarkupTextSerializer.Deserialize(Encoding.UTF8.GetBytes(json), Registry)).Throws<JsonException>();
	}

	[Test]
	public async Task LoneSurrogate_FailsAsADocumentDoes()
	{
		var json = "{\"t\":\"a\ud800b\"}";
		var expected = Catch(() => JsonDocument.Parse(json));
		await Assert.That(Catch(() => MarkupTextSerializer.Deserialize(json, Registry))).IsEqualTo(expected);
	}

	[Test]
	public async Task Serialize_WritesTheSameText_CallAfterCall()
	{
		var long_ = MarkupText.Plain(new string('x', 5000) + "\"quoted\"");
		var short_ = MarkupText.Wrap(AnsiMarkup.Create(bold: true), "short");
		var first = (MarkupTextSerializer.Serialize(long_, Registry), MarkupTextSerializer.Serialize(short_, Registry));
		var second = (MarkupTextSerializer.Serialize(long_, Registry), MarkupTextSerializer.Serialize(short_, Registry));

		await Assert.That(second).IsEqualTo(first);
		await Assert.That(first.Item2).IsEqualTo("""{"t":"short","p":[null,[{"k":"ansi","bo":1}]],"r":[5,1]}""");
	}

	[Test]
	public async Task Serialize_FromInsideACodec_LeavesTheOuterCallWhole()
	{
		var registry = MarkupRegistry.Empty.WithAnsi().With(new NestingCodec());
		var text = MarkupText.Concat([MarkupText.Plain("before "), MarkupText.Wrap(new Nesting(), "inner"), MarkupText.Plain(" after")]);

		var json = MarkupTextSerializer.Serialize(text, registry);

		await Assert.That(json).IsEqualTo(
			"""{"t":"before inner after","p":[null,[{"k":"nesting","j":"{\"t\":\"nested\",\"p\":[null,[{\"k\":\"ansi\",\"f\":1}]],\"r\":[6,1]}"}]],"r":[7,0,5,1,6,0]}""");
		var buffer = new System.Buffers.ArrayBufferWriter<byte>();
		MarkupTextSerializer.Serialize(text, buffer, registry);
		await Assert.That(Encoding.UTF8.GetString(buffer.WrittenSpan)).IsEqualTo(json);
	}

	private static string Catch(Action action)
	{
		try
		{
			action();
			return "none";
		}
		catch (Exception exception)
		{
			return exception.GetType().Name;
		}
	}

	private static readonly MarkupRegistry Inner = MarkupRegistry.Empty.WithAnsi();

	private sealed record Nesting : IMarkup;

	/// <summary>Writes a whole serialised text of its own inside the object, as a codec holding text might.</summary>
	private sealed class NestingCodec : IMarkupCodec
	{
		public string Kind => "nesting";

		public Type MarkupType => typeof(Nesting);

		public void Write(Utf8JsonWriter writer, IMarkup markup) =>
			writer.WriteString("j", MarkupTextSerializer.Serialize(
				MarkupText.Wrap(AnsiMarkup.Create(foreground: new AnsiColor.Standard(1, false)), "nested"), Inner));

		public IMarkup Read(JsonElement element) => new Nesting();
	}
}
