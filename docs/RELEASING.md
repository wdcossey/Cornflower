# Releasing

How Cornflower's packages are versioned, built and checked. Nothing here publishes a package.

## The packages

Five libraries pack, and nothing else:

| Package | Depends on |
|---|---|
| `Cornflower` | `Cornflower.Controls` and `Cornflower.Themes.Wp81`, each at exactly its own version. No code of its own |
| `Cornflower.Controls` | Avalonia |
| `Cornflower.Themes.Wp81` | `Cornflower.Controls` at exactly its own version, and Avalonia |
| `Cornflower.Themes.Wp81.DataGrid` | `Cornflower.Themes.Wp81` at exactly its own version, Avalonia and `Avalonia.Controls.DataGrid` |
| `Cornflower.Themes.Wp81.ColorPicker` | `Cornflower.Themes.Wp81` at exactly its own version, Avalonia and `Avalonia.Controls.ColorPicker` |

A project packs only if its csproj says `IsPackable` true: `Directory.Build.props` makes false the default, so no tool,
sample or test becomes a package.

Each package has:

- its licence expression (`Apache-2.0`; `Cornflower.Controls` `Apache-2.0 AND ISC AND MIT`, for the Lucide icons, with
  their licence in `icons/Lucide/`; `Cornflower.Themes.Wp81` `Apache-2.0 AND OFL-1.1`, for Selawik, with its licence in
  `fonts/Selawik/`);
- its page on nuget.org, the `README.md` beside its csproj (`Directory.Build.targets` packs it). Links in it are
  absolute: a relative link or image breaks on nuget.org;
- a symbols package (`.snupkg`) beside it, whose pdbs have SourceLink to this repository on GitHub (the .NET SDK's own),
  with the sources Git doesn't track (the generated ones) embedded, and, on CI, deterministic paths
  (`ContinuousIntegrationBuild`, when `GITHUB_ACTIONS` is `true`).

No package has an icon yet: adding one is a `PackageIcon` line in `Directory.Build.props` and the image packed beside the
README.

## One version, in lock step

All five packages share one version, set in `Directory.Build.props` and nowhere else. For the first alpha:

```xml
<VersionPrefix>0.0.1</VersionPrefix>
<VersionSuffix>alpha</VersionSuffix>
```

A plain `dotnet pack` joins them with a dash: `0.0.1-alpha`. A release changes these two lines and nothing else; an
empty `VersionSuffix` gives a release without a suffix. Keep them literal and unconditional: the CI check reads them
from the file.

A Cornflower package depends on **exactly** its own version of the others (`[0.0.1-alpha]` for the first alpha), not on that version or
later. `Cornflower.Themes.Wp81` uses `Cornflower.Controls`' internals (CLAUDE.md, rule 7), so an app that mixed two
versions could break at run time. A `ProjectReference` packs as "this version or later"; the
`CornflowerExactProjectReferenceVersions` target in `Directory.Build.targets` makes it exact. Avalonia and the other
packages from elsewhere stay "this version or later".

## The versioning path

`0.0.1-alpha` first, then on through alphas to `0.1.0-beta`, then `1.0.0-rc`, then `1.0.0`.

Later alphas can be numbered either way, as SemVer orders them: `0.0.1-alpha` < `0.0.1-alpha.2` < `0.0.2-alpha`. A
pre-release suffix is compared part by part between the dots, numbers as numbers, so `alpha.10` comes after `alpha.9`,
but `alpha10` comes before `alpha9`: number with a dot.

## What CI checks

The `build-test` job packs the solution in Release from its build and runs `tools/pack/check-packages.cs`, which fails
unless:

- exactly the five `.nupkg`s and the five `.snupkg`s come out, nothing else;
- each has the version `Directory.Build.props` gives;
- each has its licence expression and the licence files it carries, a README, a description, and the repository and
  commit it was built from;
- each Cornflower dependency is an exact range at that version, and each package depends on just the Cornflower
  packages in the table above;
- each symbols package has the assembly's portable pdb, with SourceLink to the repository at the commit the nuspec
  names. SourceLink maps to the clone's `origin`, so CI passes `--repository "$GITHUB_REPOSITORY"` and a fork's CI
  passes too; the nuspec's repository is this one's in any clone, from `Directory.Build.props`.

The packages are kept as the run's `packages` artifact for five days. To try one, download it and add its folder as a
NuGet source: `dotnet nuget add source <folder> --name cornflower-local`.

The `tools` job runs the check's `--self-test`, on fake packages it makes, good and broken one way at a time.

## Packing locally

```sh
rm -rf artifacts/packages
dotnet pack Cornflower.sln --configuration Release --output artifacts/packages
dotnet run tools/pack/check-packages.cs -- artifacts/packages Directory.Build.props
```

Empty the folder first: the check fails on any package but the five at the current version, an earlier pack's too. In a
fork's clone, add `--repository <owner>/<name>` (the fork's), which its SourceLink maps to. `artifacts/` is ignored by
Git. Locally the SourceLink points at the commit checked out, which GitHub has only once it
is pushed.

## Publishing

Not set up yet: how, when and with what credential packages go to nuget.org is the maintainer's decision. Until then no
workflow, tag or key publishes anything.
