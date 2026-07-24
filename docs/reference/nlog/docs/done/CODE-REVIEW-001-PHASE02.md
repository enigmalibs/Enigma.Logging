# CODE-REVIEW-001-PHASE02 — [Medium] M1: expose factory / categorized loggers (DONE)

## Summary

The builder previously handed out only a single standalone `ILogger` (via `NLogLoggerHandle.Logger`),
disconnected from the `Microsoft.Extensions.Logging` (M.E.L) pipeline — no `ILoggerFactory` and no
categorized `ILogger<T>` were obtainable.

`NLogLoggerHandle` now wraps its owned `NLogLoggerProvider` in a `Microsoft.Extensions.Logging.LoggerFactory`
and exposes two new members on top of PHASE01's ownership model:

- `ILoggerFactory Factory { get; }` — the factory backed by the owned provider; callers get additional
  loggers by category name (`Factory.CreateLogger("Custom.Category")`) or type.
- `ILogger<T> CreateLogger<T>()` — a categorized logger whose category is `typeof(T)`'s full name.

Both mirror what the DI `services.AddLogging(b => b.AddNLog())` pipeline yields, but their lifetime is
owned by the handle. The handle owns and disposes the `LoggerFactory` (which disposes the provider), so
PHASE01's flush → shutdown teardown is preserved. Both new members throw `ObjectDisposedException` after
`Dispose()`, consistent with `Flush()`.

This is a **purely additive** change to the public surface — no further breaking change beyond PHASE01,
so the version stays **2.0.0** (the breaking bump landed in PHASE01; PHASE06 finalizes release notes).

## Files/modules touched

**Created**
- `tests/NLogLoggerBuilder.Tests/LoggerFactoryTests.cs` — top-level `SampleService` sample type + 4 tests
  (see evidence).

**Modified**
- `src/NLogLoggerBuilder/NLogLoggerHandle.cs`
  - Now holds an `ILoggerFactory _loggerFactory` (a `LoggerFactory` over the provider) instead of a bare
    `NLogLoggerProvider _provider` field.
  - Internal ctor signature changed from `(LogFactory, NLogLoggerProvider, ILogger)` to
    `(LogFactory, NLogLoggerProvider, string name)`; `Logger` is now sourced from the factory
    (`_loggerFactory.CreateLogger(name)`) — same observable behavior (default M.E.L filter min is `Trace`,
    so NLog rules still perform all real level filtering).
  - Added `Factory` property and `CreateLogger<T>()` method, both with disposed guards and XML docs that
    document the relationship to the `AddLogging`/`AddNLog` DI pipeline.
  - `Dispose()` now disposes `_loggerFactory` (which disposes the owned provider) in place of the former
    explicit `_provider.Dispose()`; flush/shutdown ordering unchanged.
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs` — `BuildLogger` and `BuildLoggerFromConfigFile` pass
  `name` to the handle instead of a pre-built `provider.CreateLogger(name)`; the handle builds loggers from
  its factory. No other logic changed.
- `docs/roadmap.md` — PHASE02 status `TODO → IN PROGRESS → DONE` (item CODE-REVIEW-001 stays `IN PROGRESS`).

## Deviations & follow-ups

- **API surface confirmed with the user before implementing:** expose **both** `Factory` and
  `CreateLogger<T>()` (the plan allowed "ILoggerFactory and/or CreateLogger<T>()"). Chosen as the superset,
  purely additive.
- **`.Logger` re-sourced through the factory.** PHASE01 built `.Logger` from `provider.CreateLogger(name)`;
  it now comes from `_loggerFactory.CreateLogger(name)`. For a single provider these route identically and
  the default M.E.L filter min level is `Trace`, so no level is dropped that NLog would have logged. All 5
  PHASE01 lifetime tests still pass, confirming no regression.
- **Plan file per-phase status not edited.** The plan file (`docs/plan/CODE-REVIEW-001.md`) tracks only the
  item-level status (`IN PROGRESS`); per-phase status lives in the roadmap. Followed the convention PHASE01
  established — nothing to flip in the plan for this phase.
- **Consumer-facing docs (README) not touched** — that is **PHASE06** (docs polish, 1.x → 2.0 migration).
  Relationship to `AddLogging`/`AddNLog` is documented here via XML docs on the new members.
- **Build-once / reuse semantics unchanged** — building twice on one builder is still a footgun owned by
  **PHASE04**; out of scope here.
- **Line endings (CRLF):** no action needed — touched and committed files are all LF (verified); this dev
  introduced no CRLF↔LF churn.

## Build/test evidence

- `dotnet build NLogLoggerBuilder.slnx -c Release` → **Build succeeded, 0 Warning(s), 0 Error(s)** across
  all 5 library TFMs (`netstandard2.0`, `netstandard2.1`, `net472`, `net8.0`, `net9.0`) under
  `TreatWarningsAsErrors`; package built as `NLogLoggerBuilder.2.0.0.nupkg`.
- `dotnet test --solution NLogLoggerBuilder.slnx -c Release` → **Passed! total: 19, failed: 0**
  (15 pre-existing + 4 new). New `LoggerFactoryTests`:
  - `CreateLoggerOfT_WritesCategorizedTraceEntryToTarget` — `CreateLogger<SampleService>()` logs a
    **Trace** entry to a buffered file target; after dispose the file contains both the message and
    `SampleService`'s full name as the category (`${logger}`) **(primary acceptance: categorized logger
    obtained and used; also proves the M.E.L layer does not filter low levels)**.
  - `Factory_CreatesUsableNamedLogger` — `Factory` is non-null and `Factory.CreateLogger("Custom.Category")`
    writes to the target **(acceptance: factory-based logger obtained and used)**.
  - `CreateLoggerOfT_AfterDispose_Throws` — `CreateLogger<T>()` after dispose throws
    `ObjectDisposedException`.
  - `Factory_AfterDispose_Throws` — the `Factory` getter after dispose throws `ObjectDisposedException`.
