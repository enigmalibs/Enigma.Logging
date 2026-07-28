**Status:** DONE · Single-phase · Built on branch `feature/feature-5c7b-abstractions` · Completion record `docs/done/FEATURE-5C7B.md`

# FEATURE-5C7B — Enigma.Logging.Abstractions (ILoggerHandle / IFlushableLoggerHandle)

## Objective

Create the shared contract package `Enigma.Logging.Abstractions`: a pure, provider-agnostic
package that defines the two interfaces both adapters depend on and implement — `ILoggerHandle`
and `IFlushableLoggerHandle` — plus its packaging metadata and packed README. This is the
foundation both `Enigma.Logging.NLog` (FEATURE-4AF5) and `Enigma.Logging.Serilog` (FEATURE-3C3D)
`<ProjectReference>` and build on top of. The package carries no NLog or Serilog dependency —
its only external reference is `Microsoft.Extensions.Logging.Abstractions` (SPEC §5).

## Context

Per SPEC §0, the solution merges two libraries into three sibling 1.0.0 packages under the
`Enigma.Logging` umbrella. The interview (SPEC §13) decided both adapters should share a single
`ILoggerHandle` contract living in its own package so consumers can depend on the abstraction
without pulling either logging backend. The NLog handle supports flush-without-close and Serilog
does not, so a narrower `ILoggerHandle` (dispose only) and a `IFlushableLoggerHandle : ILoggerHandle`
(adds `Flush()`) split the capability (SPEC §5). The concrete handles being renamed to implement
these interfaces are `Enigma.Logging.NLog.LoggerHandle` (→ `IFlushableLoggerHandle`) and
`Enigma.Logging.Serilog.LoggerHandle` (→ `ILoggerHandle` only) — see SPEC §4/§6.3; their behaviour
is fixed by the reviewed snapshots
`docs/reference/nlog/src/NLogLoggerBuilder/NLogLoggerHandle.cs` and
`docs/reference/serilog/src/SerilogLoggerBuilder/SerilogLoggerHandle.cs`, which already expose the
exact `Logger` / `Factory` / `CreateLogger<T>` / `Flush` / `Dispose` surface these interfaces
abstract, including the post-`Dispose` `ObjectDisposedException` behaviour (SPEC §5). This item only
ships the interfaces; the implementations land in the two adapter features.

The transitive/MEL-floor strategy in SPEC §3.3 and §7 governs why this package pins
`Microsoft.Extensions.Logging.Abstractions` at **8.0.0** directly while the adapters float their MEL
floor transitively — see Notes / risks below.

## Scope

### In scope
- `src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj` — TFMs, packaging metadata
  (SPEC §11), single CPM package reference to `Microsoft.Extensions.Logging.Abstractions`.
- `src/Enigma.Logging.Abstractions/ILoggerHandle.cs` — verbatim per SPEC §5.
- `src/Enigma.Logging.Abstractions/IFlushableLoggerHandle.cs` — verbatim per SPEC §5.
- `src/Enigma.Logging.Abstractions/README.md` — packed into the package.
- Append the project's `<Project>` row under `<Folder Name="/src/">` in `Enigma.Logging.slnx`, per
  FEATURE-5A79's incremental-slnx contract (FEATURE-5A79 creates the slnx project-less; SPEC §3.4 is
  the five-project end-state).

### Out of scope
- No implementation of `LoggerHandle` (concrete handles ship in FEATURE-4AF5 / FEATURE-3C3D).
- No DI helper, no builders, no NLog/Serilog references.
- **No Abstractions unit-test project** (deliberate — see Acceptance criteria and SPEC §13).
- No `<PackageReleaseNotes>` on the csproj — added later in FEATURE-0C65 (SPEC §11).
- Root docs (`README.md`, `RELEASENOTES.md`, `LICENSE.md`, `CLAUDE.md`), CPM/props/global.json,
  and the solution file itself are created by FEATURE-5A79 — this item only appends the project row.

## Design

File-by-file deliverables. Target paths are relative to the repo root
`/home/jo/Dev/Enigma.Logging`.

### 1. `src/Enigma.Logging.Abstractions/ILoggerHandle.cs`

Copy **verbatim** from SPEC §5 (interface + XML docs are authoritative there — reproduce exactly,
do not paraphrase the docs). Shape:

```csharp
using System;
using Microsoft.Extensions.Logging;

namespace Enigma.Logging.Abstractions;

public interface ILoggerHandle : IDisposable
{
    ILogger Logger { get; }
    ILoggerFactory Factory { get; }
    ILogger<T> CreateLogger<T>();
}
```

