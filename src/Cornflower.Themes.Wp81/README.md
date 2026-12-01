# Cornflower.Themes.Wp81

The Windows Phone 8.1 theme for [AvaloniaUI](https://avaloniaui.net/): ControlThemes for Avalonia's controls and for
[Cornflower.Controls](https://www.nuget.org/packages/Cornflower.Controls)' own, the era's colours, accents, type ramp
and sizes, and the phone's tilt and motion, each measured against the 8.1 emulator. Plain themes, Cornflower's own
design in the era's style, cover the controls the phone never had.

It depends on exactly its own version of Cornflower.Controls. Most apps want
[Cornflower](https://www.nuget.org/packages/Cornflower), which brings in both.

## Install

```sh
dotnet add package Cornflower.Themes.Wp81 --prerelease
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

The accent is `SystemColorControlAccentColor`: define it in your `Application.Resources` to change it.

The bundled font is [Selawik](https://github.com/microsoft/Selawik) 1.01 (SIL Open Font License 1.1), packed with its
licence. No Microsoft font or template ships.

Targets .NET 8, 9, 10 and 11, and Avalonia 12. .NET 8 and 9 are out of support, and a later release will drop them.

## Status

**Alpha.** APIs and looks will change between releases, without notice, until 1.0.

## Links

- Source, issues and the full documentation: https://github.com/wdcossey/Cornflower
- Licence: see the package's licence expression; the repository has the full texts.

Cornflower is an independent implementation for AvaloniaUI. It is not affiliated with or endorsed by Microsoft or the
AvaloniaUI team.
