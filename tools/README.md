# tools

| Path | What it does | Runs on | Who can run it |
|---|---|---|---|
| [`refapp/`](refapp/README.md) | The Windows Phone 8.1 reference app. `run.ps1` builds it on the reference VM, runs it in the emulator and pulls every capture back; `-Probe` runs a probe that logs values every frame (the tilt, the pages and the turnstile, scrolling, a list's press and its check mode, Pivot's and Hub's headers, Pivot's wide headers and two items, the Hub's background image and loop, the page's app bar under touches), `-Record` records the display, `-Native` reads what the phone computes (the visible bounds, the page's app bar, `TemplateSettings`) | Anywhere with `pwsh` and OpenSSH, driving the VM over SSH; its `vm/` scripts run on the VM | The maintainer: the reference setup |
| [`android/`](android/README.md) | The device run: builds the Android sample, installs and starts it on the phone over ADB, and pulls back a frame, the start time, the display's refresh rate and what the device reported; `selftest.ps1` checks its readers without a phone | Anywhere with `pwsh`, the .NET SDK's `android` workload and `adb`, with the phone on USB or wireless debugging | Anyone with an Android device: a real phone preferred, as only it gives real timings; an emulator for layout and a smoke run |
| [`real-window/`](real-window/README.md) | `drive.ps1`: opens the desktop sample's real window, opens every page with a real click and saves a frame of it, checks its size, Back, Alt+Left and resizing, and drives the ToggleSwitch, Slider and RepeatButton by touch, mouse and wheel; `selftest.ps1` checks it without a window | `drive.ps1`: Windows only, with a display; it takes the cursor for a few seconds a page. `selftest.ps1` runs anywhere | Anyone with a Windows PC (`drive.ps1`); anyone (`selftest.ps1`) |
| [`winrt-api/`](winrt-api/Program.cs) | `types`: lists the XAML control types in a `Windows.winmd`, and which have a default style in a `generic.xaml`. `checklist <Type>`: one control's spec as a Markdown checklist, from the `.winmd`, `generic.xaml` and `themeresources.xaml`, beside Avalonia's control ([PROCESS.md](../docs/PROCESS.md) §1). `enum <Type>`: an enum's members and values | Anywhere with the .NET SDK, with the SDK files | The maintainer: the reference setup |
| [`lucide/`](lucide/Program.cs) | `generate`: the Lucide icons for `Cornflower.Controls`, from the release pinned in `pin.json`, checked by SHA-256, so the same pin gives the same files. `pin <version>` bumps the pin. `symbols.tsv` maps WinRT's `Symbol` values to Lucide icons | Anywhere with the .NET SDK and the network (or the release's files, with `--zip` and `--licence`) | Anyone |
| [`motion/`](motion/README.md) | Measures the reference app's motion runs, from a run's recording or probe log: the camera, the tilt and its release, the turnstile and its forward start, the slide and continuum, the ToggleSwitch, the popups, the ProgressRing, the ScrollViewer's inertia, squash and indicator, a list item's press and its check box, Pivot's and Hub's headers and the Hub's background and loop, the page's app bar opening and closing (`appbar.py`). `selftest.py` checks the fits on synthetic data | Anywhere with Python 3 (standard library); `decode.py` also needs `ffmpeg`. With the runs, outside the repo | The maintainer: the reference setup (`selftest.py`: anyone) |
| [`breakage/run.cs`](../docs/performance/README.md#breakage-runs) | Breaks each behaviour in a list (JSON) on its own, in a fresh clone, and checks that a test goes red; `--self-test` checks what a timeout kills, on real processes | Anywhere with the .NET SDK and git (`dotnet run tools/breakage/run.cs`) | Anyone |
| [`fonts/`](fonts/README.md) | Compares font metrics, weight by weight | Anywhere with Node | The maintainer: the reference setup |
| [`tokens/`](tokens/README.md) | Writes the 8.1 theme's token files and the token tests' expected values from the SDK, and cross-checks the SDK's values against a reference app run | Anywhere with Python 3, with the SDK files and a capture | The maintainer: the reference setup |
| `guard/hash-reference.cs` | Writes the hashes of the pulled Microsoft files for the repository guard test (`tests/Cornflower.Tests/Repository/`), reading the reference folder only. Run it whenever more files are pulled: `dotnet run tools/guard/hash-reference.cs -- <reference folder> tests/Cornflower.Tests/Repository/microsoft-sha256.txt` (it writes the file itself, and refuses one inside the reference folder). `--self-test` checks it on a folder it makes, and its text form on `text-form-cases.json`, which the guard test shares | Anywhere with the .NET SDK, with the reference folder (`--self-test`: anywhere) | The maintainer: the reference setup (`--self-test`: anyone) |
| `pack/check-packages.cs` | Checks the packages `dotnet pack Cornflower.sln` writes: exactly the five libraries' packages and symbols packages, each at `Directory.Build.props`' version, with its licence, README, an assembly, dependency group and SourceLinked pdb for each of `CornflowerLibraryFrameworks` and none for another framework, and each Cornflower dependency at exactly that version ([RELEASING.md](../docs/RELEASING.md)): `dotnet run tools/pack/check-packages.cs -- artifacts/packages Directory.Build.props`, on a folder holding only that pack's packages; in a fork's clone, add `--repository <owner>/<name>`, as SourceLink maps to the clone's origin. `--tag v<version>` (the release workflow's) also checks the tag is `v` and the version and that every package's release notes link to that release (without it, a package with release notes fails); `--version Directory.Build.props` prints the version, normalised. `--self-test` checks it on fake packages it makes | Anywhere with the .NET SDK | Anyone |
| `collect-vm.ps1` | Inventories a reference VM's SDK files, and with `-CopyReferenceFiles` copies them out | The VM (Windows only). Its output is Microsoft's files: keep it outside every repository | The maintainer: the reference setup |
| `setres.ps1` | Sets the VM's desktop resolution (`-W 2560 -H 1440`) | The VM (Windows only) | The maintainer: the reference setup |

