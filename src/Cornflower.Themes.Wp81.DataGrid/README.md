# Cornflower.Themes.Wp81.DataGrid

Plain themes for Avalonia's DataGrid (`DataGrid`, its rows, cells, headers and group headers), in the style of the
Windows Phone 8.1 theme,
[Cornflower.Themes.Wp81](https://www.nuget.org/packages/Cornflower.Themes.Wp81). They are Cornflower's own design, not a
reproduction: the phone had no grid.

A package of its own, so an app that doesn't use Avalonia.Controls.DataGrid doesn't take it. It depends on
`Avalonia.Controls.DataGrid`
and on exactly its own version of Cornflower.Themes.Wp81. The [Cornflower](https://www.nuget.org/packages/Cornflower)
package doesn't include it.

## Install

```sh
dotnet add package Cornflower.Themes.Wp81.DataGrid --prerelease
```

Add its theme after `Wp81Theme`, in your `App.axaml`:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:wp81="using:Cornflower.Themes.Wp81"
             xmlns:wp81dg="using:Cornflower.Themes.Wp81.DataGrid">
  <Application.Styles>
    <SimpleTheme />
    <wp81:Wp81Theme />
    <wp81dg:Wp81DataGridTheme />
  </Application.Styles>
</Application>
```

Don't add the DataGrid package's own `Themes/Simple.xaml`, whose cell themes would reach the cells.

Targets .NET 8, 9, 10 and 11, and Avalonia 12. .NET 8 and 9 are out of support, and a later release will drop them.

## Status

**Alpha.** APIs and looks will change between releases, without notice, until 1.0.

## Links

- Source, issues and the full documentation: https://github.com/wdcossey/Cornflower
- Licence: see the package's licence expression; the repository has the full texts.

Cornflower is an independent implementation for AvaloniaUI. It is not affiliated with or endorsed by Microsoft or the
AvaloniaUI team.
