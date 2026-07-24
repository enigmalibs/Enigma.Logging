# CODE-REVIEW-001 — Address code review findings

**Status:** DONE
**Type:** CODE-REVIEW (multi-phase; each finding is one phase, ordered highest-severity first)
**Branches (at /build time, one per phase):** `review/code-review-001-phaseNN-<slug>`
**Version:** bump library to **2.0.0** (breaking changes accepted). The bump lands with the
first breaking phase (PHASE01); PHASE06 finalizes release notes / migration docs.

> Paths below assume FEATURE-001 has moved the library to `src/NLogLoggerBuilder/`.
> Findings M2, L2, L4 are **not** here — they are folded into FEATURE-001.

## PHASE01 — [High] H1: flush/dispose lifetime

- **Severity:** High
- **Location:** `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs:31,37,50`
- **Problem:** `BuildLogger` news up a `NLogLoggerProvider` over a `LogFactory` and returns
  an `ILogger`, but nothing owns or disposes the provider/`LogFactory`. Buffered targets
  (async/file/DB) may never flush on shutdown → lost logs + resource leak.
- **Fix:** give the produced logger deterministic flush/shutdown — builder owns the
  `LogFactory`; expose `IDisposable` and/or `Shutdown()`/`Flush()`; disposal flushes
  buffered targets. Breaking reshape allowed (e.g. `BuildLogger` returns a disposable owner
  handle). Coherent with PHASE02's factory ownership.
- **Acceptance:** a test logs then disposes/shuts down and asserts the sink was flushed
  (e.g. file target contents present after dispose); no leaked factory.

## PHASE02 — [Medium] M1: expose factory / categorized loggers

- **Severity:** Medium
- **Location:** `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs` (`BuildLogger`)
- **Problem:** the builder hands out standalone `ILogger` instances disconnected from the
  M.E.L pipeline; no `ILoggerFactory` or categorized `ILogger<T>` is obtainable.
- **Fix:** add access to an `ILoggerFactory` and/or `CreateLogger<T>()`; document the
  relationship to the standard `AddLogging`/`AddNLog` pipeline. Designed with PHASE01's
  ownership model.
- **Acceptance:** a categorized/factory-based logger can be obtained and used; test covers it.

## PHASE03 — [Medium] M3: argument validation

- **Severity:** Medium
- **Location:** `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs:95` and all 5 extension methods
- **Problem:** null `name`/`target`/`config`/`configFilePath` produce `NullReferenceException`
  instead of a clear error (e.g. `config.Invoke`).
- **Fix:** throw `ArgumentNullException` (with param names) on null inputs across the builder
  and the 5 `Add*Target` extension methods.
- **Acceptance:** tests assert `ArgumentNullException` for each null argument.

## PHASE04 — [Medium] M4: build-once guard

- **Severity:** Medium
- **Location:** `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs` (`BuildLogger` / `AddTarget`)
- **Problem:** after `BuildLogger` loads the config, a later `AddTarget` silently no-ops;
  repeated `BuildLogger` re-loads config on the same factory. Reuse semantics undocumented.
- **Fix:** after `BuildLogger`, further `AddTarget` throws `InvalidOperationException` (or a
  documented, tested reuse contract). Remove the silent no-op.
- **Acceptance:** test asserts the guard/contract; behavior documented.

## PHASE05 — [Low] L1: logger-name scoping

- **Status:** DONE
- **Severity:** Low
- **Location:** `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs:70`
- **Problem:** the `LoggingRule` name pattern is hardcoded to `"*"`; targets can only be
  scoped by level range, never by logger name.
- **Fix:** add an optional `loggerNamePattern` param (default `"*"`) to `AddTarget`/
  `AddTargetWithConfiguration` and the 5 extension methods, replacing the hardcoded `"*"`.
- **Acceptance:** test shows a custom pattern reaches the created rule; default unchanged.

## PHASE06 — [Low] L3: docs polish

- **Status:** DONE
- **Severity:** Low
- **Location:** `README.md`, `src/NLogLoggerBuilder/NLogLoggerBuilder.csproj` (`Description`, `Version`)
- **Problem:** thin README (no install step, no `BuildLoggerFromConfigFile` docs, no
  flush/dispose or level-semantics guidance, no thread-safety note); `Description` grammar
  ("library that build NLog logger").
- **Fix:** README — `dotnet add package` step, `BuildLoggerFromConfigFile` docs, flush/dispose
  guidance, min/max level semantics, thread-safety note, **1.x → 2.0 migration** section.
  Fix csproj `Description` grammar. Finalize `<Version>2.0.0</Version>`.
- **Acceptance:** README covers the above; package `Description` reads correctly; version is 2.0.0.

## Acceptance criteria (every phase)

Build clean (zero warnings); `dotnet test` green including the phase's new/updated tests;
the finding's behavior verified; roadmap + this plan's phase status updated; completion doc
`docs/done/CODE-REVIEW-001-PHASENN.md` written.
