# FEATURE-001 — Repo restructure to house .NET standard

**Status:** DONE
**Type:** FEATURE (single-phase)
**Branch (at /build time):** `feature/feature-001-house-standard-restructure`

## Objective

Bring the repo to the `dotnet-solution-setup` house layout and csproj defaults **without
changing runtime behavior**. Absorbs review findings M2 (no tests), L2 (csproj drift),
and L4 (Tester quality).

## Scope / steps

1. Move the library to `src/NLogLoggerBuilder/` (all `.cs` + `.csproj`).
2. Migrate `NLogLoggerBuilder.sln` → `NLogLoggerBuilder.slnx` (`dotnet sln migrate`, then
   delete the `.sln`; keep only one). SDK is 10.0.103.
3. Convert `Tester/` into `tests/NLogLoggerBuilder.Tests/` as an **xUnit v3** project
   (`net10.0`, per the `xunit-v3` skill). Drop the console demo; port its usage into real
   tests. Cover, against the **current** API:
   - `ConvertToNLogLevel` mapping for every `LogLevel` incl. `None` and the default arm.
   - `BuildLogger` throws `InvalidOperationException` when no target was added.
   - `AddTarget` adds exactly one target and one rule to the configuration.
   (The SQLite / `System.Data.SQLite.Core` demo dependency drops with the console app.)
4. Add `Directory.Build.props` at the solution root applying to all projects:
   `LangVersion 14`, `Nullable enable`, `TreatWarningsAsErrors true`,
   `ImplicitUsings disable`. Remove now-redundant per-csproj copies of these. Fix any
   nullable/warning breaks surfaced by warnings-as-errors.
5. Fix the library csproj `Pack` relative paths after the move:
   `<None Include="..\README.md">` / `LICENSE.md` → `..\..\` (README/LICENSE stay at repo
   root and remain packaged).
6. Reconcile NLog package versions (lib 5.1.0 vs old Tester 5.4.0) to a single current 5.x.

## Out of scope (applied default)

Target frameworks stay `netstandard2.0;netstandard2.1;net8.0;net9.0;net472`.
Follow-up suggestion only: consider adding `net10.0` / dropping the redundant `net472`.

## Acceptance criteria

- Root has `src/`, `tests/`, `docs/`, and `NLogLoggerBuilder.slnx`; no `.sln` remains.
- `dotnet build` of the solution is clean with **zero warnings** for every library TFM.
- `dotnet test` green; the three test areas above exist and pass.
- `Directory.Build.props` present and effective; csproj files no longer redeclare the shared props.
- `dotnet pack` still produces the package with README/LICENSE embedded.

## Verification

`dotnet build NLogLoggerBuilder.slnx -warnaserror` clean across TFMs; `dotnet test`;
`dotnet pack` and inspect nupkg contents for README/LICENSE.

## Notes

- Working tree is currently an all-files CRLF↔LF flip — recommendation only: add
  `.gitattributes` (`* text=auto eol=lf`). Not part of this dev.
