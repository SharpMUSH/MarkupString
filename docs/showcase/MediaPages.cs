using System.Net;
using MarkupString;
using MarkupString.Ansi;
using MarkupString.Ansi.Decoding;
using MarkupString.Decoding;
using MarkupString.Html;
using MarkupString.Layout;
using MarkupString.Web;

/// <summary>
/// The pages of pictures, clips and page-like blocks. Each lays one value out for a terminal and for a page. The
/// terminal side is the bytes <see cref="MarkupFormat.Ansi"/> writes, read back by this library's own decoder.
/// </summary>
internal static class MediaPages
{
	private static readonly MarkupRegistry Registry = MarkupRegistry.Empty
		.WithAnsi()
		.WithHtml()
		.WithLayoutImages(_ => true);

	public static void Write(string output)
	{
		var boat = Save(output, "boat", Scenes.Boat());
		var peaks = Save(output, "peaks", Scenes.Peaks());
		var street = Save(output, "street", Scenes.Street());
		var lighthouse = Save(output, "lighthouse", Scenes.Lighthouse(0.02));
		var pictures = new Pictures([boat, peaks, street, lighthouse]);

		WriteGallery(output, pictures);
		WriteClip(output);
		WriteBlocks(output);
		WriteForm(output, pictures);
	}

	private static void WriteGallery(string output, Pictures pictures)
	{
		var gallery = new Gallery(
		[
			new GalleryItem(new ImageMarkup("boat.bmp", "A boat at sunset"), P("Evening sail")),
			new GalleryItem(new ImageMarkup("peaks.bmp", "Snowy peaks"), P("The north pass")),
			new GalleryItem(new ImageMarkup("street.bmp", "Houses at night"), P("Lantern Street")),
			new GalleryItem(new ImageMarkup("lighthouse.bmp", "A lighthouse"), P("Harbour light")),
		])
		{ Tile = 35, Gap = 2 };

		var value = BlockLayout.Build(gallery, 72);
		var terminal = Terminal(value, 72, pictures, TerminalFeatures.BlockArt, out _);
		File.WriteAllText(Path.Combine(output, "pictures.html"), Page(
			"One gallery, drawn by a terminal and a page",
			"Half blocks need only colour. Kitty, iTerm2 and sixel terminals get the real pixels.",
			"Gallery <span>→</span> tiles that fit",
			"ANSI terminal", "half blocks", "<pre class=\"terminal pictures\">" + terminal + "</pre>",
			"HTML browser", "linked images", "<div class=\"browser pictures\">" + value.Render(MarkupFormat.Html, Registry) + "</div>", height: 554));
	}

	private static void WriteClip(string output)
	{
		var clip = Path.Combine(output, "clip");
		Directory.CreateDirectory(clip);
		var frames = Enumerable.Range(0, Scenes.ClipFrames)
			.Select(i => new TerminalPictureFrame(Scenes.Lighthouse((double)i / Scenes.ClipFrames), TimeSpan.FromSeconds(1.0 / Scenes.ClipFramesPerSecond)))
			.ToArray();
		var moving = new TerminalPicture("lighthouse-clip", Scenes.Width, Scenes.Height, frames);
		var pictures = new Pictures([("lighthouse.gif", moving)]);

		var scene = new Stack(
		[
			new Figure(new ImageMarkup("lighthouse.gif", "A lighthouse turning", Width: 200), MarkupText.Empty)
			{
				Float = FigureFloat.Left,
				Gap = 2,
				Beside = MarkupText.Concat(
				[
					Colour("h#fbbf24", "Harbour light"),
					P("\nThe lamp turns every four seconds."),
				]),
			},
			new Video("https://example.com/harbour.webm") { Caption = P("Night over the harbour"), Poster = "clip/00.bmp" },
		]);

		var value = BlockLayout.Build(scene, 58);
		var terminal = Terminal(value, 58, pictures, TerminalFeatures.KittyGraphics | TerminalFeatures.MovingPictures, out var shown, most: 28);

		// What the decoder read back from the Kitty sequences, frame by frame: what such a terminal holds.
		for (var i = 0; i < shown!.Frames.Count; i++)
			File.WriteAllBytes(Path.Combine(clip, $"{i:00}.bmp"), Scenes.ToBmp(shown.Width, shown.Height, shown.Frames[i].Rgba.Span));

		// The page plays local files, which the capture steps through; the value keeps its public addresses.
		var html = value.Render(MarkupFormat.Html, Registry)
			.Replace("src=\"lighthouse.gif\"", "src=\"clip/00.bmp\" data-clip", StringComparison.Ordinal)
			.Replace("src=\"https://example.com/harbour.webm\"", "src=\"harbour.webm\"", StringComparison.Ordinal);
		File.WriteAllText(Path.Combine(output, "video.html"), Page(
			"Moving pictures and clips",
			"A moving picture plays in a terminal that can. A clip plays on a page, and is an address elsewhere.",
			"Figure + Video <span>→</span> what plays",
			"Kitty terminal", "animation frames", "<pre class=\"terminal\">" + terminal + "</pre>",
			"HTML browser", "img + video", "<div class=\"browser\">" + html + "</div>",
			$$"""
			<script>
			// Puts every moving part on frame i, for a capture that repeats exactly.
			window.showFrame = async i => {
			  const stills = [...document.querySelectorAll('[data-clip]')];
			  for (const still of stills) still.src = `clip/${String(i).padStart(2, '0')}.bmp`;
			  await Promise.all(stills.map(still => still.decode()));
			  const video = document.querySelector('video');
			  await new Promise(done => { video.onseeked = done; video.currentTime = (i + 0.5) / {{Scenes.ClipFramesPerSecond}}; });
			};
			</script>
			""", height: 554));
	}

