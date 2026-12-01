# Cornflower

A faithful reproduction of the Windows Phone design languages for [AvaloniaUI](https://avaloniaui.net/), mobile first.
The first era is Windows Phone 8.1: Avalonia's own controls themed as the phone drew them, measured against the 8.1
emulator, and the controls Avalonia lacks (Pivot, Hub, ProgressRing, ContentDialog, SemanticZoom, the pickers and
more), with the phone's tilt and motion.

This is the package most apps want. It brings in
[Cornflower.Controls](https://www.nuget.org/packages/Cornflower.Controls) and
[Cornflower.Themes.Wp81](https://www.nuget.org/packages/Cornflower.Themes.Wp81), at exactly its own version.

## Install

```sh
dotnet add package Cornflower --prerelease
dotnet add package Avalonia.Themes.Simple
```

Add Avalonia's Simple theme first, then the Windows Phone 8.1 theme, in your `App.axaml`:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:wp81="using:Cornflower.Themes.Wp81"
             RequestedThemeVariant="Dark">
  <Application.Styles>
    <!-- Simple first, so Wp81Theme wins where it has a theme. -->
    <SimpleTheme />
    <wp81:Wp81Theme />
  </Application.Styles>
</Application>
```

`SimpleTheme` is in the `Avalonia.Themes.Simple` package, which your app references itself. Install the themes before
any window or content is made: a control picks its theme once, when it joins the tree.

Two more packages theme Avalonia's DataGrid and ColorPicker, for an app that uses them:
[Cornflower.Themes.Wp81.DataGrid](https://www.nuget.org/packages/Cornflower.Themes.Wp81.DataGrid) and
[Cornflower.Themes.Wp81.ColorPicker](https://www.nuget.org/packages/Cornflower.Themes.Wp81.ColorPicker). This package
doesn't include them.

Targets .NET 8, 9, 10 and 11, and Avalonia 12. .NET 8 and 9 are out of support, and a later release will drop them.

## Status

**Alpha.** APIs and looks will change between releases, without notice, until 1.0.

## Links

- Source, issues and the full documentation: https://github.com/wdcossey/Cornflower
- Licence: see the package's licence expression; the repository has the full texts.

Cornflower is an independent implementation for AvaloniaUI. It is not affiliated with or endorsed by Microsoft or the
AvaloniaUI team.
