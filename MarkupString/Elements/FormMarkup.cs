using System.Collections.Immutable;

namespace MarkupString;

/// <summary>What a <see cref="FormField"/> asks for, and how a client that draws forms shows it.</summary>
public enum FormFieldKind
{
	/// <summary>One line of text.</summary>
	Text,

	/// <summary>A whole number.</summary>
	Number,

	/// <summary>One of <see cref="FormField.Choices"/>.</summary>
	Choice,

	/// <summary>A tick box: yes or no.</summary>
	Check,

	/// <summary>Several lines of text.</summary>
	Long,
}

/// <summary>One field of a <see cref="FormMarkup"/>.</summary>
/// <param name="Kind">What it asks for.</param>
/// <param name="Label">What the field is called, shown beside it.</param>
public sealed record FormField(FormFieldKind Kind, string Label)
{
	/// <summary>The choices of a <see cref="FormFieldKind.Choice"/> field, in order; empty for every other kind.</summary>
	public ImmutableArray<string> Choices { get; init; } = [];

	/// <summary>Whether the form may not be sent with the field empty.</summary>
	public bool Required { get; init; }

	/// <summary>The least a number may be, or the fewest characters text may have; none when null.</summary>
	public int? Min { get; init; }

	/// <summary>The most a number may be, or the most characters text may have; none when null.</summary>
	public int? Max { get; init; }

	/// <summary>An example shown in the empty field, or null.</summary>
	public string? Placeholder { get; init; }

	/// <summary>What the field holds to start with, or null for nothing (<c>1</c> ticks a tick box).</summary>
	public string? Value { get; init; }

	/// <summary>A line of help shown under the field, or null.</summary>
	public string? Hint { get; init; }

	/// <summary>How many characters wide the field's box is drawn; as wide as the form when null.</summary>
	public int? Width { get; init; }

	/// <summary>Value equality, the choices compared item by item.</summary>
	public bool Equals(FormField? other) =>
		other is not null
		&& Kind == other.Kind
		&& string.Equals(Label, other.Label, StringComparison.Ordinal)
		&& Choices.AsSpan().SequenceEqual(other.Choices.AsSpan())
		&& Required == other.Required
		&& Min == other.Min
		&& Max == other.Max
		&& string.Equals(Placeholder, other.Placeholder, StringComparison.Ordinal)
		&& string.Equals(Value, other.Value, StringComparison.Ordinal)
		&& string.Equals(Hint, other.Hint, StringComparison.Ordinal)
		&& Width == other.Width;

	/// <inheritdoc/>
	public override int GetHashCode()
	{
		var hash = new HashCode();
		hash.Add(Kind);
		hash.Add(Label, StringComparer.Ordinal);
		foreach (var choice in Choices) hash.Add(choice, StringComparer.Ordinal);
		hash.Add(Required);
		hash.Add(Min);
		hash.Add(Max);
		return hash.ToHashCode();
	}
}

/// <summary>
/// A form a client draws and fills in itself: its fields, its button, and the id the game knows it by. A client
/// sends it back as Pueblo's <c>PUEBLOFORM ?id=&lt;id&gt;&amp;f1=…&amp;f2=…</c> line, field <c>f1</c> being the
/// first. What sending it does is the game's business, which looks the form up by <see cref="Id"/>.
/// </summary>
/// <remarks>
/// It is a point (<see cref="IPointMarkup"/>), and a <see cref="Layout.Fillable"/> block is what puts one in a
/// layout, for the readers whose client fills in forms (<see cref="Layout.LayoutContext.Forms"/>). Pueblo writes
/// <c>&lt;form method="xch_cmd"&gt;</c>; a page draws the block's form; every other format writes nothing for it.
/// </remarks>
/// <param name="Id">The game's id for the form: letters and digits.</param>
/// <param name="Button">The text of the button that sends it.</param>
/// <param name="Fields">The fields, in order.</param>
public sealed record FormMarkup(string Id, string Button, ImmutableArray<FormField> Fields) : IPointMarkup
{
	/// <summary>What sending the form does, shown over its button; none when null.</summary>
	public string? Hint { get; init; }

	/// <summary>Whether a page puts each label to the left of its field, rather than above it.</summary>
	public bool LabelsBeside { get; init; }

	/// <summary>
	/// The form's state as the game sees it (<c>sent</c>, <c>completed</c>, or any word of the game's): a page marks
	/// the form with it for a stylesheet to show; none when null.
	/// </summary>
	public string? Status { get; init; }

	/// <summary>The name a client sends field <paramref name="index"/> (from 0) under: <c>f1</c> for the first.</summary>
	public static string FieldName(int index) => $"f{index + 1}";

	/// <summary>The name a client sends the form's id under.</summary>
	public const string IdName = "id";

	/// <summary>Value equality, the fields compared item by item.</summary>
	public bool Equals(FormMarkup? other) =>
		other is not null
		&& string.Equals(Id, other.Id, StringComparison.Ordinal)
		&& string.Equals(Button, other.Button, StringComparison.Ordinal)
		&& string.Equals(Hint, other.Hint, StringComparison.Ordinal)
		&& LabelsBeside == other.LabelsBeside
		&& string.Equals(Status, other.Status, StringComparison.Ordinal)
		&& Fields.AsSpan().SequenceEqual(other.Fields.AsSpan());

	/// <inheritdoc/>
	public override int GetHashCode() => HashCode.Combine(Id, Button, Hint, Fields.Length);
}
