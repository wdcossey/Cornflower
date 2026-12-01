# ADR 0008 — Tool languages

**Date:** 2026-11-30 · **Status:** Accepted 2026-11-30 by the maintainer, on the recommendation below.

## Context

`tools/` is written in four languages: C# (`lucide`, `winrt-api`, the reference app), PowerShell 7 (`real-window`,
`android`, `refapp/run.ps1`), Windows PowerShell (the reference VM's own scripts: `collect-vm.ps1`, `setres.ps1`,
`refapp/vm/`), Python (`motion`, `tokens`, `refapp`'s readers) and Node
(`fonts`, `guard`, `breakage`). The rule until now was only that a tool runs on any OS: PowerShell 7, Node or Python,
no Windows-only paths. That allows the mix; it doesn't reduce it.

What a contributor meets is smaller than four runtimes. Most of the Python and Node tools need the reference setup
(the Windows Phone 8.1 emulator and the files pulled from it), which only the maintainer has
([`tools/README.md`](../../tools/README.md), "Who can run it"). But `dotnet test` starts `pwsh` (`RealWindowTests` runs
`tools/real-window/selftest.ps1`), so today a contributor needs .NET and PowerShell 7 to run the gate.

## Decision

**The aim: a contributor needs only .NET. A contributor's tools move there as they are reworked, not in a rewrite; the
reference tools stay.**

1. **`dotnet test` needs nothing but .NET.** What a test checks of a script it checks in C#; a script's own self-test
   runs in CI's `tools` job, which has every runtime. Done in #275.
2. **A new tool is C#.** .NET 10 runs a single `.cs` file (`dotnet run tool.cs`), so a one-file tool needs no project; CI's `tools` job builds each such
   file (`dotnet build <file>.cs`), as a tool outside the solution is otherwise never compiled.
   A tool that runs on the reference VM is the exception: it is in what the VM has (Windows PowerShell or MSBuild 14).
3. **A contributor's tool written in another language moves to C# when it is next reworked**, not before:
   `tools/android/run.ps1`, `tools/breakage/run.js`. `tools/real-window/drive.ps1` is left as it is: a cross-platform
   driver is planned to replace it.
4. **The reference tools stay as they are.** `tools/motion`'s fits are quoted by ADR 0005 and the tools' READMEs, as
   checked against the phone; porting them could move those numbers for no one's benefit. One moves only if it has to
   change anyway, and its port reproduces the numbers it printed.

Moved so far: `tools/breakage/run.js` to `run.cs` (#279), and `tools/guard/hash-reference.js` to `hash-reference.cs`
(#289), a reference tool moved at the maintainer's pick, its port writing the same list byte for byte but the tool's
name in its header.

## Consequences

- Since #275, a contributor installs the .NET SDK (and has git, from the clone) and nothing else to run the gate.
  PowerShell 7 stays needed for `drive.ps1` and `android/run.ps1` (with the `android` workload) until they move.
- CI's `tools` job keeps PowerShell, Python and Node, as the reference tools stay in them.
- Python and Node remain in the repo for as long as the reference tools need them, which may be for good.
