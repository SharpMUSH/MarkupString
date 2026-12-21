using System.Runtime.CompilerServices;

namespace MarkupString.Layout;

/// <summary>
/// Content shown only to a reader whose client draws its pictures where the layout puts them, and
/// <see cref="Otherwise"/> (or nothing) for everyone else: a box section holding a picture, which a client
/// that cannot draw it inside the box would otherwise break.
/// </summary>
/// <param name="Content">What a reader whose client draws the pictures sees.</param>
/// <remarks>
/// <para>A terminal reader sees <see cref="Content"/> when its client draws pictures in its cells
/// (<see cref="LayoutContext.Pictures"/>) and every <see cref="Figure"/> in the content is drawn as its picture
/// there; a figure with no address, or one the client is not drawing, shows <see cref="Otherwise"/> instead. A
/// screen reader (<see cref="LayoutContext.Linear"/>) hears <see cref="Otherwise"/>. HTML draws the content
/// when the page may load every figure's picture.</para>
/// <para>As a <see cref="Frame"/>'s body, or a child of its <see cref="Stack"/> body, it is a section of the
/// frame: the branch shown takes its place, so a <see cref="Rule"/> inside it divides the frame, and a branch
/// that is empty leaves no line behind.</para>
/// </remarks>
public sealed record Pictured(Block Content) : Block
{
	/// <summary>What a reader whose client does not draw the pictures sees instead; none when null.</summary>
	public Block? Otherwise { get; init; }

	/// <inheritdoc/>
	public override Block MapText(Func<MarkupText, MarkupText> map) =>
		this with { Content = Content.MapText(map), Otherwise = Otherwise?.MapText(map) };

	/// <summary>The branch <paramref name="context"/> sees at <paramref name="width"/> cells: <see cref="Content"/> or <see cref="Otherwise"/>.</summary>
	public Block? Shown(LayoutContext context, int width) => Shows(context, width) ? Content : Otherwise;

	/// <summary>
	/// Whether <paramref name="context"/> sees <see cref="Content"/> at <paramref name="width"/> cells: its client draws
	/// pictures in its cells, and every figure in the content is drawn as its picture.
	/// </summary>
	public bool Shows(LayoutContext context, int width)
	{
		ArgumentNullException.ThrowIfNull(context);
		if (context.Linear) return false;
		if (context.ShowSections) return true;
		if (context.Pictures is null) return false;

		width = Math.Max(1, width);
		using var scope = ProbeScope.Enter();
		var key = (this, context with { Unpictured = null }, width);
		if (scope.Probes.TryGetValue(key, out var known)) return known;
		var shows = TryDraw(context, width, new List<MarkupText>());
		scope.Probes[key] = shows;
		return shows;
	}

	/// <summary>
	/// Draws <see cref="Content"/> into <paramref name="lines"/>, and whether every figure in it was drawn as its picture.
	/// A section inside it answers for its own figures.
	/// </summary>
	private bool TryDraw(LayoutContext context, int width, List<MarkupText> lines)
	{
		var missed = false;
		(context with { Unpictured = () => missed = true }).Draw(Content, width, lines);
		return !missed;
	}

	/// <summary>
	/// Whether <paramref name="root"/> is a section, under any modifiers: laid out as its content by
	/// <see cref="BlockLayout.Build"/> and laid out again for every reader by <see cref="BlockLayout.Relayout"/>.
	/// </summary>
	internal static bool Root(Block root) => root switch
	{
		Pictured or Linked or Fillable => true,
		Themed themed => Root(themed.Content),
		Bounded bounded => Root(bounded.Content),
		Aligned aligned => Root(aligned.Content),
		Colored colored => Root(colored.Content),
		Shaded shaded => Root(shaded.Content),
		Sized sized => Root(sized.Content),
		_ => false,
	};

	/// <inheritdoc/>
	public override void Draw(LayoutContext context, int width, IList<MarkupText> lines)
	{
		// One pass: the content is drawn once, and kept when every figure in it was drawn as its picture.
		if (context.ShowSections)
		{
			context.Draw(Content, width, lines);
			return;
		}
		if (context.Pictures is not null)
		{
			var drawn = new List<MarkupText>();
			if (TryDraw(context, width, drawn))
			{
				foreach (var line in drawn) lines.Add(line);
				return;
			}
		}
		if (Otherwise is { } otherwise) context.Draw(otherwise, width, lines);
	}

	/// <inheritdoc/>
	public override void DrawLinear(LayoutContext context, int width, IList<MarkupText> lines)
	{
		if (Otherwise is { } otherwise) context.Draw(otherwise, width, lines);
	}

	/// <summary>
	/// <paramref name="parts"/> with each <see cref="Pictured"/>, <see cref="Linked"/> and <see cref="Fillable"/> replaced by what <paramref name="context"/> sees at
	/// <paramref name="width"/>: its branch's own parts when that is a <see cref="Stack"/>, else the branch, and nothing
	/// for an empty one. How a frame takes a section's rules as its dividers.
	/// </summary>
	public static IEnumerable<Block> Sections(IEnumerable<Block> parts, LayoutContext context, int width)
	{
		ArgumentNullException.ThrowIfNull(parts);
		// Held while the frame draws what this yields, so a section nested in it is judged once per reader and width.
		using var scope = ProbeScope.Enter();
		foreach (var part in parts)
		{
			Block? shown;
			if (part is Pictured pictured) shown = pictured.Shown(context, width);
			else if (part is Linked linked) shown = linked.Shown(context);
			else if (part is Fillable fillable) shown = fillable.Shown(context);
			else
			{
				yield return part;
				continue;
			}
			if (shown is null) continue;
			var inner = shown is Stack { Children.IsDefault: false } stack ? stack.Children.AsEnumerable() : [shown];
			foreach (var section in Sections(inner, context, width)) yield return section;
		}
	}

	/// <summary>
	/// What the sections of one drawing were judged to show, so a section nested in sections is judged once for each
	/// reader and width rather than once for every enclosing probe. It lasts only while the outermost probe or frame
	/// draws, so a picture fetched later is judged afresh.
	/// </summary>
	private readonly struct ProbeScope : IDisposable
	{
		[ThreadStatic] private static Dictionary<(Pictured Section, LayoutContext Context, int Width), bool>? current;

		private readonly bool _owner;

		private ProbeScope(bool owner) => _owner = owner;

		public Dictionary<(Pictured Section, LayoutContext Context, int Width), bool> Probes => current!;

		public static ProbeScope Enter()
		{
			if (current is not null) return new ProbeScope(false);
			current = new(SameSection.Instance);
			return new ProbeScope(true);
		}

		public void Dispose()
		{
			if (_owner) current = null;
		}
	}

	/// <summary>
	/// Compares probe keys by the section object itself, so a lookup never hashes the section's whole tree, the branch
	/// that is not shown included.
	/// </summary>
	private sealed class SameSection : IEqualityComparer<(Pictured Section, LayoutContext Context, int Width)>
	{
		public static readonly SameSection Instance = new();

		public bool Equals((Pictured Section, LayoutContext Context, int Width) x, (Pictured Section, LayoutContext Context, int Width) y) =>
			ReferenceEquals(x.Section, y.Section) && x.Width == y.Width && x.Context.Equals(y.Context);

		public int GetHashCode((Pictured Section, LayoutContext Context, int Width) key) =>
			HashCode.Combine(RuntimeHelpers.GetHashCode(key.Section), key.Context, key.Width);
	}
}
