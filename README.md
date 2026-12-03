# Cornflower

[![CI](https://github.com/wdcossey/Cornflower/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/wdcossey/Cornflower/actions/workflows/ci.yml)
[![.NET 8 | 9 | 10 | 11](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-512BD4)](https://dotnet.microsoft.com/download/dotnet)
[![Avalonia 12](https://img.shields.io/badge/Avalonia-12.1-8B44AC)](https://avaloniaui.net/)
[![Licence: Apache-2.0](https://img.shields.io/badge/licence-Apache--2.0-blue)](LICENSE)
<!-- Shown once the first release is on nuget.org (docs/RELEASING.md, "After the first release"):
[![NuGet](https://img.shields.io/nuget/vpre/Cornflower)](https://www.nuget.org/packages/Cornflower)
-->

A faithful reproduction of the Windows Phone design languages for
[AvaloniaUI](https://avaloniaui.net/), mobile first. The first era is Windows Phone 8.1.

<p>
<img src="docs/preview/dark__pivot.png" width="250" alt="Pivot, dark">
<img src="docs/preview/light__contentdialog__dialog.png" width="250" alt="ContentDialog, light">
<img src="docs/preview/dark__theme.png" width="250" alt="The accent and the 20 named accents">
</p>

More in [PREVIEW.md](PREVIEW.md).

## Status

In progress, and not yet published: the first package, `0.0.1-alpha`, waits on [#232](https://github.com/wdcossey/Cornflower/issues/232)
([releasing](docs/RELEASING.md)).

What the statuses mean:
- **Done**: the control is measured against the Windows Phone 8.1 emulator, and it has been run on a real phone
  (a Pixel 8).
- **Done, plain**: the control is Cornflower's own design, for a control the phone never had
  ([ADR 0007](docs/decisions/0007-plain-themes.md)). It isn't measured, and its look has been checked on a phone unless
  the notes say otherwise.
- **Fixing**: done, with a fix under way that the notes name.
- **Not started**: on the roadmap, with no work yet.
- In the notes, an Avalonia type is the control Cornflower themes for the phone's one. Where the phone's control has
  no Avalonia counterpart, Cornflower adds its own.

Every sample page also opens in the desktop window (`tools/real-window/drive.ps1`). Motion is configurable through
`CornflowerConfig` (off, or faster or slower, overall or by area), and faithful by default. Each control's README
under [`docs/controls/`](docs/controls/) has its own `Status:` line; the [roadmap](docs/ROADMAP.md) has the rest.

| Component | Status | Notes |
|---|---|---|
| Text styles (the type ramp) | Done | `TextBlock` themes |
| Button | Done |  |
| HyperlinkButton | Done |  |
| RepeatButton, ToggleButton | Done |  |
| CheckBox | Done |  |
| RadioButton | Done |  |
| ToggleSwitch | Done |  |
| Slider | Done |  |
| ProgressBar | Done |  |
| ProgressRing | Done | Cornflower's own control |
| TextBox | Done |  |
| PasswordBox | Done | A `TextBox` with the `PasswordBox` theme |
| ScrollViewer, ScrollBar, Thumb | Done | The scroll physics are Avalonia's (a recorded deviation); [#129](https://github.com/wdcossey/Cornflower/issues/129) would make them a part class |
| ContentControl | Done |  |
| App bar (CommandBar, AppBarButton, AppBarToggleButton, AppBarSeparator) | Done | `CommandBar` and its items |
| ListView, ListViewItem | Done | `ListBox` and `ListBoxItem` |
| Item click (`IsItemClickEnabled`, `ItemClick`) | Done | On any `ListBox`, through `ListBoxOptions` |
| Page, Frame and the page transitions | Done | `ContentPage` and `NavigationPage` |
| Pivot | Done | Cornflower's own control |
| Hub | Done | Cornflower's own control |
| Flyout | Done |  |
| MenuFlyout | Done |  |
| ListPickerFlyout, PickerFlyout | Done | Cornflower's own controls |
| LoopingSelector (the pickers' wheel) | Done | `DateTimePickerPanel` |
| ComboBox | Done |  |
| DatePicker, TimePicker | Done |  |
| DatePickerFlyout, TimePickerFlyout | Done | Cornflower's own controls |
| ContentDialog | Done | Cornflower's own control |
| AutoSuggestBox | Done | `AutoCompleteBox` |
| The keyboard's pan (the page moves up so the focused box shows) | Fixing | [#232](https://github.com/wdcossey/Cornflower/issues/232): a rotation with the keyboard up can leave the box hidden (blocks the alpha); [#302](https://github.com/wdcossey/Cornflower/issues/302) follows it |
| ListBox (8.1) | Done | `ListBox` with the `Wp81ListBoxTheme` theme |
| GridView | Done | `ListBox` with the `Wp81GridViewTheme` theme |
| Grouped lists (ListViewHeaderItem, GridViewHeaderItem) | Done | Through `ListBoxOptions`; [#222](https://github.com/wdcossey/Cornflower/issues/222): `SelectedIndex` counts the headers |
| FlipView | Done | `Carousel` |
| SemanticZoom | Done | Cornflower's own control |
| Text selection grippers | Not started | [#245](https://github.com/wdcossey/Cornflower/issues/245) |
| RichEditBox, RichTextBlock | Not started | Later, or out |
| LucideIcon | Done | Cornflower's own: Lucide's icons by name; not a phone control |
| Plain: `Window`, `EmbeddableControlRoot`, `PopupRoot`, `OverlayPopupHost`, `ItemsControl`, `Separator` | Done, plain | Batch 1 |
| Plain: `DropDownButton`, `SplitButton`, `ButtonSpinner`, `NumericUpDown`, `GridSplitter` | Done, plain | Batch 2 |
| Plain: `Label`, `HeaderedContentControl`, `GroupBox`, `PathIcon`, `ToolTip`, `TransitioningContentControl` | Done, plain | Batch 3 |
| Plain: `MenuItem`, `ContextMenu`, `Menu` | Done, plain | Batch 4 |
| Plain: `TabItem`, `TabStripItem`, `TabStrip`, `TabControl`, `TabbedPage`, `CarouselPage` | Done, plain | Batch 5 |
| Plain: `Expander`, `TreeView`, `TreeViewItem`, `SplitView`, `DrawerPage` | Done, plain | Batch 6 |
| Plain: `CalendarDayButton`, `CalendarButton`, `CalendarItem`, `Calendar`, `CalendarDatePicker` | Done, plain | Batch 7 |
| Plain: `DataValidationErrors`, `NotificationCard`, `WindowNotificationManager`, `RefreshContainer`, `RefreshVisualizer`, `PipsPager` | Done, plain | Batch 8 |
| Plain: `TableViewCell`, `TableViewColumnHeader`, `TableViewRow`, `TableView` | Done, plain | Batch 9 |
| Plain: `DataGrid`, `DataGridRow`, `DataGridCell`, `DataGridColumnHeader`, `DataGridRowHeader`, `DataGridRowGroupHeader` | Done, plain | Batch 10, in `Cornflower.Themes.Wp81.DataGrid`; its look on a phone not yet checked; [#304](https://github.com/wdcossey/Cornflower/issues/304): a Hub round a grid pans on a row's tap |
| Plain: `ColorView`, `ColorPicker`, `ColorSpectrum`, `ColorSlider`, `ColorPreviewer` | Done, plain | Batch 11, in `Cornflower.Themes.Wp81.ColorPicker`; its look on a phone not yet checked |

## What "faithful" means here

- **Measured, not remembered.** Geometry, colour, states and motion come from the Windows Phone
  8.1 SDK's own templates and API metadata, and from captures of the emulator.
- **Avalonia's controls, themed.** Where Avalonia has a control of the same shape, Cornflower
  themes it. Where it has none (Pivot, Hub, ProgressRing, ContentDialog and others), Cornflower
  adds one, with the WinRT name.
- **Fonts and icons are substituted.** No Microsoft font or file ships.
- **The phone's by default; quicker if you ask.** Every motion runs at the phone's measured time unless an app sets
  `CornflowerConfig` ([ADR 0006](docs/decisions/0006-faithful-defaults-and-cornflowerconfig.md)): `Animated`,
  `MotionSpeed` (2 is twice as fast), a speed for each area (`PopupSpeed`, `PageSpeed`, `TiltSpeed`,
  `PivotAndHubSpeed`, `ControlSpeed`), and `Deviations`, the named departures from the phone, each off by default.
  Set them at start-up or at any time: each motion reads them as it starts. The sample starts at speed 2, and its
  theme page changes them.

## Packages

| Package | Contents |
|---|---|
| `Cornflower` | Everything: the one most apps want |
| `Cornflower.Controls` | Cornflower's own controls and behaviours, no visual opinion |
| `Cornflower.Themes.Wp81` | The Windows Phone 8.1 theme |
| `Cornflower.Themes.Wp81.DataGrid` | Plain themes for Avalonia's DataGrid, for an app that uses one: add `Wp81DataGridTheme` after `Wp81Theme` (not in `Cornflower`) |
| `Cornflower.Themes.Wp81.ColorPicker` | Plain themes for Avalonia's ColorPicker and its parts, for an app that picks colours: add `Wp81ColorPickerTheme` after `Wp81Theme` (not in `Cornflower`) |

Targets .NET 8, 9, 10 and 11, with Avalonia 12. .NET 8 and 9 are out of support, and a later release will drop them.

## Starting an app

[`samples/Cornflower.Starter`](samples/Cornflower.Starter) is a small 8.1 style app to copy and build on: a to-do
list as a Pivot app, with a task page, an app bar, and a settings page for the theme, the accent colour and motion,
kept between starts. It runs on desktop and Android; its README says how to make it yours.

## Building

```sh
dotnet build Cornflower.sln
dotnet test  Cornflower.sln
```

### What a contributor runs

- **`dotnet test` is the gate**, on any OS, with .NET SDK 11 (which `global.json` pins, for the libraries' `net11.0`),
  the .NET 10 runtime (the tests and tools run on it; SDK 10 brings it) and git, and nothing else: every
  control is checked headless against the reference's measurements, and CI runs the same suite on every pull request.
- **PowerShell** (`pwsh`, free on Windows, macOS and Linux:
  [`tools/README.md`](tools/README.md#powershell) says how to install it) runs the device run, which needs 7.4 or
  later, the real window, which also runs in Windows PowerShell 5.1, and their self-tests. Building and testing the
  source doesn't need it. Each moves to C# when it is next reworked
  ([ADR 0008](docs/decisions/0008-tool-languages.md)).
- **The real window** (`tools/real-window/drive.ps1`) runs on a Windows PC with a display, and on Windows only for now.
- **The device run** (`tools/android/run.ps1`) runs on any OS with `pwsh`, the .NET SDK's `android` workload and
  `adb`. An Android emulator is fine for layout and a smoke run; a real phone is preferred, as only real hardware
  gives real timings.
- **The reference tools** (`tools/refapp`, `tools/motion` but its `selftest.py`, which anyone can run,
  `tools/tokens`, `tools/fonts`, `tools/winrt-api`'s checklists, `tools/guard`) need the Windows Phone 8.1 emulator and the maintainer's reference files, which never
  enter this repository. They are here as the record of how each measurement was made; a contributor doesn't need them.

See [`tools/README.md`](tools/README.md) for each tool.

## Attribution

Cornflower reproduces the visual design of Microsoft's Windows Phone. It is an independent
implementation for the AvaloniaUI ecosystem and is not affiliated with or endorsed by Microsoft
or the AvaloniaUI team. Windows Phone is a trademark of Microsoft.

## Licence

Apache License 2.0; see [LICENSE](LICENSE). The Windows Phone 8.1 theme package bundles the
Selawik fonts under the SIL Open Font License 1.1
([`OFL.txt`](src/Cornflower.Themes.Wp81/Fonts/OFL.txt)), so its licence is
`Apache-2.0 AND OFL-1.1`.
