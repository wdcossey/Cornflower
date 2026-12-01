# DataGridColumnHeader

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#243](https://github.com/wdcossey/Cornflower/issues/243) · its look on the Pixel owed (no timings)

The `Avalonia.Controls.DataGrid` package's `DataGridColumnHeader`, themed by type in
`src/Cornflower.Themes.Wp81.DataGrid/Controls/DataGridColumnHeader.axaml`: a [`DataGrid`](../DataGrid/README.md)
column's header, in small print over the page, as the plain [`TableViewColumnHeader`](../TableViewColumnHeader/README.md),
with a chevron when its column is sorted.

## What it sets

| Property | Value |
|---|---|
| `Foreground` | `PhoneMidBrush`, which the sort glyph takes |
| `Background` | `Transparent` (Simple's fills the strip) |
| `Padding` | `CornflowerPlainTableHeaderPadding`, 0,4.8,9.5,4.8: the cells' 9.5 after it, so it starts where its column's text does, and the control header's 4.8 above and below |
| `VerticalContentAlignment` | `Center` |
| `Template` | `PART_ContentPresenter` and `SortIcon` |

The text is as the app writes it: the phone's headers are lower case because apps wrote them so. No separator between
headers (no grid lines); DataGrid's own edge still resizes a column. A header isn't tilted: it is dragged to reorder
its column, and what is dragged has none; the sort glyph is its feedback. The copy a reorder drags is a header as any
other. The strip has the row's rule under it (the grid's `PART_HeaderRule`).

## The template's parts

- `PART_ContentPresenter`: the header, in Wp81's `Wp81HeaderContentPresenterTheme` (the phone's control header:
  `PhoneFontFamilyNormal` at `TextStyleMediumFontSize`, 16, Normal, `PhoneMidBrush`, the 1.33 em line), as the plan's
  rule 2 names a column header small print.
- `SortIcon`: a `LucideIcon` (20, stroked in the header's colour), `CornflowerPlainChevronMargin` (9.5) after the
  text, as a button's chevron stands after its content: `ChevronUp` while `:sortascending`, `ChevronDown` while
  `:sortdescending`, hidden while unsorted.
