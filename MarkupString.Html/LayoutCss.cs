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
		".ms-box:has(> .ms-flex.ms-joined) > .ms-box-title:not(.ms-titles) { position: relative; z-index: 1; background: var(--ms-canvas, Canvas); }\n" +
		".ms-box:has(> .ms-flex.ms-joined) > :is(.ms-box-title.ms-titles, .ms-divider, .ms-box-bottom) { gap: 0; }\n" +
		".ms-box:has(> .ms-flex.ms-joined) > :is(.ms-box-title, .ms-divider, .ms-box-bottom) .ms-rule-title { position: relative; z-index: 1; padding: 0 1ch; background: var(--ms-canvas, Canvas); }\n" +
		".ms-box > .ms-divider:empty:has(+ .ms-flex.ms-joined), .ms-box > .ms-flex.ms-joined + .ms-divider:empty, .ms-flex.ms-joined .ms-divider:empty { gap: 0; min-height: 1lh; }\n" +
		".ms-figure { display: flow-root; }\n" +
		".ms-figure-image { max-width: 100%; height: auto; vertical-align: top; }\n" +
		".ms-box.ms-box-picture { padding: 0; width: fit-content; max-width: 100%; box-sizing: border-box; }\n" +
		".ms-box-picture .ms-figure-image { display: block; }\n" +
		".ms-box.ms-sectioned, .ms-box.ms-sectioned:has(> .ms-box-bottom) { display: flex; flex-direction: column; gap: 1px; padding: 1px; border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-section { min-width: 0; padding: 0 var(--ms-pad, 1ch); border: 1px solid var(--ms-border, var(--ms-border-default, currentColor)); }\n" +
		".ms-box-picture > .ms-section { padding: 0; }\n" +
		".ms-box.ms-sectioned > .ms-box-title, :is(.ms-box.ms-sectioned, .ms-box.ms-sectioned > .ms-flex.ms-joined > .ms-item) > :is(.ms-divider, .ms-box-bottom) .ms-rule-title { position: relative; z-index: 1; background: var(--ms-canvas, Canvas); }\n" +
		".ms-box.ms-sectioned > .ms-box-title[data-align=\"left\"] { margin-inline: var(--ms-pad, 1ch) auto; }\n" +
		".ms-box.ms-sectioned > .ms-box-title[data-align=\"right\"] { margin-inline: auto var(--ms-pad, 1ch); }\n" +
		".ms-box.ms-sectioned > .ms-box-title.ms-titles { margin-inline: -1px; width: calc(100% + 2px); background: none; }\n" +
		".ms-box.ms-sectioned > .ms-box-title.ms-titles { gap: 0; }\n" +
		".ms-box.ms-sectioned > .ms-box-title.ms-titles > .ms-rule-title { position: relative; z-index: 1; padding: 0 1ch; background: var(--ms-canvas, Canvas); }\n" +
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
		".ms-disclosure > .ms-summary { cursor: pointer; white-space: pre-wrap; overflow-wrap: anywhere; }\n" +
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
		".ms-shaded:not(.ms-shade-text) :is(.ms-box, .ms-section, .ms-gauge-bar), .ms-shaded:not(.ms-shade-text) :is(.ms-rule, .ms-divider)::before, .ms-shaded:not(.ms-shade-text) :is(.ms-rule, .ms-divider)::after, .ms-shaded:not(.ms-shade-text) .ms-line { border-image: var(--ms-shade) 1; }\n" +
		".ms-shaded.ms-toned:not(.ms-shade-borders) { background-image: var(--ms-shade); }\n" +
		"@supports (background-image: linear-gradient(in oklch, red, blue)) { .ms-shaded.ms-toned:not(.ms-shade-borders) { background-image: var(--ms-shade-toned); } .ms-shaded.ms-toned:not(.ms-shade-text) :is(.ms-box, .ms-section, .ms-gauge-bar), .ms-shaded.ms-toned:not(.ms-shade-text) :is(.ms-rule, .ms-divider)::before, .ms-shaded.ms-toned:not(.ms-shade-text) :is(.ms-rule, .ms-divider)::after, .ms-shaded.ms-toned:not(.ms-shade-text) .ms-line { border-image: var(--ms-shade-toned) 1; } .ms-gauge-fill.ms-toned { background-image: var(--ms-shade-toned) !important; } }\n" +
		".ms-table-wrap { max-width: 100%; overflow-x: auto; }\n" +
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
		"@media (max-width: 32em) { .ms-table .ms-p2 { display: none; } }\n";
}
