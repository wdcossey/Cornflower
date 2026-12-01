# ColorView

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#244](https://github.com/wdcossey/Cornflower/issues/244) · its look on the Pixel owed (no timings)

The `ColorView` of the `Avalonia.Controls.ColorPicker` package (12.1.4, versioned with Avalonia, MIT), themed by type
in `src/Cornflower.Themes.Wp81.ColorPicker/Controls/ColorView.axaml`. The phone had no colour picker; its pattern is
the phone's own accent picker, a grid of swatches. So the view opens on its palette, the phone's 20 accents, four to a
row, in the phone's order (lime first, taupe last), and a tap on one makes it the colour.

## What an app adds

The themes are in an assembly of their own, `Cornflower.Themes.Wp81.ColorPicker` (its package of the same name), as
the [DataGrid](../DataGrid/README.md)'s are, so a phone app that doesn't pick colours doesn't take the
`Avalonia.Controls.ColorPicker` package. The umbrella `Cornflower` package doesn't reference it. An app references
the package and adds `Wp81ColorPickerTheme` after `Wp81Theme`, whose resources and themes it uses:

```xml
<Application xmlns:wp81="using:Cornflower.Themes.Wp81"
             xmlns:wp81cp="using:Cornflower.Themes.Wp81.ColorPicker">
  <Application.Styles>
    <SimpleTheme />
    <wp81:Wp81Theme />
    <wp81cp:Wp81ColorPickerTheme />
  </Application.Styles>
</Application>
```

That is all: the package's own `Themes/Simple/Simple.xaml` or `Themes/Fluent/Fluent.xaml` isn't needed, as the theme
gives each of the package's five templated controls a template, and its templates use none of the package's keyed
resources.

## Usage

```xml
<ColorView Color="{Binding Accent}" />
```

## What it sets

| Property | Value |
|---|---|
| `Palette` | `PlainAccentPalette` (internal): the 20 `CornflowerAccent<Name>Color` of Wp81's `Tokens/Accent.axaml`, read from that file, in the registry's order, `ColorCount` 4. An app's own `Palette` wins |
| `SelectedIndex` | 1, the palette (`ColorViewTab.Palette`). An app's own wins |
| `HexInputAlphaPosition` | `Trailing`, as Simple's: the alpha after the colour, as CSS writes it |
| `Template` | `PART_TabControl` over a [`ColorPreviewer`](../ColorPreviewer/README.md) inset by `PivotItemMargin` |

`PART_TabControl` is Wp81's plain [`TabControl`](../TabControl/README.md) (by type): the Pivot's headers without its
swipe, the content inset by `PivotItemMargin`, the header row panning past the edge. Its three tabs are in Avalonia's
order, so `SelectedIndex` keeps `ColorViewTab`'s meaning, each headed by a word, as a Pivot's items are:

- **spectrum**: the [`ColorSpectrum`](../ColorSpectrum/README.md), a square as wide as its column, between two vertical
  [`ColorSlider`](../ColorSlider/README.md)s (the third component, and alpha), each `PhoneButtonMinHeight` wide.
- **palette**: the swatches (`SwatchList`).
- **components**: RGB and HSV as two radio buttons; the hex value in Wp81's `TextBox` (`PART_HexTextBox`, headed
  "hex" by `ControlHeader`); and a row per component: its letter in `BodyTextBlockStyle` (a column
  `CornflowerPlainTreeViewItemIndent` wide), its whole value in the plain [`NumericUpDown`](../NumericUpDown/README.md)
  with no spinner, `PhoneButtonMinWidth` wide, and its slider.

## The part themes

The package's template asks for its own keyed `TabItem`, `RadioButton`, `ListBox` and `ListBoxItem` themes, which no
theme by type reaches. Here they are plain ones of `ColorView.axaml`:

| Key | What it is |
|---|---|
| `Wp81PlainColorTabItemTheme` | A tab's header: batch 5's [`TabItem`](../TabItem/README.md) look by its setters, not its theme: `PivotHeaderItemFontSize` and family, `PivotHeaderItemPadding`, `CornflowerPlainTabHeaderMargin` before it, unselected `PivotHeaderForegroundUnselectedBrush`, selected `PivotHeaderForegroundSelectedBrush`, disabled `PhoneDisabledBrush`, the tilt |
| `Wp81PlainColorModelRadioButtonTheme` | Wp81's [`RadioButton`](../RadioButton/README.md) look, drawn by its keys: the 25.5 circle, the 12.5 dot, the accent while pressed, the tilt; only as wide as its text, so RGB and HSV stand side by side |
| `Wp81PlainSwatchListTheme` | The grid: no box, no `ScrollViewer` of its own (the page scrolls it), `ListBoxOptions.KeepsScrollInList` on |
| `Wp81PlainSwatchTheme` | A swatch: a square as wide as its column, the colour inside a 2.5 gap and a 2.5 edge (`PhoneBorderThickness`), the edge transparent at rest and `PhoneAccentBrush` when selected, the tilt; disabled, the colour at `ListViewItemDisabledThemeOpacity` |

A theme keyed here can't be `BasedOn` one in Wp81's dictionaries, and Wp81's `PhoneCharacterSpacing`,
`PhoneHeaderLine` and `PhoneContentLine` are internal, so the tab headers have no character spacing and the headers'
and radio buttons' text has the font's own line, not the phone's 1.33 em. A one-line word reads the same.

## A selection never moves the page

The swatch list has no `ScrollViewer`, so every request to bring a swatch into view (the selection at load, from code,
or the focus a tap gives) would scroll the page round the view (#220, #251, #252, #264). `KeepsScrollInList` stops
it at the list. Held by `ColorPickerTests.A_Selection_Doesnt_Scroll_The_Page`.

## Android keyboard (#254)

The hex box is Wp81's `TextBox`, with no button inside it, and the component boxes have no spinner. Only a box a tap
focuses raises the keyboard.

No checkerboard behind a translucent colour: it shows the page through it (rule 5). No motion of its own (rule 8).
