# DataGrid

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#243](https://github.com/wdcossey/Cornflower/issues/243) · its look on the Pixel owed (no timings)

The `DataGrid` of the `Avalonia.Controls.DataGrid` package (12.1.2, MIT), themed by type in
`src/Cornflower.Themes.Wp81.DataGrid/Controls/DataGrid.axaml`. The phone had no grid: an 8.1 app showed one as a
`ListView` whose item template was a `Grid`. It reads as the plain [`TableView`](../TableView/README.md), so the
two read alike: [`DataGridRow`](../DataGridRow/README.md)s with the rule under each, in the body's type, under a
strip of [`DataGridColumnHeader`](../DataGridColumnHeader/README.md)s in small print, with no box and no grid lines.

## What an app adds

The theme is in an assembly of its own, `Cornflower.Themes.Wp81.DataGrid` (its package of the same name), so a phone
app that doesn't use the grid doesn't take the `Avalonia.Controls.DataGrid` package. The umbrella `Cornflower`
package doesn't reference it. An app references the package and adds `Wp81DataGridTheme` after `Wp81Theme`, whose
resources and part themes it uses:

```xml
<Application xmlns:wp81="using:Cornflower.Themes.Wp81"
             xmlns:wp81dg="using:Cornflower.Themes.Wp81.DataGrid">
  <Application.Styles>
    <SimpleTheme />
    <wp81:Wp81Theme />
    <wp81dg:Wp81DataGridTheme />
  </Application.Styles>
</Application>
```

That is all: the package's own `Themes/Simple.xaml` or `Themes/Fluent.xaml` isn't needed, as the theme gives each
of the package's six templated controls a template. Don't add them as well: their `DataGridCellTextBlockTheme` and
`DataGridCellTextBoxTheme`, which the text column finds by key, would reach the cells, and an edit would be in
Simple's `TextBox`, not Wp81's.

## Usage

```xml
<DataGrid ItemsSource="{Binding Files}" SelectedIndex="0">
  <DataGrid.Columns>
    <DataGridTextColumn Header="name" Width="*" Binding="{Binding Name}" />
    <DataGridTextColumn Header="size" Width="90" Binding="{Binding Size}" IsReadOnly="True" />
    <DataGridCheckBoxColumn Header="done" Width="72" Binding="{Binding Done}" />
  </DataGrid.Columns>
</DataGrid>
```

Write the headers in lower case, as the phone's headers are: the theme shows them as written.

## What it sets

