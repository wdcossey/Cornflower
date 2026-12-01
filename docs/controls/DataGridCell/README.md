# DataGridCell

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#243](https://github.com/wdcossey/Cornflower/issues/243) · its look on the Pixel owed (no timings)

The `Avalonia.Controls.DataGrid` package's `DataGridCell`, themed by type in
`src/Cornflower.Themes.Wp81.DataGrid/Controls/DataGridCell.axaml`: a [`DataGrid`](../DataGrid/README.md) column's
element in a row, as the plain [`TableViewCell`](../TableViewCell/README.md).

## What it sets

| Property | Value |
|---|---|
| `Background` | `Transparent` |
| `Padding` | `CornflowerPlainTableCellPadding`, 0,0,9.5,0: the first column's text lines up with the page's and with its header's, and the columns stand 9.5 apart |
| `VerticalContentAlignment` | `Center`, in the row's height |
| `PlainCellCheckBox.IsEnabled` | `True`: a check box column's `CheckBox` takes no `MinWidth`, and one tap on it toggles it (#298) |
| `Template` | `PART_ContentPresenter`, the column's element, stretched across the column (a `ContentControl`'s own `HorizontalContentAlignment`), so an editing `TextBox` takes the column's width |

No grid lines and no box: the row's rule is the only line, and the template has no `PART_RightGridLine`. Selected,
current and focused, nothing of its own: the row shows a selection. A column's own `CellTheme`, or the grid's,
replaces this one.

## Editing

The text column's `TextBlock` takes the row's type and colour, and no theme of the grid's. Its edit is in Wp81's
`TextBox` (by type), across the column. A check box column's `CheckBox` is Wp81's (by type), with the tilt; with no
text, it would still be 168 wide at the least (`CheckBoxAndRadioButtonMinWidthSize`), drawn over the column before,
so `PlainCellCheckBox` (internal) gives it no `MinWidth`, at template priority, and DataGrid centres the box. A
ControlTheme can't style its control's content, and a global style would be checked against every element. One tap on
the box toggles it, in any row: `PlainCellCheckBox` starts the edit with the press that made the cell current, if it is
on the `CheckBox` (a touch's at its tap, so a pan toggles nothing), where DataGrid would wait for a second tap ([DataGrid](../DataGrid/README.md#editing-on-a-phone)).

Nothing in a cell holds a button inside a text box, so nothing raises the keyboard but an edit's own `TextBox` (#254).
