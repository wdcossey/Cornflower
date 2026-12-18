# Releasing

How Cornflower's packages are versioned, built, checked and published. Only a `v*` tag, approved by the maintainer,
publishes anything.

## The packages

Five libraries pack, and nothing else:

| Package | Depends on |
|---|---|
| `Cornflower` | `Cornflower.Controls` and `Cornflower.Themes.Wp81`, each at exactly its own version. No code of its own |
| `Cornflower.Controls` | Avalonia |
| `Cornflower.Themes.Wp81` | `Cornflower.Controls` at exactly its own version, and Avalonia |
| `Cornflower.Themes.Wp81.DataGrid` | `Cornflower.Themes.Wp81` at exactly its own version, Avalonia and `Avalonia.Controls.DataGrid` |
| `Cornflower.Themes.Wp81.ColorPicker` | `Cornflower.Themes.Wp81` at exactly its own version, Avalonia and `Avalonia.Controls.ColorPicker` |

Each package holds an assembly for each of `net8.0`, `net9.0`, `net10.0` and `net11.0` (`CornflowerLibraryFrameworks` in
`Directory.Build.props`, which every project under `src/` builds for), and lists its dependencies once for each. .NET 8
and 9 went out of support in November 2026; they stay while apps still on them can take Cornflower, and a later release
drops them, a minor version's change before `1.0.0`. Dropping one is that property's line in the build;
`tools/pack/check-packages.cs` reads it, so the check follows, and the docs that name the frameworks (the README's badge
and targets line, each package's README, this file and CLAUDE.md) change with it. The tests run on `net10.0` alone: the
other frameworks' assemblies are built from the same sources, with no warning, but not run. The SDK's warning about an out-of-support framework (NETSDK1138) is
off (`CheckEolTargetFramework`): SDK 11.0.100 doesn't give it for them yet, a later one will, and warnings are errors.

A project packs only if its csproj says `IsPackable` true: `Directory.Build.props` makes false the default, so no tool,
sample or test becomes a package.

Each package has:

- its licence expression (`Apache-2.0`; `Cornflower.Controls` `Apache-2.0 AND ISC AND MIT`, for the Lucide icons, with
  their licence in `icons/Lucide/`; `Cornflower.Themes.Wp81` `Apache-2.0 AND OFL-1.1`, for Selawik, with its licence in
  `fonts/Selawik/`);
- its page on nuget.org, the `README.md` beside its csproj (`Directory.Build.targets` packs it). Links in it are
  absolute: a relative link or image breaks on nuget.org;
- beside each assembly, its XML documentation file, so an app's IntelliSense shows the doc comments (#363). Every
  library writes one (`GenerateDocumentationFile`, in `Directory.Build.props`), so a public member with no doc comment,
  or a comment the compiler can't read or resolve, fails the build. The compiler writes every documented member, the
  internal ones too; `Cornflower` has no code, so its file is empty, as its assembly is;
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
- no package has release notes: only a release's pack sets them (below);
- each has an assembly, its XML documentation file and a dependency group for each of `CornflowerLibraryFrameworks`, and
  none for another framework;
- each symbols package has each of those assemblies' portable pdbs, and no other framework's, with SourceLink to the repository at the commit the nuspec
  names. SourceLink maps to the clone's `origin`, so CI passes `--repository "$GITHUB_REPOSITORY"` and a fork's CI
  passes too; the nuspec's repository is this one's in any clone, from `Directory.Build.props`.

The packages are kept as the run's `packages` artifact for five days. To try one, download it and add its folder as a
NuGet source: `dotnet nuget add source <folder> --name cornflower-local`.

The `tools` job runs the check's `--self-test`, on fake packages it makes, good and broken one way at a time.

## Packing locally

This needs .NET SDK 11, as `global.json` pins, and the .NET 10 runtime, which the check runs on (SDK 10 brings it).

```sh
rm -rf artifacts/packages
dotnet pack Cornflower.sln --configuration Release --output artifacts/packages
dotnet run tools/pack/check-packages.cs -- artifacts/packages Directory.Build.props
```

Empty the folder first: the check fails on any package but the five at the current version, an earlier pack's too. In a
fork's clone, add `--repository <owner>/<name>` (the fork's), which its SourceLink maps to. `artifacts/` is ignored by
Git. Locally the SourceLink points at the commit checked out, which GitHub has only once it
is pushed.