Notes:
- Namespace is exactly `Enigma.Logging.Abstractions` (SPEC §4 table, last row).
- `ImplicitUsings` is disabled solution-wide (SPEC §2), so the explicit `using System;` and
  `using Microsoft.Extensions.Logging;` shown in SPEC §5 are required.
- The XML `<summary>` on the interface references `CreateLogger{T}`, `ILogger`, and `ILoggerFactory`
  — keep the `<see cref=...>` docs from SPEC §5 intact so `GenerateDocumentationFile` (enabled below)
  produces clean XML with no CS1591/CS1574 warnings.

### 2. `src/Enigma.Logging.Abstractions/IFlushableLoggerHandle.cs`

Copy **verbatim** from SPEC §5. Shape:

```csharp
namespace Enigma.Logging.Abstractions;

public interface IFlushableLoggerHandle : ILoggerHandle
{
    void Flush();
}
```

Notes:
- Extends `ILoggerHandle`; same-namespace, so no extra `using` beyond what SPEC §5 shows (none is
  needed — `ILoggerHandle` is in the same namespace). Keep the file consistent with SPEC §5 exactly.
- The doc comment states the NLog handle implements this and Serilog does not (matches SPEC §5
  bullets and SPEC §6.3).

### 3. `src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj`

SDK-style project. All shared build settings (`LangVersion 14`, `Nullable enable`,
`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `Authors`, `Copyright`) are inherited from the
root `Directory.Build.props` (SPEC §3.2) — **do not** redeclare them. Package versions come from
Central Package Management (SPEC §3.3), so the single `PackageReference` carries **no** `Version`.

Required per-project properties (packaging metadata per SPEC §11; Description/Tags per SPEC §11
bullet for Abstractions):

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Library</OutputType>
    <TargetFrameworks>netstandard2.0;net8.0;net10.0</TargetFrameworks>
    <ImplicitUsings>disable</ImplicitUsings>

    <PackageId>Enigma.Logging.Abstractions</PackageId>
    <Title>Enigma.Logging abstractions</Title>
    <Version>1.0.0</Version>
    <Description>Shared abstractions (ILoggerHandle) for the Enigma.Logging provider builders.</Description>
    <PackageTags>enigma logging abstractions ilogger microsoft-extensions-logging dotnet open-source</PackageTags>

    <PackageReadmeFile>README.md</PackageReadmeFile>
    <PackageLicenseFile>LICENSE.md</PackageLicenseFile>
    <RepositoryUrl>https://github.com/josueclement/Enigma.Logging</RepositoryUrl>
    <PackageProjectUrl>https://github.com/josueclement/Enigma.Logging</PackageProjectUrl>
    <RepositoryType>git</RepositoryType>
    <IncludeSymbols>true</IncludeSymbols>
    <SymbolPackageFormat>snupkg</SymbolPackageFormat>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" />
  </ItemGroup>

  <ItemGroup>
    <None Include="README.md" Pack="true" PackagePath="\" />
    <None Include="..\..\LICENSE.md" Pack="true" PackagePath="\" />
  </ItemGroup>

</Project>
```

Constraints & rationale:
- `ImplicitUsings` disabled explicitly per SPEC §2 (belt-and-braces even though the props default
  it off — the reviewed adapter csprojs set it per project; keep parity).
- TFMs exactly `netstandard2.0;net8.0;net10.0` (SPEC §2, §11). No `net472`/`netstandard2.1`/`net9.0`
  — those were the *old* NLogLoggerBuilder TFMs and are dropped (SPEC §13).
- **`GeneratePackageOnBuild` is NOT set** — pack is explicit (`dotnet pack`), per SPEC §2/§11. This
  differs from the old snapshot csproj (`docs/reference/nlog/src/NLogLoggerBuilder/NLogLoggerBuilder.csproj`,
  which sets `GeneratePackageOnBuild=True`) — do not copy that flag.
- README is project-local (`README.md`, `PackagePath="\"`); LICENSE is the shared root file at
  `..\..\LICENSE.md` relative to this project directory (SPEC §11 pack snippet). LICENSE.md is
  produced by FEATURE-5A79 (SPEC §12) — the reference in this csproj resolves once 5A79 has run.
- The single dependency `Microsoft.Extensions.Logging.Abstractions` gets its version (8.0.0) from
  the central pin already added by FEATURE-5A79 (SPEC §3.3). Do **not** add any other MEL / DI /
  Configuration package reference here (SPEC §3.3 warning) — this is an interface-only package and
  needs nothing else.

### 4. `src/Enigma.Logging.Abstractions/README.md` (packed)

A short package README (packed via the `<None>` item above). Include, per the brief and SPEC §11
docs bullet:
- **Title + one-line description** — "Shared abstractions for the Enigma.Logging provider builders."
- **NuGet + license badges** using the SPEC §11 badge template, substituting
  `Enigma.Logging.Abstractions` for `<PackageId>`:
  ```markdown
  [![NuGet](https://img.shields.io/nuget/v/Enigma.Logging.Abstractions.svg)](https://www.nuget.org/packages/Enigma.Logging.Abstractions)
  [![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)
  ```
- **What the package is** — the provider-agnostic contract layer; depends only on
  `Microsoft.Extensions.Logging.Abstractions`; no NLog/Serilog dependency.
- **The contract** — describe `ILoggerHandle` (`Logger`, `Factory`, `CreateLogger<T>`, `IDisposable`;
  `Factory`/`CreateLogger<T>` — and `IFlushableLoggerHandle.Flush` — throw `ObjectDisposedException`
  after `Dispose`, while `Logger` returns its cached reference — SPEC §5) and `IFlushableLoggerHandle`
  (adds `Flush()` for flush-without-close). State explicitly that **`Enigma.Logging.NLog`'s handle
  implements `IFlushableLoggerHandle`** (NLog supports flush-without-close) while
  **`Enigma.Logging.Serilog`'s handle implements `ILoggerHandle` only** (Serilog cannot flush
  without closing) — SPEC §5.
