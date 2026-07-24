# CODE-REVIEW-001-PHASE05 — [Low] L1: logger-name scoping (DONE)

## Summary

Previously the `LoggingRule` created for every target was hardcoded to the logger name pattern `"*"`, so
targets could only be scoped by level range (`minLevel`/`maxLevel`) and never by logger name. A caller who
wanted a target to fire only for a subtree of loggers (e.g. `MyApp.*`) had no way to express it.

`AddTarget<T>` and `AddTargetWithConfiguration<T>` now take an optional `string loggerNamePattern = "*"`
parameter (appended after `maxLevel`), which is passed straight to the `LoggingRule` constructor in place of
the hardcoded `"*"`. The same optional parameter was added to the five `Add*Target` extension methods, which
forward it through `AddTargetWithConfiguration`. NLog wildcard syntax applies (e.g. `MyApp.*`).

The default value `"*"` preserves the exact previous behavior, so existing positional callers are
unaffected. The parameter is appended at the end of each signature, keeping every prior positional call
valid.

## Design note (matches the plan, with one deliberate consistency addition)

The plan asked to "add an optional `loggerNamePattern` param (default `"*"`) to `AddTarget`/
`AddTargetWithConfiguration` and the 5 extension methods, replacing the hardcoded `"*"`" — done exactly.

- **Parameter position:** appended after `maxLevel` (rather than inserted mid-list) so all existing
  positional calls keep compiling — the least surprising placement for an optional knob.
- **Null validation (slight extension of the literal plan):** `loggerNamePattern` is validated for null in
  the core `AddTarget<T>`, throwing `ArgumentNullException(nameof(loggerNamePattern))`. This is the single
  point where the value is consumed (`new LoggingRule(loggerNamePattern, …)`), analogous to how
  `minLevel`/`maxLevel` are consumed there. It is **not** re-guarded at the five extension boundaries,
  matching the codebase's existing "validate what you dereference" pattern (the extensions guard
  `builder`/`name`/`config` because they dereference those locally; `loggerNamePattern`, like the levels, is
  a pass-through). A null pattern passed to any entry point still surfaces as
  `ArgumentNullException(loggerNamePattern)` from the core. This keeps the finding coherent with PHASE03
  (M3): no new public input silently produces an NRE deep inside NLog.

## Files/modules touched

**Created**
- `tests/NLogLoggerBuilder.Tests/LoggerNameScopingTests.cs` — 4 tests: default pattern is `"*"` and matches
  all logger names; a custom pattern reaches the rule via core `AddTarget` (and functionally matches/rejects
  the right logger names via `LoggingRule.NameMatches`); a custom pattern reaches the rule via
  `AddTargetWithConfiguration`; and a custom pattern reaches the rule via an extension method
  (`AddConsoleTarget`, covering the full extension → `AddTargetWithConfiguration` → `AddTarget` path).

**Modified**
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs`
  - `AddTarget<T>`: added `string loggerNamePattern = "*"` param; validate null; use it in the
    `LoggingRule` constructor instead of the hardcoded `"*"`.
  - `AddTargetWithConfiguration<T>`: added the same param; forward it to `AddTarget`.
  - Added `<param>`/`<exception>` XML doc tags for the new parameter on both methods.
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.Extensions.ConsoleTarget.cs`,
  `...ColoredConsoleTarget.cs`, `...FileTarget.cs`, `...DatabaseTarget.cs`, `...DebugSystemTarget.cs`
  - Each `Add*Target` extension: added `string loggerNamePattern = "*"` param (after `maxLevel`); forward it
    to `AddTargetWithConfiguration`; added `<param>` doc and extended the `<exception>` tag.
- `tests/NLogLoggerBuilder.Tests/ArgumentValidationTests.cs` — added 2 tests asserting
  `ArgumentNullException` with param name `loggerNamePattern` for a null pattern passed to `AddTarget` and
  `AddTargetWithConfiguration`.
- `docs/roadmap.md` — PHASE05 status `TODO → IN PROGRESS → DONE` (item CODE-REVIEW-001 stays `IN PROGRESS`;
  PHASE06 remains `TODO`).
- `docs/plan/CODE-REVIEW-001.md` — PHASE05 status set to `DONE`.

## Deviations & follow-ups

- **Null validation added for `loggerNamePattern`** — a small addition beyond the literal plan text; see
  *Design note*. Deliberate, for consistency with PHASE03's null-input contract.
- **README documentation of logger-name scoping** is left to **PHASE06** (docs polish), per the plan's
  phase split. Code-level XML docs for the new parameter are in place.
- **Line endings (CRLF):** no action needed — touched files are LF; this dev introduced no CRLF↔LF churn.

## Build/test evidence

- `dotnet build -c Release` → **Build succeeded, 0 Warning(s), 0 Error(s)** across all 5 library TFMs
  (`netstandard2.0`, `netstandard2.1`, `net472`, `net8.0`, `net9.0`) under `TreatWarningsAsErrors`; package
  built as `NLogLoggerBuilder.2.0.0.nupkg`.
- `dotnet test -c Release --no-build` → **Passed! total: 41, failed: 0, skipped: 0** (35 pre-existing + 6
  new: 4 `LoggerNameScopingTests` + 2 `ArgumentValidationTests`).
