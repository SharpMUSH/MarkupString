# Changelog

All notable changes to `MarkupString`, `MarkupString.Ansi`, `MarkupString.Html`, `MarkupString.Mxp`,
`MarkupString.Pueblo`, `MarkupString.Extensions.DependencyInjection` and `MarkupString.Web`. The packages share one version and are released together.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project
follows [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## Unreleased

### Added

- A theme's look can leave out the sides of its boxes: `"look":{"side":""}` draws a line above, a line below and
  dividers, each the whole width of the box. On a page such a box has the class `ms-open`.

- `ThemeRole.Heading`: a colour for table headings apart from the borders. Unset, headings keep the primary colour.

- `Grid.Fill` and `Table.Fill`: the columns share the width they leave over, so a short list or a narrow table reaches
  across all of it. A column with a `Grow` of its own still takes the spare width first. Both are off unless set.

- Moments in the reader's zone: `TimeMarkup` (`MarkupText.When`) marks text as a moment, written as its zone shows it
  in a style (`Date`, `Time`, `Both`, `Relative`, `Countdown`), a `timefmt()` pattern or a named form (`iso`, `rfc`,
  `short`, `long`), with its own words for a time to come or past (`due in`, `overdue by`). HTML writes a `<time>`
  element in UTC for the page to show in the reader's zone. `MarkupText.WithTimesIn`, and `LayoutContext.Clock`
  inside a layout, show every moment in a reader's zone for a renderer that knows it.

- `MarkupText.Tip`: text with an explanation, which keeps its formatting. A page shows the explanation in a hover
  card; every other reader gets `text (explanation)`.

- `MarkupText.Copyable`: text a page puts a copy button after; every other reader gets the text alone. A status
  says the copy aloud, and where the clipboard is refused the text is selected instead.

- Web runtime: a tip is described by its note (`aria-describedby`), and Escape closes an open note wherever focus
  is. A filter box says how many rows it leaves (`.ms-filter-status`). A relative moment is `aria-live="off"`, so a
  live log does not read each tick. Blinking text and the bell's flash stop under `prefers-reduced-motion`. The copy
  button's words are `--ms-copy-label`, `--ms-copied-label` and `--ms-copy-failed-label`.

- Blocks: `Chart` (a spark, bars or a line; block characters, `#` without UTF-8, a spark under 20 cells, each label
  and value read aloud), `Graph` (a directed graph placed in layers: boxes and curves on a page, boxes and lines in a
  terminal up to 12 nodes that fit, else one line a node; loops told, never drawn), `Areas` (blocks in the named
  regions of a template, a CSS grid on a page, cut into rows and columns in a terminal, in template order when
  narrow), `Video` (a clip with controls on a page, its caption and address elsewhere) and `Styled` (classes and an id,
  prefixed `ms-c-` and `ms-id-`, on the element a page draws a block as).

- `ImageMarkup.Classes` and `ImageMarkup.Id`: class names and an id for a picture, written on its `<img>` with the
  same `ms-c-` and `ms-id-` prefixes; a name that is not one is left off.

- On a page each region of an `Areas` keeps its author's name, as its grid area and an `ms-area-<name>` class, and
  the template is the `--ms-areas` property (with `--ms-area-columns`, `--ms-areas-gap`, `--ms-areas-row-gap`), so a
  stylesheet can lay the same regions out another way by name. A name CSS cannot use is numbered instead.

- `Areas.Joined`: the regions in one frame, their edges shared and each title set in the line above it, in a terminal
  as on a page; `Areas.Border` picks the frame's lines. Panes too narrow to sit side by side stack in the same frame.

- `Table.Sets`: a narrow table's rows in up to that many sets side by side, each under the headings, when they fit.
  A page draws a table per set, which wrap under one another on a narrow screen; sorting and filtering share the rows
  out again.

- `Tree.Layout`: `Down` and `Right` draw a tree as an org chart, as the outline when it does not fit. `Flex.Wrap`:
  as many items on each row as fit, the rows even, instead of every item stacking. `Table.Sortable`, `SortedBy`,
  `Descending` and `Filterable`: sort buttons on the headings and a filter box on a page, the rows as given elsewhere;
  a cell holding a moment sorts by the moment.

- Form looks: a field's `Hint` (a line of help under it) and `Width` (its box in characters), a form's `LabelsBeside`
  (labels to the left of their fields on a page), and a `Fillable`'s `Accent`, a colour layer the page's send button
  takes. Pueblo shows a hint in italics under its field.

- A page form's send button carries `data-form-send` with the form's id, so a page can find the form and its button.

- Every part a page draws has a class of its own, for a stylesheet to restyle or move it: a form field's label,
  control and hint (`ms-form-label`, `ms-form-control`, `ms-form-hint`), the field itself by kind (`ms-form-text`,
  `ms-form-number`, `ms-form-choice`, `ms-form-check`, `ms-form-long`), a crumb (`ms-crumb`, `ms-crumb-current`), a
  field's label and value (`ms-field-label`, `ms-field-value`), and the items of bullets, grids and trees
  (`ms-bullet-item`, `ms-grid-item`, `ms-tree-item`, `ms-tree-branch`).

- Seven layout blocks for the elements web pages use, each its web element in HTML and a text form everywhere else,
  with words alone for a screen reader: `Card` (a panel with a title, a footer under a divider and an optional
  background), `Stat` (a figure with its label and a note), `Steps` (stages done, under way and to come), `Timeline`
  (dated entries along a line, as rows, spaced rows or across, dates beside or above), `Crumbs` (a breadcrumb trail
  that keeps its ends when too wide), `Pager` (a page count between what leads either side) and `Tabs` (panes a page
  switches in place; every pane stacked under its label, or what the caller gives, elsewhere).

- `Linked`, a block shown only to a reader whose client follows command links (`LayoutContext.Links`), and its
  `Otherwise` (or nothing) to everyone else: a line of actions that are only links, which a client without links would
  show as words that do nothing. In a frame it is a section, as `Pictured` is; HTML always shows its content and
  Markdown its `Otherwise`.

- Forms: `FormMarkup` (an id, a button, and fields of five kinds: text, number, choice, tick box and several lines,
  each with its label, choices, required, min, max, placeholder and starting value) and the `Fillable` block that puts
  one in a layout. A page draws it as an HTML form and Pueblo as `<form method="xch_cmd">`; both send it back as
  Pueblo's `PUEBLOFORM ?id=…&f1=…` line (the web runtime's new `form` effect). Every other reader, and a screen reader,
  gets the block's `Otherwise`. `LayoutContext.Forms` says the reader's client draws forms itself.

- `Frame.Background`, a layer painted behind the whole box as `Card.Background` is behind a card, left off for a screen
  reader; a page tints the box with it.

- `Card.Backdrop` and `Frame.Backdrop`, the address of a picture a page lays behind a card or a box under a veil
  (`--ms-backdrop-veil` at `--ms-backdrop-scrim`) that keeps its text readable. It is decoration: only a page that may
  load the picture draws it, and every other reader, a screen reader included, gets the card or box as before.

- `markupstring.js` works the layout pieces a page gets from `MarkupFormat.Html`: a copy button copies its text, a
  sortable table's headings sort its rows (numbers as numbers, a moment by when it is), a table's filter box hides the
  rows that lack its words, and a tip shows its note while it is pointed at or focused. Each is a cancelable effect
  (`ms:copy`, `ms:sort`, `ms:filter`, `ms:tip`) a page can take over, like the others.

- `Gallery`, pictures with a caption under each (`GalleryItem`). A page draws a grid of equal tiles, each picture a link
  to itself; a terminal that draws pictures puts as many tiles of `Tile` cells on a row as fit; every other reader gets
  each picture, or its description, with its caption under it; a screen reader hears each caption and description.

- `MarkupText.WithTones` draws text in a reader's theme: colours that `ColorGradient.Shade` blended from theme colours
  (`ColorGradient.Roles`) are blended again from the reader's. `LayoutContext.Tones` does the same for text inside a
  layout. The blend is a `ColorBlend`, kept on the colour as `AnsiColor.Rgb.Blend` and stored as `"fb"`; earlier
  releases show the colour it was written in.

### Fixed

- On a page, text shaded by a gradient of theme colours (`ColorGradient.Roles`) is drawn in the page's own theme,
  through its `--ms-tone-*` variables, as a layout already was. Its spans have the class `ms-toned`.

- On a page, a title on a double border inside a gradient is drawn in the gradient instead of being invisible, as are
  the titles of a box with joined panes and the names in a graph. A title on the bottom edge is no longer cut in half.

- A layout with many colours in it is written once in the stored form (`MarkupTextSerializer`), under `"s"`, instead of
  once for each colour. A grid of 110 rows with 7 colours each took megabytes. Text stored by earlier releases
  reads the same. An earlier release shows text written this way as it was laid out, with its colours, but without
  the layout itself.

- `LayoutCss`: a card whose first block is a picture with its text beside it keeps the card's padding. The text and
  the picture no longer touch the card's edges.

- A one-line block that shares its line with other text, such as a spark `Chart` in a sentence, is laid out again for
  a reader without UTF-8 or a screen reader, in running text and inside another block. A spark keeps its rising
  characters instead of becoming a row of `#`, and a screen reader hears its values.

- The same inline picture twice in a row is two pictures in HTML, MXP and Pueblo, so a row of one map tile draws
  every tile; it was drawn once, over all their descriptions.
- A gauge's label and value stay on one line in HTML; in a narrow column the bar gives way first, then the label, which
  ends in an ellipsis rather than spilling out of its box.
- A graph's edge label in HTML sits on its edge; it was drawn up and to the left, over the node it leaves.
- A table that fills its width keeps, in HTML, the width each column that does not grow needs for its text, so a name or
  subject that fits on one line in a terminal no longer wraps on the page. A column's share used to leave out its cell
  padding and came out two cells short. The growing columns take the rest, and a page narrower than the layout squeezes
  them first.

- A screen reader hears a bulleted list as its items alone, one to a line, without a bullet, dash or star read out before
  each. A numbered list keeps its numbers.

### Changed

- Reading and writing the stored form is faster and allocates less, and reads and writes exactly what it did before.
  Text with no markup (`{"t":"…"}`) is read without building a JSON document, a colour object is read in one pass
  over its keys, and `Serialize` to a string keeps its buffer for the thread's next call instead of growing a new one
  to several times the text. Measured on SharpMUSH's package attributes: a plain read takes about half the time, a
  coloured one about a fifth less, and a write a fifth to a half less, with a quarter to a sixth of the allocation.

