**Status:** DONE · Single-phase · Built on branch `feature/feature-0c65-release-prep` ·
Completion record: `docs/done/FEATURE-0C65.md`

# FEATURE-0C65 — Release preparation & NuGet publish runbook (v1.0.0 ×3)

## Objective

Bring all three `Enigma.Logging` packages to a publishable **1.0.0** and produce the release
collateral, then **print** (never run) the pack/tag/push runbook for the three packages that ship
together. This is the final phase of the solution: version confirmation, per-csproj
`<PackageReleaseNotes>`, `RELEASENOTES.md`, README badges/callouts, `docs/RELEASE.md`, and a
Release-config build/test/pack verification that yields **3 nupkg + 3 snupkg** with correct
metadata, embedded README, and LICENSE. Follows the `dotnet-release` skill: **in-repo edits only;
outward-facing commands are printed for the user to run.**

## Context

Per SPEC §0/§13, the three sibling packages all ship at **1.0.0**:

| PackageId | Source / predecessor | csproj (created by) |
|---|---|---|
| `Enigma.Logging.Abstractions` | new — shared `ILoggerHandle` | `src/Enigma.Logging.Abstractions/…csproj` (FEATURE-5C7B) |
| `Enigma.Logging.NLog` | supersedes `NLogLoggerBuilder` 2.0.0 | `src/Enigma.Logging.NLog/…csproj` (FEATURE-4AF5) |
| `Enigma.Logging.Serilog` | supersedes `SerilogLoggerBuilder` 1.0.0 | `src/Enigma.Logging.Serilog/…csproj` (FEATURE-3C3D) |

The three library `.csproj` files, the four READMEs (root + one per package), `LICENSE.md`, an
initial `RELEASENOTES.md`, and `CLAUDE.md` are all created by the **earlier** FEATURE items
(FEATURE-5A79 for the root docs and solution; FEATURE-5C7B/4AF5/3C3D for the packages and their
per-package READMEs, adapted from the snapshot READMEs `docs/reference/nlog/README.md` and
`docs/reference/serilog/README.md`). **This item finalizes them for release** — it does not
recreate them. Where a required release element is already present it is confirmed; where it is
absent (notably `<PackageReleaseNotes>`, which SPEC §11 explicitly defers here: *"PackageReleaseNotes
added in FEATURE-0C65"*) it is added.

There is **no new product code** in this item. Per the `dev-workflow` "no build/no test" clause,
Definition-of-Done criteria 1–2 are satisfied by a clean zero-warning Release build, a green test
run, and successful `dotnet pack` + inspection (stated explicitly in Acceptance).

## Scope

### In scope
- Confirm/normalize the three library csprojs' packaging metadata (version, packed README/LICENSE,
  docs generation, symbols, `GeneratePackageOnBuild` off). (SPEC §11)
- Add `<PackageReleaseNotes>` to each of the three library csprojs. (SPEC §11; `dotnet-release`)
- Finalize `RELEASENOTES.md` — one `## Enigma.Logging.<pkg> v1.0.0 Release Notes` section per
  package, with the MEL-floor Compatibility note for NLog and Serilog. (SPEC §7, §11)
- Finalize the four READMEs (root + three per-package): NuGet + License badges, "What's new in 1.0"
  callout, supported-TFMs line, cross-links. (SPEC §11; `dotnet-release`)
- Create `docs/RELEASE.md` from the `dotnet-release` runbook template, filled for the three packages.
- Verify Release build + test + pack are clean and produce valid nupkg/snupkg for each library.
- **Print** (do not run) the pack/tag/push runbook for the three packages. (`dotnet-release` —
  "Runbook — print, never run")

### Out of scope
- Any change to product source, public API, tests, or the SPEC-verified dependency pins in
  `Directory.Packages.props` (already at their release-target versions, SPEC §3.3/§7 — no refresh
  needed for 1.0.0; a future bump must obey the transitive/no-direct-MEL-pin rule of SPEC §3.3).
