<p align="center">
  <img src="docs/assets/markupstring-logo.png" width="360" alt="MarkupString logo: a terminal prompt, an M, and three styled text runs">
</p>

<h1 align="center">MarkupString</h1>

<p align="center">
  <strong>Immutable, Unicode-aware styled text for terminals and the web.</strong><br>
  Build once. Preserve every layer. Render anywhere.
</p>

<p align="center">
  <a href="https://github.com/SharpMUSH/MarkupString/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/SharpMUSH/MarkupString/ci.yml?branch=main&amp;style=flat-square&amp;logo=githubactions&amp;logoColor=white&amp;label=build" alt="Build status"></a>
  <a href="https://www.nuget.org/packages/MarkupString"><img src="https://img.shields.io/nuget/v/MarkupString?style=flat-square&amp;logo=nuget&amp;logoColor=white" alt="MarkupString NuGet version"></a>
  <a href="https://www.nuget.org/packages/MarkupString"><img src="https://img.shields.io/nuget/dt/MarkupString?style=flat-square&amp;logo=nuget&amp;logoColor=white&amp;label=downloads" alt="NuGet downloads"></a>
  <img src="https://img.shields.io/badge/.NET-10_%7C_11-512BD4?style=flat-square&amp;logo=dotnet&amp;logoColor=white" alt="Builds for .NET 10 and .NET 11">
  <img src="https://img.shields.io/badge/Native_AOT-ready-0F766E?style=flat-square" alt="Native AOT ready">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/SharpMUSH/MarkupString?style=flat-square&amp;color=2563EB" alt="Apache-2.0 license"></a>
</p>

<p align="center">
  <a href="#quick-start">Quick start</a> ·
  <a href="#packages">Packages</a> ·
  <a href="#pictures-and-video">Pictures and video</a> ·
  <a href="#blocks-for-whole-screens">Blocks</a> ·
  <a href="#unicode-aware-layout">Layout</a> ·
  <a href="#theme-a-whole-layout">Theming</a> ·
  <a href="#documentation">Documentation</a> ·
  <a href="#contributing">Contributing</a>
</p>

---

`MarkupText` pairs a plain string with immutable, layered markup runs. The same value can render
as ANSI, HTML, Pueblo, MXP, BBCode, Markdown, or plain text—and round-trip through JSON without discarding
markup a reader does not understand.

```text
                  ┌─ ANSI
                  ├─ HTML
plain text + runs ┼─ MXP / Pueblo
                  ├─ BBCode / Markdown
                  └─ plain text
```

String operations preserve those runs. Layout uses terminal display cells, understands wide CJK,
combining marks, and emoji sequences, and never cuts a grapheme cluster in half.

## One value, native output

Choose the renderer at the boundary. The underlying `MarkupText` stays the same while each target
gets the representation it understands best.

### Box drawing becomes browser structure

The ANSI renderer emits exact terminal cells and SGR colour. The HTML renderer turns that same
block tree into responsive fieldsets, definitions, flex rows, rules, and meters.

![The same MarkupString block rendered as ANSI box drawing and semantic HTML](docs/assets/showcase-box-drawing.png)

### Images become useful terminal art

A `Figure` sends text art and flowing copy to a terminal, then becomes a real image with alt text
and naturally flowing content in HTML.

![The same MarkupString figure rendered as ANSI terminal art and an HTML image](docs/assets/showcase-image-drawing.png)

## Pictures and video

Say what the picture is once. Each reader gets the best version it can show, down to a description
in words.

![The same four-picture gallery drawn in coloured half blocks by a terminal and as images by a browser](docs/assets/showcase-pictures.webp)

```csharp
var registry = MarkupRegistry.Empty.WithAnsi().WithHtml();

var gallery = new Gallery(
[
    new GalleryItem(new ImageMarkup("https://example.com/boat.png", "A boat at sunset"), MarkupText.Plain("Evening sail")),
    new GalleryItem(new ImageMarkup("https://example.com/peaks.png", "Snowy peaks"), MarkupText.Plain("The north pass")),
]) { Tile = 35 };

var value = BlockLayout.Build(gallery, width: 72);
var html = value.Render(MarkupFormat.Html, registry);

// For a terminal, say what it can draw, how many cells a picture takes, and where the pixels are.
// `pictures` is your ITerminalPictureSource: it answers an address with RGBA pixels you have decoded.
var options = new AnsiOutputOptions(Features: TerminalFeatures.KittyGraphics) { Pictures = pictures };
var reader = new LayoutContext { Pictures = (image, columns) => PictureCells.Fit(320, 180, columns) };
var ansi = BlockLayout.Relayout(value, width: 72, reader)
    .Render(MarkupFormat.Ansi, registry.WithAnsiOutput(options));
```