- A Pueblo command link with a hint, and a Pueblo command menu, carry MXP's `<SEND>` inside their `<a xch_cmd>`.
  BeipMU makes a link of `<a xch_cmd>` only when it has no other attribute, and reads `<SEND>` in Pueblo, so it now
  gets the link, and a menu's choices on a right-click. Other Pueblo clients skip the element. Decoding reads the
  pair as one link.

### Added

- On a page, a box with no border but a left side (the coloured bar down a callout) draws that side as a bar in
  its own colour beside the box, where it drew nothing before.

- `Disclosure`, a block a page draws as a show/hide control: a `<details>` element with its `Summary` as the
  `<summary>`, closed unless `Open`. A terminal, a screen reader and Markdown get its `Otherwise`, or the summary line,
  and never its content, so a spoiler's text stays out of their output and out of a layout's plain text. Only a
  layout built for a reader that opens disclosures itself (`LayoutContext.OpensDisclosures`, as a page's `Pictured`
  judges them) draws the summary and content as text. The content travels in the layout's tree and stored
  form for a page to draw. Stored as kind `disclosure`.

- `Pictured`, a block shown only to a reader whose client draws its pictures where the layout puts them: a picture
  terminal or an MXP client that draws `<IMAGE>` (`LayoutContext.Pictures`), with every figure in it drawn as its
  picture, or a page that may load every figure's picture. Everyone else gets its `Otherwise`, or nothing, so a
  Pueblo client, a plain terminal or a screen reader is never sent a picture inside a box that it cannot draw
  there. As a frame's body or a section of it, the branch shown takes its place: its rules divide the frame, and an
  empty one leaves no line behind. A section at the root of a layout is laid out as its content, so its text carries
  the tree, and `Relayout` lays it out again for every reader, taking its line with it where it has nothing for them.
  Stored as kind `pictured`.

- `CommandMenuMarkup` is written in MXP and Pueblo. MXP gets one `<SEND HREF="a|b" HINT="hint|A|B">` around
  the whole text, so Mudlet and MUSHclient offer every choice on a right-click; Pueblo, which has no menus, gets
  a link to the first command. A choice MXP cannot separate (a `|` or a control character in its command) is
  left out, and a hint holding one gives way to the first choice's label. Both formats wrote only the text before.

### Fixed

- `BlockLayout.Blocks` keeps an empty line between two blocks as an empty `TextBlock`, so a box built from text that
  holds two blocks a blank line apart draws that line. The two blocks were drawn touching. In HTML an empty text
  (`.ms-text:empty`) is one line high, as it is in every other format.

- In HTML, a divider in a box, and a rule in a joined pane, is drawn with the box's own line: double in a double box
  and heavy in a heavy one. They were drawn as single lines.

- In HTML, a title that a line between joined panes meets cuts that line, across its whole width, spaces included, in
  every border style: the title covers it with `--ms-canvas`. The line ran through the title's text.

- In HTML, a box's bottom edge with titles on it ends at its line: the box's sides stop there instead of running half
  a line past it, and the half of each title below the line has room under the box.