- Target-framework normalization: the libraries are **already** `netstandard2.0;net8.0;net10.0`
  (SPEC §2/§11), which matches the `dotnet-release` `net8.0`+`net10.0` LTS policy with `netstandard`
  preserved. No `old → new` TFM proposal, and no confirm-and-wait, is triggered. (Noted, not edited.)
- `CLAUDE.md` (owned by FEATURE-5A79), `LICENSE.md` (SPEC §12, created by FEATURE-5A79), `global.json`,
  and the shared props/config files — untouched here.
- Running any outward-facing command (`git tag`, `dotnet pack` for publish, `dotnet nuget push`, the
  merge to `main`). Those are **printed** for the user. The NuGet API key is never stored or echoed.
- MSI profiles — those are app-only in `dotnet-release`; all three projects have a `PackageId`, so
  none applies.

## Design

### D0. Preconditions to verify before editing (read-only)
Confirm the prior four FEATUREs are built and green (Dependencies section). Specifically confirm each
library csproj already carries the SPEC §11 metadata block so this item only has to *confirm* it and
*add* `<PackageReleaseNotes>`. Reference the intended shape at SPEC §11 (lines 523–548). The old
snapshot csprojs (`docs/reference/nlog/src/NLogLoggerBuilder/NLogLoggerBuilder.csproj`,
`docs/reference/serilog/src/SerilogLoggerBuilder/SerilogLoggerBuilder.csproj`) are the *predecessors*
and are **not** the files edited here — they have wrong ids, TFMs, versions, and
`GeneratePackageOnBuild=True`; the new csprojs must not inherit those.

### D1. Library csproj normalization — all three
Target files: `src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj`,
`src/Enigma.Logging.NLog/Enigma.Logging.NLog.csproj`,
`src/Enigma.Logging.Serilog/Enigma.Logging.Serilog.csproj`.

Confirm (edit only if a value is wrong/missing) each of the following, per SPEC §11:

| Element | Required value | Note |
|---|---|---|
| `<OutputType>` | `Library` | per SPEC §11 |
| `<TargetFrameworks>` | `netstandard2.0;net8.0;net10.0` | already correct — **no change** (SPEC §2/§11); do not run the `dotnet-release` TFM rewrite |
| `<Version>` | `1.0.0` | SPEC §0/§13 — all three at 1.0.0 |
| `<PackageId>` / `<Title>` / `<Description>` / `<PackageTags>` | per SPEC §11 (lines 552–554) | confirm the exact ids/descriptions/tags |
| `<PackageReadmeFile>` | `README.md` | packed (see `<None>` below) |
| `<PackageLicenseFile>` | `LICENSE.md` | packed from repo root |
| `<GenerateDocumentationFile>` | `true` | ON |
| `<IncludeSymbols>` | `true` | symbols on |
| `<SymbolPackageFormat>` | `snupkg` | |
| `<RepositoryUrl>` / `<PackageProjectUrl>` | `https://github.com/josueclement/Enigma.Logging` | SPEC §11 |
| `<RepositoryType>` | `git` | |
| `GeneratePackageOnBuild` | **absent / false** | pack explicitly — `dotnet-release` "print, don't run" boundary |

Confirm each csproj packs the per-package README and the shared root LICENSE (SPEC §11 lines 543–548):
```xml
<ItemGroup>
  <None Include="README.md" Pack="true" PackagePath="\" />
  <None Include="..\..\LICENSE.md" Pack="true" PackagePath="\" />
</ItemGroup>
```
(The per-package `README.md` is project-local, hence `Include="README.md"`; SPEC §1 places a
`README.md` inside each `src/…` package folder.)

### D2. `<PackageReleaseNotes>` — add to each library csproj
Add one `<PackageReleaseNotes>` element to the metadata `<PropertyGroup>` of each library csproj. It
is a short prose summary mirroring the top of that package's `RELEASENOTES.md` section (D3) and
**ends with** `See RELEASENOTES.md for the full details.` (`dotnet-release`, and SPEC §11 line 566).
Suggested text (single-line each):

