# CODE-REVIEW-001-PHASE03 — [Medium] M3: argument validation (DONE)

## Summary

Null reference arguments to the builder's public entry points previously surfaced as an opaque
`NullReferenceException` (e.g. `config.Invoke(target)` on a null `config`, or a null `this builder` in an
extension method) instead of a clear, parameter-named error.

Every public entry point now guards its null-able reference arguments and throws
`ArgumentNullException` with the offending parameter name, using the classic
`if (x is null) throw new ArgumentNullException(nameof(x));` guard (which matches the existing
`InvalidOperationException` guard style and, unlike `ArgumentNullException.ThrowIfNull`, compiles on the
`netstandard2.0`/`netstandard2.1`/`net472` targets).

Guarded arguments:

- `NLogLoggerProviderBuilder.BuildLogger(name)` → `name`
- `NLogLoggerProviderBuilder.BuildLoggerFromConfigFile(name, configFilePath)` → `name`, `configFilePath`
- `NLogLoggerProviderBuilder.AddTarget<T>(target, …)` → `target`
- `NLogLoggerProviderBuilder.AddTargetWithConfiguration<T>(target, config, …)` → `target`, `config`
  (both guarded **before** `config.Invoke(target)`, the NRE site the finding named)
- All 5 `Add*Target` extension methods (`AddColoredConsoleTarget`, `AddConsoleTarget`, `AddDatabaseTarget`,
  `AddDebugSystemTarget`, `AddFileTarget`) → `builder`, `name`, `config`

This is a **behavior-refinement** change to the public surface (a clearer exception type on invalid input);
no signature changed, so the version stays **2.0.0** (the breaking bump landed in PHASE01; PHASE06 finalizes
release notes).

## Files/modules touched

**Created**
- `tests/NLogLoggerBuilder.Tests/ArgumentValidationTests.cs` — 11 tests (6 core-builder + 5 extension), each
  asserting both the `ArgumentNullException` and its `ParamName`.

**Modified**
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs` — added null guards to `BuildLogger`,
  `BuildLoggerFromConfigFile`, `AddTarget<T>`, and `AddTargetWithConfiguration<T>`; added `<exception>` XML
  doc tags for the new `ArgumentNullException` cases. No control-flow change beyond the guards.
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.Extensions.ColoredConsoleTarget.cs`
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.Extensions.ConsoleTarget.cs`
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.Extensions.DatabaseTarget.cs`
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.Extensions.DebugSystemTarget.cs`
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.Extensions.FileTarget.cs`
  - Each converted from an expression body to a block body that guards `builder`, `name`, `config` before
    delegating to `AddTargetWithConfiguration`; added an `<exception>` XML doc tag. Delegation target and
    arguments are unchanged.
- `docs/roadmap.md` — PHASE03 status `TODO → IN PROGRESS → DONE` (item CODE-REVIEW-001 stays `IN PROGRESS`).

## Deviations & follow-ups

- **`config` is guarded in the extension methods even though `AddTargetWithConfiguration` also guards it.**
  Chosen deliberately: each public entry point self-guards its full contract, so a reader need not trace the
  delegation chain, and `builder`/`name` (used before/at the delegation) must be guarded there anyway. The
  duplicate guard is cheap and the resulting `ParamName` is identical (`config`) at either layer.
- **No value/content validation** (e.g. empty-string `name`, whitespace `configFilePath`). The finding M3 is
  strictly about null → NRE; empty/whitespace names are out of scope and left to NLog's own handling.
- **Plan file per-phase status not edited.** Per-phase status lives in the roadmap; the plan file
  (`docs/plan/CODE-REVIEW-001.md`) tracks only the item-level status. Followed the PHASE01/PHASE02 convention.
- **Build-once / reuse semantics unchanged** — still PHASE04's scope. README/docs untouched — PHASE06's scope.
- **Line endings (CRLF):** no action needed — all touched files are LF (verified); this dev introduced no
  CRLF↔LF churn.

## Build/test evidence

- `dotnet build -c Release` → **Build succeeded, 0 Warning(s), 0 Error(s)** across all 5 library TFMs
  (`netstandard2.0`, `netstandard2.1`, `net472`, `net8.0`, `net9.0`) under `TreatWarningsAsErrors`; package
  built as `NLogLoggerBuilder.2.0.0.nupkg`.
- `dotnet test --solution NLogLoggerBuilder.slnx -c Release` → **Passed! total: 30, failed: 0, skipped: 0**
  (19 pre-existing + 11 new). New `ArgumentValidationTests` cover, with `ParamName` assertions:
  - `BuildLogger` (`name`); `BuildLoggerFromConfigFile` (`name`, `configFilePath`); `AddTarget` (`target`);
    `AddTargetWithConfiguration` (`target`, `config`).
  - Each of the 5 `Add*Target` extension methods for null `builder`, `name`, and `config`.
