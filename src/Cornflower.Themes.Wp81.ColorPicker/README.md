# Cornflower.Themes.Wp81.ColorPicker

Plain themes for Avalonia's ColorPicker (`ColorView`, `ColorPicker`, `ColorSpectrum`, `ColorSlider` and
`ColorPreviewer`), on the phone's 20 accents as a grid of swatches, in the style of the Windows Phone 8.1 theme,
[Cornflower.Themes.Wp81](https://www.nuget.org/packages/Cornflower.Themes.Wp81). They are Cornflower's own design, not a
reproduction: the phone had no colour picker.

A package of its own, so an app that doesn't use Avalonia.Controls.ColorPicker doesn't take it. It depends on
`Avalonia.Controls.ColorPicker`
and on exactly its own version of Cornflower.Themes.Wp81. The [Cornflower](https://www.nuget.org/packages/Cornflower)
package doesn't include it.

## Install

```sh
dotnet add package Cornflower.Themes.Wp81.ColorPicker --prerelease
```

Add its theme after `Wp81Theme`, in your `App.axaml`:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:wp81="using:Cornflower.Themes.Wp81"
             xmlns:wp81cp="using:Cornflower.Themes.Wp81.ColorPicker">
  <Application.Styles>
    <SimpleTheme />
    <wp81:Wp81Theme />
    <wp81cp:Wp81ColorPickerTheme />
  </Application.Styles>
</Application>
```

Don't add the ColorPicker package's own `Simple.xaml` or `Fluent.xaml`: this theme templates all five controls.

Targets .NET 8, 9, 10 and 11, and Avalonia 12. .NET 8 and 9 are out of support, and a later release will drop them.

## Status

**Alpha.** APIs and looks will change between releases, without notice, until 1.0.

## Links

- Source, issues and the full documentation: https://github.com/wdcossey/Cornflower
- Licence: see the package's licence expression; the repository has the full texts.

Cornflower is an independent implementation for AvaloniaUI. It is not affiliated with or endorsed by Microsoft or the
AvaloniaUI team.