## Cutting a release

A release is a commit that sets the version, then a tag on it. `.github/workflows/release.yml` does the rest, once the
maintainer approves it.

1. **Set the version in a PR.** Change `VersionPrefix` and `VersionSuffix` in `Directory.Build.props` (for the second
   alpha, `0.0.1` and `alpha.2`) and nothing else; merge it once CI is green.
2. **Dry run, if you like** (below), on `main`.
3. **Tag the merge on `main` and push the tag.** The tag is `v` and the version exactly as the packages are named:
   `v0.0.1-alpha`, not `v0.0.1.0-alpha` or `0.0.1-alpha`. `dotnet run tools/pack/check-packages.cs -- --version
   Directory.Build.props` prints that version.

   ```sh
   git fetch origin
   git tag -a v0.0.1-alpha origin/main -m "Cornflower 0.0.1-alpha"
   git push origin v0.0.1-alpha
   ```

4. **Approve the run.** The tag starts the Release workflow. Once `pack` passes, `publish` waits for the `nuget`
   environment's reviewer: in the run, *Review deployments*, tick `nuget`, *Approve and deploy*. Nothing reaches
   nuget.org before that; *Reject* ends the run there.
5. `publish` pushes the packages and `release` makes the GitHub Release. nuget.org validates and indexes a new package
   before it can be installed, which can take a while.

If `pack` refuses the tag (not the version, not on `main`, or no protected `nuget` environment), nothing was
published: delete the tag (`git push origin :refs/tags/v0.0.1-alpha`, then `git tag -d v0.0.1-alpha`), fix what it
said, and tag again. Once
`publish` has pushed a version, that version is nuget.org's for good: it can be unlisted, never pushed again with other
contents. If a later step fails, **re-run the failed jobs** of the same run, which pushes the rest of the same packages:
`publish` skips a package nuget.org already serves with the same contents, pushing its symbols again in case they were
what failed, and `release` attaches the packages to a release an earlier try made. A package nuget.org has taken and not
yet listed (some minutes) refuses the push with a conflict: run the job again later. Never re-tag a version `publish`
has pushed any package of, and don't *Re-run all jobs* then: a second pack may have other contents, which `publish`
refuses.
Fix it and release the next version instead.

### After the first release

The README's NuGet badge is commented out until the first release is on nuget.org, as shields.io shows "not found"
before then. Once `Cornflower` can be installed from nuget.org, uncomment it in a PR. Its `vpre` form shows the newest
version, pre-releases included; after `1.0.0`, `v` shows the newest stable one.

## What the release workflow does

It runs on a `v*` tag, on GitHub-hosted runners, with only `actions/*` actions. Its token is read-only but in the
`release` job. A tag or ref reaches a script only through `env`, never written into it.