`TerminalFeatures` also has `InlineImages` (iTerm2), `Sixel` and `BlockArt`, which draws two pixels to a
cell in any terminal with colour and UTF-8. `TerminalProfile` knows what kitty, WezTerm, iTerm2, foot and
others can be sent; see [terminal features](MarkupString.Ansi/README.md#terminal-features-links-and-pictures).

### Moving pictures and clips

![A lighthouse turning in a Kitty terminal and in a browser, with a video player under the browser's picture](docs/assets/showcase-video.webp)

A moving picture is a `TerminalPicture` made of frames. With `TerminalFeatures.MovingPictures`, Kitty is
sent the frames and iTerm2 a looping GIF. A `Video` is a clip with controls on a page, which never plays
on its own:

```csharp
var clip = new Video("https://example.com/harbour.webm")
{
    Caption = MarkupText.Plain("Night over the harbour"),
    Poster = "https://example.com/harbour.png",
};

BlockLayout.Build(clip, width: 60).ToPlainText();
// ▶ Night over the harbour: https://example.com/harbour.webm
```

| Reader | Picture | Moving picture | `Video` |
|---|---|---|---|
| Web page | `<img>` | `<img>` | `<video>` with controls, caption and poster |
| Kitty graphics | pixels | plays, with `MovingPictures` | caption and address |
| iTerm2 images | pixels | plays, with `MovingPictures` | caption and address |
| Sixel, half blocks | pixels, or two to a cell | first frame | caption and address |
| MXP, Pueblo | `<IMAGE>`, `<img>` | the client's choice | caption and address |
| Screen reader | the description | the description | the caption |

It works the other way too: the [decoder](docs/decoding.md#pictures) reads Kitty, iTerm2 and sixel
pictures from a server's output, so a picture sent for one terminal can be written again for another.

## Blocks for whole screens

Compose a dashboard, a profile or a sign-up card from blocks. A terminal gets aligned text, a page gets
elements a stylesheet can reach, and a screen reader gets the content in reading order.

![A dashboard of stats, steps, a bar chart and a graph, drawn as text cells and as HTML](docs/assets/showcase-blocks.webp)

```csharp
var dashboard = new Stack(
[
    new Flex(
    [
        new Stat(MarkupText.Plain("42"), MarkupText.Plain("On watch")) { Note = MarkupText.Plain("up 3") },
        new Stat(MarkupText.Plain("7"), MarkupText.Plain("Ships in")) { Note = MarkupText.Plain("2 due") },
    ]),
    new Rule(MarkupText.Plain("Joining the watch")),
    new Steps([MarkupText.Plain("Sign up"), MarkupText.Plain("Training"), MarkupText.Plain("First watch")], 2),
    new Rule(MarkupText.Plain("Ships by day")),
    new Chart(ChartKind.Bar, [4, 9, 6, 12])
    {
        Labels = [MarkupText.Plain("Mon"), MarkupText.Plain("Tue"), MarkupText.Plain("Wed"), MarkupText.Plain("Thu")],
    },
]).Bordered(MarkupText.Plain("HARBOUR WATCH"), BorderStyle.Rounded);

var screen = BlockLayout.Build(dashboard, width: 60);
```

| For | Blocks |
|---|---|
| Data | `Table` (sortable and filterable on a page, rows in sets side by side), `Chart`, `Graph`, `Gauge`, `Stat`, `Fields` |
| Structure | `Areas` (named regions, as in a CSS grid), `Flex`, `Card`, `Frame`, `Tabs`, `Disclosure` |
| Progress and place | `Steps`, `Timeline`, `Crumbs`, `Pager`, `Tree` (an outline or an org chart) |
| Media | `Figure`, `Gallery`, `Video`, and a `Backdrop` picture behind a card or frame |
| Only for readers who can use it | `Pictured`, `Linked` and `Fillable`, each with an `Otherwise` for everyone else |

[Layout](docs/layout.md#blocks-boxes-rules-columns-and-pictures) shows what each one draws.

### Forms, tips and moments

![A sign-up card: a form over a lighthouse backdrop on a page, and a line saying what to type in a terminal](docs/assets/showcase-form.webp)

A page draws a `Fillable` as a form, and so does a Pueblo client laid out for with
`LayoutContext.Forms`. Everyone else gets its `Otherwise`.

```csharp
var form = new FormMarkup("watch", "Join the watch",
[
    new FormField(FormFieldKind.Text, "Name") { Required = true, Hint = "As it goes in the log" },
    new FormField(FormFieldKind.Choice, "Shift") { Choices = ["Dawn", "Dusk", "Night"] },
]);

var card = new Card(new Fillable(form) { Otherwise = MarkupText.Plain("Type +watch/join <name> to sign up.") })
{
    Title = MarkupText.Plain("Harbour watch"),
    Backdrop = "https://example.com/lighthouse.png",
};
```

Three marks work anywhere in a line of text:

```csharp
MarkupText.Tip(MarkupText.Plain("AC"), MarkupText.Plain("Armour Class"));
// a hover card on a page; "AC (Armour Class)" elsewhere

MarkupText.Copyable(MarkupText.Plain("+watch/invite Tam"));
// a copy button on a page; the text elsewhere

var start = new DateTimeOffset(2026, 12, 25, 2, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
MarkupText.When(start, "America/Chicago", TimeStyle.Both, DateTimeOffset.UtcNow);
// "Thu 24 Dec 2026 20:00 UTC-6", with the UTC moment in a <time> element on a page
```

`WithTimesIn` rewrites every moment in a text for a reader whose time zone you know. The script in
[`MarkupString.Web`](docs/web.md) works the copy buttons, tips, forms, sorting and filtering.

## Theme a whole layout

A theme changes semantic parts together: borders, titles, labels, bullets, guides, gauges, table
headings, and striped rows. Presets can change the drawing characters too; generated palettes build
accessible colour roles from a single seed.

```csharp
var registry = MarkupRegistry.Empty.WithAnsi().WithHtml();

var sheet = new Stack(
[
    new Fields(
    [
        new Field(MarkupText.Plain("Name"), MarkupText.Plain("Lyra Vale")),
        new Field(MarkupText.Plain("Role"), MarkupText.Plain("Wayfinder")),
    ]),
    new Gauge(7, 10) { Label = MarkupText.Plain("Trail") },
]).Bordered(MarkupText.Plain("WAYFINDER'S JOURNAL"));

var fantasy = sheet.Themed(ThemePalette.Preset("fantasy")!.ToLayoutTheme());
var housePalette = ThemePalette.Generate(
    new RgbColor(34, 211, 238),
    ThemeHarmony.Triadic,
    contrast: 0.35);
var house = sheet.Themed(housePalette.ToLayoutTheme());

var value = BlockLayout.Build(house, width: 46);
var ansi = value.Render(MarkupFormat.Ansi, registry);
var html = value.Render(MarkupFormat.Html, registry);
```

![The same MarkupString layout rendered with a fantasy preset and a generated triadic palette](docs/assets/showcase-theming.png)

Use `.Themed(...)` to override the surrounding theme, or `.ThemedUnder(...)` to provide defaults
that a reader's theme can replace. See [themes and palettes](docs/layout.md#themes-and-palettes) for
the built-in presets, light and dark modes, custom glyphs, base16 schemes, JSON, and contrast checks.

## Why MarkupString?

- **One source of truth** — keep content and semantics together, then choose the output format at
  the boundary.
- **Immutable values** — slicing, editing, wrapping, padding, and composition return new values
  while preserving markup.
- **Pictures and video** — real pixels in Kitty, iTerm2 and sixel terminals, half blocks in others,
  images and clips on a page, and words for everyone else.
- **Unicode-correct layout** — distinguish UTF-16 length, grapheme count, and terminal display
  width.
- **Extensible formats** — add an `IMarkup`, emitter, and codec through an explicit registry; no
  runtime discovery or reflection.
- **Streaming output** — render directly to an `IBufferWriter<char>` when allocating a string is
  unnecessary.
- **Native AOT ready** — every package is trimming-safe and free of reflection and dynamic code.

## Quick start

Install the core model and the markup kinds you need:

```sh
dotnet add package MarkupString
dotnet add package MarkupString.Ansi
```

Register those kinds once at startup, build a value, and render it explicitly:

```csharp
using MarkupString;
using MarkupString.Ansi;

MarkupRegistry.Default = MarkupRegistry.Empty.WithAnsi();

var greeting = MarkupText.Concat(
[
    MarkupText.Plain("Hello, "),
    MarkupText.Wrap(AnsiCodeParser.Parse("hr"), "world"),
    MarkupText.Plain("!")
]);

greeting.Render(MarkupFormat.Ansi);  // Hello, \e[1;31mworld\e[0m!
greeting.Render(MarkupFormat.Html);  // Hello, <span ...>world</span>!
greeting.Render(MarkupFormat.Plain); // Hello, world!
greeting.ToString();                 // Hello, world! — always plain text
```

Need a buffer instead of a new string?

```csharp
greeting.RenderTo(MarkupFormat.Ansi, bufferWriter);
```

See [Getting started](docs/getting-started.md) for registry lifetime, direct style construction,
parsing existing ANSI, and serialization.

## Packages

Choose only the markup kinds your application uses. The core package deliberately has no
rendering opinions.

| Package | Purpose |
|---|---|
| [`MarkupString`](https://www.nuget.org/packages/MarkupString) | `MarkupText`, runs, formats, registry and emitter contracts, JSON serialization, Unicode helpers, layout, and the shared sound/image/pane/gauge vocabulary. |
| [`MarkupString.Ansi`](https://www.nuget.org/packages/MarkupString.Ansi) | ANSI colours and attributes, links, code and escape-sequence parsers, multi-format emitters, and the matching HTML stylesheet. |
| [`MarkupString.Html`](https://www.nuget.org/packages/MarkupString.Html) | Checked raw HTML markup with configurable tag policies for trusted and untrusted input. |
| [`MarkupString.Mxp`](https://www.nuget.org/packages/MarkupString.Mxp) | The shared vocabulary expressed as client-supported MXP elements. |
| [`MarkupString.Pueblo`](https://www.nuget.org/packages/MarkupString.Pueblo) | The shared vocabulary expressed through Pueblo client extensions. |
| [`MarkupString.Extensions.DependencyInjection`](https://www.nuget.org/packages/MarkupString.Extensions.DependencyInjection) | `AddMarkupString()` for ASP.NET Core and other `Microsoft.Extensions` hosts, with options bound from configuration. |
| [`MarkupString.Web`](https://www.nuget.org/packages/MarkupString.Web) | The browser side of the HTML output: one stylesheet, and a script that runs links and menus, sounds, the bell, clears, expiry, variables and panes. See [Web pages](docs/web.md). |

```sh
dotnet add package MarkupString.Html
dotnet add package MarkupString.Mxp
dotnet add package MarkupString.Pueblo
dotnet add package MarkupString.Extensions.DependencyInjection
dotnet add package MarkupString.Web
```

All packages share one version and are released together.

## Unicode-aware layout

MarkupString keeps three measurements separate because they answer different questions:

| Measurement | Meaning | Example API |
|---|---|---|
| UTF-16 code units | Compatible with .NET string indexes and run offsets | `Length`, `Substring` |
| Grapheme clusters | User-perceived characters that must stay intact | `GraphemeCount`, `EnumerateGraphemes` |
| Display cells | Columns occupied in a terminal | `DisplayWidth`, `TruncateToWidth` |

`DisplayWidth.Of(text)` measures literal source text. For an already-rendered fragment, use
`DisplayWidth.OfAnsi(text)` for ANSI sequences or `DisplayWidth.OfTagged(text)` for HTML, MXP,
and Pueblo tags, entities, and ANSI. These measure the fragment's text cells, not browser layout,
image dimensions, or terminal cursor motion. They do not parse Markdown or BBCode. For example,
`Of("&amp;")` is 5, while `OfTagged("&amp;")` is 1.

Inside an emitter, `DisplayWidth.Of(body, context)` uses `context.SourceDisplayWidth` when available,
so a picture keeps its reserved source cells even if an inner emitter replaced the text. Without
source geometry it selects the ANSI helper for ANSI or the tagged helper when `format.IsTagged` is
true. This capability specifically means angle-bracket tags/comments and HTML-style entities, not
BBCode or an arbitrary tag grammar. HTML, MXP and Pueblo declare it; custom formats can opt in with
`MarkupFormat.Custom("my-format", TextEncoding.Html, isTagged: true)`. The existing two-argument
`Custom` overload stays untagged regardless of literal-text encoding. Other formats keep literal
measurement. The renderer supplies source geometry for every run.

That distinction powers grapheme-safe wrapping, truncation, padding, alignment, and multi-column
layouts:

```csharp
var format = new ColumnFormat
{
    Width = 24,
    Wrap = WrapMode.Word,
    Alignment = Alignment.Paragraph
};

var rows = TextLayout.Rows(
[
    new LayoutColumn(left, format),
    new LayoutSeparator(MarkupText.Plain("  │  ")),
    new LayoutColumn(right, format)
], new LayoutOptions());
```

Read [Text operations](docs/text-operations.md) for slicing and grapheme rules, then
[Layout](docs/layout.md) for wrapping, justification, fills, and column assembly.

## Design

MarkupString stores text as a `string` and markup as coalesced, non-overlapping runs. Each run owns
an ordered stack of layers; a slice clips the run array instead of rebuilding a markup tree.

Emitters are registered explicitly by `(markup type, format)`. ANSI output writes only the
difference between adjacent styles, while unknown serialized markup remains available for a
future reader that understands it.

The result is a small model with predictable composition, format-independent operations, and no
reflection hidden behind convenience APIs.

## Documentation

| Guide | Covers |
|---|---|
| [Getting started](docs/getting-started.md) | Installation, registry setup, building, rendering, parsing, and storage. |
| [Text operations](docs/text-operations.md) | Slicing, editing, searching, padding, alignment, and Unicode measurement. |
| [Layout](docs/layout.md) | Wrapping, justification, multi-column rows, and every block: boxes, tables, charts, pictures and forms. |
| [Formats and rendering](docs/formats.md) | Built-in formats, shared vocabulary, framers, untrusted tags, and custom formats. |
| [Custom markup kinds](docs/custom-markup.md) | Implementing an `IMarkup`, emitter, and codec. |
| [Serialization](docs/serialization.md) | JSON wire format, forward compatibility, and `UnknownMarkup`. |
| [Decoding](docs/decoding.md) | Reading server output: ANSI and VT sequences, OSC, events, replies, limits, and plugins. |
| [Display](docs/display.md) | Output capabilities, degrading, spans for a web page, and cell grids with hit testing. |
| [Web pages](docs/web.md) | The stylesheet and script for HTML output: links, menus, sounds, forms, copy buttons, tips and tables. |
| [Dependency injection](docs/dependency-injection.md) | `AddMarkupString()`, configuration, a shared picture cache, link policy, metrics, and the interfaces to replace. |
| [Releasing](docs/releasing.md) | Versioning and publishing for maintainers. |

## Requirements

- .NET 10 or later; every package carries a net10.0 and a net11.0 build
- Any runtime supported by .NET, including Native AOT deployments

## Contributing

Building needs the .NET 11 SDK, and running the net10.0 tests needs the .NET 10 runtime.

```sh
dotnet build MarkupString.slnx
dotnet run --project MarkupString.Tests --framework net11.0
dotnet run --project MarkupString.Tests --framework net10.0
```

The build enforces the repository's formatting rules and public API compatibility. Versions follow
[Semantic Versioning](https://semver.org/) through [MinVer](https://github.com/adamralph/minver): a
`v1.2.3` tag builds `1.2.3`; other commits produce preview versions.

## License

[Apache-2.0](LICENSE). MarkupString was extracted from and is used by
[SharpMUSH](https://github.com/SharpMUSH/SharpMUSH).
