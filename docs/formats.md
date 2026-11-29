# Formats and rendering

A `MarkupText` holds no opinion about how it looks. `Render` asks a `MarkupRegistry` how to write
it in one format, and the registry answers with the emitters the kind packages installed.

```csharp
text.Render(MarkupFormat.Ansi);                  // MarkupRegistry.Default
text.Render(MarkupFormat.Html, registry);        // an explicit registry
text.RenderTo(MarkupFormat.Ansi, bufferWriter);  // straight into a buffer, no string
```

`ToString()` is always the plain text. There is no `ToAnsi()` or `ToHtml()`: rendering is a
decision about an audience, and it is made where that audience is known.

## The seven built-in formats

| Format | Text encoding | What `MarkupString.Ansi` writes | What `MarkupString.Html` writes |
|---|---|---|---|
| `Plain` | control characters stripped | nothing — the body passes through | nothing |
| `Ansi` | verbatim | SGR sequences, written as diffs between runs | folds `b`/`i`/`u`/`s` into styling |
| `Html` | HTML-escaped | `<span>` with `ms-*` classes and inline colour | the tag itself |
| `Pueblo` | HTML-escaped, and a line ending becomes `<BR>` | SGR sequences (Pueblo reads ANSI), plus `<A XCH_CMD>` / `<A HREF>` for a link | the tag itself |
| `Mxp` | HTML-escaped | SGR sequences, plus `<SEND HREF>` / `<A HREF>` for a link | the tag itself |
| `BBCode` | control characters stripped | `[color]`, `[b]`, `[i]`, `[u]`, `[s]` | nothing — the body passes through |
| `Markdown` | control characters stripped, Markdown escaped | `**`, `*`, `~~`, `[text](url)`; a layout as tables and lists | nothing — the body passes through |

```csharp
var link = MarkupText.Wrap(
  AnsiMarkup.Create(linkUrl: "north", linkKind: LinkKind.Command, linkText: "Go north"),
  MarkupText.Wrap(AnsiCodeParser.Parse("hr"), "north"));

link.Render(MarkupFormat.Html);    // <span style="color: #ff5555"><a class="ms-cmd-link" role="button" tabindex="0" xch_cmd="north" title="Go north">north</a></span>
link.Render(MarkupFormat.Pueblo);  // \e[1;31m<A XCH_CMD="north" XCH_HINT="Go north"><SEND HREF="north" HINT="Go north">north</SEND></A>\e[0m
link.Render(MarkupFormat.Mxp);     // \e[1;31m<SEND HREF="north" HINT="Go north">north</SEND>\e[0m
link.Render(MarkupFormat.Ansi);    // \e[1;31mnorth\e[0m
link.Render(MarkupFormat.BBCode);  // [color=#ff5555]north[/color]
link.Render(MarkupFormat.Markdown); // north
link.Render(MarkupFormat.Plain);   // north
```