- In HTML, a double box meets its dividers and panes with clean junctions. The box draws its outer line, and each
  run of content between dividers, and each joined pane, frames itself with the inner one (`ms-sectioned`,
  `ms-section`), so two double lines meet as `╠`, `╦` and `╬` do instead of crossing over each other. A title on an edge or a
  divider covers the lines under it with `--ms-canvas` (the page's `Canvas` colour when unset), so a host drawing on
  another background sets `--ms-canvas` to it. Boxes in other lines are written as before.

- In HTML, the line between joined panes meets the box's title edge above them and a titled divider or the box's
  bottom titles below them, as the tees do in a terminal. It stopped half a line short of each.

- In HTML, a figure's picture keeps to its text art's cells, the area a terminal and an MXP client already draw it
  in: as wide as the art's widest line and no taller than its lines (`width:<n>ch;max-height:<rows>lh`), shrunk to
  fit without stretching. It was drawn at its own size, up to half the layout. A picture given a width or height in
  pixels keeps that size.

- A heavy rule, and the line between several titles on a heavy rule or box edge, is drawn 2px thick in HTML, as a
  heavy box's border is. It was drawn 1px, the same as a single rule (SharpMUSH#2912).

- An `HtmlMarkup` tag over text that an inner layer splits into runs is written as one element in HTML, Pueblo
  and MXP. `tagwrap(pre,[cmdlink(aaa,look)][space(5)][cmdlink(bbb,look)])` was written as three `<pre>`
  elements, one per run, so a client drew three blocks on three lines. A tag still closes before an outer layer
  it does not share, so the elements nest.

- `MarkupText.ClearScreen()` is written in MXP as `ESC[H ESC[2J` when `WithAnsi()` is registered, in place of
  nothing: MXP has no clear of its own, and its clients already read SGR in the same stream. Pueblo keeps
  `<xch_page clear="text">` alone. [Formats](docs/formats.md#clearing-the-screen) has a table of which clients
  clear: MUSHclient, Mudlet and BeipMU drop both instructions, so a game should not count on a clear having
  happened (#109).

- Half-block pictures write a cell whose two halves are the same colour as a space on that background, not
  as `█`. A background fills the whole cell in every client, but clients that draw `█` from the font (BeipMU
  among them) fill only the glyph's height, which is shorter than a line, so solid areas came out striped.
  No cell has a foreground equal to its background, so 2.31.3's hidden-text fix still holds.

## 2.31.3 — 2026-11-15

### Fixed

- Half-block pictures write a cell whose two halves are the same colour (at the client's colour depth) as
  `█` in that colour alone, not `▀` with equal foreground and background. Clients such as BeipMU flag a
  cell whose foreground matches its background as hidden text, and the cell needed one colour code, not two.

## 2.31.2 — 2026-11-14

### Fixed

- Pueblo writes no `<xch_mudtext>` around preformatted text, and each of its lines ends in `<BR>` like
  the rest of the stream. MUSHclient does not know the element and, after `xch_mode=purehtml`, breaks a
  line only at `<BR>`, so every line of a table or layout ran into the next.
- In Pueblo, a CRLF split between two runs (plain text, then styled) is one `<BR>`, not two.

## 2.31.1 — 2026-11-14

### Fixed

- In HTML, an item of a `Flex` row with a set width keeps that width beside an item with none, as a
  terminal draws it: the spare width goes to the item with none. A two-cell marker beside a reply took
  half the row and pushed the reply to the right.

## 2.31.0 — 2026-11-12

### Added

- `MarkupText.Create(string, ReadOnlySpan<Run>)`: text and its runs in one step, normalised as every
  text's runs are, for a reader that already knows where each style starts and ends. Refuses overlapping
  runs, a run without a set, and a point off its carrier, as `Wrap` does.

### Changed

- `DisplayWidth.Of` and `IndexAtWidth` count a stretch of printable ASCII with one vectorised scan:
  2,000 characters measure in about 32 ns instead of 6 µs.
- `WrapLines`, `Shape` and `FormatColumn` measure each line only as far as the line. They measured the
  whole rest of the paragraph for every line, so wrapping a 2,000-character paragraph at 78 columns took
  89 µs; it takes 4.6 µs.
- Rendering shares one pair of pooled scratch buffers across all of a text's runs, hands a run's own
  characters to its emitter when the format does not encode them, and `Render` returns its string from a
  pooled buffer. The ANSI set emitter writes straight to the output when no other layer wraps the run.
  Rendering 40 coloured runs to ANSI allocates 4.6 KB instead of 19.2 KB and takes a third of the time;
  an 8-run line to HTML allocates 960 B instead of 4.5 KB.
- `AnsiColor.ToHex` returns a shared string for the palette colours.
- Kana, CJK ideographs and Hangul syllables are measured without the Unicode category and wide-range
  lookups: a line of Chinese and Korean measures in less than half the time.
- Wrapping styled text in another layer (`Wrap(IMarkup, MarkupText)`, and `Insert` inside a run) builds its
  runs in an array of exactly the right size: a third less allocated and a third faster for an 8-run line.
- `Concat` and `Join` build their runs in an array of exactly the right size, and plain text builds none:
  concatenating two short plain texts allocates 96 B instead of 152 B.
- `AnsiEscapeParser.Parse` builds the text and its runs in one pass through `MarkupText.Create`, finds
  escapes with a vectorised search, and reuses the markup of the last four styles it read: 2,000 characters
  of coloured text parse in 12 µs and 6.4 KB instead of 32 µs and 44 KB.

## 2.30.0 — 2026-11-12

### Added

- `MarkupText.Split(string, StringSplitOptions)` and `Split(MarkupText, StringSplitOptions)`.
  `RemoveEmptyEntries` drops empty segments and `TrimEntries` trims white space off each, in the same pass
  as the split, so splitting a list into its words no longer needs a second array to filter.

### Changed

- Appending to long text no longer copies it. `MarkupText.Concat` of 1,024 characters or more keeps its
  parts and joins them the first time `Text` or `Runs` is read; `Length` and `Trim` with nothing to trim
  don't join. A softcode accumulator (`setq(0,%q0…)` or `fold()` over 1,000 items) went from about 50 MB
  to about 3 MB allocated per call in SharpMUSH. `Text`, `Runs` and the serializer see the same values as
  before, and a text read from several threads at once is joined safely.
- `Splice`, and `Insert`, `Remove`, `Replace` and `ReplaceAll` on top of it, write the result once at its
  final length instead of through a growing builder: about a third less allocated per `edit()`.
- `Substring` and `Split` on styled text copy the runs they keep into an array of exactly that size.
  Splitting a list of 1,000 coloured words allocates 132 KB instead of 312 KB.
- Enumerating a `MarkupSet` inside the library no longer boxes an enumerator.

### Fixed

- A screen reader hears one row of a fixed-width table as one line. `BlockLayout.Relayout` with
  `LayoutContext.Linear` now wraps a block that is not fluid at the reader's width, as it does a fluid one;
  before, it wrapped at the width the block's columns took, so a 35-cell WHO listing broke each player's row in two. The same holds for one nested in another block (`Bounded`).

## 2.29.1 — 2026-11-10

### Added

- `UrlPolicy.RefusingControlCharacters()`: the same policy, also refusing a link address that holds a
  control character (U+0000–U+001F, U+007F–U+009F) or starts or ends with a space. A browser removes those
  before reading the scheme, so an MXP or Pueblo `href="java&#9;script:alert(1)"` passes `UrlPolicy.Safe` as a
  relative address and runs as `javascript:` when clicked. Opt-in; `UrlPolicy.Safe` is unchanged.
  `MarkupStringOptions.RefuseControlCharactersInLinks` turns it on for `AddMarkupString`.

## 2.29.0 — 2026-11-10

### Added

- `ElementMarkup`, data markup that numbers the element text is in, and `DecodeContext.NextElement()`. Stored by
  the serializer like the other shared markup.

### Fixed

- Two equal elements side by side stay two. Before, an element closed and an equal one opened straight after it
  became one run, so a client saw one thing where the server sent two. This happened with two exits of one
  flagged element (`<Exit>north</Exit><Exit>south</Exit>` read as one exit, `northsouth`), two `<SEND>`s, `<A>`s
  or OSC 8 or MSLP links to one place, two `<VAR>`s of one variable, and two pictures of one file (MXP
  `<IMAGE>`, Pueblo `<img>`), which `SpanRenderer` also drew as one picture. The decoder now puts an
  `ElementMarkup` on each link, menu, picture, variable and flagged element, and `SpanRenderer` joins spans
  only within one element. An OSC 8 link opened again with the same address before it ends is still one
  link, and an OSC 8 `id` still joins links. Elements that only style text (bold, a colour) are unchanged.

## 2.28.1 — 2026-11-10

### Fixed

- MXP: a sequence cancelled by CAN or SUB ends a temporary secure arming (`ESC[4z`), as a finished
  sequence does. Before, `ESC[4z ESC[1 CAN` left it armed for the next tag, so a `<SEND>` after it was honoured.
- HTML: reverse video with only one colour now swaps it with the page's default on the other side, as a
  terminal does. `\e[32;7m` was a green background under the page's text colour; the text is now
  `var(--ms-bg)`, and `\e[41;7m` gets `var(--ms-fg)` as its background. These are the properties `ms-invert`
  already swaps.

## 2.28.0 — 2026-11-10

### Panes

- `Flex.Join`: inside a `Frame`, the items are panes that share its edges. A line of the frame's side
  runs between each two and meets the edge above and below with `BorderStyle.TeeTop` and `TeeBottom`,
  a divider across them with `Cross`, and a `Rule` in a pane's own body divides that pane from side to
  side with `TeeLeft`/`TeeRight`. A junction never replaces a title's characters, and a divider with a
  border of its own takes that border's junctions. A style that leaves a join piece out, or draws it
  wider than its side, gets its side in that place. Panes need sides a cell wide; with wider sides, in a
  frame with no border, in a vertical row, or when the panes do not fit side by side, the row is drawn
  as an ordinary row, and so it is outside a frame. HTML draws a joined row directly in a
  bordered frame as panes, marked `ms-joined`, and a pane's dividers in the frame's border; there the
  panes narrow with the window instead of wrapping, and a borderless frame, a vertical row or a row
  outside a frame is an ordinary row. A line between panes meets a divider with no title; next to a
  titled edge it stops half a line short, so it does not cross the title.
- `BorderStyle.TeeTop`, `TeeBottom` and `Cross` for every preset (`+` for ASCII and MUSH, `┬┴┼`,
  `╦╩╬`, `┳┻╋`), translated for an ASCII reader and kept by the serializer (`et`, `eb`, `x`).
- HTML: a rule or divider with no title is a line tall, as it is in a terminal.

### Changed

- Built with the .NET 11 GA SDK; the net11.0 build of the core package is compiled against the release runtime.
- Every package now carries a net11.0 build alongside net10.0 (before, only `MarkupString` did). The net11.0
  build of `MarkupString.Extensions.DependencyInjection` takes the 11.0 `Microsoft.Extensions` packages, and
  leaves out the ones .NET 11 ships in its own runtime; the net10.0 build keeps 10.0.14.
- The repository needs the .NET 11 SDK (global.json); the .NET 10 SDK fallback through
  `Microsoft.Net.Compilers.Toolset` is gone. Tests run on both net10.0 and net11.0, and the AOT smoke app
  publishes for net11.0.

### Added

- `Bounded` (and `BlockExtensions.Bounded`): a block drawn at most a given number of cells wide,
  against the left of what holds it, and in fewer when that is all it is given. HTML draws it as a
  `div.ms-bounded` with `max-width` in `ch`. In a `Flex` it asks for its width and takes no spare,
  as an item `Sized` to that many cells does, narrowing (never below its `Min`) before the row would
  stack; `Flex.SizeOf` says how any item asks to be sized.

### Fixed

- `BlockLayout.Blocks` keeps the width of a block laid out at a width of its own: a non-fluid layout
  nested in another comes back `Bounded` by the width it was built at, so a 30-cell box inside a
  wider box stays 30 cells instead of stretching to the outer one. A fluid layout still takes the
  width it is nested in, and a `Rule` still spans what holds it (a frame's divider).

## 2.27.3 — 2026-11-09

### Added

- `MarkupFormat.IsTagged` declares the angle-bracket/entity grammar used for fragment-width
  measurement, independently of literal-text encoding. HTML, MXP and Pueblo declare it; custom
  formats can opt in explicitly through a new overload without changing existing custom formats.

- `DisplayWidth.Of(body, context)` centralizes picture-placeholder measurement. The new context
  property is named `SourceDisplayWidth` to distinguish original run cells from emitted text.

- `DisplayWidth.OfAnsi` and `DisplayWidth.OfTagged` measure text cells in formatted fragments
  without counting ANSI sequences, tags or entity syntax. Literal-text width and truncation keep
  their existing semantics. MXP, Pueblo and HTML image emitters use tagged measurement when a
  caller has not supplied original source-cell geometry.

### Fixed

- Picture placeholder rows preserve their original display-cell width across nested styling and text
  encoding. ANSI escapes and HTML/BBCode syntax no longer become extra blank cells beside MXP,
  Pueblo, HTML, BBCode or Markdown images. This fixes welcome-screen rules wrapping after a colored logo.

## 2.27.2 — 2026-11-07

### Added

- `TerminalProfile.MudForge`: MudForge 2.0.5657, recognized by `MUDFORGE`, with still iTerm2 inline images and
  Sixel.

### Changed

- Sixel uses an adaptive palette of up to 255 colours chosen from the image's colour histogram (median cut, shared
  with GIF encoding), instead of the 216-colour cube. GIF output is unchanged.

## 2.27.1 — 2026-11-07

### Fixed

- MXP images a client does not support can fall back to configured ANSI terminal graphics, preserving
  the other MXP elements. The fallback requires both enabled graphics and available picture pixels.

## 2.27.0 — 2026-11-06

### Added

- **Output effects.** `OutputEffect` is a C# union of what output asks of a client besides text: the points
  (`BellMarkup`, `ClearScreenMarkup`, `SoundMarkup`, `SoundStopMarkup`, `ExpireLinksMarkup`, `PrefetchMarkup`,
  `LoginPromptMarkup`, `RelocateMarkup`, any other `IPointMarkup`) and the decoder's events (`TitleEvent`,
  `VariableEvent` and the rest, any other `DecodeEvent`). `OutputEffects.Of(text)` reads them out of a line, a
  decoder's events convert to one, and `EffectDispatcher` hands them to `IEffectHandler`s, newest first, which
  `AddMarkupString().AddEffectHandler<T>()` registers. See [Display](docs/display.md#effects).
- **`MarkupString.Web`**: `markupstring.css` (every class the HTML writer uses) and `markupstring.js`, an ES
  module whose `attach(root, { send })` runs command links and `SEND` menus, plays and stops sounds by channel,
  rings the bell, clears, expires link groups, keeps variables and the gauges that show them, and moves pane
  text to its pane. Each effect is a cancelable `ms:<effect>` DOM event first, then a plugin's, then the host's
  option. `attachDotNet` does the same for a Blazor host. See [Web pages](docs/web.md).
- HTML for the vocabulary that wrote nothing there: `CommandMenuMarkup` (`ms-menu`, with its choices in
  `data-commands`), `HighlightMarkup` (`ms-highlight`), `LinkGroupMarkup` (`ms-link-group`), `RelocateMarkup`
  (`ms-relocate`) and `LoginPromptMarkup` (`ms-login`). An MXP `SEND` with several commands was its text alone.
- With the .NET 11 SDK, `MarkupString` also builds for net11.0, where its unions implement the runtime's
  `IUnion`. The net10.0 build declares them with internal copies of the compiler's union types; with the
  .NET 10 SDK the repository builds through `Microsoft.Net.Compilers.Toolset`.
- `Decoder.OpenElements` and `DecodeContext.PendingLine`: the elements a text protocol has open, and the line read
  so far. `DecodeContext.Insert(column, text)` puts text into the line at a display column.
- `ISequenceObserver`: a text protocol is told when an escape sequence arrives.
- `GaugeEvent` for MXP `GAUGE` and `STAT`.
- `MxpOptions` for `WithMxp(options)`: `ShowRefusedTags` shows a refused tag as the text it was, and `Supports`
  sets the tags and attributes `<SUPPORT>` is answered with. `MxpOptions.Answer` gives that answer to a host.
- MXP `FRAME` redirects (`ACTION=REDIRECT`, `CLOSE`) through `DisplayLine.Destination`; `SOUND` priority and
  type (`SoundMarkup.Priority`, `SoundMarkup.Type`); the `IMAGE` `T` folder; `<VERSION n>` sets the reported style.
- Pueblo `<send href>`, `<a xch_mode=prompt>`, and `strong`/`em`/`strike`/`del` closing their canonical tags.

### Fixed

- An MXP element that used itself (`<!ELEMENT loop "<loop>x">`) overflowed the stack. Expansion is now bounded
  in depth and per line, and definitions, entities and their lengths are capped (`MxpPlugin.MaxElements` and the
  rest). Built-in tags and entities cannot be redefined.
- An element defined on an open line played back as secure, so a player could send a secure tag through it.
- `ESC [ 4 z` (temp secure) stayed armed past text and escape sequences; `ESC [ z` with no number, and an
  undefined line tag in 10–99, changed the line mode.
- Leaving open mode mid-line left the open part's elements open.
- `A` and `SEND` links, and Pueblo `a`, ran on past their line.
- A tab inside an MXP tag moved the cursor instead of being part of the tag.
- `<!ELEMENT name EMPTY>` took `EMPTY` as its definition and printed it.
- `SEND` hints with several commands were matched to the wrong labels.
- A cell-sized `IMAGE` could cover text the server wrote over its cells; it now goes inline at the tag.
- MXP `IMAGE` and `SOUND` put the file in the `T=` type's directory under the base address, as the MXP
  specification says: `<IMAGE map.png URL=https://h/img/ T=maps>` is `https://h/img/maps/map.png`.
- An SGR extended colour with too few components (`38;2;40`) no longer reads what is left as codes of their own,
  so it does not set a black background.
- A `<VAR>` could grow the entity table past `MaxEntities` or store a value past `MaxDefinitionLength`.
- An `IMAGE` sized in cells with a huge `W` or `H` could throw at the end of the line. A size over 1024 cells is
  ignored, and the picture goes inline.
- A second cell-sized `IMAGE` on a line looked for its cells in the wrong place after the first went inline.
- A picture put inline on a line that had no room for it emptied the line. The line is now left as it was.
- A FRAME redirect outlived turning MXP off.
- A handler that threw during an element's playback could leave the line secure.
- Writing a sound as MXP dropped its `P` and `T`.
- Pueblo: `</a>` left a `xch_mode=prompt` menu open; a `<pre>` closed with the link around it stayed in force;
  `<send href="buy|look">` was one link to `buy|look` rather than a menu.

## 2.26.0 — 2026-11-06

### Added

- **Decoding server output.** `MarkupString.Decoding` reads what a server sends into `MarkupText` lines: a VT
  tokenizer, a `DecoderRegistry` of plugins (`IDecoderPlugin`, handlers tried newest first), and a `Decoder` per
  connection with `Feed`, `EndLine` and `EndPrompt`. Carriage return, backspace and erase overwrite in place, so a
  progress bar ends as its last state. Titles, palette changes, the clipboard, variables and replies to send back
  are `DecodeEvent`s; `ClientIdentity` says what the client answers, and `ToMtts` gives its MTTS bits. See
  [Decoding](docs/decoding.md).
- **Terminal plugins** in `MarkupString.Ansi.Decoding`: `WithVt()` reads SGR (colon subparameters included),
  the C0 controls, the DEC special graphics set, OSC 8 and MSLP links, titles, palette, clipboard, and answers
  device attributes, XTVERSION, size and colour queries. The cursor position is not answered unless the host
  allows it.
- **Pictures**: `WithPictures()` reads Kitty graphics (placeholders included), iTerm2 inline images and sixel into
  `ImageMarkup` rows, with PNG and sixel decoders and a per-connection `PictureStore` that is also the
  `ITerminalPictureSource` to write them out again. What the ANSI writer sends reads back cell for cell.
- **MXP and Pueblo decoding**: `WithMxp()` in `MarkupString.Mxp` (line modes, open and secure tags, `SEND`
  menus, custom elements, entities, `VERSION` and `SUPPORT`) and `WithPueblo()` in `MarkupString.Pueblo`. What
  each package writes reads back to the same markup. `MarkupString.Mxp` now depends on `MarkupString.Ansi`.
- **Display.** `MarkupString.Display` resolves markup to RGB styles for an output, degraded to its
  `OutputCapabilities`: `SpanRenderer` for a web page (spans, inline CSS, classes) and `CellRenderer` for a cell
  grid (wide characters, tabs, wrapping, picture cells, hit testing). `DisplayRegistry.Core.WithAnsi()` folds
  terminal styles; `TerminalProfile.ToOutputCapabilities` and `ToTerminalFeatures` convert between the two
  models. See [Display](docs/display.md).
- `CommandMenuMarkup` (a menu of commands, or a prompt), `HighlightMarkup` (a background) and `LinkGroupMarkup`
  (an OSC 8 `id`, which becomes `Interaction.Group`) in core, with codecs.
- **`MarkupString.Extensions.DependencyInjection`**: `AddMarkupString()` registers the markup, decoder and display
  registries, a shared picture cache, an `IDecoderFactory`, default `DisplayOptions` and the link policy as singletons,
  configured in code or with `BindConfiguration()` (`MarkupStringOptions`, AOT-safe). See
  [Dependency injection](docs/dependency-injection.md).
- Interfaces to inject: `IDecoderFactory` (a `DecoderRegistry` is one), `IStyleResolver` (a `DisplayRegistry` is one;
  `SpanRenderer` and `CellRenderer` take it), and `IUrlPolicy` with `UrlPolicy.Safe` and `UrlPolicy.WithSchemes`, set as
  `DecoderOptions.Links`, `DisplayOptions.Links`, `MarkupRegistry.WithLinks` (every writer asks it) and
  `HtmlTagPolicy.Links`.
- Decode diagnostics are reported on the `MarkupString.Decoding` meter (`markupstring.decoding.dropped`, by `kind`),
  through `DecoderOptions.Meters` when a host gives its `IMeterFactory`, and raised as `DecodeDiagnostics.Dropped`;
  the DI package logs them at debug level to the host's `ILoggerFactory`.
- `IPictureCache` and `MemoryPictureCache`: `WithPictures(cache)` shares decoded pictures between connections, and a
  host can keep them in a cache of its own.
- Kitty animation frames (`a=f`, and frame times with `a=a`) decode into a moving `StoredPicture`, given as a GIF.
- Spans and cells at `ColorLevel.Standard` or `Xterm256` get the nearest colour of that palette.
- `AnsiStyle.Concealed` (SGR 8), written as SGR 8 and as `ms-conceal` in HTML.
- `PictureRow.FirstColumn`, for a picture row shown from a column other than its first.

## 2.25.0 — 2026-11-02

### Changed

- **Splitting and joining text with no markup allocate less.** `Substring` of a text with no runs no longer
  builds a run list to clip, `Split` counts its delimiters first and sizes the result exactly, and
  `Join` with one separator writes the parts and separators straight into the result instead of
  collecting them into a list, copying it to an array and copying that again. `Concat` no longer copies
  its parts, and skips the run builder when none of them has runs. Splitting a 100-item list on spaces
  went from 8.7 µs and 28,336 B to 4.2 µs and 8,752 B; joining 100 items with a space from 2.7 µs and
  8,232 B to 1.6 µs and 656 B. Results are unchanged, runs and all.

## 2.24.2 — 2026-10-29

### Fixed

- **A table's heading rule matches its border**: unless a theme names its own, the line under a table's
  headings is `─` (the default `LayoutTheme.Defaults.HeaderRule`), and `-` under an ASCII border or for an
  ASCII reader. It was always `-`, so a table in a Unicode box had an ASCII rule under its headings.

## 2.24.1 — 2026-10-29

### Fixed

- **A copied table keeps its rows**: a cell's text is no longer a block of its own, which a browser copied
  as a line per cell. A cell that holds one text is laid out inline, so a copied row is its cells with tabs
  between them.

## 2.24.0 — 2026-10-28

### Added

- **`ColorGradient.Roles`**: the theme colour each stop stands for (`ThemeRole?`, by position). Where a
  layout is drawn for a reader with a theme of their own, `LayoutContext.Tones` gives the colour for
  each role, and a `Shaded` block or a gauge is shaded in those colours rather than the ones the stops
  were written with (`ColorGradient.Toned`). A reader with no theme keeps the written colours. A page
  writes such a stop as `var(--ms-tone-<role>, <colour>)`, in `--ms-shade-toned`
  beside the sampled `--ms-shade` (class `ms-toned`), and the stylesheet uses it where the browser can
  blend in the gradient's space. The roles are stored on the wire as `ro`.

### Changed

- **A `Table` read linearly is one line per row**: its labelled values, comma-separated
  (`Player Name: Dave, On For: 4s`), where it was one line per cell. A cell with nothing in it is left
  out with its label, so a screen reader no longer reads a bare `Doing:`. A column with no heading reads
  its value alone. A table too narrow for its columns still draws its rows as cards.

## 2.23.0 — 2026-10-23

### Added

- **`MarkupText.StandIn(content, text)`** (`StandInMarkup`): the ASCII text a reader whose client cannot
  show `content` is sent instead, so a 📌 can reach an ASCII client as `P` rather than `??`.
  `AsciiFold` replaces the whole covered text when any character in it would be replaced, before a
  game's translations and the built-in stand-ins, and leaves it alone for a reader who shows all of
  it. No format writes anything for it, and it is stored on the wire as `standin`.

## 2.22.1 — 2026-10-23

### Fixed

- A `Table` read as cards (linear, or too narrow for its columns) trims the spaces around each heading
  before using it as a label, so a heading padded for its column, such as `"Idle "`, reads `Idle: 59s`
  instead of `Idle : 59s`.

## 2.22.0 — 2026-10-20

### Added

- **`Shaded.Target`**: what a gradient over a layout falls on. `GradientTarget.All` (the default)
  shades everything, `Borders` only the box drawing (borders and the rules across them, table column
  separators and heading rules, tree guides, gauge brackets) and `Text` only the text, titles and
  labels with it. The part left out keeps its own colour or its theme's. The HTML writes
  `ms-shade-borders` or `ms-shade-text` beside `ms-shaded`, and the stylesheet clips only that part to
  the gradient.

### Fixed

- **A gradient over a themed layout shades the whole of it.** The colours a `LayoutTheme` gives a
  layout's parts (its border, title, labels, headings, bullets, guides) were laid inside a `Shaded`
  block's gradient and won over it, so a box drawn in a game's theme showed the gradient only in its
  plain text. Inside a `Shaded` block those part colours are now left off; colour the text sets
  itself, and a table's stripe, are still kept.
- **A gradient runs over what a layout draws, not the padding after it.** A table narrower than the
  width it was laid out at was shaded across that whole width, so `across` and `diagonal` reached
  only the first few colours over its columns. In HTML a shaded block holding nothing that fills the
  width (no box, rule, flex row or gauge), a table say, is as wide as what it holds, for the same
  reason.

## 2.21.0 — 2026-10-15

### Added

- **Data markup.** `IDataMarkup` marks a layer that says what the text is rather than how it looks,
  such as a list separator. No format draws it: the renderer takes it off each run before any emitter
  sees the run, so the text is written as the layers around it write it. It is stored, carried and
  compared like any other layer. See [Data markup](docs/custom-markup.md#data-markup).
- **`MarkupText.WithoutVisualMarkup()`**: the plain text with every data layer kept, for stripping
  colour from text that also carries data.
- **`MarkupText.WithoutDataMarkup()`**: the text with every data layer taken off and its visual
  markup and points kept, for text whose data must not be trusted.

## 2.20.0 — 2026-10-14

### Added

- **A Markdown format.** `MarkupFormat.Markdown` writes GitHub-flavoured Markdown, for a wiki page or a
  README that stores it, and `WithAnsi()` registers the whole of it, as it does BBCode
  (`AnsiMarkdownEmitter`). Bold, italic and strikethrough are `**`, `*` and `~~`, written once round runs
  that share them and kept off the whitespace at their ends; colour, underline and the rest of what
  Markdown cannot say are dropped with the text kept. A URL link is `[text](address)` and a command link
  its text; a picture is `![description](address)`; points write nothing. See
  [Markdown](docs/formats.md#markdown).
- **A layout in Markdown is drawn from its tree**, with nothing laid out to a width: a `Table` as a pipe
  table whose delimiter row carries each column's alignment, its cells escaped and a line ending in a cell
  written as `<br>`; `Bullets`, `Tree`, `Grid` and `Fields` as lists (`**Label:** value`); a `Rule` as
  `---`; a `Frame` or a titled rule as its title in bold over what it holds; a `Flex` as its items in
  order; a `Gauge` as its figures; a `Figure` as an image. A block of your own is its lines in a fenced
  code block. A block is set apart from the text around it by a blank line.
- **`TextEncoding.Markdown`** escapes what would start Markdown syntax, so stored text reads back as
  itself: `\`, `` ` ``, `*`, `_`, `[`, `]`, `<`, `|` and `~` anywhere, `&` where it starts an entity, and a
  heading, quote, list or setext marker at the start of a line. It drops control characters, writes a line
  ending as `\n`, and drops indentation at the start of a line, which a reader would take for code.

### Changed

- **`HtmlMarkup`'s `b`, `i`, `u` and `s` tags and their kin fold into the styling in Markdown** as they do in
  ANSI and BBCode: `b`, `i` and `s` come out as `**`, `*` and `~~`, and `u` as its text.

## 2.19.0 — 2026-10-13

### Added

- **`MarkupTextSerializer.Inspect` says whether a stored text can be saved back without loss.** It
  reads like `Deserialize` and returns a `MarkupReadResult`: the value, a `Status` (`Complete`,
  `Opaque`, `Unsupported`, `Damaged`), one diagnostic per problem, and `CanRewrite`. It never throws
  on bad input. It reports an unknown property on a known kind, an unknown layout block, a gradient
  stop that would be dropped, an unknown envelope property, an unused palette entry, a cover that
  overruns its text, a codec that throws, and payloads that are not JSON objects. See
  [Serialization](docs/serialization.md#reading-stored-text-for-saving-inspect).
- **A wire version.** The stored shape is wire version 1 (`MarkupTextSerializer.WireVersion`), which
  writes no `"v"`, as every release since 1.0.0 has. The bytes written are unchanged. A payload with
  any other `"v"` reads as its `"t"` in plain text, without the rest being read as version 1, and
  every later version keeps `"t"` as the document's plain text so that this fallback always works.
- **`MarkupTextSerializer.VersionOf` and `NeedsUpgrade`** report the wire version a stored text was
  written in, without parsing the rest of it, so that a store can find what a later version would
  upgrade. See [Upgrading stored text](docs/serialization.md#upgrading-stored-text).

### Changed

- **A codec that throws no longer fails the read.** Its layer reads as an `UnknownMarkup` holding the
  raw object, which renders as nothing and is written back as it was.

### Fixed

- **A layout read from a copy of a row with a different tree is no longer taken for the original.**
  Layers are interned by equality, which compared a layout's id and text but not its tree, so after
  reading an edited or damaged copy, reading the original could hand back the copy's tree, and
  saving it wrote that tree.

## 2.18.1 — 2026-10-13

### Changed

- **`Repeat` writes the text once instead of concatenating copies.** It builds the string in a few
  block copies and the runs directly, so `MarkupText.Space.Repeat(1000000)` takes about 1 ms and 2 MB
  instead of 18 ms and 18 MB. Padding, fills and blank lines in layouts go through it too. The
  result is unchanged.

## 2.18.0 — 2026-10-10

### Added

- **More theme colours.** `ThemeRole` gains `Subtle` (text quieter than muted), `Link`, `Highlight` (a
  background behind marked text) and eight hues, `Red`, `Orange`, `Yellow`, `Green`, `Cyan`, `Blue`,
  `Purple` and `Pink`, which each theme draws in its own way, as a terminal colour scheme draws its red.
  Every preset, `FromBase16` (`base02` highlight, `base08` to `base0E` the hues) and `Generate` set them;
  a JSON palette works out the ones it leaves out (`ThemePalette.Completed`).
- **A page can theme the sixteen ANSI colours.** HTML writes a standard colour as
  `var(--ms-ansi-N, #hex)`, so a page that sets `--ms-ansi-0` to `--ms-ansi-15` gives `ansi()` colours
  its own scheme, and `--ms-ansi-bg-N` for backgrounds. A page that sets none shows the same colours as before.

### Changed

- **A base16 palette's tertiary colour is `base09` (orange),** not `base0C`, which info already used,
  so bullets and info text are no longer the same colour.

## 2.17.0 — 2026-10-09

### Added

- **Text for a client without Unicode.** `AsciiFold` replaces each character an ASCII-only or
  Latin-1 client cannot show with the nearest one it can (`·` to `*`, `—` to `-`, `é` to `e`, `?` for
  the rest), keeping markup and, for the built-in stand-ins, each character's width. A game's own
  stand-ins come first. `LayoutContext.Fold` folds the text inside every block before it is
  measured, through the new `Block.MapText`, so tables stay aligned whatever the stand-ins' widths.

## 2.16.0 — 2026-10-09

### Added

- **A rule or box edge holds several titles.** `Rule.Titles` and `Frame.Titles` add titles beside the
  first, each an `EdgeTitle` placed left, centre or right, so one line carries
  `=< Wren >=========< Scene 3 >=< 21:04 >=`. `Frame.BottomTitles` puts titles in a box's bottom
  edge. Titles that do not fit are left out by `EdgeTitle.Priority`, highest first, as a table's
  columns are; unset, a title takes its side's (left 1, right 2, centre 3). A screen
  reader hears them left to right, HTML draws them as a flex row, and the JSON codec keeps them
  (`tt`, `bt`). `BlockText.Edge` takes a list of titles for blocks of your own.

## 2.15.5 — 2026-10-09

### Changed

- **`ansi()` codes parse and wrap faster.** `AnsiCodeParser.Parse` reads the codes in place and shares
  its palette colours, so for letter and xterm codes the markup is its only allocation (`hr`: 139 ns and 312 B before, 54 ns and
  88 B after). Wrapping text in a style seen before reuses its `MarkupSet`, and wrapping styled text
  again reuses what that pair made last time; `MarkupText` keeps runs that are already in normal form
  instead of copying them. `MarkupText.Wrap(ansi, plain text)` went from 351 ns and 640 B to 154 ns and
  208 B, and wrapping it again from 552 ns to 246 ns. `AnsiStyle` compares and hashes its switches as
  one bit field, and `AnsiMarkup` keeps its hash.

## 2.15.4 — 2026-10-08

### Fixed

- **A divider stops at its box's sides in HTML.** `.ms-divider` reached 1ch past each side of its box
  whatever the box's padding, so in a box padded 0 (`--ms-pad:0ch`) every divider ran past the border.
  It now reaches across `--ms-pad`, and not at all in a borderless box. Each box sets `--ms-pad: 1ch`
  itself, so a box inside one padded 0 is no longer padded 0 too.

## 2.15.3 — 2026-10-07

The same code as 2.14.3, on the 2.15 line: 2.15.0 has the MXP sizing below without the box width fix.

## 2.15.0 — 2026-10-07

### Added

- `PictureRow.IsDescription`, for the fix below.

### Fixed

- **An MXP client draws a figure's picture in its cells.** A figure's `<IMAGE>` carried no size, so a
  client drew the picture at its own size under the line it was named on, outside any box round it. It
  is now sized in the cells laid out for it (`W=12c H=5c`), the art's or `PictureCells`', and a client
  that honours cell sizes draws it there. A figure with neither, whose row is only its description
  (`PictureRow.IsDescription`), still leaves the picture its own size.

## 2.14.3 — 2026-10-07

### Fixed

- **A box round a picture spans the width in a terminal again.** 2.14.2 fitted a box holding only a
  picture to the picture, so in a scene log it stood narrower than every box and rule around it. It is
  drawn across the width again, with its padding, and the picture at its left. HTML still fits it
  (`ms-box-picture`).
- **An MXP client draws a figure's picture in its cells.** As in 2.15.0.

## 2.14.2 — 2026-10-07

### Fixed

- **A box round a picture fits it in a terminal too.** A terminal that draws pictures got the box across
  the whole width with the picture in its left corner, so it stood wider than the rules and lines
  around it. A `Frame` whose body is only a picture on a line of its own, for a reader shown that
  picture, now has no padding and is as wide as the picture (or its title, if that is wider). A reader
  shown the art or the description instead still gets the box across the width. (2.14.3 took this back.)

## 2.14.1 — 2026-10-07

### Fixed

- **A figure whose art is the picture's own placeholder is one picture.** Art marked as the picture
  inline (a Markdown image laid out as a figure) carried both marks, so MXP, Pueblo and BBCode wrote the
  picture twice or dropped its cells, and the text beside it moved. A figure's rows now carry its mark
  alone.

## 2.14.0 — 2026-10-07

### Changed

- **A picture is one `ImageMarkup`, laid out or inline.** `PictureCellsMarkup` is gone: a figure's rows
  carry its `ImageMarkup` with `Row` (a `PictureRow`: which row, how many, how many cells wide), and the
  serialiser keeps it. MXP, Pueblo, HTML and BBCode write a picture's element once
  (`ImageMarkup.StartsPicture`): at the start of an inline picture, however many runs its description is
  in, or on a figure's first row.

### Fixed

- **A figure's picture reaches MXP, Pueblo and BBCode.** A `Figure` laid out as text marked its picture
  only for a terminal that draws pictures in its cells, so every other format wrote the art alone and an
  MXP client was never sent `<IMAGE>`. Its rows (or its `[description]`) now always carry the picture
  when it has an address: a format with a picture element writes it on the first row and keeps the
  figure's cells blank, so text beside it stays in its column, and a client that refuses the element, or
  an HTML policy that refuses `<img>`, reads the art. A terminal without the picture's pixels still writes
  the art.

## 2.13.0 — 2026-10-07

### Added

- **Moving pictures.** A `TerminalPicture` made from `TerminalPictureFrame`s plays for a client with
  `MovingPictures` as well as a way of drawing it: Kitty is sent each frame (`a=f,X=1`) and starts the
  loop itself (`a=a,s=3,v=1`), and iTerm2 is sent a looping GIF (one global palette by median cut, no
  dithering, so nothing shimmers between frames). Everywhere else, and without `MovingPictures`, it is
  its first frame. A frame of 10 ms or less is shown for 100 ms, as browsers do.
- **Terminals by name.** `TerminalProfile` lists the terminals this package knows (kitty, Ghostty,
  WezTerm, iTerm2, Konsole, foot, xterm, Windows Terminal, mintty, VS Code, Contour, Rio, mlterm,
  Alacritty, VTE and tmux): what each can be sent, read from its own source and release notes, and how.
  `Identify` reads one from a terminal type or an XTVERSION reply, `Find` from the id a player gives.
  `AnsiOutputOptions.For(terminal, chosen)` sends a terminal only what the player turned on of what it
  can do, and `AnsiOutputOptions.Terminal` carries how it wants it: an iTerm2 inline image longer than
  the terminal takes in one sequence (a mebibyte, for iTerm2) is sent in parts where it reads them
  (`MultipartFile`), and a moving one is sent still where it does not.

### Fixed

- **A box round a picture fits it in HTML.** The `<img>` of a `Figure` sat on the text baseline,
  leaving a band the height of a descender below it, and the box's side padding left gaps left and
  right but none above. The picture now aligns to the top of its line, and a box whose body is only a
  picture on a line of its own (`ms-box-picture`) has no padding and is no wider than the picture.
  A `Frame`'s `Padding` reaches the HTML as `--ms-pad` (it was always `1ch`).

## 2.12.0 — 2026-10-07

### Added

- **Terminal features beyond colour.** `AnsiOutputOptions` describes one client: its colour depth,
  its `TerminalFeatures`, and where pictures' pixels come from (`ITerminalPictureSource`).
  `WithAnsiOutput(options)` builds its registry; the `(depth, hyperlinks)` overload is that with
  `Hyperlinks` or `None`.
  - `CommandLinks` writes a command link as an MSLP link (`ESC ] 68 ; 1 ; SEND ; …`), which a client
    advertising MTTS's MSLP bit sends back when clicked. A command holding a control character is
    written as its text.
  - **Pictures in a figure's cells.** A `Figure` laid out under `LayoutContext.Pictures` reserves the
    cells its picture takes (its art's, or `PictureCells` for one with none) and marks each row with its
    `ImageMarkup`, `Row` set to a `PictureRow`. In `MarkupFormat.Ansi` such a row is drawn as the picture for a client with
    `KittyGraphics` (Unicode placeholders, the picture sent once per connection), `InlineImages`
    (iTerm2), `Sixel`, or `BlockArt` (half blocks), and as the art otherwise. The rows are the same
    width either way, so a box or a flex row around the figure stays aligned.
  - Each encoding is made once per picture and size and kept with the `TerminalPicture`, so a picture
    shown to many connections is resized and compressed once. PNGs (iTerm2, and Kitty's `f=100`) are
    RGB when the picture is opaque, filtered Up, at zlib level 2; sixel reads each band once and writes a
    colour only over the columns it reaches.

## 2.11.3 — 2026-10-07

### Fixed

- **Percentage flex items stay beside their gaps in HTML.** A row of items sized in percent that added
  up to 100% wrapped, because the gaps between them took width the percentages did not leave. Each
  item's width now gives up its share of the gaps (`calc(50% - 1ch)`), and an item's padding and border
  count inside its width.

## 2.11.2 — 2026-10-07

### Fixed

- **A figure on its own takes the alignment around it.** In a centred or right-aligned block, a
  `Figure` drawn as text moves its art (or its `[description]`) to the centre or the right as one
  piece, so the lines of the art keep their spacing against each other. A floated figure is unchanged.

## 2.11.1 — 2026-10-07

### Fixed

- **A page narrow enough to hide columns gives up their shares without `!important`.** `LayoutCss`
  hides a filling table's `<colgroup>` there instead of overriding each column's inline width, so a
  site whose stylesheets forbid `!important` can carry the rule as written.

## 2.11.0 — 2026-10-07

### Added

- **Tables that fill their width.** `TableColumn.Grow` gives a column a share of the width a table has
  left once every column fits; a table with a growing column fills its width, and its heading rule
  with it. HTML writes such a table as `ms-fill` (`width: 100%` in `LayoutCss`) with a `<colgroup>`
  giving each column its share of the width as the text layout draws it
  (`Table.ColumnWidths`), so a narrower page squeezes every column alike. The serializer keeps it (`gr`).

## 2.10.0 — 2026-10-07

### Added

- **A look sets a border's corners, edges and sides.** `ThemeLook.TopLeft`, `TopRight`, `BottomLeft`,
  `BottomRight` and `Side` are one column wide and `Edge` is a pattern along the top, the bottom and a
  rule; in JSON `corners` (`[top-left, top-right, bottom-left, bottom-right]`), `edge` and `side`. An
  ASCII-only reader gets the border's ASCII form.

### Changed

- **The genre themes are told apart by their frames.** Each has corners and edges of its own: fantasy
  `❖` corners and fleurons round its titles, horror a cracked heavy line between daggers, mystery dashed
  lines with `◇` corners, science-fiction `▛▜▙▟` brackets, spiritual a dotted line between stars, and
  so on.

### Removed

- **The `adult` genre theme.** `romance` serves MSSP's Adult as well.

### Fixed

- **Half of a surrogate pair no longer throws from `ThemePalette.TryParse`.** Written out or escaped
  as `\ud800`, it threw `ArgumentException` or `InvalidOperationException`; it is now refused like any
  other text that is not a theme.
- **A look refuses a piece that would break the line.** A control character (an escape, a newline) or
  a piece with no width, such as a lone combining mark, is refused with the reason instead of drawn.
- **A field separator an ASCII-only reader cannot see falls back to `: `,** as a gauge's pieces and a
  bullet already did.

## 2.9.0 — 2026-10-07

### Added

- **Themes with colour.** `LayoutTheme` colours each part of a layout (`BorderColor`, `TitleColor`,
  `HeadingColor`, `LabelColor`, `SeparatorColor`, `BulletColor`, `GuideColor`, `HeaderRuleColor`,
  `GaugeFilledColor`, `GaugeEmptyColor`), kept through the serializer and written in HTML as custom
  properties (`--ms-border`, ...) that `LayoutCss` reads. `ThemePalette` names ten colours by role and
  maps them onto the parts (`ToTheme`; `AnsiTheme.ToLayoutTheme` in the ANSI package). Palettes come
  from presets (`terminal`, catppuccin, dracula, gruvbox, nord, solarized, tokyo-night), from base16
  schemes, from JSON, or from one colour (`ThemePalette.Generate`): accent hues by harmony
  (monochrome, analogous, complementary, split, triadic, tetradic), each made lighter or darker until
  it meets a WCAG contrast ratio against the background. Every colour carries the standard colour a
  sixteen-colour client gets instead, picked by hue rather than RGB distance (`ColorMath.StandardSlot`).
  `ColorMath` has contrast, OKLCH conversion and hue rotation. `Themed.Fallback` (`ThemedUnder`) puts a
  theme under the one it is drawn in, for a game's default under a reader's own.
- **Genre themes with a look of their own.** `ThemeLook` holds the shapes a theme draws with beside
  its colours: a border preset, ornaments round a title, the tree guide, the bullet, a gauge's pieces,
  the field separator and the header rule. `ThemePalette.Look` carries one into `ToTheme`, and JSON
  reads and writes it as `look`. `ThemePalette.Genres` has a preset for each MSSP genre (`adult`,
  `fantasy`, `historical`, `horror`, `modern`, `mystery`, `romance`, `science-fiction`, `spiritual`),
  each generated from a fitting colour and given its own look; an ASCII-only reader gets the ASCII
  form of each piece.
- **Light and dark from one theme.** A generated palette keeps its seed, harmony and contrast
  (`ThemePalette.Seed`, written to JSON as `seed`), so `InMode` makes it again for the other
  background, and `{"preset":"fantasy","mode":"light"}` is fantasy for a light client.
- **Striped rows.** `Table.Striped` and `Fields.Striped` lay every second row, all its lines and the
  full width, on the theme's `StripeColor`, a background; a cell's own background still wins. Palettes
  gained a `surface` role for it (base16's `base01`, or a step off the background when generated), and
  `ToTheme` now asks for each colour as text, bold text or a background (`ThemePaint`). In HTML the
  table and list get `ms-striped` and the colour is `--ms-stripe`, a faint grey when unset.
  `IColorMarkup.Background` reports a layer's background.

### Fixed

- **A table column that does not wrap stays on one line in HTML.** Its heading and cells carry
  `ms-nowrap` (`LayoutCss.Fixed` keeps it and its text unwrapped), so a narrow page no longer breaks a short
  value such as `Thu Oct 8` between its words.
- **A table's columns make room for the separator an ASCII reader sees.** A separator with no ASCII
  form is drawn as ` | `; the columns were sized for the separator as written, so the last column was
  cut short.

## 2.8.0 — 2026-10-06

### Added

- **Gradients fall back on sixteen-colour terminals.** A gradient-painted character carries the layer
  of the stop nearest it, and `AnsiStyle.StandardForeground` keeps that stop's colour, so a client with
  only the standard colours gets bands of the stops instead of each shade's nearest standard colour.
  The ANSI codec writes it as `fs`.
- **Block layout** (`MarkupString.Layout`): blocks that draw themselves — `Frame`, `Rule`, `Flex`,
  `TextBlock`, `Stack`, `Figure`, `Fields` (labelled values lined up in a column, as a `<dl>` in HTML),
  `Tree` (items under their parents with `TreeGuide` lines, as nested `<ul>`), `Gauge` (a bar, as
  `<meter>`), `Bullets` (bulleted or numbered items), `Grid` (short items in as many columns as fit) and
  `Table` (columns that wrap, then drop by priority, then turn rows into cards; a `<table>` in HTML) —
  that `BlockLayout.Build` lays out as lines of text at a width and wraps in a `LayoutMarkup` carrying
  the tree. A terminal gets the box art; HTML draws the tree as a `<fieldset>` box with its title as the
  legend, dividers, a wrapping flex row sized in `ch`, and a picture floated beside its text
  (`LayoutCss.Fixed` styles the classes). A figure's text art stands in for the picture in a terminal,
  with the text beside it flowing round the art. `BorderStyle` has seven presets (`none`, `ascii`,
  `mush`, `single`, `double`, `heavy`, `rounded`) and every piece can be replaced, coloured, or made a
  pattern. `BlockLayout.Relayout` lays intact blocks out again for a reader: a fluid block at the
  reader's width, any block in ASCII borders (`AsciiOnly`: each box-drawing character becomes its
  nearest ASCII one, so a double or heavy line keeps `=` and a light one `-`) or as its content in
  reading order for a screen reader (`Linear`). `BlockLayout.AsBlock` nests a whole block in a larger one.
- **Composition**: optional properties left unset come from the `LayoutTheme` of the `LayoutContext`
  a block is drawn in. The modifiers `Bordered`, `Sized`, `Aligned`, `Shaded`, `Colored` and `Themed`
  wrap any block. A block of a game's own derives from `Block`; `BlockCodec` (registered with
  `MarkupRegistry.With(BlockCodec)`) keeps it through the serializer, and
  `HtmlRegistration.WithBlockHtml<T>` draws it in HTML, which otherwise shows its lines in a `<pre>`.
- **`ColorGradient`**: colour stops blended in OKLCH (the default), Oklab or HSL, never sRGB, with
  `At`, `Paint`, `Shade` and `ToCss`, `Mirror` and `Repeat`. `Shade` colours text along its characters,
  its words, across, down or diagonally (`GradientFlow`); `.Shaded()` does the same for a block. A gauge
  shades its bar with one, by cell or by value. `IColorMarkup` is the colour layer it shades with;
  `AnsiMarkup` implements it.
- **`IBlockMarkup` and `IBlockEmitter`**, the general mechanism behind it: a layer a format may draw from
  its own description instead of the text. The renderer hands a block to its emitter only when the text
  it covers is unchanged (a fingerprint check) and on lines of its own, so a block cut, edited or run into
  other text renders as the text it now is. Each layout carries an `Id`, so two built apart never merge
  into one region or stand in for each other, however alike their text. `MarkupRegistry.With(IBlockEmitter)`, `FindBlockEmitter`, and
  `MarkupTextRenderer.RenderFragment` for an emitter writing nested text.
- **`HtmlRegistration.WithLayoutImages(Func<string, bool>)`** holds the pictures layouts show in HTML to a
  host's policy; a refused picture shows its text art or description. Only http, https and relative
  addresses are ever shown; `//host` addresses are not.

## 2.7.0 — 2026-10-02

### Added

- **`AnsiColorDepth` and `MarkupRegistry.WithAnsiOutput(AnsiColorDepth, bool hyperlinks = true)`**, for
  writing colour a client can display. A server builds one registry per kind of client and renders each
  connection's output through it, so it never rewrites escape sequences after the fact. At `Xterm256` an RGB
  colour becomes its nearest palette entry; at `Standard` an RGB or palette colour becomes the nearest of the
  sixteen, with xterm entries 0-15 mapping exactly; `Attributes` drops colour but writes a bright palette
  foreground as bold; `None` writes no SGR. It applies to `Ansi`, `Pueblo` and `Mxp`, the formats that send
  SGR. With `hyperlinks: false`, a URL link in `Ansi` is written as its text alone instead of OSC 8.
  `AnsiStyle.AtDepth` is the mapping on its own, and `AnsiSetEmitter`, `AnsiPuebloEmitter` and
  `AnsiMxpEmitter` take the depth in a constructor.
- **`AnsiCodeWriter`**, the inverse of `AnsiCodeParser`: `Write(AnsiStyle)` gives the `ansi()` codes that
  produce a style, in the order PennMUSH's `write_ansi_letters` uses (`hBr`, `#ff0000!#0000ff`, `Hr`).
  `WriteColor` writes one colour. A bright palette background has no letter and is written as its xterm entry
  (`!+xterm9`), and bold on a normal palette foreground puts the `h` after the letter (`rh`), where it does not
  brighten it.

## 2.6.0 — 2026-10-02

### Fixed

`AnsiCodeParser` now reads `ansi()` codes the way PennMUSH's `define_ansi_data` does, so a game can hand it
the codes it is given and keep no parser of its own.

- **An `h` with no palette letter to brighten is bold.** PennMUSH's `h` is the hilite bit on whatever colour
  the text has, sent as SGR 1. The parser only used it to raise a following palette letter to its bright
  twin (or to set bold before a background letter), so `h` on its own produced no markup, and `hu` and
  `hd` lost it. An `h` that no palette letter in its run takes up now sets `AnsiStyle.Bold`. `hr` is
  unchanged: the bright red, not bold.
- **`F`, `H`, `I` and `U` turn their attribute off, inside an enclosing span too.** They used to clear only
  what the same code string had set, so `U` inside an underlined span was still underlined: `Combine`
  joined the two spans' attributes. Each is now recorded (`AnsiStyle.BlinkOff`, `BoldOff`, `InvertedOff`,
  `UnderlinedOff`) and `Combine` removes the attribute from what the enclosing span carries, as PennMUSH's
  `nest_ansi_data` does. `H` also brings an inherited bright palette colour back to its normal intensity,
  since that brightness is the same hilite, and `hrH` is plain red. The later of an attribute and its
  capital wins, as before.
- **A colour may follow letters without a space, and `/` or `!` marks the background anywhere.** `u#ff0000`,
  `u200`, `hBr` and `#ff0000!#0000ff` are read as PennMUSH reads them; they used to be one unreadable token.
- **A `+name` colour no longer falls through to the letters.** `+red` read `r`, `e` and then `d`, the default
  foreground. Without a resolver it is now ignored.

### Added

- **`AnsiCodeParser.Parse(string, Func<string, AnsiColor?>)`**, which resolves `+name` colours through the
  caller: the names are the game's configuration, not the markup layer's. A name may carry `_` or `-`.
- **`AnsiStyle.BlinkOff`, `BoldOff`, `InvertedOff`, `UnderlinedOff`**, the off codes above. They serialise as
  `nbl`, `nbo`, `nin` and `nun`; a payload without them reads as before.

## 2.5.0 — 2026-09-24

### Added

- **`ControlCharacterWidth`**, for counting C0 and C1 control characters as 1 cell instead of 0.
  `DisplayWidth.OfRune`, `Of`, `IndexAtWidth` and `IndexFromWidthEnd` each gain an overload that
  takes one, and `MarkupText.GetDisplayWidth(ControlCharacterWidth)` measures a markup string the
  same way. It is for a character count that still wants display cells for everything else — a
  MUSH's `strlen`, where a tab is one character but a combining mark is none. Each control code
  point counts on its own, so a CRLF is 2. The existing overloads and `MarkupText.DisplayWidth`
  still count controls as 0.

## 2.4.0 — 2026-09-24

### Added

- **A markup can decide how the text it covers is encoded.** `ITextEncodingSource` answers with a
  `TextEncoding` in place of the format's own, innermost layer first; text between runs carries no
  markup and always takes the format's.
- **`EmitContext.StartsRegion` / `EndsRegion`**, which tell an emitter whether the run it is writing
  begins or ends the stretch a layer covers. Text carrying markup of its own is several runs, and a
  wrapping layer written per run produced a string of elements — a `<pre>` each, a pane opened and
  closed around every word. The vocabulary's wrapping emitters now write one element around the lot,
  in all three dialects. Two adjacent regions that are equal are one region; ones that differ each
  open their own, and a region carries on only while the layers enclosing it do — a variable inside
  one pane and then another is two variables, not one crossing the boundary between them.
- **`MarkupText.Preformatted`**, the first of them: text laid out by its own spacing — a table, a map,
  a listing. Pueblo writes `<xch_mudtext>`, which puts the client back on MUD-text conventions, so the
  region keeps its own line endings rather than gaining a `<BR>` on each that the client would break
  again. A browser gets `<pre>`, and every other format the text itself. Everything else the encoding
  does — the entities, the dropped control characters — still happens inside it, and a leading newline
  is padded — CR, LF or CRLF — since an HTML parser normalises the line ending that sits immediately
  after `<pre>` and then drops it.
  - A layer's encoding applies only where that layer is actually written: preformatting rendered
    through a registry without the package that writes `<xch_mudtext>` marks nothing, so the region
    keeps the line endings the format would have given it rather than losing every break in it.

### Changed

- **A `MarkupSet` carries each layer once.** The same markup applied twice to one stretch of text is
  applied once: `Wrap(x, Wrap(x, text))` is one layer, not two. A repeat had its emitter write the
  element twice — `<pre><pre>` — and left the two occurrences indistinguishable to anything asking
  where a region began and ended, so the outer one ended early and opened again for the rest.

- **A Pueblo line ending is `<BR>` and a newline.** A Pueblo client renders the stream as HTML, where a
  newline is whitespace, so every line ran into the one after it. `MarkupFormat.Pueblo` now encodes with
  the new `TextEncoding.HtmlLineBreaks`, which is `Html` plus that substitution — what PennMUSH's
  `queue_eol` writes in HTML mode — and the `\r` of a `\r\n` goes with it. A blank line is a break like
  any other, and text that does not end in a newline gets none.
  - `MarkupFormat.Html` and `MarkupFormat.Mxp` are unchanged, deliberately: a page decides its own line
    handling in its stylesheet, and an MXP client reads a newline as a break already.

## 2.3.0 — 2026-09-22

### Added

- **A shared vocabulary.** A game puts a thing in its text once and every format writes it in its own
  dialect, or stands something else in for it. The types are core's and say what a thing is; each
  format's package says how it is written:

  | Factory | MXP | Pueblo | HTML | ANSI / Plain / BBCode |
  |---|---|---|---|---|
  | `MarkupText.Sound`, `Music` | `<SOUND>`, `<MUSIC>` | `<img xch_sound="play"\|"loop">` | `<audio>` | nothing |
  | `MarkupText.StopSound` | `<SOUND Off>`, `<MUSIC Off>` | `<img xch_sound="stop">` | `ms-sound-stop` | nothing |
  | `MarkupText.Image` | `<IMAGE>` | `<img>` | `<img>` | its description, or its address; BBCode `[img]` |
  | `MarkupText.Pane` | `<FRAME>` + `<DEST>` | `<xch_pane action="redirect">` and back | `ms-pane` | its text |
  | `MarkupText.ClearScreen` | nothing | `<xch_page clear="text">` | `ms-clear` | ANSI `ESC[H ESC[2J` |
  | `MarkupText.Prefetch` | nothing | `<xch_prefetch>` | `<link rel="prefetch">` | nothing |
  | `MarkupText.ExpireLinks` | `<EXPIRE>` | nothing | `ms-expire` | nothing |
  | `MarkupText.Variable`, `Gauge`, `Status` | `<VAR>`, `<GAUGE>`, `<STAT>` | their text | `ms-variable`, `ms-gauge`, `ms-status` | their text |
  | `MarkupText.Relocate`, `LoginPrompt` | `<RELOCATE>`, `<USER>`, `<PASSWORD>` | nothing | nothing | nothing |

  A link is already this kind of thing (`AnsiMarkup` with a `LinkKind`), so a picture inside a link is
  a picture that is a link in every dialect. The vocabulary serialises as built-in kinds, so storing it
  needs no package registered.
- **Points.** `IPointMarkup` is a markup that stands at a point rather than marking text — a sound, a
  bell, a clear. It rides on its own `IPointMarkup.Carrier` (a zero-width space, `MarkupText.PointCarrier`;
  the bell keeps its U+0007), and `MarkupText.Point(markup)` builds one of your own. A format with no
  emitter for a point writes nothing at all — not the carrier, and not the layers around it. A point
  marks its carrier and nothing else: `MarkupText.Wrap` refuses one over other text, and a cover read
  back with a point out of place drops the point and keeps the text.
- **`MarkupString.Mxp`**, a new package. `WithMxp()` writes the vocabulary as MXP's secure elements.
  `WithMxp(supports)` holds each element to what the client answered to `<SUPPORT>`: one it refused is
  written as a format without MXP writes it — nothing for a sound, the description for a picture, the
  text in the main window for a pane. `MxpRegistration.Elements` lists the names to ask about.
- **`MarkupString.Pueblo`**, a new package. `WithPueblo()` writes the vocabulary in the Pueblo
  client's own extensions, with the names and attributes its source reads.
- **A bell.** `MarkupText.Bell()` marks a point in the text where the client is asked to get someone's
  attention: U+0007 for a terminal, Pueblo or MXP client, and an empty `<span class="ms-bell"
  role="alert">` for HTML, where the page decides what a bell means. Plain and BBCode leave nothing
  behind. It is a point riding on the U+0007 it marks, which measures zero display cells, so it survives
  slicing, concatenation and padding without moving anything laid out around it — and it is the only
  way to get a control character into rendered output, since the encodings drop them from ordinary
  text.

### Changed

- **`ToPlainText()`, `ToString()` and equality leave out point carriers.** A sound or a bell is not
  text a reader or a pattern sees: `Concat(Sound(...), Plain("hi"))` equals `Plain("hi")`. `Text`
  still holds the carriers, so positions, slicing and padding are unchanged.
- **The kinds core serialises itself are reserved.** `MarkupRegistry.With(IMarkupCodec)` refuses a
  codec claiming `"neutral"` or one of the shared vocabulary's kinds, which are written and read
  without consulting a registry; a codec registered under one would write text that read back as
  something else.
- **A layer from another package nested inside ANSI styling now renders inside it.** The Ansi
  package's set emitters used to wrap every layer they do not own around their own output, whatever
  the nesting: `Wrap(red, Wrap(HtmlMarkup "b", "x"))` gave `<b><span style="color: …">x</span></b>`.
  It now gives `<span style="color: …"><b>x</b></span>`, and a picture inside a command link stays
  inside the link rather than replacing it. A layer *between* two styled layers keeps its place too:
  `[bold, tag, red]` is a bold inside a tag inside a red, rather than one folded bold-red inside a tag.
  A terminal is unchanged — a style there is state rather than nesting, so the sequence is still
  written once around the run. A stretch that clears (`AnsiStyle.Clear`) stays cleared across a
  delegated layer, so the styling outside it is still discarded.

## 2.2.0 — 2026-09-19

### Added

- **Checked `HtmlMarkup` construction.** `HtmlMarkup.Tag(name, params attributes)` validates the
  tag and attribute names and writes each value encoded, so nothing in a value can end the attribute
  or the tag. `HtmlMarkup.IsValidTagName`, `IsValidAttributeName` and `TryParseAttributes` (which
  reads a raw attribute string with its values decoded, as a client reads them) are public.
- **`HtmlTagPolicy`**, for tags from somewhere untrusted: which tags and attributes are allowed,
  which attributes are checked as addresses (against `UrlSafety`), and whether one bad attribute
  drops just itself or all of them. `TryCreate` builds a checked tag from a name and a raw attribute
  string; `Apply` holds an existing one to the policy. It is machinery, not a posture: `WellFormed`
  allows any well-formed tag, address checking is off until you name the attributes (with your own
  list or the published `AddressAttributes`), and a policy is a record, so `with` narrows one to
  whatever your application considers safe.
- **`WithHtml(HtmlTagPolicy)`** and `HtmlTagEmitter(format, policy)`: every tag rendered in `Html` is
  held to the policy as it is written, including markup that arrived deserialised or was built with
  the unchecked `HtmlMarkup.Create`. A refused tag leaves its body in place. Pueblo and MXP output is
  unchanged unless you register a policy for them too.
- **`ILineFramer`**, registered with `MarkupRegistry.With(ILineFramer)` and found with
  `FindLineFramer`: a prefix written at the start of every line that has content, in a slot of its
  own beside `IFormatFramer`.
- **`MxpSecureLineFramer`** and `MarkupRegistry.WithMxpSecureLines()`: open every line of
  `Mxp` output in secure mode (`ESC[1z`), which an MXP client needs before it reads the tags on a
  line. Opt-in, for the registry that renders for a connection.

### Documentation

- The guides no longer show `HtmlMarkup.Create("send", ...)` as a portable link. `<send>` is MXP's
  command link; a Pueblo client prints it as text. The formats guide now has a Pueblo-and-MXP table,
  and every example builds a link with `AnsiMarkup`'s `LinkKind.Command`, which each format writes
  in its own dialect.
- The formats guide said `TextEncoding.Html` escapes `"`; it has not since 2.1.0.

## 2.1.0 — 2026-09-08

### Added

- `MarkupText.GraphemeCount`, lazy `EnumerateGraphemes()`, and `SubstringGraphemes(start[, count])`
  preserve all markup layers while counting and extracting whole extended grapheme clusters.
- Allocation-free `Graphemes.Count` and `Graphemes.Enumerate` expose cluster counts and UTF-16 ranges.
- Explicit UTF-16, scalar, grapheme, column, normalization, and malformed-input contracts,
  with long-cluster, mixed-markup reconstruction, allocation, and native-AOT coverage.

### Changed

- Snapping uses proven boundaries without a fixed lookback and avoids prefix rescans between
  adjacent complete supplementary symbols. Context-sensitive flag pairing remains correct.

## 2.0.0 — 2026-09-07

### Changed

- **`TextEncoding.Html` no longer encodes `"` and `'`.** It now writes entities for `<`, `>` and
  `&` only — the characters that are actually markup in HTML *text*. A quote and an apostrophe are
  markup only inside an attribute value, and this encoding is never applied to one: `HtmlTagEmitter`
  writes the body between `>` and `</`, and the layers that emit attributes (`AnsiHtmlEmitter`'s
  `xch_cmd`/`href`/`title`, and whatever a caller passes as `HtmlMarkup.Attributes`) encode their
  own and are untouched by this. So the extra two entities protected nothing, and cost something:
  over a MUD socket they inflate every apostrophe in every line of dialogue fivefold, and they leave
  Pueblo and MXP output depending on the two entities a client is least likely to have implemented.

  This changes rendered output for `Html`, `Pueblo` and `Mxp` — a consumer with snapshot tests over
  text containing quotes or apostrophes will see them move. It is not a change in what is safe to
  render.

### Added

- A column layout engine in `MarkupString.Layout`. `ColumnFormat` describes a column — how its
  text is shaped into lines, how those lines are drawn, and how it behaves among its neighbours
  — and is composed with `with`. `MarkupText.FormatColumn` draws one; `TextLayout.Rows` and
  `TextLayout.Render` assemble several into aligned rows.
- `MarkupText.WrapLines`, for callers who only want lines, plus `MarkupText.Shape`,
  `MarkupText.ExpandTabs`, `MarkupText.TruncateToWidth` and `DisplayWidth.IndexFromWidthEnd`
  underneath it.
- Between them these cover the union of PennMUSH `align()` and RhostMUSH `printf()`. Where the
  two servers disagree — the space a word break lands on, whether a separator survives onto
  continuation rows, whether an exhausted column merges or shifts — both behaviours are
  reachable and neither is a default. See [the layout guide](docs/layout.md).

### Changed

- **Breaking:** a multi-character fill given to `Pad` or `Center` is now a pattern indexed by
  position in the result, rather than one restarted where the text stops. Left-padding
  `ten char filler` to 40 with `0123456789` now reads `ten char filler5678901234...` — the
  pattern continues behind the text instead of beginning again — which is what the servers this
  mirrors emit, and what makes a filler read as one unbroken run. Single-character fills, which
  is nearly every use, are unaffected. `ColumnFormat.FillPhase` set to `Restart` reproduces the
  old behaviour exactly.
- **Breaking:** `Pad` with `PadType.Full` on text with no word gap to widen now fills out to the
  requested width instead of returning the text untouched. A padding operation that hands back
  something narrower than the width it was given is a trap for a caller laying out columns.

## 1.1.0 — 2026-09-07

### Added

- `AnsiCss.Fixed` in `MarkupString.Ansi` — the stylesheet for the `ms-*` classes. Every one of
  those classes is written by this package's HTML emitter, so a consumer rendering HTML with
  `MarkupString` + `MarkupString.Ansi` alone can now reach the rules; in 1.0.0 they existed only in
  `MarkupString.Html`, a package such a consumer has no reason to take.

### Removed

- **Breaking:** `HtmlCss` in `MarkupString.Html`. Use `AnsiCss.Fixed`; the rules are identical.
  Nothing else in that package writes an `ms-*` class, so the type had no business being there.
  A removal in a minor is a semver break; 1.0.0 is unlisted, having been published the same day
  and consumed by nothing, so there is no one to break.

## 1.0.0 — 2026-09-07

### Added

- `MarkupText` — immutable text plus coalesced, non-overlapping runs of layered markup, with
  slicing, searching, splitting, trimming, splicing, padding, centring and joining that carry the
  markup with them.
- Grapheme-cluster safety on every operation: extractions snap inward, edits snap outward, and a
  range reaching the end keeps the tail. `Graphemes` exposes the primitives.
- Display-width measurement from the Unicode 16.0 East Asian Width table, used by padding,
  centring and truncation. `DisplayWidth` exposes the primitives.
- `MarkupRegistry` — an immutable, reflection-free table of emitters, framers and codecs, built
  with `With(...)` and optionally installed set-once as `MarkupRegistry.Default`.
- Six built-in formats — `Plain`, `Ansi`, `Html`, `Pueblo`, `Mxp`, `BBCode` — plus
  `MarkupFormat.Custom(name, encoding)`.
- `MarkupTextSerializer` — a compact JSON shape with a palette of distinct markup sets and a flat
  run cover. Markup whose kind has no codec survives as `UnknownMarkup` and is written back
  verbatim.
- `MarkupString.Ansi` — `AnsiMarkup`, a semantic `AnsiColor` union (default / standard / xterm-256
  / truecolor) with redmean downgrades, `AnsiCodeParser` for MUSH `ansi()` codes, `AnsiEscapeParser`
  for existing SGR text, a state-diffing `SgrWriter`, and emitters for all six formats.
- `MarkupString.Html` — `HtmlMarkup` for raw HTML/MXP tags, folding `b`/`i`/`u`/`s` into terminal
  styling through `IAnsiStyleSource`, and `HtmlCss.Fixed` for the `ms-*` classes the emitters write.
- Every package is `IsAotCompatible`, with a native-AOT publish in CI that fails on any
  trim or AOT warning.
