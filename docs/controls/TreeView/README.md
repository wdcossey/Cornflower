# TreeView

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#239](https://github.com/wdcossey/Cornflower/issues/239) · its look on the Pixel done 2026-11-24 (no timings)

Avalonia's `TreeView`, themed by type in `src/Cornflower.Themes.Wp81/Controls/TreeView.axaml`. The phone had no tree:
an 8.1 app showed one as a grouped `ListView`, a `SemanticZoom` or a page per level. This is a list of plain
[`TreeViewItem`](../TreeViewItem/README.md) rows with no box, over the page.

## Usage

```xml
<TreeView>
  <TreeViewItem Header="music" IsExpanded="True">
    <TreeViewItem Header="albums" />
    <TreeViewItem Header="artists" />
  </TreeViewItem>
  <TreeViewItem Header="videos" />
</TreeView>
```

## What it sets

| Property | Value |
|---|---|
| `Background` | `Transparent` |
| `Foreground` | `PhoneForegroundBrush`, which the items inherit |
| `FocusAdorner` | none, as the phone's lists have none |
| `AutoScrollToSelectedItem` | `False`: a selection at load or from code doesn't scroll the page round the tree (as #220 and #251's finding 1). Keyboard focus still brings an item into view |
| `PlainTreeKeepsScroll.IsEnabled` | `True`: a tap on a row moves nothing round the tree (#313). A press focuses the row, and each ScrollViewer round it asks for the whole row as the focus passes: a page round the tree scrolled by the part of the row off its edge, and a `Hub` moved to the tree's section, under the finger. A request for the row made while a press or a release is routed in the tree now stops at the tree, kept from a Hub (`KeptRequests`), as a list's tap is (#220, #230) and the plain DataGrid's (#304). The tree's own scroller still moves; a control inside a row (a TextBox in a header template) still brings itself into view; and keyboard focus, which focuses the item, not its row, still brings the item's header into view, the Hub's section with it |
| `ScrollViewer.HorizontalScrollBarVisibility`, `VerticalScrollBarVisibility` | `Auto` |
| `ScrollViewer.IsScrollChainingEnabled` | `True` |
| `Template` | a border (the app's), Wp81's `ScrollViewer`, the items |

No border and no padding of its own (Simple's has a 1 border and 4 padding): the page insets it.

## The template's parts

- `PART_Border`: bound to the app's `BorderBrush`, `BorderThickness` and `CornerRadius`, unset.
- `PART_ScrollViewer`: Wp81's by type, over the `Background`; it pans sideways once a deep tree is wider than its slot.
- `PART_ItemsPresenter`: inside the `Padding`.

## Known gaps

- No grouping, no zoom: a long tree is one list.
- A selection from code inside a long tree doesn't bring its item into view, in the tree's own scroller either. An app calls `BringIntoView` on the item itself.