	private static void WriteBlocks(string output)
	{
		var dashboard = new Stack(
		[
			new Flex(
			[
				new Stat(P("42"), P("On watch")) { Note = P("up 3") },
				new Stat(P("7"), P("Ships in")) { Note = P("2 due") },
				new Stat(P("4.1 m"), P("Tide")) { Note = P("rising") },
			]),
			new Rule(P("Joining the watch")),
			new Steps([P("Sign up"), P("Training"), P("First watch")], 2),
			new Rule(P("Ships by day")),
			new Chart(ChartKind.Bar, [4, 9, 6, 12]) { Labels = [P("Mon"), P("Tue"), P("Wed"), P("Thu")] },
			new Rule(P("Signals")),
			new Graph(
				[
					new GraphNode("lamp", P("Lamp")) { Highlight = true },
					new GraphNode("tower", P("Tower")),
					new GraphNode("fleet", P("Fleet")),
				],
				[new GraphEdge("lamp", "tower"), new GraphEdge("tower", "fleet")])
			{ Direction = GraphDirection.Right },
		]).Bordered(P("HARBOUR WATCH"), BorderStyle.Rounded).Themed(new LayoutTheme
		{
			BorderColor = AnsiCodeParser.Parse("#38bdf8"),
			TitleColor = AnsiCodeParser.Parse("h#fbbf24"),
			GaugeFilledColor = AnsiCodeParser.Parse("#22d3ee"),
		});

		var value = BlockLayout.Build(dashboard, 60);
		File.WriteAllText(Path.Combine(output, "blocks.html"), Page(
			"Dashboards from the same blocks",
			"Stats, steps, charts and graphs are drawn in cells for a terminal and as elements for a page.",
			"Stat + Steps + Chart + Graph",
			"ANSI terminal", "text cells", "<pre class=\"terminal\">" + Terminal(value, 60, null, TerminalFeatures.None, out _) + "</pre>",
			"HTML browser", "semantic elements", "<div class=\"browser\">" + value.Render(MarkupFormat.Html, Registry) + "</div>", height: 568));
	}