- **Abstractions:** `Enigma.Logging.Abstractions 1.0.0 — initial release. The shared ILoggerHandle / IFlushableLoggerHandle contract implemented by the Enigma.Logging.NLog and Enigma.Logging.Serilog provider builders. See RELEASENOTES.md for the full details.`
- **NLog:** `Enigma.Logging.NLog 1.0.0 — initial release. Build NLog-backed Microsoft.Extensions.Logging loggers with a fluent target builder and a disposable, flushable LoggerHandle (console/colored-console/file/database/debug targets, level-range + logger-name-pattern gating, IServiceCollection DI helper). Supersedes the retired NLogLoggerBuilder package (new identity, no upgrade path). See RELEASENOTES.md for the full details.`
- **Serilog:** `Enigma.Logging.Serilog 1.0.0 — initial release. Build Serilog-backed Microsoft.Extensions.Logging loggers with a fluent sink builder and a disposable LoggerHandle (console/file/debug sinks, configuration-driven build, level-range + logger-name-pattern gating, IServiceCollection DI helper). Supersedes the retired SerilogLoggerBuilder package (new identity, no upgrade path). See RELEASENOTES.md for the full details.`

### D3. `RELEASENOTES.md` (repo root) — finalize
One file, newest-first is moot (single release), **one `##` section per package** (SPEC §11 line 564).
Keep any repo H1 title (e.g. `# Enigma.Logging — Release Notes`) and place the three H2 sections under
it. Each section header is exactly `## Enigma.Logging.<pkg> v1.0.0 Release Notes`. Sub-sections per the
repo's style (New / Public surface / Compatibility / Version). Required content:

**`## Enigma.Logging.Abstractions v1.0.0 Release Notes`**
- Initial release of the shared contract package; new package identity, no predecessor.
- Public surface: `ILoggerHandle` (`Logger`, `Factory`, `CreateLogger<T>`, `IDisposable`) and
  `IFlushableLoggerHandle` (adds `Flush()`). (SPEC §5)
- Compatibility: `netstandard2.0`, `net8.0`, `net10.0`; direct dependency
  `Microsoft.Extensions.Logging.Abstractions 8.0.0`. (SPEC §5/§7)
- Version: 1.0.0.

**`## Enigma.Logging.NLog v1.0.0 Release Notes`**
- Initial release; renamed, house-aligned, NLog 5→6 modernized successor to `NLogLoggerBuilder`
  (SPEC §0, §4, §10).
- Public surface: `LoggerProviderBuilder` (fluent `AddTarget`/`AddTargetWithConfiguration` +
  `AddConsoleTarget`/`AddColoredConsoleTarget`/`AddFileTarget`/`AddDatabaseTarget`/`AddDebugSystemTarget`);
  `BuildLogger` / `BuildLoggerFromConfigFile` → `LoggerHandle` implementing `ILoggerHandle` **and**
  `IFlushableLoggerHandle`; `ServiceCollectionExtensions.AddNLogLoggerBuilder` DI helper. (SPEC §6.1,
  §6.3, §8)
- **Supersedes `NLogLoggerBuilder` 2.0.0** — new package identity (`Enigma.Logging.NLog`), new root
  namespace; there is **no in-place upgrade path** (change the `PackageReference` id and the `using`).
  (SPEC §0/§4)
- **Compatibility (MANDATORY note, SPEC §7):** TFMs `netstandard2.0`, `net8.0`, `net10.0`. Effective
  `Microsoft.Extensions.Logging` floor is **8.0.0 on `netstandard2.0`/`net8.0`** and **10.0.0 on
  `net10.0`**, resolved transitively from `NLog.Extensions.Logging 6.1.4` (not pinned directly — SPEC
  §3.3). Providers: NLog 6.1.4, NLog.Extensions.Logging 6.1.4, NLog.Database 6.0.3.
