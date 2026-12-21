using System.Buffers;
using System.Globalization;

namespace MarkupString.Html;

/// <summary>
/// Writes a <see cref="FormMarkup"/> as an HTML form: for a page, or for a Pueblo client, which sends it back itself as
/// <c>PUEBLOFORM ?id=…&amp;f1=…</c>.
/// </summary>
/// <remarks>
/// Both carry the form's id in a hidden field named <see cref="FormMarkup.IdName"/> and each field under
/// <see cref="FormMarkup.FieldName"/>, so whatever sends a page's form back sends what Pueblo would. Pueblo's HTML is
/// older than labels, number boxes and buttons, so it gets each field's label as text, a text box for a number and a
/// submit input; a page gets all three, and the checks a browser makes itself (<c>required</c>, <c>min</c>,
/// <c>maxlength</c>), which the game makes again.
/// </remarks>
public static class FormHtml
{
	/// <summary>Writes <paramref name="form"/> to <paramref name="output"/>, for Pueblo when <paramref name="pueblo"/> is set.</summary>
	public static void Write(FormMarkup form, IBufferWriter<char> output, bool pueblo) => Write(form, output, pueblo, string.Empty, string.Empty);

	/// <summary>
	/// Writes <paramref name="form"/> to <paramref name="output"/>, for Pueblo when <paramref name="pueblo"/> is set, a page's
	/// button between <paramref name="accentOpen"/> and <paramref name="accentClose"/>: a colour layer whose colour the button
	/// takes.
	/// </summary>
	public static void Write(FormMarkup form, IBufferWriter<char> output, bool pueblo, string accentOpen, string accentClose)
	{
		ArgumentNullException.ThrowIfNull(form);
		ArgumentNullException.ThrowIfNull(output);

		if (pueblo) Tag(output, "form", ("method", "xch_cmd"));
		else
		{
			var status = StatusWord(form.Status);
			var css = (form.LabelsBeside ? "ms-form ms-form-beside" : "ms-form") + (status is null ? "" : " ms-form-status-" + status);
			Tag(output, "form", ("class", css), ("data-form", form.Id), ("data-form-status", status));
		}
		Tag(output, "input", ("type", "hidden"), ("name", FormMarkup.IdName), ("value", form.Id));
		for (var index = 0; index < form.Fields.Length; index++)
			Field(form.Fields[index], FormMarkup.FieldName(index), output, pueblo);
		if (pueblo)
		{
			Tag(output, "input", ("type", "submit"), ("value", form.Button));
		}
		else
		{
			output.Write(accentOpen);
			Tag(output, "button", ("type", "submit"), ("class", "ms-form-send"), ("data-form-send", form.Id), ("title", form.Hint));
			Encode(output, form.Button);
			output.Write("</button>");
			output.Write(accentClose);
		}
		output.Write("</form>");
	}

	private static void Field(FormField field, string name, IBufferWriter<char> output, bool pueblo)
	{
		var check = field.Kind == FormFieldKind.Check;
		if (pueblo)
		{
			if (!check)
			{
				Encode(output, field.Label);
				output.Write(field.Required ? " *<br>" : "<br>");
			}
		}
		else
		{
			// Each part is its own block with its own class, so a stylesheet can place or restyle any of them.
			Tag(output, "label", ("class", $"ms-form-field ms-form-{KindName(field.Kind)}"));
			if (!check) Label(output, field);
			output.Write("<span class=\"ms-form-control\">");
		}

		var required = field.Required && !pueblo ? "required" : null;
		var placeholder = pueblo ? null : field.Placeholder;
		// A narrow field keeps its box to the characters it holds, its padding and edges added.
		var width = pueblo || field.Width is not { } characters
			? null
			: $"max-width:calc({characters.ToString(CultureInfo.InvariantCulture)}ch + 1.6ch + 2px)";
		switch (field.Kind)
		{
			case FormFieldKind.Number:
				Tag(output, "input", ("type", pueblo ? "text" : "number"), ("name", name), ("value", field.Value),
					("min", pueblo ? null : Number(field.Min)), ("max", pueblo ? null : Number(field.Max)),
					("placeholder", placeholder), ("required", required), ("style", width));
				break;
			case FormFieldKind.Choice:
				Tag(output, "select", ("name", name), ("required", required), ("style", width));
				if (!field.Required || field.Value is null) Option(output, string.Empty, field.Value is null);
				foreach (var choice in field.Choices) Option(output, choice, string.Equals(choice, field.Value, StringComparison.OrdinalIgnoreCase));
				output.Write("</select>");
				break;
			case FormFieldKind.Check:
				Tag(output, "input", ("type", "checkbox"), ("name", name), ("value", "1"),
					("checked", field.Value == "1" ? "checked" : null));
				if (pueblo)
				{
					output.Write(" ");
					Encode(output, field.Label);
				}
				break;
			case FormFieldKind.Long:
				Tag(output, "textarea", ("name", name), ("rows", "4"), ("cols", pueblo ? "60" : null),
					("maxlength", pueblo ? null : Number(field.Max)), ("placeholder", placeholder), ("required", required),
					("style", width));
				if (field.Value is not null) Encode(output, field.Value);
				output.Write("</textarea>");
				break;
			default:
				Tag(output, "input", ("type", "text"), ("name", name), ("value", field.Value), ("size", pueblo ? "40" : null),
					("maxlength", Number(field.Max)), ("minlength", pueblo ? null : Number(field.Min)),
					("placeholder", placeholder), ("required", required), ("style", width));
				break;
		}

		if (!pueblo)
		{
			output.Write("</span>");
			if (check) Label(output, field);
		}

		if (field.Hint is { Length: > 0 } hint)
		{
			output.Write(pueblo ? "<br><i>" : "<span class=\"ms-form-hint\">");
			Encode(output, hint);
			output.Write(pueblo ? "</i>" : "</span>");
		}

		output.Write(pueblo ? "<br>" : "</label>");
	}

	/// <summary>A status as a class word: lower-case letters, digits and hyphens, a run of anything else one hyphen; null when nothing is left.</summary>
	private static string? StatusWord(string? status)
	{
		if (status is null) return null;
		var word = new System.Text.StringBuilder(status.Length);
		foreach (var c in status.Trim().ToLowerInvariant())
		{
			if (c is >= 'a' and <= 'z' or >= '0' and <= '9') word.Append(c);
			else if (word.Length > 0 && word[^1] != '-') word.Append('-');
		}
		var trimmed = word.ToString().Trim('-');
		return trimmed.Length == 0 ? null : trimmed;
	}

	private static void Label(IBufferWriter<char> output, FormField field)
	{
		output.Write("<span class=\"ms-form-label\">");
		Encode(output, field.Label);
		output.Write("</span>");
	}

	/// <summary>The class word a field of <paramref name="kind"/> carries: <c>ms-form-text</c>, <c>ms-form-check</c>, …</summary>
	private static string KindName(FormFieldKind kind) => kind switch
	{
		FormFieldKind.Number => "number",
		FormFieldKind.Choice => "choice",
		FormFieldKind.Check => "check",
		FormFieldKind.Long => "long",
		_ => "text",
	};

	private static void Option(IBufferWriter<char> output, string choice, bool selected)
	{
		Tag(output, "option", ("value", choice), ("selected", selected ? "selected" : null));
		Encode(output, choice);
		output.Write("</option>");
	}

	private static string? Number(int? value) => value?.ToString(CultureInfo.InvariantCulture);

	private static void Encode(IBufferWriter<char> output, string text) =>
		MarkupTextRenderer.EncodeText(text, TextEncoding.Html, output);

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
