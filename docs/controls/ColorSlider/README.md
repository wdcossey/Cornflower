# ColorSlider

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#244](https://github.com/wdcossey/Cornflower/issues/244) · its look on the Pixel owed (no timings)

The `Avalonia.Controls.ColorPicker` package's `ColorSlider`, themed by type in
`src/Cornflower.Themes.Wp81.ColorPicker/Controls/ColorSlider.axaml`. It reads as Wp81's [`Slider`](../Slider/README.md),
by its keys, with the colour's range as its track. A `ColorSlider` is a `Slider`, and gets no theme from Wp81's.

## What it sets

| Property | Value |
|---|---|
| `Height` (horizontal), `Width` (vertical) | `PhoneButtonMinHeight` (57.5): `PART_Track` fills it, so a press anywhere across it takes the finger (rule 6) |
| `PlainNoPan.IsEnabled` | `True` (internal): a drag on it never scrolls the page, as Wp81's Slider's |
| `Template` | By orientation: `TrackRect`, `SliderTrackThemeHeight` (9) thick in the middle, filled with the slider's `Background` (the colour's range, which `ColorSlider` draws), edged by the 1.5 line in `PhoneLowBrush`; `PART_Track` with two transparent `RepeatButton`s (`Wp81PlainColorSliderTrackButtonTheme`, no focus) and the thumb |

The thumb (`Wp81PlainColorSliderHorizontalThumbTheme`, `Wp81PlainColorSliderVerticalThumbTheme`, on
`Wp81PlainColorSliderThumbTheme`) is the phone's 9.5 by 19, turned when vertical, 0.8 edged, as long as the track
makes it and across the whole slider: `FocusVisualWhiteStrokeThemeBrush` edged in black over a dark colour
(`:light-selector`), `FocusVisualBlackStrokeThemeBrush` edged in white over a light one (`:dark-selector`), and over a
colour mostly transparent, where `ColorSlider` sets neither, the phone's thumb (`SliderThumbBackgroundThemeBrush`)
edged in the page's colour. No decrease fill: the colour is the value.

Disabled, the track and thumb are at `ListViewItemDisabledThemeOpacity` (0.4), as one layer. No pointer-over or focus look (no focus adorner: none is given), no
tilt (rule 7), no motion (rule 8).
