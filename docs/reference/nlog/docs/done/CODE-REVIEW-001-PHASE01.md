# CODE-REVIEW-001-PHASE01 — [High] H1: flush/dispose lifetime (DONE)

## Summary

`BuildLogger`/`BuildLoggerFromConfigFile` used to new up an `NLogLoggerProvider` over the builder's
`LogFactory` and hand back a bare `ILogger` — nothing owned or disposed the provider/factory, so
buffered targets (async/file/database) could be lost on shutdown and the factory leaked.

Both build methods now return a new disposable **`NLogLoggerHandle`** that owns the
`NLogLoggerProvider` + `LogFactory`. The handle exposes the built logger (`.Logger`), a `Flush()`
method, and `IDisposable`; disposing it flushes buffered targets and shuts the factory down
(closes targets, releases resources). This is a **breaking API change** (return type
`ILogger` → `NLogLoggerHandle`), so the library version is bumped to **2.0.0** per the plan (the
first breaking phase carries the bump). The handle is deliberately shaped to host PHASE02's
factory / `CreateLogger<T>()` additions.

## Files/modules touched

**Created**
- `src/NLogLoggerBuilder/NLogLoggerHandle.cs` — public `sealed class NLogLoggerHandle : IDisposable`;
  owns provider + `LogFactory`, exposes `Logger`, `Flush()`, and `Dispose()` (flush → dispose
  provider → shutdown → dispose factory; disposal is idempotent, `Flush()` after dispose throws
  `ObjectDisposedException`).
- `tests/NLogLoggerBuilder.Tests/LoggerLifetimeTests.cs` — 5 tests (see evidence).

**Modified**
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs` — `BuildLogger` and `BuildLoggerFromConfigFile`
  now return `NLogLoggerHandle` instead of `ILogger`; wrap provider + factory + built logger in the
  handle. No-target guard and level mapping unchanged.
- `src/NLogLoggerBuilder/NLogLoggerBuilder.csproj` — `<Version>` `1.2.0 → 2.0.0`.
- `tests/NLogLoggerBuilder.Tests/BuilderReflection.cs` — added `GetLogFactory(NLogLoggerHandle)`
  (test-only reflection accessor, matching the existing convention) and updated the class summary.
- `docs/roadmap.md`, `docs/plan/CODE-REVIEW-001.md` — statuses (`TODO → IN PROGRESS → DONE` for the
  phase; item `TODO → IN PROGRESS`).

## Deviations & follow-ups

- **Ownership wording.** The plan says "builder owns the LogFactory"; kept the `LogFactory` as the
  builder field (created once) and gave the returned handle ownership of its *lifetime* (flush +
  shutdown on dispose). Building twice on one builder currently yields two handles over the same
  factory — a reuse footgun explicitly owned by **PHASE04** (build-once guard); not addressed here to
  keep scope tight.
- **`Flush()` uses the default NLog flush timeout.** No overload was added (YAGNI for this phase); can
  be revisited if a caller needs a bounded flush.
- **Consumer-facing docs (README, migration notes) not touched** — that is **PHASE06** (docs polish,
  1.x → 2.0 migration). This phase only bumps the assembly/package `<Version>`.
- **Line endings (CRLF) — recommendation only, no action taken.** The working tree was a pure
  CRLF↔LF flip (verified zero content change) and was discarded before this dev on your instruction.
  A `.gitattributes` with `* text=auto eol=lf` would stop the churn recurring; out of scope per the
  house workflow.

## Build/test evidence

- `dotnet build NLogLoggerBuilder.slnx -c Release` → **Build succeeded, 0 Warning(s), 0 Error(s)**
  across all 5 library TFMs (`netstandard2.0`, `netstandard2.1`, `net472`, `net8.0`, `net9.0`) under
  `TreatWarningsAsErrors=true`; package built as `NLogLoggerBuilder.2.0.0.nupkg`.
- `dotnet test --solution NLogLoggerBuilder.slnx -c Release` → **Passed! total: 15, failed: 0**
  (10 pre-existing + 5 new). New `LoggerLifetimeTests`:
  - `Dispose_FlushesBufferedFileTargetToDisk` — logs to a buffered file target
    (`KeepFileOpen=true, AutoFlush=false`), disposes, asserts the entry is on disk **(primary
    acceptance: flush on dispose)**.
  - `Flush_WritesBufferedContent_BeforeDispose` — explicit `Flush()` pushes buffered content out
    without tearing down.
  - `Dispose_ShutsDownOwnedLogFactory` — after dispose the owned `LogFactory.Configuration` is
    `null` **(acceptance: no leaked factory)**.
  - `Dispose_IsIdempotent` — second `Dispose()` does not throw.
  - `Flush_AfterDispose_Throws` — `Flush()` after dispose throws `ObjectDisposedException`.