- **Install** — `dotnet add package Enigma.Logging.Abstractions`.
- **Supported TFMs** — `netstandard2.0`, `net8.0`, `net10.0`.
- **License** — MIT (link `LICENSE.md`).

Keep it concise; the two adapter READMEs (their own richer quick-starts) live in FEATURE-4AF5 /
FEATURE-3C3D. Style may follow the header/badge/install pattern of
`docs/reference/nlog/README.md` (adapt names/versions — do not copy NLog-specific content).

### 5. `Enigma.Logging.slnx` — solution registration

Ensure the `<Folder Name="/src/">` element contains exactly this row (SPEC §3.4):

```xml
<Project Path="src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj" />
```

Per FEATURE-5A79's **incremental-slnx contract**, FEATURE-5A79 creates `Enigma.Logging.slnx` in its
**project-less** initial form (the `/src/` and `/tests/` folders, zero `<Project>` entries); each
later feature appends its own row(s). This item therefore **appends** the Abstractions row under
`/src/`. (SPEC §3.4 shows the five-project *end-state*, reached after FEATURE-3C3D.) Keep the step
idempotent — if the row is already present, leave it — and do not add, remove, or reorder any other
project row.

## Dependencies & ordering

- **Requires FEATURE-5A79** (Solution scaffolding & shared config) to be built first. This item
  relies on artifacts 5A79 produces: the `Enigma.Logging.slnx` (SPEC §3.4), `Directory.Build.props`
  (SPEC §3.2, supplies the shared build settings this csproj inherits), `Directory.Packages.props`
  with the `Microsoft.Extensions.Logging.Abstractions 8.0.0` central pin (SPEC §3.3), `global.json`
  (SPEC §3.1), and the root `LICENSE.md` (SPEC §12, packed by this csproj). Without 5A79 the build
  fails (missing CPM pin → NU1010; missing `LICENSE.md` → pack/`NU5019`-class error).
- **Blocks FEATURE-4AF5 and FEATURE-3C3D** — both adapters `<ProjectReference>` this project and
  implement its interfaces (SPEC §6.3, §7). It must build green before either adapter starts. This
  is why it sits second in the build order (roadmap sequencing; SPEC §14 build order).
- No dependency on the two adapter items — this package is purely upstream of them.

## Acceptance criteria

Testable checklist (Definition of Done per dev-workflow / SPEC §9):

1. **Build (DoD 1 — applies).** `dotnet build` of `Enigma.Logging.Abstractions` completes with
   **zero warnings across all three TFMs** (`netstandard2.0`, `net8.0`, `net10.0`). Warnings are
   errors via inherited `TreatWarningsAsErrors` (SPEC §3.2); `GenerateDocumentationFile` is on, so
   any missing/broken XML doc (CS1591/CS1574) fails the build — the SPEC §5 docs must be reproduced
   intact. `dotnet restore` shows **no NU16xx** (NU1605/NU1608) — confirming the single
   MEL.Abstractions 8.0.0 reference introduces no downgrade/conflict (SPEC §7 verification gate).