- **`pack`** checks out the tag with its history, and refuses a tag while the `nuget` environment is missing or has no
  required reviewer (it reads the environment through GitHub's API), and one that isn't `v` and `Directory.Build.props`'
  version (`check-packages.cs --version`) or whose commit isn't on `main`. Then the same gate as CI: restore, build and
  test in Release. It packs with each package's release notes (`PackageReleaseNotes`) the link to the tag's GitHub Release,
  `https://github.com/wdcossey/Cornflower/releases/tag/v<version>`, runs `check-packages.cs` with `--tag`, which also
  holds the tag to the version and every package's release notes to that link, and keeps the packages as the run's
  `packages` artifact.
- **`publish`** runs in the `nuget` environment, so it waits for the maintainer's approval. It holds no secret:
  nuget.org's [trusted publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) gives the approved
  job a key that lasts an hour, for GitHub's OIDC token. The swap is a `curl` in the job, not `NuGet/login`, as the
  workflows use `actions/*` only; only this job has `id-token: write`, for that token, and the key is masked in the log.
  It pushes the artifact's packages, not packed again, dependencies first; the `.snupkg` beside each goes to nuget.org's
  symbol server with it. nuget.org is the record of what has been pushed: a version it already serves is skipped if its
  contents are the package's (the signature nuget.org adds aside), its symbols pushed again, and fails the job otherwise.
- **`release`**, the only job with `contents: write`, makes the tag's GitHub Release with `gh release create
  --verify-tag --generate-notes` (the notes from the PRs merged since the last tag), marked `--prerelease` when the
  version has a suffix, with the ten packages attached.

## A dry run

Run the Release workflow by hand (*Actions*, *Release*, *Run workflow*, on a branch: `main`, or any other once the
workflow is on `main`). It is `pack` alone, as the tag `v` and the branch's version would be: the tests, the packages with
their release notes, the check, the artifact. `publish` and `release` are skipped, so nothing is approved, pushed or
released. On a branch that isn't on `main` it warns that a tag there would be refused, and it warns while the `nuget`
environment is missing or has no required reviewer.

## Setting up, once (the maintainer)

Nothing in the repository creates these, and no key is stored anywhere. Without the policy the workflow fails at
`publish`. Without the environment, or with one that has no required reviewer, it fails at `pack`, before the build: the
reviewer is all that stands between a tag and nuget.org, and GitHub makes an environment that a job names and doesn't
find, with no protection. A dry run warns of the same.

1. **The environment, on GitHub, first:** *Settings*, *Environments*, *New environment*, named `nuget`:
   - *Required reviewers*: yourself. Leave *Prevent self-review* off, as you push the tag you approve.
   - *Deployment branches and tags*: *Selected branches and tags*, one rule of type *Tag*, `v*`.
   - No secret.

   Before the policy below, so that there is never a policy with no reviewer in front of it.
2. **The policy, on nuget.org:** *Trusted Publishing*, a new policy for your account: GitHub Actions, repository owner
   `wdcossey`, repository `Cornflower`, workflow file `release.yml` (the file name alone), environment `nuget`. Its
   scopes must allow new packages as well as new versions, for the pattern `Cornflower*`: the first release creates the
   five.
3. `NUGET_USER` in `release.yml` is the nuget.org account that made the policy: its user name, not an email.
4. **Before the first tag, look at the policy's status.** nuget.org's docs say a new policy can start
   active for seven days only, until a publish gives it the repository's IDs; with no publish in that time it goes
   inactive, and `publish` fails with "nuget.org gave no key". The window can be started again on the policy's page.

**If the first release's push is refused.** The first release is this route's first run, and its key has to create
five IDs that don't exist yet. If `publish` gets its key and nuget.org still refuses the push, push that run's own
packages by hand, so that what is on nuget.org is what the run packed: download the run's `packages` artifact, make a
nuget.org API key with *Push new packages and package versions*, the glob pattern `Cornflower*` and a short expiry, and
push the five `.nupkg`s, dependencies first (`Cornflower.Controls`, `Cornflower.Themes.Wp81`, `Cornflower.Themes.Wp81.DataGrid`,
`Cornflower.Themes.Wp81.ColorPicker`, `Cornflower`), each with its `.snupkg` beside it:

```sh
dotnet nuget push Cornflower.Controls.0.0.1-alpha.nupkg --api-key <key> --source https://api.nuget.org/v3/index.json
```

Then, once nuget.org lists them (some minutes), *Re-run failed jobs*: `publish` finds each package there with the same
contents, and `release` makes the GitHub Release. Delete the key. Later versions of IDs that exist need none. A policy
still in its seven days may not count that re-run as its first publish, as it pushes only symbols nuget.org already
has: look at its status again before the next release.