A format nothing knows how to write is not an error: the layer is skipped and its body still comes
out. Text never disappears because a kind had no emitter. The one exception is a point
([below](#points)), which is not text and so leaves nothing.

## A bell

`MarkupText.Bell()` is a point in the text rather than a property of any of it: the client is asked to
get someone's attention where it sits.

```csharp
var line = MarkupText.Concat(MarkupText.Plain("Someone pages you"), MarkupText.Bell());

line.Render(MarkupFormat.Ansi);    // Someone pages you\a
line.Render(MarkupFormat.Html);    // Someone pages you<span class="ms-bell" role="alert"></span>
line.Render(MarkupFormat.Plain);   // Someone pages you
```

It rides on the one U+0007 it marks, which measures zero display cells, so slicing, padding and
concatenation carry it without shifting a column. The text encodings drop control characters, so this
is the only way one reaches rendered output; what the HTML element means — a sound, a flash, a title
change, nothing — is the page's to decide.

## The shared vocabulary

Sounds, pictures, panes and the rest are things a game says once. Their types are core's and say what
a thing is; each format's package says how that format writes it — or what it stands in for it.

```csharp
MarkupRegistry.Default = MarkupRegistry.Empty.WithAnsi().WithHtml().WithMxp().WithPueblo();

var line = MarkupText.Concat([
  MarkupText.Sound("door.wav"),
  MarkupText.Image("map.png", "A map of the city"),
  MarkupText.Plain(" The door creaks.")]);

line.Render(MarkupFormat.Mxp);     // <SOUND door.wav><IMAGE map.png> The door creaks.
line.Render(MarkupFormat.Pueblo);  // <img xch_sound="play" href="door.wav"><img src="map.png" alt="A map of the city"> The door creaks.
line.Render(MarkupFormat.Html);    // <audio class="ms-sound" …></audio><img class="ms-image" src="map.png" alt="A map of the city"> The door creaks.
line.Render(MarkupFormat.Ansi);    // A map of the city The door creaks.
```

| Factory | MXP (`WithMxp`) | Pueblo (`WithPueblo`) | HTML (`WithHtml`) | ANSI / BBCode / Markdown (`WithAnsi`) and Plain |
|---|---|---|---|---|
| `Sound`, `Music` | `<SOUND>`, `<MUSIC>` | `<img xch_sound="play">`, or `"loop"` | `<audio preload="none">` | nothing |
| `StopSound` | `<SOUND Off>` / `<MUSIC Off>` | `<img xch_sound="stop" xch_device>` | `ms-sound-stop` | nothing |
| `Image` | `<IMAGE>` | `<img>` | `<img>` | the description, or the address; BBCode `[img]`, Markdown `![description](address)` |
| `Pane` | `<FRAME name><DEST name>…</DEST>` | `<xch_pane action="redirect">…` and back to `_previous` | `ms-pane` around the text | the text |
| `ClearScreen` | `ESC[H ESC[2J` (with `WithAnsi`) | `<xch_page clear="text">` | `ms-clear` | ANSI `ESC[H ESC[2J` |
| `Prefetch` | nothing | `<xch_prefetch href xch_prob>` | `<link rel="prefetch">` | nothing |
| `ExpireLinks` | `<EXPIRE>` | nothing | `ms-expire` | nothing |
| `Variable`, `Gauge`, `Status` | `<VAR>`, `<GAUGE>`, `<STAT>` | the text | `ms-variable`, `ms-gauge`, `ms-status` around the text | the text |
| `Relocate`, `LoginPrompt` | `<RELOCATE>`, `<USER>` / `<PASSWORD>` | nothing | `ms-relocate`, `ms-login` | nothing |
| `Bell` | U+0007 | U+0007 | `ms-bell` | ANSI U+0007 |

`CommandMenuMarkup` is written in MXP as one `<SEND HREF="a|b" HINT="hint|A|B">`: a click sends the
first command, and a client with menus (Mudlet, MUSHclient) offers every choice on a right-click. A choice
whose command holds `|` or a control character is left out, since MXP cannot separate it; a label holding
`|` gives way to its command. Pueblo has no menus, so it is a link to the first command (`<a xch_cmd>`, with
`xch_mode="prompt"` for `Prompt`). Inside the link, a `<send>` carries the choices as MXP writes them, for
BeipMU, which reads that element in Pueblo and offers the choices on a right-click; other Pueblo clients skip
it. A `Prompt` menu has none. ANSI and Plain write the text. In HTML it is a `ms-menu` element whose
`data-commands` holds the choices as JSON, `HighlightMarkup` a `ms-highlight` with its background, and `LinkGroupMarkup` a `ms-link-group` with
its `data-group`, so an expiry can find its links.

An `ms-` element is a hook: the page decides what a clear, a pane or a gauge looks like.
[`MarkupString.Web`](web.md) is a script that does it, with a stylesheet for every class. Addresses are
written as given — whether a page fetches or plays one is its own policy, not this library's.

A link is already part of this vocabulary: `AnsiMarkup` with a `LinkKind` is written as each dialect
spells a link, so a picture inside a link is a clickable picture everywhere.

### Points

A sound, a bell or a clear stands at a point rather than marking text. It implements `IPointMarkup` and
rides on a carrier — `MarkupText.PointCarrier`, a zero-width space, or the bell's own U+0007 — so it
keeps its position through slicing, concatenation and padding and measures nothing. The carrier is not
text: `ToPlainText()`, `ToString()` and equality leave it out, and the renderer never writes it. A
format with an emitter for the point writes the point; a format with none writes nothing, not even the
styling around it. `MarkupText.Point(markup)` makes a point of your own.

A point marks its carrier and nothing else. `MarkupText.Wrap` refuses a point over anything but its own
carrier, so a point can never stand over words that a format would then swallow, and a cover read back
with one out of place drops the point rather than the text. Styling *around* a point is fine: the
styling is written only if the point is.

### Clearing the screen

`MarkupText.ClearScreen()` asks the client to clear. MXP has no clear of its own, so it is sent the
terminal's erase, which its clients already read alongside SGR. Pueblo keeps `<xch_page clear="text">`
alone: the Pueblo client turns `ESC[2J` into that same tag, and the other Pueblo clients act on neither,
so adding the erase would clear nothing more and would make one clear read back as two.

Most MUD clients keep a scrolling window and drop both, without showing anything:

| Client | `ESC[H ESC[2J` | `<xch_page clear="text">` | Where |
|---|---|---|---|
| A terminal (telnet and the like) | clears | shown as text | — |
| Pueblo | clears (rewritten as `xch_page clear=text`) | clears | `ChWConn.cpp`, `ChHeadElement.cpp` |
| MUSHclient | dropped: only `m` and `z` are read after `ESC[` | dropped: `xch_page` only turns MXP off | `telnet_phases.cpp`, `mxp/mxpOpenAtomic.cpp` |
| Mudlet | dropped: erase in display is refused | no Pueblo | `src/TBuffer.cpp` |
| BeipMU | dropped: only SGR and OSC 8 are read | dropped: its attributes are skipped | `src/AnsiParser.cpp`, `src/TextToLine.cpp` |
| SharpMUTerm | read as a `ClearScreenMarkup`, not acted on | the same | `MarkupLineParser.Point` |
| SharpClient | read as a clear, then ignored to keep scrollback | the same | `OutputView.razor` |
| A `MarkupString.Web` page | — | — | `ms-clear` removes what came before |

Nothing is written in place of a clear for a client that will drop it: the server cannot tell which
clients those are, and a blank line or a rule would stay on a screen that did clear. So a clear is a
request, not a promise. Send nothing after it that only makes sense on an empty screen, such as the
same screen again on the assumption the first one is gone.

### What an MXP client said it supports

MXP asks a client which elements it can render with `<SUPPORT>`, and a client that answered `-image`
should not be sent one. `WithMxp(supports)` takes the answer as a predicate over the element names in
`MxpRegistration.Elements`; an element it refuses is written as if the format had no MXP. Asking is the
telnet layer's job, and the answer belongs to one connection, so build a registry per answer.

## Pueblo and MXP

Pueblo and MXP are two different dialects, not one extending the other. Most formatting tags are
spelled alike, but links are not, and each client prints the other's tags as text:

| | Pueblo | MXP | Html (the portal's terminal) |
|---|---|---|---|
| Command link | `<A XCH_CMD="cmd" XCH_HINT="hint">`, with `<SEND HREF="cmd" HINT="hint">` inside for BeipMU | `<SEND HREF="cmd" HINT="hint">` | `<a class="ms-cmd-link" xch_cmd="cmd" title="hint">` |
| URL link | `<A HREF="url">` | `<A HREF="url">` | `<a href="url">` |
| Tag read on | any line | a line opened in secure mode (`ESC[1z`) | — |

So:

- Build a link with `AnsiMarkup.Create(linkUrl: ..., linkKind: ...)`, never with an `HtmlMarkup`
  that spells one dialect's tag. The Ansi package writes the link each format's own way.
- Build a sound, a picture or a pane from [the shared vocabulary](#the-shared-vocabulary), never from
  one dialect's tag.
- Keep `HtmlMarkup` for tags the formats spell alike — `b`, `i`, `pre`, `font`, `a href`. It is
  written unchanged in `Html`, `Pueblo` and `Mxp`.
- Render MXP for a live connection through a registry with `WithMxpSecureLines()`, so every line
  opens in secure mode. See [Line framers](#line-framers).

### Line endings

A Pueblo client renders the stream as HTML, where a newline is whitespace: without help, every line
runs into the one after it. So `MarkupFormat.Pueblo` encodes a line ending as `<BR>` and a newline —
what PennMUSH's `queue_eol` writes in HTML mode — and the `\r` of a `\r\n` goes with it, the break
being the tag now.

```csharp
MarkupText.Plain("north\nsouth\n").Render(MarkupFormat.Pueblo);   // north<BR>\nsouth<BR>\n
```

A blank line is a break like any other; text that does not end in a newline gets none, so rendering
pieces separately and joining them adds nothing.

The other two formats that encode as HTML keep their newlines, and the difference is deliberate. A
browser page decides its own line handling in its stylesheet, and whether a break is a `<br>` or a
paragraph belongs to the document rather than to this library. An MXP client is a line-oriented MUD
client that reads a newline as a break already.

This is the line discipline of the whole stream, and a region laid out by its own spacing keeps it:

```csharp
MarkupText.Preformatted(MarkupText.Plain("north  2\nsouth  1\n")).Render(MarkupFormat.Pueblo);
// north  2<BR>\nsouth  1<BR>\n
```

Pueblo writes no element for preformatted text. `<xch_mudtext>` would put the client back on MUD text,
where a tag is text, and the clients in use read it differently: MUSHclient does not know the element
and, after `xch_mode=purehtml`, breaks a line only at `<BR>`; BeipMU breaks at the newline and ignores
both. `<BR>` and a newline at every line end is the one form both draw.

`PreformattedMarkup` is an `ITextEncodingSource`: a markup that decides how the text it covers is
encoded, in place of the format's own. Where a format writes an element for it that the client reads as
preformatted, the line-break substitution is suspended, since the client breaks the lines itself —
everything else the encoding does, the entities and the dropped control characters, still happens. A
browser gets `<pre>`, and every other format the text as it stands. The innermost layer that answers
wins, the way the innermost styling does, and text between runs carries no markup and always takes the
format's own encoding. A layer's encoding applies only where that layer is actually written —
preformatting in a format with no element for it marks nothing, so the region keeps the line endings
the format would have given it instead of losing every break in it.

A wrapping markup covers as many runs as its content has, so the emitters ask
`EmitContext.StartsRegion` and `EndsRegion` and write one element around the whole stretch rather than
one per run. A stretch continues only while the layers enclosing it do, so regions nest rather than
cross.

## Markdown

`MarkupFormat.Markdown` writes GitHub-flavoured Markdown, for a wiki page or a README that stores it.
`WithAnsi()` registers the whole format, as it does BBCode.

```csharp
var line = MarkupText.Concat([
  MarkupText.Wrap(AnsiMarkup.Create(bold: true), "Note:"),
  MarkupText.Plain(" see "),
  MarkupText.Wrap(AnsiMarkup.Create(linkUrl: "https://example.com/rules"), "the rules"),
  MarkupText.Plain(" for *everything*.")]);

line.Render(MarkupFormat.Markdown);  // **Note:** see [the rules](https://example.com/rules) for \*everything\*.
```

- **Styling** is what GitHub's Markdown has: bold `**`, italic `*`, strikethrough `~~`. Colour,
  underline, faint, blink, overline and reverse video are dropped and the text kept, and `HtmlMarkup`'s
  `b`, `i`, `s` and their kin fold in as they do for BBCode. Styling that carries on from one run into the
  next is written once round both (`**a *b***`), kept off the whitespace at either end, and closed and
  opened again round a line ending, since emphasis cannot cross a blank line. Markdown itself does not
  read a delimiter between punctuation and a letter, as in `**Note:**text`; leave a space there.
- **Links**: a URL link is `[text](address)`, its address percent-encoded where Markdown would end it
  early (a space, parentheses, angle brackets, a backslash, a pipe); an address the registry's `Links` refuses, and a
  command link, are their text. A picture is `![description](address)` when its address is http(s) or
  relative, and its text otherwise; a picture inside a link is a linked image. Points — sounds, a bell, a
  clear — write nothing, and the rest of the shared vocabulary writes its text.
- **Escaping** (`TextEncoding.Markdown`): `\`, `` ` ``, `*`, `_`, `[`, `]`, `<`, `|` and `~` are escaped
  wherever they are, `&` where it would start an entity, and `#`, `>`, `-`, `+`, `=` and the `.` or `)` of a
  list number at the start of a line, so stored text reads back as itself. Indentation at the start of a
  line, which a reader would take for code, is dropped. A line ending is written `\n`, which Markdown
  reads as a soft break inside a paragraph; a blank line is a new paragraph.

A layout is drawn from its tree, with nothing laid out to a width: a `Table` is a pipe table, its delimiter
row carrying each column's alignment and its cells escaped, a line ending in a cell written as `<br>`.

```csharp
var scores = new Table(
  [new TableColumn(MarkupText.Plain("Name")), new TableColumn(MarkupText.Plain("Score")) { Alignment = Alignment.Right }],
  [[new TextBlock(MarkupText.Plain("Lyra")), new TextBlock(MarkupText.Plain("10"))],
   [new TextBlock(MarkupText.Plain("Bo|Ash")), new TextBlock(MarkupText.Empty)]]);

BlockLayout.Build(scores, 78).Render(MarkupFormat.Markdown);
// | Name | Score |
// | --- | ---: |
// | Lyra | 10 |
// | Bo\|Ash | |
```

Lists are lists, a rule is `---`, and a box or a titled rule is its title in bold over what it holds; the
[layout table](layout.md#how-it-fits-together) has every block. A cell holds one line, so a block in one is
its lines joined by `<br>`, and a table in one is its rows as labelled values. Two lists in a row are written
with different markers (`-` then `*`, `.` then `)`) so that a reader keeps them apart, and a block is set
apart from the text around it by a blank line.

## Colour fidelity

`AnsiColor` is a closed union — `Default`, `Standard(index, bright)`, `Xterm(index)`, `Rgb(r,g,b)`
— and stays semantic all the way to the emitter, so each format spends what it can afford:

- ANSI writes `30–37`/`90–97` for standard, `38;5;n` for xterm-256, `38;2;r;g;b` for truecolor.
- HTML writes a hex colour, resolving standard and xterm indices through `AnsiPalette`.
- A downgrade uses the redmean distance: `AnsiColor.NearestXterm`, `NearestXtermIndex` and
  `NearestStandard` are public if you need to do it yourself.
- A client that shows less than truecolor gets a registry of its own,
  `registry.WithAnsiOutput(AnsiColorDepth.Xterm256)` (or `Standard`, `Attributes`, `None`), and every
  colour is written at that depth in `Ansi`, `Pueblo` and `Mxp`. `AnsiStyle.AtDepth` is the mapping.

## Diffed ANSI

`SgrWriter.Transition(from, to, output)` writes only what changed between two runs, so nested
styling does not restate what is already in effect, and a run that changes nothing costs nothing.
The trailing reset is written once, at the end, and only if the document actually left the terminal
in a non-default state.

## Text encoding

Each format carries a `TextEncoding` that says what happens to the *body* text, independent of any
markup: `None` (verbatim), `StripControls`, or `Html` (strip controls and escape `&`, `<` and
`>`). It is why `MarkupFormat.Custom` takes one — a format you declare has to answer the same
question.

## Framers

An `IFormatFramer` writes a prologue before the first run and an epilogue after the last, and knows
whether anything was actually emitted. Use it for a document wrapper — a `<pre>` element, an XML
envelope, a terminal reset.

```csharp
public sealed class PreFramer : IFormatFramer
{
  public MarkupFormat Format => MarkupFormat.Html;
  public void WritePreamble(IBufferWriter<char> output) => output.Write("<pre>");
  public void WriteEpilogue(bool anyRunEmitted, IBufferWriter<char> output) => output.Write("</pre>");
}

var registry = MarkupRegistry.Empty.WithAnsi().WithHtml().With(new PreFramer());
```

One framer per format; the last one registered wins.

## Line framers

An `ILineFramer` writes a prefix at the start of every line that has content — a line holding
nothing, or only the `\r` of a `\r\n`, gets none. It has its own slot, so it sits alongside a
document framer for the same format rather than replacing it.

The one shipped is `MxpSecureLineFramer`, which opens each line of `Mxp` output in secure mode
(`ESC[1z`) — without it an MXP client prints the tags, whichever package wrote them. It is opt-in,
because the prefix belongs to output bound for a connection. Negotiating MXP and starting MXP mode
are the telnet layer's job; this only frames the text sent once they are done:

```csharp
var wire = MarkupRegistry.Default.WithMxpSecureLines();   // at the connection boundary
text.Render(MarkupFormat.Mxp, wire);                      // \e[1z<SEND HREF="north">north</SEND>
text.Render(MarkupFormat.Mxp);                            // <SEND HREF="north">north</SEND>
```

## Untrusted tags in HTML

`HtmlMarkup.Create` writes its tag name and attribute string as given. `HtmlTagPolicy` is the machinery
for holding one to a list of allowed tags and attributes, with any address-bearing attribute checked
against the policy's `Links` (`UrlPolicy.Safe` unless set); `WithHtml(policy)` applies it to every tag rendered in `Html` as it is written, so
a refused tag leaves its body unwrapped and a refused attribute is dropped.

The library ships no posture of its own — `HtmlTagPolicy.WellFormed` allows any well-formed tag, and
what is safe in your application is yours to declare. `Pueblo` and `Mxp` are unaffected unless you
register a policy for them too. See the
[MarkupString.Html README](../MarkupString.Html/README.md#untrusted-tags).

## Declaring a format of your own

```csharp
static readonly MarkupFormat Latex = MarkupFormat.Custom("latex", TextEncoding.None);

var registry = MarkupRegistry.Empty
  .WithAnsi()
  .With(new LatexSetEmitter())    // your IMarkupSetEmitter for the "latex" format
  .With(new LatexFramer());

text.Render(Latex, registry);
```

Formats compare by name, case-insensitively, and `Custom` refuses a name that matches one of the
seven built-ins — otherwise you could address a built-in's registry slots under a different
`TextEncoding` and get output that is escaped for the wrong medium.

Writing the emitters themselves is [Custom markup kinds](custom-markup.md).
