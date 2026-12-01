# ColorSpectrum

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#244](https://github.com/wdcossey/Cornflower/issues/244) · its look on the Pixel owed (no timings)

The `Avalonia.Controls.ColorPicker` package's `ColorSpectrum`, themed by type in
`src/Cornflower.Themes.Wp81.ColorPicker/Controls/ColorSpectrum.axaml`: the square of colour a finger drags across, in
the [`ColorView`](../ColorView/README.md)'s spectrum tab or on its own.

## What it sets

| Property | Value |
|---|---|
| `PlainNoPan.IsEnabled` | `True` (internal): a drag on it never scrolls the page, as Wp81's Slider's `PhoneNoManipulation` (internal to Wp81, so the same few lines are in this assembly) |
| `Template` | `PART_LayoutRoot`, a `PlainSquare` (internal), round the package's parts |

`PlainSquare` makes the spectrum as tall as it is wide in a page that scrolls up and down, where Simple's would be 0
tall: `ColorSpectrum` takes the smaller of its root's two sides. The `Box` shape is edged by `BorderRectangle`, the
`Ring` by `BorderEllipse`, each the 1.5 line (`CornflowerPlainLineWidth`) in `PhoneLowBrush`, a Separator's, with no
rounded corners whatever the `CornerRadius` (rule 4) and no shadow.

The selection is a ring, `PhoneStrokeThickness` (2.5) thick: `FocusVisualWhiteStrokeThemeBrush` over a dark colour
(`:light-selector`) and `FocusVisualBlackStrokeThemeBrush` over a light one, the phone's white and black in either
theme, so it shows on any colour; 16 across, 48 under a finger (`:large-selector`), so the finger doesn't hide it. As
the package does, the ring's colour follows a drag, not a colour set from code. No pointer-over or focus look (a ColorSpectrum has no focus adorner unless a theme gives it one), no tilt (rule 7:
what is dragged has none), no motion (rule 8).
