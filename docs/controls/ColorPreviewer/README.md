# ColorPreviewer

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#244](https://github.com/wdcossey/Cornflower/issues/244) · its look on the Pixel owed (no timings)

The `Avalonia.Controls.ColorPicker` package's `ColorPreviewer`, themed by type in
`src/Cornflower.Themes.Wp81.ColorPicker/Controls/ColorPreviewer.axaml`: the strip under a
[`ColorView`](../ColorView/README.md)'s tabs that shows the colour.

## What it sets

| Property | Value |
|---|---|
| `Height` | `PhoneButtonMinHeight` (57.5): its accent cells are pressed (rule 6) |
| `BorderBrush`, `BorderThickness` | `PhoneLowBrush`, `CornflowerPlainLineThickness` (1.5): the line round the strip, `PART_Edge` |
| `Template` | A `DockPanel`: `PART_AccentDecrement2Border` and `PART_AccentDecrement1Border` (darker), `PreviewBorder` (the colour), `PART_AccentIncrement1Border` and `PART_AccentIncrement2Border` (lighter) |

Each accent cell is a square as tall as the strip (`PlainSquare`, internal), which a tap makes the colour
(`ColorPreviewer`'s own handling, by each part's `Tag`); with `IsAccentColorsVisible` off, the colour alone. No
rounded corners whatever the `CornerRadius` and no shadow (rule 4); a translucent colour shows the page through it,
with no checkerboard (rule 5). No press look, no tilt (a cell isn't an item), no motion (rule 8).