- Version: 1.0.0.

**`## Enigma.Logging.Serilog v1.0.0 Release Notes`**
- Initial release; renamed, house-aligned, Serilog 3→4 modernized successor to `SerilogLoggerBuilder`
  (SPEC §0, §4, §10).
- Public surface: `LoggerProviderBuilder` (fluent `AddSink(instance)` / `AddSink(delegate)` +
  `AddConsole`/`AddFile`/`AddDebug`); `BuildLogger` / `BuildLoggerFromConfiguration` → `LoggerHandle`
  implementing `ILoggerHandle` (no `Flush` — Serilog cannot flush without closing);
  `ServiceCollectionExtensions.AddSerilogLoggerBuilder` DI helper. (SPEC §6.2, §6.3, §8)
- **Supersedes `SerilogLoggerBuilder` 1.0.0** — new package identity (`Enigma.Logging.Serilog`), new
  root namespace; **no in-place upgrade path**.
- **Compatibility (MANDATORY note, SPEC §7 — the deliberate deviation):** TFMs `netstandard2.0`,
  `net8.0`, `net10.0`. The MEL floor is **9.0.0 uniformly across all three TFMs** — a deliberate
  deviation from the MEL-8 baseline the NLog package keeps. Reason: `Serilog.Extensions.Logging 9.0.2`
  ships no `net10` asset, so every TFM resolves its net9/net8 (MEL-9) asset; the MEL-8 integration
  (8.0.0) would drag in Serilog 3.1.1, which is unsafe against Serilog core 4.4.0 — so MEL 9 is floored
  intentionally to ship current Serilog 4.x safely. Providers: Serilog 4.4.0, Serilog.Extensions.Logging
  9.0.2, Serilog.Settings.Configuration 9.0.0, Serilog.Sinks.Console 6.1.1, Serilog.Sinks.File 7.0.0,
  Serilog.Sinks.Debug 3.0.0.
- Version: 1.0.0.

Each section's opening prose must stay consistent with the matching `<PackageReleaseNotes>` (D2).

### D4. READMEs — finalize (root + three per-package)
Files: `README.md` (repo root); `src/Enigma.Logging.Abstractions/README.md`;
`src/Enigma.Logging.NLog/README.md`; `src/Enigma.Logging.Serilog/README.md`. The bodies already exist
(root from FEATURE-5A79; per-package adapted from the snapshot READMEs in FEATURE-5C7B/4AF5/3C3D).
Finalize each with these release elements (SPEC §11; `dotnet-release`):

**a) Badges** directly under the title. Per-package README badges (SPEC §11 lines 572–575), substituting
that package's id:
```markdown
[![NuGet](https://img.shields.io/nuget/v/<PackageId>.svg)](https://www.nuget.org/packages/<PackageId>)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)
```
The NuGet badge auto-tracks the published version — **no per-release edit** needed. The root
`README.md` carries the License badge under its title, and lists all three packages each with its own
NuGet badge (SPEC §11 line 563: "the three packages … + NuGet badges").

**b) "What's new in 1.0" callout** — a single blockquote after the intro (`dotnet-release`):
```markdown
> **What's new in 1.0** — first release of the Enigma.Logging umbrella: <one-line, package-specific highlight>. See the release notes.
```
**Callout link form (per D4d).** In the three **packed** per-package READMEs, the "release notes" link
must be the **absolute** form `[release notes](https://github.com/josueclement/Enigma.Logging/blob/main/RELEASENOTES.md)`
— `RELEASENOTES.md` is **not** packed, so a relative `RELEASENOTES.md` link renders as a dead link on
nuget.org. Only the root `README.md` (rendered on GitHub) may use the relative `[release notes](RELEASENOTES.md)`.
Package-specific highlight suggestions: Abstractions → "the shared `ILoggerHandle` contract"; NLog →
"NLog-backed MEL loggers via a fluent target builder + DI helper"; Serilog → "Serilog-backed MEL
loggers via a fluent sink builder + DI helper"; root → "three sibling packages — Abstractions, NLog,
Serilog".

