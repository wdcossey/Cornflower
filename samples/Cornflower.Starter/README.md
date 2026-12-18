# Cornflower Starter

A small Windows Phone 8.1 style app, written the way an app developer would write one, to copy and build on. Where
[the sample](../Cornflower.Sample) is a catalogue of every control, this is one app: a to-do list in the shape of an
8.1 Pivot app.

- **The main page** is a Pivot with the app's name as its title and two lists, *to do* and *done*. Tap a task to open
  it; hold it for a menu (*mark as done*, *delete*). The app bar adds a task, or *select* puts the list in its check
  mode, to delete several, locking the Pivot until Back. Its menu opens *settings* and *about*.
- **The task page** has a title, notes, a due date and a *done* box. *save* keeps the changes; Back leaves it as it
  was.
- **The settings page** changes the theme (dark, light or the device's), the accent colour (the app's own, cornflower blue, then the phone's twenty, in
  its full-screen picker), whether Cornflower animates, and whether deleting asks first. Each change takes effect at
  once and is kept for the next start.
- **The about page** shows the app's version and links to Cornflower.

## Running it

```sh
# Desktop, in a phone-sized window (Esc is Back):
dotnet run --project samples/Cornflower.Starter.Desktop

# Android, with the .NET SDK's android workload, on a phone or emulator adb can see:
dotnet build samples/Cornflower.Starter.Android -t:Run
```

## Where things are

| Path | What it is |
|---|---|
| `App.axaml` | The themes: `SimpleTheme` then `Wp81Theme` |
| `App.axaml.cs` | Start-up: reads the settings and tasks, puts the settings on the app, shows the `Shell` in a window or as a phone's view |
| `Models/` | What is saved: `TaskItem` and `AppSettings` |
| `Services/Storage.cs` | Saves them as JSON in the platform's local app data, with source-generated serialisation, which a trimmed Android build needs. It never loses what was saved: a bad value takes its default and the rest are kept, with the file as it was copied aside first; a file it can't open is never saved over |
| `Services/Appearance.cs` | Puts the theme, the accent and the motion setting on the app |
| `Services/IShell.cs` | What the view models ask of the frame (show a page, go back, confirm), so they know no page |
| `ViewModels/` | One per page, on a small `ObservableObject`; the pages bind to their methods as commands |
| `Views/Shell.cs` | The frame: a `NavigationPage` (the phone's Frame, with its turnstile) in a `PageNavigationHost` (which takes the Back button), and the pages made with their view models |
| `Views/StarterPage.cs` | Every page's base |
| `Views/PageHeader.axaml` | The 8.1 page's title panel: the app's name small, the page's title large |

## Making it yours

1. Copy `Cornflower.Starter`, `Cornflower.Starter.Desktop` and `Cornflower.Starter.Android` out of this repository.
2. In `Cornflower.Starter.csproj`, replace the `ProjectReference` to `Cornflower.Themes.Wp81` with a `PackageReference`
   to the `Cornflower` package, and give every `PackageReference` a version (this repository keeps them in
   `Directory.Packages.props`).
3. Rename the namespace, `App.Title`, the Android head's `ApplicationId` and its activity's `Name`, and the folder
   `Storage.DefaultFolder` saves to.

## Things worth knowing

- **A page of your own needs the theme's look named for it.** Avalonia gives a subclass no theme of its own, so a
  `ContentPage` subclass would draw nothing; `StarterPage` returns `ContentPage` as its `StyleKeyOverride`. The same
  goes for any control you subclass.
- **The accent is one resource.** Every accent brush in Wp81Theme follows `SystemColorControlAccentColor` in
  `Application.Resources`, so setting it once changes the whole app, both themes, at once. The twenty named accents are
  the theme's own `CornflowerAccent<Name>Color` resources; the app's own, `Accents.Own`, is cornflower blue, the
  default here, where the phone's is Cobalt. Make it your brand's colour.
- **The theme is the app's `RequestedThemeVariant`**: `Default` follows the device.
- **A save file the app can't read is kept, not replaced.** `Storage` reads what it can: a value it can't use (a theme
  your next version drops, a date that isn't one) takes its default, and a task that isn't one is left out, but first
  the file as it was is copied beside itself as `tasks.json.<UTC time>.bad`, then what was read is saved. A file that
  is there but won't open (locked, no access) gives the defaults and is never saved over in that run. Keep this if you
  change what is saved: an app that reads a file as empty and saves over it deletes the user's data.
- **Motion** is `CornflowerConfig`: `Animated` off makes every Cornflower motion jump to its end.
- **Back** is the platform's back request (`TopLevel.BackRequested`). The `PageNavigationHost` pops a page; a page can
  take it first, as the main page does to leave the check mode; Cornflower's popups take it before either.
