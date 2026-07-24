# FEATURE-001 — Repo restructure to house .NET standard (DONE)

## Summary

Brought the repo to the `dotnet-solution-setup` house layout and csproj defaults **without
changing library runtime behavior**. The library moved under `src/`, the console demo was
replaced by a real xUnit v3 test project under `tests/`, shared build properties were hoisted
into a root `Directory.Build.props`, and the solution was migrated from legacy `.sln` to
`.slnx`. Absorbs review findings M2 (no tests), L2 (csproj drift), and L4 (Tester quality).

## Files/modules touched

**Created**
- `Directory.Build.props` — shared: `LangVersion 14`, `Nullable enable`,
  `TreatWarningsAsErrors true`, `ImplicitUsings disable`.
- `NLogLoggerBuilder.slnx` — replaces the `.sln`; references `src/` and `tests/` projects.
- `global.json` — `dotnet test` on the .NET 10 SDK switched to the Microsoft.Testing.Platform
  runner (required by the `xunit-v3` house skill).
- `tests/NLogLoggerBuilder.Tests/NLogLoggerBuilder.Tests.csproj` — xUnit v3, `net10.0`, `Exe`.
- `tests/NLogLoggerBuilder.Tests/BuilderReflection.cs` — reflection helpers for the private members.
- `tests/NLogLoggerBuilder.Tests/LevelMappingTests.cs` — `ConvertToNLogLevel` mapping (all arms).
- `tests/NLogLoggerBuilder.Tests/BuildLoggerTests.cs` — `BuildLogger` throws with no target.
- `tests/NLogLoggerBuilder.Tests/AddTargetTests.cs` — `AddTarget` adds one target + one rule.

**Moved (git rename, content unchanged)**
- `NLogLoggerBuilder/*.cs` + `NLogLoggerBuilder.csproj` → `src/NLogLoggerBuilder/`.

**Modified**
- `src/NLogLoggerBuilder/NLogLoggerBuilder.csproj` — removed the now-shared `LangVersion`/`Nullable`
  (inherited from `Directory.Build.props`); fixed `Pack` paths `..\README.md`/`..\LICENSE.md` →
  `..\..\` after the move; reconciled NLog packages to `5.4.0`; bumped
  `Microsoft.Extensions.Logging` `6.0.0 → 8.0.0` (see Deviations).
- `docs/roadmap.md`, `docs/plan/FEATURE-001.md` — status `TODO → IN PROGRESS → DONE`.

**Deleted**
- `NLogLoggerBuilder.sln` (migrated to `.slnx`).
- `Tester/` (`Program.cs`, `Dummy.cs`, `Tester.csproj`) — console demo; usage ported into tests.
  The `System.Data.SQLite.Core` demo dependency dropped with it.

## Deviations & follow-ups

- **`Microsoft.Extensions.Logging` bumped `6.0.0 → 8.0.0` (not in the plan).** Reconciling NLog to
  `5.4.0` (step 6) pulled `NLog.Extensions.Logging 5.4.0`, whose transitive floor on
  `Microsoft.Extensions.Logging` is `>= 8.0.0`; against the old `6.0.0` pin this is an `NU1605`
  package-downgrade, which `TreatWarningsAsErrors` (step 4) turns into an error. Bumped the direct
  reference to `8.0.0` — the minimal fix; it merely aligns the declared floor with the real
  transitive requirement (a consumer of NLog.Extensions.Logging 5.4.0 already needs it at runtime),
  and `8.0.0` still supports `netstandard2.0`, so no TFM was lost. Trivially reversible if undesired.
- **Private members tested via reflection.** `ConvertToNLogLevel` (private static) and
  `_loggingConfiguration` (private field) have no public observation point. To test them against the
  **current** API without modifying the library (this dev is behavior-neutral), `BuilderReflection`
  reaches them by reflection and the tests assert on their public NLog surface. If CODE-REVIEW-001
  PHASE02 (M1: expose factory / `ILogger<T>`) later widens the surface, these tests can be simplified.
- **`global.json` added** (beyond the plan's literal steps) — mandated by the `xunit-v3` skill for
  `dotnet test` MTP mode on the .NET 10 SDK; needed to satisfy the "dotnet test green" criterion.
  Note: `dotnet test` must be invoked as `dotnet test --solution NLogLoggerBuilder.slnx` on this SDK.
- **NLog unified to `5.4.0`** (the newer of the two versions previously present: lib `5.1.0`, old
  Tester `5.4.0`).
- **Line endings (CRLF) — recommendation only, no action taken.** The pre-existing working tree was
  an all-files CRLF↔LF flip (discarded before this dev, verified pure line-ending churn with no
  content changes). Consider adding `.gitattributes` with `* text=auto eol=lf` to stop the churn.
  Out of scope for this dev per the house workflow.
- **Follow-up (from plan "Out of scope"):** consider adding `net10.0` and/or dropping the redundant
  `net472` from the library's target frameworks. Not done here.

## Build/test evidence

- `dotnet build NLogLoggerBuilder.slnx -c Release` → **Build succeeded, 0 Warning(s), 0 Error(s)**;
  library built for all 5 TFMs (`netstandard2.0`, `netstandard2.1`, `net472`, `net8.0`, `net9.0`)
  under `TreatWarningsAsErrors=true`.
- `dotnet test --solution NLogLoggerBuilder.slnx -c Release` → **Passed! total: 10, failed: 0,
  succeeded: 10, skipped: 0**. Covers the three plan areas: `ConvertToNLogLevel` for every
  `LogLevel` incl. `None` and the default arm (8 theory cases), `BuildLogger` throws
  `InvalidOperationException` with no target, `AddTarget` adds exactly one target and one rule.
- `dotnet pack` (via `GeneratePackageOnBuild`) → `NLogLoggerBuilder.1.2.0.nupkg` contains the 5 TFM
  DLLs plus `README.md` and `LICENSE.md` at the package root (verified by inspecting the nupkg).