**c) Supported-TFMs line** — replace any stale snapshot TFM line (the NLog snapshot README says
`netstandard2.0, netstandard2.1, net472, net8.0, net9.0`; Serilog says `netstandard2.0, net8.0,
net9.0` — both wrong for the new packages). Correct line (SPEC §2):
`Supported target frameworks: `netstandard2.0`, `net8.0`, `net10.0`.`

**d) Cross-links & de-branding** — update names/versions/DI throughout so no per-package README still
says `NLogLoggerBuilder`/`SerilogLoggerBuilder` types, the old package ids, or the old
"Migrating from 1.x to 2.0" / "Using with DI (AddNLog/AddSerilog)" sections that predate the new DI
helper (SPEC §8) and `ILoggerHandle` (SPEC §5). Add cross-links between the packages and to the root:
root README links to the three per-package READMEs (`src/…/README.md`), `RELEASENOTES.md`, and
`LICENSE.md`; each per-package README links back to the root and to its sibling packages.
**Link-resolution note:** `LICENSE.md` stays a **relative** link — it is packed alongside the README
so it resolves in the rendered NuGet readme. Links to files **not** packed into that package
(`RELEASENOTES.md`, the root README, sibling per-package READMEs) should use **absolute GitHub URLs**
under `https://github.com/josueclement/Enigma.Logging/…` so they resolve on nuget.org; in the root
README (rendered on GitHub) relative links are fine.

### D5. `docs/RELEASE.md` — create from the runbook template
Create `docs/RELEASE.md` from the `dotnet-release` bundled template
(`templates/RELEASE.md`), **create-only-if-missing** (do not clobber). Fill placeholders and
**generalize the single-package template to the three packages that ship together at 1.0.0**:
- `{{SOLUTION}}` → `Enigma.Logging.slnx`; `{{DEFAULT_BRANCH}}` → `main`; tag form **bare `X.Y.Z`**
  (repo has no tags yet → bare default, `dotnet-release`).
- Intro: state that **all three** packable libraries publish together at the same version; list
  `Enigma.Logging.Abstractions`, `Enigma.Logging.NLog`, `Enigma.Logging.Serilog` with their
  `src/…csproj` paths as `{{LIB_CSPROJ}}`/`{{LIB_DIR}}`.
- Pre-release checklist references all three csprojs' `<Version>`/`<PackageReleaseNotes>` and the three
  README callouts.
- **Single shared tag** `1.0.0` for the batch (Step 3).
- Pack (Step 4): one `dotnet pack … -c Release -o ./artifacts` line **per library** (three lines).
- Push (Step 5): one `dotnet nuget push` **per package**, **Abstractions first** (NLog/Serilog depend
  on it, so it must be indexed first); pushing each `.nupkg` uploads its matching `.snupkg`. Keep the
  API-key-is-secret warning verbatim.
- Post-publish verification (Step 6): repeat the package-page / badge / `dotnet add package` / tag
  checks for each of the three ids.

### D6. Release verification (in-repo, run by the builder)
Run and confirm clean, from the repo root:
1. `dotnet build Enigma.Logging.slnx -c Release` → **zero warnings** (TreatWarningsAsErrors is on,
   SPEC §2/§3.2; any NU16xx means a stray direct MEL pin — SPEC §3.3/§7).
2. `dotnet test Enigma.Logging.slnx -c Release` → **green** (existing suites from FEATURE-4AF5/3C3D;
   no new tests are added by this item).
3. `dotnet pack <each library csproj> -c Release -o ./artifacts` → produces, for each of the three:
   `<PackageId>.1.0.0.nupkg` **and** `<PackageId>.1.0.0.snupkg` (6 files total).
