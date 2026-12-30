namespace MarkupString.Html;

/// <summary>
/// The stylesheet for the classes the layout emitter writes: boxes, rules, flex rows, figures, fields, trees, gauges, show/hide sections, lists, grids and tables.
/// A page that shows rendered layouts includes it, or carries its own copy of these rules.
/// </summary>
/// <remarks>
/// Borders and rules take <c>currentColor</c>, so they follow the colour of the text around them, unless
/// a theme sets a part's colour: <c>--ms-border</c>, <c>--ms-title</c>, <c>--ms-heading</c>, <c>--ms-label</c>,
/// <c>--ms-separator</c>, <c>--ms-bullet</c>, <c>--ms-guide</c>, <c>--ms-header-rule</c>, <c>--ms-gauge</c>, <c>--ms-gauge-empty</c>, and <c>--ms-stripe</c>, the background of every
/// second row of a striped table or list (a faint grey when unset). A page
/// sets these to theme every layout on it; a layout's own theme sets them on its block, and a game's
/// default theme sets the <c>-default</c> form of each, under what the page sets.
/// A card's or box's backdrop picture lies under a veil of <c>--ms-backdrop-veil</c> (the page's background colour,
/// <c>Canvas</c>, unless set) at <c>--ms-backdrop-scrim</c> strength (<c>72%</c> unless set), so its text stays readable.
/// A box's padding is <c>--ms-pad</c>, <c>1ch</c> unless the box sets its own; a divider in the box reaches
/// across that padding to the box's sides.
/// Everything is sized in <c>ch</c>, the width of a cell in the terminal font the layout was laid out
/// in, and every row wraps, so nothing scrolls sideways on a narrow page.
/// </remarks>
public static class LayoutCss
{
	/// <summary>The rules, one per line.</summary>
	public static readonly string Fixed =
		".ms-layout { display: block; max-width: 100%; white-space: normal; }\n" +
		".ms-text { white-space: pre-wrap; overflow-wrap: anywhere; }\n" +
		".ms-text:empty { min-height: 1lh; }\n" +
		".ms-box { --ms-pad: 1ch; margin: 0; padding: 0 var(--ms-pad); min-width: 0; border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-box.ms-border-none { border: none; padding: 0; }\n" +
		".ms-sided { display: flex; gap: 1ch; }\n" +
		".ms-sided > .ms-box { flex: 1 1 auto; }\n" +
		".ms-side { display: flex; flex: none; }\n" +
		".ms-side > * { display: flex; }\n" +
		".ms-side-bar { display: block; width: 0.25em; border-radius: 1px; background: currentColor; }\n" +
		".ms-box.ms-border-double { border: 3px double var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-box.ms-border-heavy { border-width: 2px; }\n" +
		".ms-box.ms-border-rounded { border-radius: 0.5em; }\n" +
		".ms-box-title { padding: 0 1ch; margin-inline: auto; }\n" +
		".ms-box-title, .ms-rule-title { color: var(--ms-title, var(--ms-title-default, inherit)); }\n" +
		".ms-box-title[data-align=\"left\"] { margin-inline: 0 auto; }\n" +
		".ms-box-title[data-align=\"right\"] { margin-inline: auto 0; }\n" +
		".ms-rule, .ms-divider { display: flex; align-items: center; gap: 1ch; }\n" +
		".ms-rule::before, .ms-rule::after, .ms-divider::before, .ms-divider::after { content: \"\"; flex: 1 1 0; border-top: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-rule[data-align=\"left\"]::before, .ms-divider[data-align=\"left\"]::before { flex: 0 0 1ch; }\n" +
		".ms-rule[data-align=\"right\"]::after, .ms-divider[data-align=\"right\"]::after { flex: 0 0 1ch; }\n" +
		".ms-divider { margin: 0 calc(-1 * var(--ms-pad, 1ch)); }\n" +
		".ms-titles::before, .ms-titles::after { content: none; }\n" +
		".ms-line { flex: 1 1 0; min-width: 1ch; border-top: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-line.ms-end { flex: 0 0 1ch; }\n" +
		".ms-border-double.ms-titles > .ms-line { border-top: 3px double var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-border-heavy.ms-titles > .ms-line { border-top-width: 2px; }\n" +
		".ms-border-none.ms-titles > .ms-line { border-top: none; }\n" +
		".ms-box-title.ms-titles { display: flex; align-items: center; gap: 1ch; flex-wrap: wrap; padding: 0; margin-inline: calc(-1 * var(--ms-pad)); width: calc(100% + 2 * var(--ms-pad)); box-sizing: border-box; }\n" +
		".ms-box:has(> .ms-box-bottom) { border-bottom: none; }\n" +
		".ms-box-bottom { display: flex; align-items: center; gap: 1ch; flex-wrap: wrap; margin: 0 calc(-1 * var(--ms-pad, 1ch)); }\n" +
		".ms-box > .ms-box-bottom { margin-bottom: -0.5lh; }\n" +
		".ms-box:has(> .ms-box-bottom) { margin-bottom: 0.5lh; }\n" +
		".ms-box.ms-border-none > .ms-divider { margin: 0; }\n" +
		".ms-border-double:is(.ms-rule, .ms-divider)::before, .ms-border-double:is(.ms-rule, .ms-divider)::after { border-top: 3px double var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-border-heavy:is(.ms-rule, .ms-divider)::before, .ms-border-heavy:is(.ms-rule, .ms-divider)::after { border-top-width: 2px; }\n" +
		".ms-border-none:is(.ms-rule, .ms-divider)::before, .ms-border-none:is(.ms-rule, .ms-divider)::after { border-top: none; }\n" +
		".ms-flex { display: flex; flex-wrap: wrap; }\n" +
		".ms-flex.ms-vertical { flex-direction: column; }\n" +
		".ms-item { min-width: 0; box-sizing: border-box; }\n" +
		".ms-flex.ms-divided > .ms-item + .ms-item { border-left: 1px solid var(--ms-separator, var(--ms-separator-default, currentColor)); padding-left: 1ch; }\n" +
		".ms-box > .ms-flex.ms-joined { flex-wrap: nowrap; column-gap: 0 !important; margin: 0 calc(-1 * var(--ms-pad)); }\n" +
		".ms-box > .ms-flex.ms-joined > .ms-item { padding: 0 var(--ms-pad); }\n" +
		".ms-box > .ms-flex.ms-joined > .ms-item + .ms-item { border-left: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-box.ms-border-double > .ms-flex.ms-joined > .ms-item + .ms-item { border-left: 3px double var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-box.ms-border-heavy > .ms-flex.ms-joined > .ms-item + .ms-item { border-left-width: 2px; }\n" +
		".ms-box > :is(.ms-box-title, .ms-divider) + .ms-flex.ms-joined { margin-top: -0.5lh; }\n" +
		".ms-box > .ms-flex.ms-joined:has(+ :is(.ms-divider, .ms-box-bottom)) { margin-bottom: -0.5lh; }\n" +
		".ms-box > :is(.ms-box-title, .ms-divider) + .ms-flex.ms-joined > .ms-item { padding-top: 0.5lh; }\n" +
		".ms-box > .ms-flex.ms-joined:has(+ :is(.ms-divider, .ms-box-bottom)) > .ms-item { padding-bottom: 0.5lh; }\n" +
		".ms-box:has(> .ms-flex.ms-joined) > .ms-box-title:not(.ms-titles) { position: relative; z-index: 1; background: var(--ms-shade-fill,) var(--ms-canvas, Canvas); }\n" +
		".ms-box:has(> .ms-flex.ms-joined) > :is(.ms-box-title.ms-titles, .ms-divider, .ms-box-bottom) { gap: 0; }\n" +
		".ms-box:has(> .ms-flex.ms-joined) > :is(.ms-box-title, .ms-divider, .ms-box-bottom) .ms-rule-title { position: relative; z-index: 1; padding: 0 1ch; background: var(--ms-shade-fill,) var(--ms-canvas, Canvas); }\n" +
		".ms-box > .ms-divider:empty:has(+ .ms-flex.ms-joined), .ms-box > .ms-flex.ms-joined + .ms-divider:empty, .ms-flex.ms-joined .ms-divider:empty { gap: 0; min-height: 1lh; }\n" +
		".ms-figure { display: flow-root; }\n" +
		".ms-figure-image { max-width: 100%; height: auto; vertical-align: top; }\n" +
		".ms-box.ms-box-picture { padding: 0; width: fit-content; max-width: 100%; box-sizing: border-box; }\n" +
		".ms-box-picture .ms-figure-image { display: block; }\n" +
		".ms-box.ms-sectioned, .ms-box.ms-sectioned:has(> .ms-box-bottom) { display: flex; flex-direction: column; gap: 1px; padding: 1px; border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-section { min-width: 0; padding: 0 var(--ms-pad, 1ch); border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-box-picture > .ms-section { padding: 0; }\n" +
		".ms-box.ms-sectioned > .ms-box-title, :is(.ms-box.ms-sectioned, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item) > :is(.ms-divider, .ms-box-bottom) .ms-rule-title { position: relative; z-index: 1; background: var(--ms-shade-fill,) var(--ms-canvas, Canvas); }\n" +
		".ms-box.ms-sectioned > .ms-box-title[data-align=\"left\"] { margin-inline: var(--ms-pad, 1ch) auto; }\n" +
		".ms-box.ms-sectioned > .ms-box-title[data-align=\"right\"] { margin-inline: auto var(--ms-pad, 1ch); }\n" +
		".ms-box.ms-sectioned > .ms-box-title.ms-titles { margin-inline: -1px; width: calc(100% + 2px); background: none; }\n" +
		".ms-box.ms-sectioned > .ms-box-title.ms-titles { gap: 0; }\n" +
		".ms-box.ms-sectioned > .ms-box-title.ms-titles > .ms-rule-title { position: relative; z-index: 1; padding: 0 1ch; background: var(--ms-shade-fill,) var(--ms-canvas, Canvas); }\n" +
		".ms-box.ms-sectioned > .ms-box-title.ms-titles > .ms-line { border-top: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		":is(.ms-box.ms-sectioned, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item) > :is(.ms-divider, .ms-box-bottom) { position: relative; z-index: 1; gap: 0; min-height: 1lh; margin: calc(-0.5lh - 0.5px) 0; }\n" +
		".ms-box.ms-sectioned > .ms-box-bottom { margin-bottom: calc(-0.5lh - 1.5px); }\n" +
		":is(.ms-box.ms-sectioned, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item) > :is(.ms-divider, .ms-box-bottom)::before, :is(.ms-box.ms-sectioned, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item) > :is(.ms-divider, .ms-box-bottom)::after { border-top-color: transparent; }\n" +
		":is(.ms-box.ms-sectioned, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item) > :is(.ms-divider, .ms-box-bottom) > .ms-line { border-top-color: transparent; }\n" +
		":is(.ms-box.ms-sectioned, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item) > :is(.ms-divider, .ms-box-bottom) .ms-rule-title { padding: 0 1ch; }\n" +
		".ms-box.ms-sectioned > .ms-box-title + :is(.ms-section, .ms-flex.ms-joined) { margin-top: calc(-0.5lh + 0.5px); }\n" +
		".ms-box.ms-sectioned > :is(.ms-box-title, .ms-divider) + .ms-section, .ms-box.ms-sectioned > :is(.ms-box-title, .ms-divider) + .ms-flex.ms-joined > .ms-item > .ms-section:first-child, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item > .ms-divider + .ms-section { padding-top: 0.5lh; }\n" +
		":is(.ms-box.ms-sectioned, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item) > .ms-section:has(+ :is(.ms-divider, .ms-box-bottom)), .ms-box.ms-sectioned > .ms-flex.ms-joined:has(+ :is(.ms-divider, .ms-box-bottom)) > .ms-item > .ms-section:last-child { padding-bottom: 0.5lh; }\n" +
		".ms-box.ms-sectioned > .ms-flex.ms-joined { margin: 0; column-gap: 1px !important; }\n" +
		".ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item + .ms-item { display: flex; flex-direction: column; gap: 1px; padding: 0; border-left: none; }\n" +
		".ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item > .ms-section:last-child { flex-grow: 1; }\n" +
		".ms-box.ms-open, .ms-box.ms-open.ms-sectioned:has(> .ms-box-bottom), .ms-open > .ms-section { border-inline: none; }\n" +
		".ms-open > .ms-flex.ms-joined > .ms-item:first-child > .ms-section { border-inline-start: none; }\n" +
		".ms-open > .ms-flex.ms-joined > .ms-item:last-child > .ms-section { border-inline-end: none; }\n" +
		".ms-figure-art { margin: 0; font: inherit; white-space: pre; }\n" +
		".ms-float-left > .ms-figure-image, .ms-float-left > .ms-figure-art { float: left; max-width: 50%; margin: 0 2ch 0.5em 0; }\n" +
		".ms-float-right > .ms-figure-image, .ms-float-right > .ms-figure-art { float: right; max-width: 50%; margin: 0 0 0.5em 2ch; }\n" +
		".ms-fields { display: grid; grid-template-columns: minmax(min-content, max-content) minmax(0, 1fr); column-gap: 1ch; margin: 0; }\n" +
		".ms-field { display: contents; }\n" +
		".ms-field > dt { grid-column: 1; white-space: pre-wrap; overflow-wrap: anywhere; color: var(--ms-label, var(--ms-label-default, inherit)); }\n" +
		".ms-field > dd { grid-column: 2; margin: 0; min-width: 0; }\n" +
		".ms-fields.ms-label-right > .ms-field > dt { text-align: right; }\n" +
		".ms-fields.ms-leader > .ms-field > dt { display: flex; gap: 0.5ch; }\n" +
		".ms-fields.ms-leader > .ms-field > dt::after { content: \"\"; flex: 1 0 2ch; border-bottom: 1px dotted currentColor; margin-bottom: 0.3em; }\n" +
		".ms-fields.ms-striped { column-gap: 0; }\n" +
		".ms-fields.ms-striped > .ms-field > dt { padding-right: 1ch; }\n" +
		".ms-fields.ms-striped > .ms-field:nth-child(even) > * { background: var(--ms-stripe, var(--ms-stripe-default, rgba(127, 127, 127, 0.12))); }\n" +
		".ms-tree, .ms-tree ul { list-style: none; margin: 0; padding: 0; }\n" +
		".ms-tree ul { margin-left: 1ch; }\n" +
		".ms-tree ul > li { position: relative; padding-left: 3ch; border-left: 1px solid var(--ms-guide, var(--ms-guide-default, currentColor)); }\n" +
		".ms-tree ul > li:last-child { border-left-color: transparent; }\n" +
		".ms-tree ul > li::before { content: \"\"; position: absolute; left: -1px; top: 0; width: 2ch; height: 0.7em; border-left: 1px solid var(--ms-guide, var(--ms-guide-default, currentColor)); border-bottom: 1px solid var(--ms-guide, var(--ms-guide-default, currentColor)); }\n" +
		".ms-tree.ms-guide-rounded ul > li:last-child::before { border-bottom-left-radius: 0.4em; }\n" +
		".ms-tree.ms-guide-heavy ul > li, .ms-tree.ms-guide-heavy ul > li::before { border-width: 2px; }\n" +
		".ms-tree.ms-guide-double ul > li, .ms-tree.ms-guide-double ul > li::before { border-left-style: double; border-left-width: 3px; }\n" +
		".ms-tree.ms-guide-none ul > li, .ms-tree.ms-guide-none ul > li::before { border-color: transparent; }\n" +
		".ms-gauge { display: flex; align-items: center; gap: 1ch; }\n" +
		".ms-gauge > meter { flex: 1 1 8ch; min-width: 4ch; accent-color: var(--ms-gauge, var(--ms-gauge-default, auto)); }\n" +
		".ms-gauge-bar { flex: 1 1 8ch; min-width: 4ch; height: 1em; display: flex; border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); box-sizing: border-box; }\n" +
		".ms-gauge-fill { height: 100%; }\n" +
		".ms-gauge-label { flex: 0 1 auto; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }\n" +
		".ms-gauge-value { flex: none; white-space: nowrap; }\n" +
		".ms-disclosure > .ms-summary { cursor: pointer; white-space: pre-wrap; overflow-wrap: anywhere; }\n" +
		".ms-unseen { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); white-space: nowrap; }\n" +
		".ms-card { border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); border-radius: 0.75em; overflow: hidden; }\n" +
		".ms-card-inner { display: flex; flex-direction: column; }\n" +
		".ms-card-title { padding: 0.5em 1.5ch 0; font-weight: 600; color: var(--ms-title, var(--ms-title-default, inherit)); white-space: pre-wrap; overflow-wrap: anywhere; }\n" +
		".ms-card-body { padding: 0.5em 1.5ch; }\n" +
		".ms-card-body > .ms-stack > .ms-figure:not(.ms-float-left, .ms-float-right):first-child, .ms-card-body > .ms-figure:not(.ms-float-left, .ms-float-right):first-child { margin: -0.5em -1.5ch 0.5em; }\n" +
		".ms-card-body > .ms-stack > .ms-figure:not(.ms-float-left, .ms-float-right):first-child .ms-figure-image, .ms-card-body > .ms-figure:not(.ms-float-left, .ms-float-right):first-child .ms-figure-image { display: block; width: 100%; max-width: none; max-height: none; object-fit: cover; }\n" +
		".ms-card-footer { padding: 0.4em 1.5ch; border-top: 1px solid var(--ms-separator, var(--ms-separator-default, color-mix(in srgb, currentColor 30%, transparent))); }\n" +
		":has(> .ms-card-tinted), :has(> .ms-box-tinted) { display: block; }\n" +
		".ms-card-tinted { background: color-mix(in srgb, currentColor 14%, transparent); border-color: color-mix(in srgb, currentColor 45%, transparent); }\n" +
		".ms-card-tinted > .ms-card-inner { color: var(--ms-card-text, var(--ms-text, CanvasText)); }\n" +
		".ms-box-tinted { background: color-mix(in srgb, currentColor 14%, transparent); border-color: color-mix(in srgb, currentColor 45%, transparent); }\n" +
		".ms-box-tinted > :not(legend) { color: var(--ms-card-text, var(--ms-text, CanvasText)); }\n" +
		".ms-box-tinted > legend { color: var(--ms-title, var(--ms-title-default, var(--ms-card-text, var(--ms-text, CanvasText)))); }\n" +
		".ms-box-tinted.ms-backdropped::before { background: color-mix(in srgb, color-mix(in srgb, currentColor 22%, var(--ms-backdrop-veil, Canvas)) var(--ms-backdrop-scrim, 72%), transparent); }\n" +
		".ms-backdropped { position: relative; isolation: isolate; }\n" +
		".ms-backdropped > .ms-backdrop { position: absolute; inset: 0; width: 100%; height: 100%; max-width: none; max-height: none; margin: 0; object-fit: cover; z-index: -2; pointer-events: none; }\n" +
		".ms-backdropped::before { content: \"\"; position: absolute; inset: 0; z-index: -1; pointer-events: none; background: color-mix(in srgb, var(--ms-backdrop-veil, Canvas) var(--ms-backdrop-scrim, 72%), transparent); }\n" +
		".ms-card-tinted.ms-backdropped::before { background: color-mix(in srgb, color-mix(in srgb, currentColor 22%, var(--ms-backdrop-veil, Canvas)) var(--ms-backdrop-scrim, 72%), transparent); }\n" +
		".ms-gallery { display: grid; grid-template-columns: repeat(auto-fill, minmax(min(var(--ms-tile, 20ch), 100%), 1fr)); row-gap: 1em; }\n" +
		".ms-gallery-item { margin: 0; min-width: 0; display: flex; flex-direction: column; gap: 0.25em; }\n" +
		".ms-gallery-link { display: block; }\n" +
		".ms-gallery-image { display: block; width: 100%; aspect-ratio: 1; object-fit: cover; border-radius: 0.4em; }\n" +
		".ms-gallery-caption { text-align: center; white-space: pre-wrap; overflow-wrap: anywhere; }\n" +
		".ms-form { display: grid; gap: 0.6em; margin: 0; white-space: normal; }\n" +
		".ms-form-field { display: grid; gap: 0.2em; }\n" +
		".ms-form-label, .ms-form-hint { display: block; min-width: 0; }\n" +
		".ms-form-control { display: grid; min-width: 0; }\n" +
		".ms-form-label { font-weight: 600; }\n" +
		".ms-form-hint { font-size: 0.9em; opacity: 0.75; }\n" +
		".ms-form-check { grid-template-columns: auto 1fr; align-items: center; column-gap: 1ch; }\n" +
		".ms-form-check .ms-form-hint { grid-column: 1 / -1; }\n" +
		".ms-form-beside .ms-form-field:not(.ms-form-check) { grid-template-columns: minmax(8ch, max-content) 1fr; align-items: baseline; column-gap: 1.5ch; }\n" +
		".ms-form-beside .ms-form-field:not(.ms-form-check) .ms-form-hint { grid-column: 2; }\n" +
		".ms-form input:not([type=checkbox]), .ms-form select, .ms-form textarea { box-sizing: border-box; width: 100%; margin: 0; padding: 0.3em 0.8ch; font: inherit; color: inherit; background: color-mix(in srgb, currentColor 6%, Canvas); border: 1px solid color-mix(in srgb, currentColor 35%, transparent); border-radius: 0.3em; }\n" +
		".ms-form textarea { resize: vertical; }\n" +
		".ms-form input[type=checkbox] { margin: 0; accent-color: var(--ms-form-accent, currentColor); }\n" +
		".ms-form-send { justify-self: start; margin: 0; padding: 0.35em 2ch; font: inherit; font-weight: 600; color: inherit; cursor: pointer; background: color-mix(in srgb, var(--ms-form-accent, currentColor) 14%, transparent); border: 1px solid color-mix(in srgb, var(--ms-form-accent, currentColor) 55%, transparent); border-radius: 0.3em; }\n" +
		".ms-form-send:hover { background: color-mix(in srgb, var(--ms-form-accent, currentColor) 24%, transparent); }\n" +
		".ms-form :focus-visible { outline: 2px solid var(--ms-form-accent, Highlight); outline-offset: 1px; }\n" +
		".ms-stat { display: flex; flex-direction: column; align-items: center; text-align: center; padding: 0.5em 1ch; }\n" +
		".ms-stat-value { font-size: 1.75em; font-weight: 700; line-height: 1.2; }\n" +
		".ms-stat-label { opacity: 0.8; }\n" +
		".ms-stat-note { font-size: 0.9em; }\n" +
		".ms-steps { list-style: none; margin: 0; padding: 0; display: flex; flex-wrap: wrap; align-items: center; gap: 0.5em 1ch; }\n" +
		".ms-step { display: flex; align-items: center; gap: 0.75ch; }\n" +
		".ms-steps:not(.ms-steps-vertical) > .ms-step + .ms-step::before { content: \"\"; width: 3ch; border-top: 2px solid var(--ms-separator, var(--ms-separator-default, color-mix(in srgb, currentColor 40%, transparent))); margin-right: 1ch; }\n" +
		".ms-steps-vertical { flex-direction: column; align-items: flex-start; }\n" +
		".ms-step-mark { flex: none; width: 1.1em; height: 1.1em; border-radius: 50%; border: 2px solid currentColor; box-sizing: border-box; opacity: 0.6; }\n" +
		".ms-step-done > .ms-step-mark { opacity: 1; background: currentColor; mask: none; }\n" +
		".ms-step-done > .ms-step-mark::after { content: \"\"; display: block; width: 0.3em; height: 0.55em; margin: 0.08em auto 0; border: solid Canvas; border-width: 0 2px 2px 0; transform: rotate(45deg); }\n" +
		".ms-step-current > .ms-step-mark { opacity: 1; background: radial-gradient(currentColor 0 40%, transparent 45%); }\n" +
		".ms-step-current > .ms-step-name { font-weight: 600; }\n" +
		".ms-timeline { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: max-content minmax(0, 1fr); column-gap: 1.5ch; }\n" +
		".ms-moment { display: contents; }\n" +
		".ms-when { grid-column: 1; white-space: pre; color: var(--ms-label, var(--ms-label-default, inherit)); }\n" +
		".ms-entry { grid-column: 2; position: relative; padding: 0 0 0.25em 2ch; min-width: 0; border-left: 2px solid var(--ms-guide, var(--ms-guide-default, color-mix(in srgb, currentColor 40%, transparent))); }\n" +
		".ms-moment:last-child > .ms-entry { border-left-color: transparent; }\n" +
		".ms-entry::before { content: \"\"; position: absolute; left: calc(-0.35em - 1px); top: 0.35em; width: 0.7em; height: 0.7em; border-radius: 50%; background: var(--ms-guide, var(--ms-guide-default, currentColor)); }\n" +
		".ms-timeline-spaced .ms-entry { padding-bottom: 1em; }\n" +
		".ms-timeline.ms-dates-above { grid-template-columns: minmax(0, 1fr); }\n" +
		".ms-timeline.ms-dates-above .ms-when, .ms-timeline.ms-dates-above .ms-entry { grid-column: 1; }\n" +
		".ms-timeline-across { display: flex; overflow-x: auto; gap: 0; }\n" +
		".ms-timeline-across > .ms-moment { display: flex; flex-direction: column; flex: 1 0 14ch; min-width: 14ch; }\n" +
		".ms-timeline-across .ms-when { order: 0; padding-right: 2ch; }\n" +
		".ms-timeline-across .ms-entry { grid-column: auto; border-left: none; border-top: 2px solid var(--ms-guide, var(--ms-guide-default, color-mix(in srgb, currentColor 40%, transparent))); margin-top: 0.6em; padding: 0.75em 2ch 0 0; }\n" +
		".ms-timeline-across .ms-moment:last-child > .ms-entry { border-top-color: transparent; }\n" +
		".ms-timeline-across .ms-entry::before { left: 0; top: calc(-0.35em - 1px); }\n" +
		".ms-crumbs > ol { list-style: none; margin: 0; padding: 0; display: flex; flex-wrap: wrap; }\n" +
		".ms-crumbs li + li::before { content: \"›\"; padding: 0 1ch; color: var(--ms-separator, var(--ms-separator-default, inherit)); }\n" +
		".ms-crumbs li[aria-current] { font-weight: 600; }\n" +
		".ms-pager { display: flex; align-items: center; justify-content: center; gap: 2ch; flex-wrap: wrap; }\n" +
		".ms-pager-previous:empty, .ms-pager-next:empty { visibility: hidden; }\n" +
		".ms-pager-previous > .ms-cmd-link, .ms-pager-next > .ms-cmd-link, .ms-pager-previous > a, .ms-pager-next > a { display: inline-block; padding: 0.15em 1.5ch; border: 1px solid currentColor; border-radius: 0.4em; text-decoration: none; }\n" +
		".ms-tabs { display: flex; flex-wrap: wrap; align-items: flex-end; }\n" +
		".ms-tab-input { position: absolute; opacity: 0; pointer-events: none; }\n" +
		".ms-tab { padding: 0.3em 1.5ch; cursor: pointer; border-bottom: 2px solid transparent; opacity: 0.75; }\n" +
		".ms-tab-input:checked + .ms-tab { opacity: 1; font-weight: 600; border-bottom-color: currentColor; }\n" +
		".ms-tab-input:focus-visible + .ms-tab { outline: 2px solid currentColor; outline-offset: 2px; }\n" +
		".ms-tab-panel { display: none; order: 1; flex: 1 0 100%; padding-top: 0.5em; border-top: 1px solid var(--ms-separator, var(--ms-separator-default, color-mix(in srgb, currentColor 30%, transparent))); }\n" +
		".ms-tab-input:checked + .ms-tab + .ms-tab-panel { display: block; }\n" +
		".ms-bullets { margin: 0; padding-left: 3ch; }\n" +
		".ms-bullets > li::marker, .ms-bullets .ms-marker { color: var(--ms-bullet, var(--ms-bullet-default, inherit)); }\n" +
		".ms-bullet-dash { list-style-type: \"- \"; }\n" +
		".ms-bullet-star { list-style-type: \"* \"; }\n" +
		".ms-bullet-none, .ms-bullet-custom { list-style: none; }\n" +
		".ms-bullet-custom > li > .ms-marker { display: inline-block; margin-left: -2ch; min-width: 2ch; }\n" +
		".ms-grid { list-style: none; margin: 0; padding: 0; display: grid; }\n" +
		".ms-grid.ms-down { display: block; }\n" +
		".ms-grid > li { break-inside: avoid; white-space: pre-wrap; overflow-wrap: anywhere; }\n" +
		".ms-pre { margin: 0; font: inherit; white-space: pre; overflow-x: auto; }\n" +
		".ms-shaded:not(:has(.ms-box, .ms-flex, .ms-rule, .ms-divider, .ms-gauge)) { width: fit-content; max-width: 100%; }\n" +
		".ms-shaded:not(.ms-shade-borders) { -webkit-background-clip: text; background-clip: text; color: transparent; }\n" +
		".ms-shaded:not(.ms-shade-borders) :is(.ms-box-title, .ms-rule-title, .ms-field > dt, .ms-table th, .ms-bullets .ms-marker) { color: transparent; }\n" +
		// A title over a border's lines and a node of a graph hide what is behind them, and the gradient shows from behind,
		// so each paints a gradient of its own over its background: the part of it on the side the title is at.
		".ms-shaded:not(.ms-shade-borders) :is(.ms-box-title, .ms-rule-title, .ms-graph-node, .ms-graph-edge-word) { --ms-shade-fill: var(--ms-shade) var(--ms-shade-at, center) / 400% 400% text,; }\n" +
		".ms-shaded .ms-box-title { --ms-shade-at: center top; }\n" +
		".ms-shaded :is(.ms-box-title[data-align=\"left\"], .ms-box-title > .ms-line.ms-end + .ms-rule-title) { --ms-shade-at: left top; }\n" +
		".ms-shaded :is(.ms-box-title[data-align=\"right\"], .ms-box-title > .ms-rule-title:has(+ .ms-line.ms-end)) { --ms-shade-at: right top; }\n" +
		".ms-shaded .ms-box-bottom { --ms-shade-at: center bottom; }\n" +
		".ms-shaded .ms-box-bottom > .ms-line.ms-end + .ms-rule-title { --ms-shade-at: left bottom; }\n" +
		".ms-shaded .ms-box-bottom > .ms-rule-title:has(+ .ms-line.ms-end) { --ms-shade-at: right bottom; }\n" +
		".ms-shaded:has(.ms-box-bottom) { display: flow-root; }\n" +
		".ms-shaded:not(.ms-shade-text) :is(.ms-box, .ms-section, .ms-gauge-bar), .ms-shaded:not(.ms-shade-text) :is(.ms-rule, .ms-divider)::before, .ms-shaded:not(.ms-shade-text) :is(.ms-rule, .ms-divider)::after, .ms-shaded:not(.ms-shade-text) .ms-line { border-image: var(--ms-shade) 1; }\n" +
		".ms-shaded.ms-toned:not(.ms-shade-borders) { background-image: var(--ms-shade); }\n" +
		"@supports (background-image: linear-gradient(in oklch, red, blue)) { .ms-shaded.ms-toned:not(.ms-shade-borders) { background-image: var(--ms-shade-toned); } .ms-shaded.ms-toned:not(.ms-shade-borders) :is(.ms-box-title, .ms-rule-title, .ms-graph-node, .ms-graph-edge-word) { --ms-shade-fill: var(--ms-shade-toned) var(--ms-shade-at, center) / 400% 400% text,; } .ms-shaded.ms-toned:not(.ms-shade-text) :is(.ms-box, .ms-section, .ms-gauge-bar), .ms-shaded.ms-toned:not(.ms-shade-text) :is(.ms-rule, .ms-divider)::before, .ms-shaded.ms-toned:not(.ms-shade-text) :is(.ms-rule, .ms-divider)::after, .ms-shaded.ms-toned:not(.ms-shade-text) .ms-line { border-image: var(--ms-shade-toned) 1; } .ms-gauge-fill.ms-toned { background-image: var(--ms-shade-toned) !important; } }\n" +
		".ms-table-wrap { max-width: 100%; overflow-x: auto; }\n" +
		".ms-table-wrap.ms-sets { display: flex; flex-wrap: wrap; align-items: flex-start; gap: 0 2em; }\n" +
		".ms-sets > .ms-filter, .ms-sets > .ms-filter-status { flex-basis: 100%; }\n" +
		".ms-filter-status { display: block; margin: -0.2em 0 0.4em; font-size: 0.9em; opacity: 0.8; }\n" +
		".ms-filter-status:empty { position: absolute; margin: 0; }\n" +
		".ms-sets > .ms-table { flex: 1 1 calc(var(--ms-set-width) + 2ch); width: auto; }\n" +
		".ms-table { border-collapse: collapse; }\n" +
		".ms-table.ms-fill { width: 100%; }\n" +
		".ms-table th, .ms-table td { padding: 0 1ch; vertical-align: top; text-align: left; }\n" +
		// A block inside a cell is copied as a line of its own, so a cell of one text is laid out inline: a copied
		// row is its cells with tabs between, as a table with bare text in its cells copies.
		".ms-table :is(th, td) > .ms-text:only-child { display: inline-block; width: 100%; }\n" +
		".ms-table th { border-bottom: 1px solid var(--ms-header-rule, var(--ms-header-rule-default, currentColor)); color: var(--ms-heading, var(--ms-heading-default, inherit)); }\n" +
		".ms-table.ms-striped > tbody > tr:nth-child(even) { background: var(--ms-stripe, var(--ms-stripe-default, rgba(127, 127, 127, 0.12))); }\n" +
		".ms-table .ms-nowrap, .ms-table .ms-nowrap .ms-text { white-space: pre; overflow-wrap: normal; }\n" +
		"@media (max-width: 48em) { .ms-table .ms-p3 { display: none; } .ms-table.ms-fill > colgroup { display: none; } }\n" +
		".ms-flex.ms-wrap { row-gap: 0.5lh; }\n" +
		".ms-time { white-space: nowrap; }\n" +
		".ms-tip { text-decoration: underline dotted; text-underline-offset: 0.2em; cursor: help; }\n" +
		".ms-tip-note { margin: 0; padding: 0.4em 1ch; max-width: 40ch; border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); border-radius: 0.4em; background: var(--ms-canvas, Canvas); color: var(--ms-text, CanvasText); white-space: normal; text-decoration: none; font-size: 0.95em; }\n" +
		".ms-tip-note:not(:popover-open) { display: none; }\n" +
		".ms-copy { display: inline-flex; align-items: baseline; gap: 0.5ch; }\n" +
		".ms-copy-button { font: inherit; font-size: 0.8em; line-height: 1; padding: 0.15em 0.5ch; border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); border-radius: 0.3em; background: transparent; color: inherit; cursor: pointer; }\n" +
		".ms-copy-button::before { content: var(--ms-copy-label, \"Copy\"); }\n" +
		".ms-copy-button[data-copied]::before { content: var(--ms-copied-label, \"Copied\"); }\n" +
		".ms-copy-button[data-copy-failed]::before { content: var(--ms-copy-failed-label, \"Selected\"); }\n" +
		".ms-copy-status { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); white-space: nowrap; }\n" +
		".ms-tip:focus-visible { outline: 2px solid currentColor; outline-offset: 2px; border-radius: 0.2em; }\n" +
		".ms-chart { margin: 0; color: var(--ms-gauge, var(--ms-gauge-default, currentColor)); }\n" +
		".ms-chart-caption { margin-bottom: 0.25em; font-weight: 600; color: var(--ms-title, var(--ms-title-default, inherit)); }\n" +
		".ms-chart-spark { display: inline-block; vertical-align: middle; width: min(100%, var(--ms-spark, 12ch)); height: 1lh; }\n" +
		".ms-chart-spark > svg { display: block; width: 100%; height: 100%; overflow: visible; }\n" +
		".ms-chart-stroke { fill: none; stroke: currentColor; stroke-width: 2; stroke-linejoin: round; stroke-linecap: round; }\n" +
		".ms-chart-bars { display: grid; grid-template-columns: max-content minmax(4ch, 1fr) max-content; gap: 0.25em 1ch; align-items: center; color: var(--ms-text, inherit); }\n" +
		".ms-chart-row { display: contents; }\n" +
		".ms-chart-label { color: var(--ms-label, var(--ms-label-default, inherit)); }\n" +
		".ms-chart-track { display: block; height: 0.9em; border-radius: 0.2em; background: var(--ms-gauge-empty, var(--ms-gauge-empty-default, color-mix(in srgb, currentColor 12%, transparent))); overflow: hidden; }\n" +
		".ms-chart-fill { display: block; height: 100%; border-radius: inherit; background: var(--ms-gauge, var(--ms-gauge-default, currentColor)); }\n" +
		".ms-chart-value { font-variant-numeric: tabular-nums; text-align: right; }\n" +
		".ms-chart-plot { display: flex; gap: 1ch; align-items: stretch; }\n" +
		".ms-chart-axis { flex: none; white-space: nowrap; text-align: right; display: flex; flex-direction: column; justify-content: space-between; font-size: 0.85em; color: var(--ms-label, var(--ms-label-default, inherit)); }\n" +
		".ms-chart-svg { flex: 1 1 auto; min-width: 0; max-height: 12em; overflow: visible; }\n" +
		".ms-chart-dot { fill: currentColor; }\n" +
		".ms-chart-ends { display: flex; justify-content: space-between; font-size: 0.85em; color: var(--ms-label, var(--ms-label-default, inherit)); }\n" +
		".ms-graph { margin: 0; }\n" +
		".ms-graph-scroll { max-width: 100%; overflow-x: auto; }\n" +
		".ms-graph-canvas { position: relative; margin: 0.25em auto; }\n" +
		".ms-graph-edges { position: absolute; inset: 0; width: 100%; height: 100%; overflow: visible; }\n" +
		".ms-graph-edge { fill: none; stroke: var(--ms-guide, var(--ms-guide-default, currentColor)); stroke-width: 1.5; }\n" +
		".ms-graph-edge.ms-line-dotted { stroke-dasharray: 3 3; }\n" +
		".ms-graph-edge.ms-line-thick { stroke-width: 3; }\n" +
		".ms-graph-arrow { fill: var(--ms-guide, var(--ms-guide-default, currentColor)); }\n" +
		".ms-graph-node { position: absolute; box-sizing: border-box; height: 2.2em; display: flex; align-items: center; justify-content: center; padding: 0 1ch; border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); border-radius: 0.3em; background: var(--ms-shade-fill,) var(--ms-canvas, Canvas); text-align: center; }\n" +
		".ms-graph-label { white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }\n" +
		".ms-graph-node.ms-shape-round { border-radius: 1.1em; }\n" +
		".ms-graph-node.ms-shape-diamond { border-radius: 0; clip-path: polygon(1.2ch 0, calc(100% - 1.2ch) 0, 100% 50%, calc(100% - 1.2ch) 100%, 1.2ch 100%, 0 50%); border: none; background: var(--ms-shade-fill,) color-mix(in srgb, var(--ms-border, var(--ms-border-default, currentColor)) 22%, var(--ms-canvas, Canvas)); }\n" +
		".ms-graph-node.ms-graph-highlight { border: 2px solid var(--ms-gauge, var(--ms-gauge-default, currentColor)); font-weight: 600; }\n" +
		// The label is placed in the canvas's own ch and em, so its smaller type is on the word inside it.
		".ms-graph-edge-label { position: absolute; transform: translate(-50%, -50%); white-space: nowrap; }\n" +
		".ms-graph-edge-word { display: block; padding: 0 0.5ch; font-size: 0.85em; background: var(--ms-shade-fill,) var(--ms-canvas, Canvas); }\n" +
		".ms-graph-loops { margin: 0.25em 0 0; padding: 0; list-style: none; font-size: 0.9em; color: var(--ms-label, var(--ms-label-default, inherit)); }\n" +
		".ms-areas-host { container-type: inline-size; }\n" +
		".ms-areas { display: grid; grid-template-areas: var(--ms-areas); grid-template-columns: repeat(var(--ms-area-columns, 1), minmax(0, 1fr)); column-gap: var(--ms-areas-gap, 2ch); row-gap: var(--ms-areas-row-gap, 0.5lh); }\n" +
		".ms-area { min-width: 0; display: flex; flex-direction: column; }\n" +
		".ms-area > :only-child { flex: 1 0 auto; }\n" +
		".ms-areas.ms-joined { gap: 1px; row-gap: 1px; border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); border-radius: 0.75em; overflow: hidden; }\n" +
		".ms-joined > .ms-area { box-shadow: 0 0 0 1px var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-joined > .ms-area > .ms-card, .ms-joined > .ms-area > .ms-box { border: 0; border-radius: 0; }\n" +
		"@container (max-width: 44ch) { .ms-areas { display: flex; flex-direction: column; } }\n" +
		".ms-video { margin: 0; }\n" +
		".ms-video-player { display: block; max-width: 100%; border-radius: 0.4em; }\n" +
		".ms-video-caption { margin-top: 0.25em; font-size: 0.9em; }\n" +
		".ms-filter { display: block; margin-bottom: 0.4em; width: min(100%, 30ch); font: inherit; padding: 0.2em 0.75ch; border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); border-radius: 0.3em; background: transparent; color: inherit; }\n" +
		".ms-sort { font: inherit; font-weight: inherit; color: inherit; background: none; border: none; padding: 0; cursor: pointer; text-align: inherit; }\n" +
		".ms-sort::after { content: \" \\2195\"; opacity: 0.45; }\n" +
		"th[aria-sort=\"ascending\"] > .ms-sort::after { content: \" \\25B2\"; opacity: 1; }\n" +
		"th[aria-sort=\"descending\"] > .ms-sort::after { content: \" \\25BC\"; opacity: 1; }\n" +
		"@media (max-width: 32em) { .ms-table .ms-p2 { display: none; } }\n";
}
