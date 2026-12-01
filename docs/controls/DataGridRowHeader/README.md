# DataGridRowHeader

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#243](https://github.com/wdcossey/Cornflower/issues/243) · its look on the Pixel owed (no timings)

The `Avalonia.Controls.DataGrid` package's `DataGridRowHeader`, themed by type in
`src/Cornflower.Themes.Wp81.DataGrid/Controls/DataGridRowHeader.axaml`: a [`DataGrid`](../DataGrid/README.md) row's
header, shown when the grid's `HeadersVisibility` has `Row` (the plain grid's is `Column`).

## What it sets

| Property | Value |
|---|---|
| `Background` | `Transparent` |
| `Padding` | `CornflowerPlainTableCellPadding`, 0,0,9.5,0, as a cell's: it stands as the row's first column |
| `VerticalContentAlignment` | `Center`, in the row's height |
| `Template` | `PART_Root` round `PART_ContentPresenter`, the row's `Header` |

It takes the row's type and colour, so a selected row's header is the accent with its cells, and it tilts with the
row. Nothing drawn of its own: no fill, no separator, no invalid mark, no pointer-over look. In a group's heading it
keeps the row headers' column, and draws nothing.
