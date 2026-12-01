# DataGridRowGroupHeader

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#243](https://github.com/wdcossey/Cornflower/issues/243) · its look on the Pixel owed (no timings)

The `Avalonia.Controls.DataGrid` package's `DataGridRowGroupHeader`, themed by type in
`src/Cornflower.Themes.Wp81.DataGrid/Controls/DataGridRowGroupHeader.axaml`: a group's heading in a grouped
[`DataGrid`](../DataGrid/README.md) (a `DataGridCollectionView` with `GroupDescriptions`), read as Wp81's
`ListViewHeaderItem` reads a grouped list's: transparent, at the left, no rule, a press tilting it.

## What it sets

| Property | Value |
|---|---|
| `Background` | `Transparent` |
| `Foreground` | `PhoneMidBrush`, which the chevron takes |
| `MinHeight` | `PhoneButtonMinHeight` (57.5), a row's |
| `Tilt.IsEnabled` | `True`: a press tilts the heading (`PART_TiltTarget`) |
| `Template` | the chevron, then the heading's text |

## The template's parts

- `PART_TiltTarget`: the tilt's target, inside the untilted root, which takes the finger across the heading. Not
  `PART_Root`, the `DataGridFrozenGrid` whose frozen parts DataGrid moves by a `RenderTransform` of its own.
- `PART_IndentSpacer`: sized by DataGrid for a nested group.
- `PART_ExpanderButton`: opens and closes the group, in `Wp81PlainHeaderToggleButtonTheme` (the tree's chevron's
  part theme), `CornflowerPlainTreeViewItemIndent` (38.5) wide, a fingertip, holding a `LucideIcon` (`Chevron`):
  `ChevronDown` while `:expanded`, `ChevronRight` closed. Not focusable, so a tap on it leaves the grid the focus
  and its keys. A double tap on the heading opens and closes it too
  (DataGrid's own).
- `PART_HeadingPresenter`: the heading's text, in `Wp81PlainGroupHeaderTheme` (the GroupBox's heading:
  `PhoneFontFamilySemiLight` at 23.73 in `PhoneMidBrush`, its character spacing), as the plan's rule 2 names a
  table's group. It holds the group's key (`KeyText`) and, when the app shows them, the property's name before it
  (`PART_PropertyNameElement`, `IsPropertyNameVisible`) and the count after it (`PART_ItemCountElement`,
  `IsItemCountVisible`), `CornflowerPlainDataGridGroupHeaderSpacing` (9.5, a new token) apart.
- `PART_RowHeader`: the row headers' column while they show, drawing nothing.

No motion of its own: a group opens and closes at once.