	private static void WriteForm(string output, Pictures pictures)
	{
		var form = new FormMarkup("watch", "Join the watch",
		[
			new FormField(FormFieldKind.Text, "Name") { Required = true, Placeholder = "Wren", Hint = "As it goes in the log" },
			new FormField(FormFieldKind.Choice, "Shift") { Choices = ["Dawn", "Dusk", "Night"], Value = "Night" },
			new FormField(FormFieldKind.Check, "I can row") { Value = "1" },
		])
		{ LabelsBeside = true };

		var card = new Card(new Stack(
		[
			MarkupText.Concat([P("Bring a "), MarkupText.Tip(P("lantern"), P("the brass one")), P(" and a warm coat.")]),
			new Fillable(form) { Otherwise = MarkupText.Concat([P("Type "), Colour("h#fbbf24", "+watch/join <name>"), P(" to sign up.")]) },
		]))
		{
			Title = P("Harbour watch"),
			Footer = MarkupText.Concat([P("Invite a friend: "), MarkupText.Copyable(P("+watch/invite Tam"))]),
			Backdrop = "lighthouse.bmp",
			Border = BorderStyle.Rounded,
		};

		var value = BlockLayout.Build(card, 56);
		File.WriteAllText(Path.Combine(output, "form.html"), Page(
			"Forms where they work, words where they do not",
			"A page and Pueblo draw the form. Every other reader gets the line you wrote for them.",
			"Card + Fillable + Tip + Copyable",
			"ANSI terminal", "Otherwise text", "<pre class=\"terminal\">" + Terminal(value, 56, pictures, TerminalFeatures.None, out _) + "</pre>",
			"HTML browser", "form + backdrop", "<div class=\"browser\">" + value.Render(MarkupFormat.Html, Registry) + "</div>", height: 508));
	}

	/// <summary>
	/// <paramref name="value"/> as a terminal with <paramref name="features"/> is sent it, read back from the bytes and
	/// written for the browser that takes the capture. A picture sent in pixels is left as <c>data-clip</c>, over its cells.
	/// </summary>
	private static string Terminal(MarkupText value, int width, Pictures? pictures, TerminalFeatures features, out TerminalPicture? shown, int most = 35)
	{
		var context = new LayoutContext
		{
			Pictures = pictures is null || (features & TerminalFeatures.Pictures) == 0
				? null
				: (image, columns) => pictures.TryGetPicture(image, out var picture)
					? PictureCells.Fit(picture.Width, picture.Height, Math.Min(columns, most))
					: null,
		};
		var options = new AnsiOutputOptions(Features: features) { Pictures = pictures };
		var ansi = BlockLayout.Relayout(value, width, context)
			.Render(MarkupFormat.Ansi, MarkupRegistry.Empty.WithAnsi().WithAnsiOutput(options));

		var decoder = DecoderRegistry.Empty.WithVt().WithPictures().CreateDecoder();
		var lines = decoder.Feed(ansi + "\n");
		shown = null;
		var html = new List<string>();
		foreach (var line in lines)
		{
			var text = line.Content;
			var overlay = "";
			foreach (var run in text.Runs)
			{
				foreach (var image in run.Markups.OfType<ImageMarkup>())
				{
					if (!decoder.Pictures().TryGetPicture(image, out shown)) throw new InvalidOperationException("The picture did not read back.");
					if (image.Row is not { Row: 0 } row || overlay.Length > 0) continue;
					overlay = $"<img data-clip src=\"clip/00.bmp\" alt=\"\" style=\"left:{text.Substring(0, run.Start).DisplayWidth}ch;width:{row.Columns}ch;height:{row.Rows}lh\">";
				}
			}
			html.Add(overlay + (shown is null ? text.Render(MarkupFormat.Html, Registry) : WithoutPictures(text)));
		}
		return string.Join("\n", html);
	}

	/// <summary>The line with the cells of its pictures left blank, for the picture laid over them.</summary>
	private static string WithoutPictures(MarkupText text)
	{
		var parts = new List<MarkupText>();
		var at = 0;
		foreach (var run in text.Runs.Where(run => run.Markups.OfType<ImageMarkup>().Any()))
		{
			parts.Add(text.Substring(at, run.Start - at));
			parts.Add(P(new string(' ', text.Substring(run.Start, run.Length).DisplayWidth)));
			at = run.Start + run.Length;
		}
		parts.Add(text.Substring(at, text.Length - at));
		return MarkupText.Concat(parts).Render(MarkupFormat.Html, Registry);
	}

	private static MarkupText P(string text) => MarkupText.Plain(text);

	private static MarkupText Colour(string code, string text) => MarkupText.Wrap(AnsiCodeParser.Parse(code), text);

	private static (string Source, TerminalPicture Picture) Save(string output, string name, byte[] rgba)
	{
		File.WriteAllBytes(Path.Combine(output, name + ".bmp"), Scenes.ToBmp(Scenes.Width, Scenes.Height, rgba));
		return (name + ".bmp", new TerminalPicture(name, Scenes.Width, Scenes.Height, rgba));
	}