4. **Inspect each `.nupkg`** (e.g. `unzip -l` / extract the `.nuspec`): confirm `id`, `version=1.0.0`,
   `<releaseNotes>` present, the packed `README.md` and `LICENSE.md` at package root, and the expected
   dependency groups/floors per SPEC §7 (NLog: MEL 8 on ns2.0/net8, MEL 10 on net10; Serilog: MEL 9
   across all TFMs; Abstractions: MEL.Abstractions 8.0.0). Confirm each `.snupkg` exists.
   `./artifacts/` is a scratch output dir — it is git-ignored, not committed.

### D7. Printed runbook (print, never run)
As the final build output, **print** the block below to the console, prefaced with an explicit
statement: *"The `dotnet-release` skill PRINTS these commands; the USER runs them. Nothing outward-facing
(tag, pack-for-publish, push, merge to `main`) is executed automatically. The NuGet API key is a secret —
never commit or echo it."* Tag form **bare `1.0.0`**; default branch **`main`** (SPEC §1).

```bash
# 1. Pre-flight (Release configuration)
dotnet build Enigma.Logging.slnx -c Release
dotnet test  Enigma.Logging.slnx -c Release

# 2. Merge the release branch into main, then locally:
git switch main && git pull

# 3. Tag — bare X.Y.Z; all three packages ship as 1.0.0 under one tag
git tag 1.0.0
git push origin 1.0.0

# 4. Pack all three libraries (GeneratePackageOnBuild is off)
dotnet pack src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj -c Release -o ./artifacts
dotnet pack src/Enigma.Logging.NLog/Enigma.Logging.NLog.csproj                 -c Release -o ./artifacts
dotnet pack src/Enigma.Logging.Serilog/Enigma.Logging.Serilog.csproj           -c Release -o ./artifacts

# 5. Push (Abstractions first — the adapters depend on it). Each .nupkg push uploads its .snupkg.
dotnet nuget push ./artifacts/Enigma.Logging.Abstractions.1.0.0.nupkg --api-key <NUGET_API_KEY> --source https://api.nuget.org/v3/index.json
dotnet nuget push ./artifacts/Enigma.Logging.NLog.1.0.0.nupkg         --api-key <NUGET_API_KEY> --source https://api.nuget.org/v3/index.json
dotnet nuget push ./artifacts/Enigma.Logging.Serilog.1.0.0.nupkg      --api-key <NUGET_API_KEY> --source https://api.nuget.org/v3/index.json
```
Follow with the `dotnet-release` post-publish checks (package pages show 1.0.0; README NuGet badges
resolve; `dotnet add package <id> --version 1.0.0` restores; tag `1.0.0` exists with notes matching
`RELEASENOTES.md`) — same as `docs/RELEASE.md` Step 6.

## Dependencies & ordering
Must be built **after** all package-producing items exist and build green (roadmap sequencing; SPEC §14):
- **FEATURE-5A79** — solution, shared props/config, root `README.md`/`LICENSE.md`/`RELEASENOTES.md`
  skeletons this item finalizes.
- **FEATURE-5C7B** — `Enigma.Logging.Abstractions` csproj + README this item normalizes.
- **FEATURE-4AF5** — `Enigma.Logging.NLog` csproj + README + tests.
- **FEATURE-3C3D** — `Enigma.Logging.Serilog` csproj + README + tests.

Rationale: `dotnet build`/`dotnet test`/`dotnet pack` verification and the runbook can only be
produced once all three packages compile, test green, and pack — this is the terminal release item.
It has no dependents.

## Acceptance criteria
A testable checklist (this is documentation/packaging work with **no new product code**; DoD 1–2 are
met by the Release build/test/pack + inspection of D6, stated explicitly):

- [x] All three library csprojs confirmed against SPEC §11: `<Version>1.0.0</Version>`; TFMs
      `netstandard2.0;net8.0;net10.0` (unchanged); packed `README.md` + `LICENSE.md`;
      `GenerateDocumentationFile` on; symbols on (`snupkg`); `GeneratePackageOnBuild` off.