"The reference setup" is the Windows Phone 8.1 emulator and the reference files pulled from it and the SDK, which
only the maintainer has: those tools are here as the record of how each measurement was made. A contributor needs
none of them; `dotnet test` is the gate ([README](../README.md#what-a-contributor-runs)).

A new tool is C#; a contributor's tools move to C# as they are reworked, and the reference tools stay as they are
([ADR 0008](../docs/decisions/0008-tool-languages.md)).

None of these read Microsoft's files from the repository, because none are in it. They read them
from where they are kept, outside it, named on the command line. The one default is where
`refapp/run.ps1` puts its runs: `-Out`, or else `$CORNFLOWER_REFERENCE/refapp`, or else, on Windows
only, `R:\cornflower-reference\refapp`.

## PowerShell

The scripts are PowerShell 7 (`pwsh`), run as `pwsh -NoProfile -File tools/<tool>/<script>.ps1`
(`-NoProfile`, so that nothing in a profile changes a run); `android/` and `refapp/run.ps1` need 7.4
or later. Install it from
[Microsoft's instructions](https://learn.microsoft.com/powershell/scripting/install/installing-powershell)
(on Windows `winget install Microsoft.PowerShell`, on macOS `brew install --cask powershell`, on Linux
the distribution's package from Microsoft's repository). Windows PowerShell 5.1 isn't supported, except
by `real-window/drive.ps1`, which runs under both. The scripts in `refapp/vm/`, `collect-vm.ps1` and
`setres.ps1` run on the reference VM, in its own Windows PowerShell.

`python` in the tools' READMEs is Python 3: where the command is `python3`, as on most Linux and
macOS systems, use that. CI parses every script with `pwsh`, compiles the Python tools, checks the
Node tools' syntax, builds the one-file C# tools and runs their `--self-test`s (`breakage/run.cs`,
`guard/hash-reference.cs`, `pack/check-packages.cs`), and runs `motion/selftest.py`, `real-window/selftest.ps1` and `android/selftest.ps1`, on Linux (`tools` in
`.github/workflows/ci.yml`). The test suite needs none of them: `RealWindowTests` checks what it needs of
`real-window/drive.ps1` in C#, reading the script as text ([ADR 0008](../docs/decisions/0008-tool-languages.md), #275).