2. **Tests (DoD 2 — N/A, justified).** There is **deliberately no `Enigma.Logging.Abstractions`
   test project** (SPEC §13: "Abstractions has no separate test project — interface-only; covered
   via the adapter handle tests"). The contract is exercised where it is implemented: the
   `ILoggerHandle` / `IFlushableLoggerHandle` contract tests live in the NLog and Serilog suites
   (FEATURE-4AF5 / FEATURE-3C3D — see SPEC §9 "Add new tests: ILoggerHandle contract"). State this
   explicitly in the completion doc; there is nothing to unit-test in an interface-only package.
3. **Interfaces match SPEC §5** — `ILoggerHandle` exposes exactly `Logger` (`ILogger`), `Factory`
   (`ILoggerFactory`), `CreateLogger<T>()` (`ILogger<T>`), and `IDisposable`; `IFlushableLoggerHandle`
   extends `ILoggerHandle` and adds `void Flush()`. Namespace is `Enigma.Logging.Abstractions`.
   XML docs are the SPEC §5 text verbatim. (Verify by inspection against SPEC §5.)
4. **Packaging metadata correct** — csproj carries `PackageId Enigma.Logging.Abstractions`, `Title`,
   `Version 1.0.0`, the SPEC §11 Description and Tags for Abstractions, `PackageReadmeFile`/
   `PackageLicenseFile` with the README + root LICENSE packed, `RepositoryUrl`/`PackageProjectUrl`/
   `RepositoryType git`, `IncludeSymbols`/`SymbolPackageFormat snupkg`, `GenerateDocumentationFile`;
   `GeneratePackageOnBuild` is **not** set; the sole `PackageReference` is
   `Microsoft.Extensions.Logging.Abstractions` with **no** `Version` (CPM).
5. **`dotnet pack` (optional here).** Producing a clean `.nupkg` (README + LICENSE embedded, .snupkg
   symbols) **may be verified in this item or deferred to FEATURE-0C65**. Decision: **defer the full
   pack verification to FEATURE-0C65** (the release-prep item that owns pack/tag/push per SPEC §14).
   A quick `dotnet pack` smoke check here is welcome but not required; the DoD gate for this item is
   a clean zero-warning **build**. Note whichever was done in the completion doc.
6. **Solution registration** — `Enigma.Logging.slnx` lists
   `src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj` under `/src/` (SPEC §3.4);
   the project loads and builds as part of the solution.
7. **Roadmap + plan status flipped (DoD 4).** `docs/roadmap.md` FEATURE-5C7B row and this plan's
   header flipped `TODO → IN PROGRESS` at build start, then `→ DONE` at completion.
8. **Completion doc (DoD 5).** `docs/done/FEATURE-5C7B.md` written — summary, files created, the
   DoD-2 N/A justification, the pack decision (criterion 5), and build evidence (zero-warning build
   across the three TFMs).

## Notes / risks

- **No NLog / Serilog dependency — hard rule.** This package must reference **only**
  `Microsoft.Extensions.Logging.Abstractions` (SPEC §5, §11 bullet). Adding NLog/Serilog (or MEL,
  DI, or Configuration packages) here would defeat the purpose of a provider-agnostic contract and
  is a review failure.
- **Why MEL.Abstractions 8.0.0 is safe (SPEC §7).** The direct 8.0.0 pin here is a *floor*, not a
  ceiling. The adapters pull higher MEL/MEL.Abstractions versions transitively (NLog → MEL 8.0.0 on
  ns2.0/net8.0 and **10.0.0** on net10.0; Serilog → MEL **9.0.0** — SPEC §7 table). NuGet unifies to
  the highest referenced version, so 8.0.0 is satisfied by the higher transitive versions with **no
  downgrade** — this is exactly why SPEC §3.3 forbids adding a direct low pin of `Microsoft.Extensions.Logging`
  in the *adapter* projects (it would trigger NU1605). Here, in the Abstractions package, a direct
  8.0.0 pin of *MEL.Abstractions* is correct and raises no NU16xx because nothing else in this
  project references a lower or conflicting version.
- **CPM pin ownership.** The `Microsoft.Extensions.Logging.Abstractions 8.0.0` `PackageVersion` lives
  in `Directory.Packages.props`, created by FEATURE-5A79 (SPEC §3.3). If 5A79's props is missing that
  entry, the build fails with NU1010 — that is a 5A79 defect, not this item's; do not add a local
  `Version` to work around it.
- **Namespace clash does not apply here.** The `global::NLog` / `global::Serilog` qualifier hazard
  (SPEC §4) is an adapter concern; the Abstractions namespace never collides with MEL, so no
  `global::` qualifiers are needed in these two files.
- **`ImplicitUsings` off.** Because implicit usings are disabled solution-wide (SPEC §2), the explicit
  `using System;` (for `IDisposable`) and `using Microsoft.Extensions.Logging;` (for `ILogger`/
  `ILoggerFactory`/`ILogger<T>`) shown in SPEC §5 are mandatory in `ILoggerHandle.cs`; omitting them
  produces CS0246 build errors.
- **Line endings** — fresh repo, LF enforced by `.gitattributes` (SPEC §2/§3.5); no CRLF concern.