	/// <summary>The host's side of a terminal picture: the pixels it already has, by address.</summary>
	private sealed class Pictures((string Source, TerminalPicture Picture)[] known) : ITerminalPictureSource
	{
		private readonly Dictionary<string, TerminalPicture> _known = known.ToDictionary(k => k.Source, k => k.Picture);
		private readonly HashSet<uint> _sent = [];

		public bool TryGetPicture(ImageMarkup image, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out TerminalPicture? picture) =>
			_known.TryGetValue(image.Source, out picture);

		public bool MarkTransmitted(uint imageId) => _sent.Add(imageId);
	}

	private static string Page(
		string title, string subtitle, string flow,
		string leftLabel, string leftNote, string left,
		string rightLabel, string rightNote, string right,
		string script = "", int height = 639) => $$"""
<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>{{WebUtility.HtmlEncode(title)}}</title>
<style>
{{MarkupWeb.Stylesheet}}
:root { color-scheme: dark; font-family: "DejaVu Sans", sans-serif; --ms-canvas: #0f172a; }
* { box-sizing: border-box; }
body { margin: 18px; width: 1164px; color: #e2e8f0; }
main { height: {{height}}px; padding: 36px 30px 30px; overflow: hidden; border-radius: 24px; background: radial-gradient(circle at 50% -20%, #312e81 0, #111827 42%, #070b14 100%); }
header { display: flex; align-items: end; justify-content: space-between; gap: 28px; margin-bottom: 24px; }
h1 { margin: 0 0 7px; color: #f8fafc; font-size: 30px; letter-spacing: -0.035em; }
.subtitle { margin: 0; color: #94a3b8; font-size: 16px; }
.flow { color: #67e8f9; font: 700 13px "DejaVu Sans Mono", monospace; white-space: nowrap; }
.flow span { color: #64748b; }
.comparison { display: grid; grid-template-columns: 1fr 1fr; gap: 24px; height: {{height - 161}}px; }
.panel { min-width: 0; overflow: hidden; border: 1px solid #334155; border-radius: 16px; background: #080d18; box-shadow: 0 24px 70px rgba(0, 0, 0, .3); }
.panel-head { height: 48px; display: flex; align-items: center; padding: 0 17px; border-bottom: 1px solid #334155; background: rgba(30, 41, 59, .72); }
.dot { width: 10px; height: 10px; border-radius: 50%; background: #fb7185; box-shadow: 17px 0 #fbbf24, 34px 0 #22d3ee; margin-right: 42px; }
.label { font: 700 12px "DejaVu Sans Mono", monospace; letter-spacing: .08em; color: #cbd5e1; text-transform: uppercase; }
.native { margin-left: auto; padding: 4px 8px; border: 1px solid #475569; border-radius: 99px; color: #94a3b8; font: 600 10px "DejaVu Sans Mono", monospace; }
.terminal { position: relative; margin: 22px; color: #e2e8f0; font: 13px/15px "DejaVu Sans Mono", monospace; white-space: pre; }
.browser.pictures { font-size: 11px; }
.browser.pictures .ms-gallery-image { aspect-ratio: 16 / 9; }
.terminal.pictures { font-size: 11px; line-height: 13px; }
.terminal img { position: absolute; }
.browser { padding: 22px; overflow: hidden; color: #cbd5e1; font: 14px/1.45 "DejaVu Sans Mono", monospace; }
.browser .ms-layout { margin-inline: auto; }
</style>
</head>
<body>
<main>
  <header>
    <div><h1>{{WebUtility.HtmlEncode(title)}}</h1><p class="subtitle">{{WebUtility.HtmlEncode(subtitle)}}</p></div>
    <div class="flow">{{flow}}</div>
  </header>
  <section class="comparison">
    <article class="panel">
      <div class="panel-head"><i class="dot"></i><span class="label">{{leftLabel}}</span><span class="native">{{leftNote}}</span></div>
      {{left}}
    </article>
    <article class="panel">
      <div class="panel-head"><i class="dot"></i><span class="label">{{rightLabel}}</span><span class="native">{{rightNote}}</span></div>
      {{right}}
    </article>
  </section>
</main>
{{script}}
</body>
</html>
""";
}
