# Release runbook

Reusable checklist for publishing new **Enigma.Logging** versions to NuGet. The solution has **three
packable libraries**, and they **publish together at the same version** under a single tag:

| Package | Project | Directory |
|---|---|---|
| `Enigma.Logging.Abstractions` | `src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj` | `src/Enigma.Logging.Abstractions/` |
| `Enigma.Logging.NLog` | `src/Enigma.Logging.NLog/Enigma.Logging.NLog.csproj` | `src/Enigma.Logging.NLog/` |
| `Enigma.Logging.Serilog` | `src/Enigma.Logging.Serilog/Enigma.Logging.Serilog.csproj` | `src/Enigma.Logging.Serilog/` |

Test projects under `tests/` are never published.

Replace `X.Y.Z` with the version being released (e.g. `1.1.0`) throughout. The version lives in each
library csproj's `<Version>` — keep all three in step.

## 1. Pre-release checks

Run from the repository root, on the branch that will be merged:

- [ ] `<Version>X.Y.Z</Version>` set in **all three** library csprojs.
- [ ] `RELEASENOTES.md` has an `## Enigma.Logging.<pkg> vX.Y.Z Release Notes` section for **each** of
      the three packages, including the `Microsoft.Extensions.Logging` floor note for the NLog and
      Serilog adapters.
- [ ] `<PackageReleaseNotes>` in each library csproj summarizes that package's release and points to
      `RELEASENOTES.md`.
- [ ] The "what's new" callout in each of the four READMEs (root + one per package) reflects `X.Y`.
      The NuGet version badges track the published version on their own — no per-release edit.
- [ ] Packed-README links still resolve: `LICENSE.md` relative (it is packed alongside the README);
      `RELEASENOTES.md`, the root README, and sibling readmes as absolute
      `https://github.com/josueclement/Enigma.Logging/…` URLs (nuget.org cannot resolve relative
      links to unpacked files).
- [ ] `<TargetFrameworks>` reflect the `net8.0` + `net10.0` policy with `netstandard2.0` preserved;
      any change was proposed/confirmed and logged in `RELEASENOTES.md` *Compatibility*.
- [ ] No direct `Microsoft.Extensions.Logging(.Abstractions)` pin leaked into a library — MEL
      resolves transitively from the provider integration packages. A stray pin surfaces as NU1605 /
      NU1608, which `TreatWarningsAsErrors` turns into a build failure.
- [ ] Clean, warning-free build across all TFMs:
      ```bash
      dotnet build Enigma.Logging.slnx -c Release
      ```
- [ ] Full test suite green:
      ```bash
      dotnet test --solution Enigma.Logging.slnx -c Release
      # The MTP-native xUnit v3 runner requires --solution.
      # If the test apphost can't find the runtime, prefix: DOTNET_ROOT=~/.dotnet
      ```
- [ ] README samples verified against the built version.

## 2. Merge to the default branch

Merge the release branch into the default (published) branch — `main` — via a pull request (or
fast-forward), then check it out locally:

```bash
git switch main
git pull
```

## 3. Tag the release

All three packages ship under **one shared tag**. Match the repo's existing tag convention — run
`git tag` to see how prior releases were tagged (bare `X.Y.Z` vs. `vX.Y.Z`). This repo uses **bare
`X.Y.Z`**. Tag the merge commit and push the tag:

```bash
git tag X.Y.Z
git push origin X.Y.Z
```

## 4. Pack

`GeneratePackageOnBuild` is **off** for all three libraries, so no `.nupkg` is produced on an ordinary
build — pack each one explicitly in Release:

```bash
dotnet pack src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj -c Release -o ./artifacts
dotnet pack src/Enigma.Logging.NLog/Enigma.Logging.NLog.csproj                 -c Release -o ./artifacts
dotnet pack src/Enigma.Logging.Serilog/Enigma.Logging.Serilog.csproj           -c Release -o ./artifacts
```

This writes six files into `./artifacts/` (git-ignored): one `.nupkg` and one `.snupkg` per package.
Confirm the version in each filename matches the tag, and (optionally) inspect the package contents —
each should bundle `README.md` and `LICENSE.md` at the package root and declare the expected
dependency floors.

## 5. Push to NuGet

Publish with a NuGet API key that has push rights for the three package ids. **Push
`Enigma.Logging.Abstractions` first** — the two adapters depend on it, so it must be indexed before
they are:

```bash
dotnet nuget push ./artifacts/Enigma.Logging.Abstractions.X.Y.Z.nupkg \
  --api-key <NUGET_API_KEY> \
  --source https://api.nuget.org/v3/index.json

dotnet nuget push ./artifacts/Enigma.Logging.NLog.X.Y.Z.nupkg \
  --api-key <NUGET_API_KEY> \
  --source https://api.nuget.org/v3/index.json

dotnet nuget push ./artifacts/Enigma.Logging.Serilog.X.Y.Z.nupkg \
  --api-key <NUGET_API_KEY> \
  --source https://api.nuget.org/v3/index.json
```

`dotnet pack` also emits a `.snupkg` symbols package alongside each `.nupkg`; pushing the `.nupkg`
uploads the matching symbols automatically. The API key is a secret — never commit or echo it.

## 6. Post-publish verification

Repeat for each of the three package ids:

- [ ] The package page shows the new version (indexing can take a few minutes):
      - <https://www.nuget.org/packages/Enigma.Logging.Abstractions>
      - <https://www.nuget.org/packages/Enigma.Logging.NLog>
      - <https://www.nuget.org/packages/Enigma.Logging.Serilog>
- [ ] Each README NuGet badge resolves to `X.Y.Z` (shields.io caches briefly).
- [ ] A scratch project can restore the new versions:
      ```bash
      dotnet add package Enigma.Logging.Abstractions --version X.Y.Z
      dotnet add package Enigma.Logging.NLog         --version X.Y.Z
      dotnet add package Enigma.Logging.Serilog      --version X.Y.Z
      ```
- [ ] The adapters' package pages show the expected dependency groups — `Enigma.Logging.Abstractions
      X.Y.Z` plus the provider packages, with no direct `Microsoft.Extensions.Logging` pin.
- [ ] The GitHub release/tag `X.Y.Z` is present and its notes match `RELEASENOTES.md`.