| Property | Value |
|---|---|
| `Background` | `Transparent`, over the page (Simple's headers sit on a filled strip) |
| `Foreground` | `PhoneForegroundBrush`, which the rows inherit |
| `RowBackground` | `Transparent`, which each row binds, as Simple's does: an app's own still reaches the rows |
| `HeadersVisibility` | `Column`, as Simple's |
| `HorizontalScrollBarVisibility`, `VerticalScrollBarVisibility` | `Auto` |
| `DropLocationIndicatorTemplate` | where a dragged column goes: a `CornflowerPlainLineWidth` (1.5) line in `PhoneAccentBrush` (Simple's is 2 in a border's colour) |
| `PlainGridKeepsScroll.IsEnabled` | `True`: the focus a press gives the grid moves no `ScrollViewer` round it (below) |
| `PlainCellEdit.IsEnabled` | `True`: a tap's edit keeps its focus, its row stands still, and Back while editing ends the edit (below) |
| `Template` | a border (the app's), the headers with the rule under them, the rows, two thin scroll bars |

No border and no padding of its own (Simple's has a border): the page insets it. An app's `Padding` goes round the
headers and the rows both, so they stay lined up. `GridLinesVisibility` draws nothing: the templates have no grid
lines, and the rows' rules are the only lines, as in Metro's lists.

## A selection never moves the page

DataGrid brings its current row into view in its own rows only (`ScrollIntoView`), never by a request up the tree, so
a selection at load or from code moves no `ScrollViewer` round the grid, nor the grid's own rows. A press, though,
focuses the grid, and a `ScrollViewer` brings a focused element into view: a tap on a row half off the page's edge
would scroll the page by that half. `PlainGridKeepsScroll` (internal) stops that request at the grid, as Wp81's lists
stop theirs (`ListBoxOptions.KeepsScrollInList`, #220), and keeps it from a `Hub` round the grid, which hears handled
requests and would move to the grid's section (Cornflower.Controls' internal `KeptRequests`, which the Hub reads, #304).
Focus the keyboard or code moves (an edit's `TextBox`) still brings its element into view.

A press's focus counts as the pointer's whichever way it comes (#288). A cell's own press handler focuses the grid
with no method as the press is routed. Under a mouse, Avalonia has focused the cell on the press just before; under a
touch or a pen it focuses only on the release, so the grid's own focus came first and the page brought the whole grid
into view, its top at the page's top, on a tap on any row. So the grid's own focus while a press is routed in it is
stopped too. Anything else focused in a press with no method still brings itself into view: once the grid has the
focus (a first tap gives it), a tap on the current cell starts an edit, whose cell and `TextBox` are focused in the
press. In the press that focuses the grid, what is focused after it is stopped too, as under a mouse.

## Editing on a phone

DataGrid starts an edit as a press on the current cell comes in, puts its editing element (the text column's
`TextBox`, Wp81's) in the cell and focuses it from code. Under a mouse that focus stays: Avalonia focuses what a press
lands on before the press reaches the cell. Under a touch or a pen Avalonia focuses on the release, from the element
the pointer is captured to, and the press's capture had moved, as the cell's text left the tree, to the cell's
presenter: so the release took the focus back from the box to the cell, and on Android the keyboard came up and went
at once (#290). `PlainCellEdit` (internal) captures such a press to what the edit focused (any pointer's: under a mouse the release
focuses nothing, so it changes nothing there), so the release leaves the
focus there and the keyboard stays up, as for a tap on any `TextBox`.

The row an edit starts in is put at rest as the edit starts, in the press, when the edit focused a `TextBox`, so a tap
that edits a cell's text doesn't tilt its row, as a tap on a `TextBox` tilts nothing; the next press tilts it again. A
check box's edit, which raises no keyboard, keeps the press's tilt. This was first also how the keyboard pan read
the box's place: the keyboard comes up while the press's tilt would still be showing (its hold is 182.6 ms), and the
pan read the box through the tilt, so once the tilt had eased back the box was lower than the page had moved for, its
caret's line cut by the keyboard's top (#297). The pan now measures any box with the tilts round it at rest (#302), so
a box in a template column's display template, or in a row already being edited, stops with its caret line at the
keyboard's top too.

A check box column's box toggles at one tap (#298, the maintainer's decision). DataGrid edits in two steps: a press
on a cell that isn't current only selects its row and makes it current, and a press on the current cell starts its
edit, where the column toggles the box if the press is on the `CheckBox`. So on a phone a row's box took two taps.
`PlainCellCheckBox` (internal, the cell theme's) starts the edit with the press that made a check box cell current,
when that press (a left button's, or a touch's or a pen's, with no modifier key) is on the box: a mouse's at once, as
DataGrid's own, and a touch's or a pen's at its tap, so a finger that starts a pan on a box toggles nothing. The
column's own rule then toggles it once, and the value reaches the item as the edit ends, as for any check box edit of
DataGrid's (a tap on another row, Back, the focus leaving the grid). The edit's focus doesn't move the page, as
no keyboard comes up for a box: a tap on the box of a row half off the page leaves the page where it is. A tap beside the box in its cell, or on
another cell of the row, keeps DataGrid's two steps, as does a right click, a Ctrl or Shift click (a selection), a
press the app handled first, and a read-only column.

Back while the edit's `TextBox` has the focus is Wp81's keyboard pan's, as on any page: it takes the box's focus, and
DataGrid commits a bound column's edit as the focus leaves the grid; a template column's, which DataGrid leaves open
then (its editor may have a popup of its own), `PlainCellEdit` commits when the focus has gone to nothing. Back while a
cell is edited with the focus elsewhere in the grid (a template column's editing element that takes no focus, say)
commits the edit too, and is taken: the page stays, and the next Back is the page's. An edit the app won't let commit
(its validation, or `CellEditEnding` cancelling the commit) is cancelled instead, so Back always ends it. A grid nested
in another's row details has its own edits: the outer grid doesn't take Back for them. Committed, not cancelled, as Back on the phone hides the
keyboard and keeps what was typed; Escape still cancels, DataGrid's own.

## The template's parts

- `PART_Border`: bound to the app's `Background`, `BorderBrush`, `BorderThickness`, `CornerRadius` and `Padding`.
- `PART_HeaderRule`: the row's rule (`CornflowerPlainRuleThickness`, 0,0,0,1.5, in `PhoneLowBrush`) under the
  header strip, shown while the column headers are.
- `PART_TopLeftCornerHeader`, `PART_ColumnHeadersPresenter`, `PART_TopRightCornerHeader`: the headers. The corners
  have no content and draw nothing; the right one has no padding, so the bar's column is the bar's width (DataGrid sizes the left one to the row headers).
- `PART_RowsPresenter`: the rows, which DataGrid lays out and scrolls itself; a touch drag scrolls them (a
  `ScrollGestureRecognizer`, as Simple's). A grid with no height, on a page in a `ScrollViewer`, shows every row and
  scrolls with the page; one with a height keeps its headers while its rows scroll.
- `PART_VerticalScrollbar`, `PART_HorizontalScrollbar` (and `PART_FrozenColumnScrollBarSpacer`): Wp81's
  `ScrollBar`s by type, the phone's thin indicators, `ScrollBarMinThemeWidth` (7) across, in a column and a row of
  their own (DataGrid makes room for a bar by its `Width`, as Simple's sets it).

## Known gaps

- On a phone, DataGrid's own keyboard and mouse habits stay: a double tap on a group's heading opens and closes it,
  a second tap on the current cell edits it (but for a check box's box, which one tap toggles), and a header dragged sideways reorders its column.
- A check box column's boxes are disabled but in the current cell (DataGrid's own), so they show Wp81's disabled
  look until a row's box is the current cell.
- The cells' text takes the font's own line, not the phone's 1.33 em: the text column makes a `TextBlock` the theme
  can only reach through `PhoneTextLine`, internal to `Cornflower.Themes.Wp81`. One line in a 57.5 row looks the same.
