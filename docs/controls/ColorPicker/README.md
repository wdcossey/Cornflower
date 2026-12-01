# ColorPicker

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#244](https://github.com/wdcossey/Cornflower/issues/244) · its look on the Pixel owed (no timings)

The `ColorPicker` of the `Avalonia.Controls.ColorPicker` package, themed by type in
`src/Cornflower.Themes.Wp81.ColorPicker/Controls/ColorPicker.axaml`: a [`ColorView`](../ColorView/README.md) in a
drop-down. An app adds `Wp81ColorPickerTheme` as the ColorView's README says.

## Usage

```xml
<ColorPicker Color="{Binding Accent}" />
```

## What it sets

| Property | Value |
|---|---|
| `Palette`, `SelectedIndex`, `HexInputAlphaPosition` | As the plain `ColorView`'s (the phone's accents, the palette first, `Trailing`): `ColorPicker` is a `ColorView` and gets no theme from its base's |
| `HorizontalAlignment` | `Left`: as wide as the button, as Simple's |
| `HorizontalContentAlignment`, `VerticalContentAlignment` | `Stretch`: the swatch fills the button's content area |
| `Content` | `Swatch`: a `Border` in the colour, across the button's content area (the button's least width, `PhoneButtonMinWidth`, less its padding and chevron), edged by the 1.5 line (`CornflowerPlainLineThickness`) in `PhoneLowBrush`. An app's own `Content` wins |
| `Template` | `PART_DropDownButton`, Wp81's plain [`DropDownButton`](../DropDownButton/README.md) (by type: the phone's Button with a chevron), whose `Flyout` holds `PART_ColorView` |

`PART_ColorView` is a `ColorView` in the plain theme (by type), bound to the picker both ways for the colour, the
tab and the colour model, and one way for the rest. Wp81's `FlyoutPresenter` shows the flyout at the window's top with
the phone's swing, whatever its `Placement`; a tap below it or Back closes it, and the picker keeps the colour picked.
The picker itself has no `PART_HexTextBox`: the view inside has.

The flyout is `Transient`: it opens without taking the focus, and its light dismiss is unchanged. A `Standard` flyout
gives its first tab stop the focus as it opens. That stop is the selected tab's header, and the flyout's ScrollViewer
brings it into view. The headers' row takes that request: on the Pixel 8's 411.43-wide view, "palette" didn't fit,
so the row panned 17.5 and "spectrum" lost its margin (#291). Now the row opens unpanned, its first header at
`CornflowerPlainTabHeaderMargin`, as on a page's own view. A tap on a header or a part still focuses it.

No motion of its own (rule 8): the flyout's is Wp81's.
