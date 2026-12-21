namespace MarkupString;

/// <summary>
/// Gives the text it wraps an explanation a reader can ask for. <see cref="MarkupText.Tip"/> builds one: the text, then
/// the explanation in brackets under a <see cref="TipNoteMarkup"/>, the whole under this.
/// </summary>
/// <remarks>
/// A page draws the explanation as a card shown on hover or focus, and leaves the brackets out
/// (<see cref="TipBracketMarkup"/>). Every other reader is sent the text and the bracketed explanation as they are,
/// its formatting with it.
/// </remarks>
/// <param name="Note">The explanation's words, for a page to name the text by, and so two tips side by side stay two.</param>
public sealed record TipMarkup(string Note) : IMarkup;

/// <summary>The explanation of a <see cref="TipMarkup"/>, brackets and all: a page's hover card.</summary>
/// <param name="Note">The explanation's words, as the <see cref="TipMarkup"/> round it has them.</param>
public sealed record TipNoteMarkup(string Note) : IMarkup;

/// <summary>A bracket round a <see cref="TipNoteMarkup"/>'s explanation, which a page leaves out.</summary>
public sealed record TipBracketMarkup : IMarkup
{
	/// <summary>The one instance.</summary>
	public static TipBracketMarkup Instance { get; } = new();

	private TipBracketMarkup()
	{
	}
}

/// <summary>
/// Marks the text it wraps as something a reader will want to copy: a page puts a copy button after it. Every other
/// reader gets the text alone, so it copies cleanly by hand. <see cref="MarkupText.Copyable"/> builds one.
/// </summary>
/// <param name="Text">What the button copies: the text's plain words.</param>
public sealed record CopyMarkup(string Text) : IMarkup;
