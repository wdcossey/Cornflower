# DataGridRow

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#243](https://github.com/wdcossey/Cornflower/issues/243) · its look on the Pixel owed (no timings)

The `Avalonia.Controls.DataGrid` package's `DataGridRow`, themed by type in
`src/Cornflower.Themes.Wp81.DataGrid/Controls/DataGridRow.axaml`: a [`DataGrid`](../DataGrid/README.md)'s row, as the
plain [`TableViewRow`](../TableViewRow/README.md) and the tree's row read.

## What it sets

| Property | Value |
|---|---|
| `Background` | bound to the grid's `RowBackground` (the plain grid's is `Transparent`), as Simple's |
| `FontFamily`, `FontSize` | `PhoneFontFamilyNormal` at `TextStyleLargeFontSize` (18.14), the body's type |
| `Tilt.IsEnabled` | `True`: a press tilts the row (`PART_Root`), except one that starts an edit in a `TextBox` (the grid's `PlainCellEdit` puts the row at rest, #297) |
| `Template` | `PART_Row`, round `PART_Root` with the row header, the cells and the details |

Selected, the row's text is `PhoneAccentBrush` (rule 3), with no fill (Simple's fills it). Disabled,
`PhoneDisabledBrush`. No pointer-over look, no invalid mark, no grid line, no motion.

## The template's parts

- `PART_Row`: a `Border` in `Wp81PlainRowTheme` (batch 6's part theme): transparent, so the whole row takes the
  finger, the 1.5 rule under it in `PhoneLowBrush`, and the phone's touch height as its least (`PhoneButtonMinHeight`,
  57.5). A row with a check box column is 59: Wp81's `CheckBox` is 57.5 tall, the rule under it.
- `PART_Root`: the `DataGridFrozenGrid` DataGrid lays the row out in, and the tilt's target (`Tilt.IsTarget`). Not
  the cells presenter: DataGrid moves the frozen parts by a `RenderTransform` of its own as the grid scrolls sideways.
- `PART_RowHeader` ([`DataGridRowHeader`](../DataGridRowHeader/README.md)), `PART_CellsPresenter` (the
  [`DataGridCell`](../DataGridCell/README.md)s), `PART_DetailsPresenter` (the row's details, under the cells).
- No `PART_BottomGridLine`: `GridLinesVisibility` draws nothing.
