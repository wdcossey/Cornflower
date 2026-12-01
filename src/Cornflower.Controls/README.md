# Cornflower.Controls

Cornflower's own controls and behaviours, for [AvaloniaUI](https://avaloniaui.net/): the Windows Phone controls
Avalonia lacks (Pivot, Hub, ProgressRing, ContentDialog, SemanticZoom, ListPickerFlyout, PickerFlyout, DatePickerFlyout,
TimePickerFlyout, LucideIcon), the tilt as an attached behaviour, and attached options for Avalonia's own controls
(headers, item click, grouped lists, the app bar's closed mode), with `CornflowerConfig` for the motion.

Behaviour only, with no visual opinion: on its own a control here has no template. Pair it with a theme, such as
[Cornflower.Themes.Wp81](https://www.nuget.org/packages/Cornflower.Themes.Wp81), or your own templates. Most apps want
[Cornflower](https://www.nuget.org/packages/Cornflower), which brings in both.

## Install

```sh
dotnet add package Cornflower.Controls --prerelease
```

The icons are [Lucide](https://lucide.dev/)'s (ISC; the ones Lucide took from Feather, MIT), packed with their licence.

Targets .NET 8, 9, 10 and 11, and Avalonia 12. .NET 8 and 9 are out of support, and a later release will drop them.

## Status

**Alpha.** APIs and looks will change between releases, without notice, until 1.0.

## Links

- Source, issues and the full documentation: https://github.com/wdcossey/Cornflower
- Licence: see the package's licence expression; the repository has the full texts.

Cornflower is an independent implementation for AvaloniaUI. It is not affiliated with or endorsed by Microsoft or the
AvaloniaUI team.