- [x] `<PackageReleaseNotes>` present in each of the three library csprojs, mirroring that package's
      `RELEASENOTES.md` section and ending `See RELEASENOTES.md for the full details.` (D2)
- [x] `RELEASENOTES.md` has exactly three `## Enigma.Logging.<pkg> v1.0.0 Release Notes` sections; the
      NLog and Serilog sections each carry the SPEC §7 Compatibility/MEL-floor note (NLog 8/8/10;
      Serilog 9 uniform + the stated reason); all three describe the public surface and the
      supersede-old-package note. (D3)
- [x] All four READMEs finalized: NuGet + License badges, "What's new in 1.0" callout, correct
      supported-TFMs line (`netstandard2.0`, `net8.0`, `net10.0`), cross-links, and no residual old
      type/package names. (D4)
- [x] `docs/RELEASE.md` present, filled for the three packages (solution `Enigma.Logging.slnx`,
      default branch `main`, bare `X.Y.Z` tag, per-package pack/push lines, Abstractions pushed first).
- [x] `dotnet build Enigma.Logging.slnx -c Release` completes with **zero warnings** (DoD 1). (D6.1)
- [x] `dotnet test Enigma.Logging.slnx -c Release` is **green** (DoD 2; no new tests — this is
      docs/packaging, verified by pack + inspection). (D6.2)
- [x] `dotnet pack -c Release` produces **3 nupkg + 3 snupkg**; each nupkg inspected to carry correct
      id/`version=1.0.0`/release-notes metadata, embedded `README.md` + `LICENSE.md`, and the SPEC §7
      dependency floors. (D6.3–4)
- [x] The pack/tag/push runbook is **printed, not run**, with the explicit "skill prints / user runs"
      statement, bare `1.0.0` tag, and `main` branch. (D7)
- [x] All version surfaces agree at **1.0.0**: three csproj `<Version>`, three `<PackageReleaseNotes>`,
      three `RELEASENOTES.md` sections, README callouts.
- [x] **DoD 3–5:** every criterion above met; `docs/roadmap.md` row and this plan's header flipped to
      `DONE`; completion doc `docs/done/FEATURE-0C65.md` written (per `dev-workflow`), recording that
      there was no product code to build/test and how pack + inspection verified the release.

## Notes / risks
- **No direct MEL pins.** Any NU1605/NU1608 during the Release build means a direct
  `Microsoft.Extensions.Logging(.Abstractions)` / `…Configuration.Abstractions` pin leaked into a
  library — remove it or make it TFM-conditional per SPEC §3.3/§7. `TreatWarningsAsErrors` turns this
  into a hard build failure, which is the intended gate.
- **Packed-README link resolution.** Relative links in a packed README resolve against the package,
  not the repo — hence `LICENSE.md` relative (packed) but `RELEASENOTES.md`/root/sibling links
  absolute GitHub URLs (D4d). A wrong choice renders as a dead link on nuget.org, not a build error,
  so verify by eye during D6 inspection.
- **README de-branding is the easy miss.** The snapshot READMEs are a strong base but still say
  `NLogLoggerBuilder`/`SerilogLoggerBuilder`, carry old TFM lines, an old "Migrating from 1.x to 2.0"
  section, and old DI guidance (`AddNLog`/`AddSerilog`) that predates the SPEC §8 DI helper and
  §5 `ILoggerHandle`. Sweep every occurrence.
- **Print boundary.** Do not run `git tag`, publish-`dotnet pack`, `dotnet nuget push`, or the merge
  to `main`. The D6 verification pack writes to a scratch `./artifacts/` for inspection only and is
  distinct from the publish pack the user runs from the printed runbook.
- **Tag convention.** Repo has no tags yet → bare `X.Y.Z` is the correct default (`dotnet-release`);
  do not introduce a `v` prefix.
- **CRLF.** If any touched doc/csproj shows line-ending churn, note a one-line recommendation in the
  completion doc only — do not renormalize as part of this dev (`dev-workflow` line-endings rule).
