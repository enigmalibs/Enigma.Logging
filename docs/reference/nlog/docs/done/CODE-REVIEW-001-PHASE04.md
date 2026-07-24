# CODE-REVIEW-001-PHASE04 — [Medium] M4: build-once guard (DONE)

## Summary

Previously, once `BuildLogger`/`BuildLoggerFromConfigFile` had loaded configuration into the owned
`LogFactory`, a later `AddTarget` still mutated the in-memory `LoggingConfiguration` but that change was
never reloaded into the factory — so it **silently no-oped**. A second `BuildLogger` call re-loaded config
onto the same already-configured factory. Neither behavior was documented, and both are surprising.

The builder is now **single-use**, enforced by a single private `_built` flag:

- A successful `BuildLogger` or `BuildLoggerFromConfigFile` sets `_built = true` (after the config load
  succeeds), sealing the builder.
- After that, `AddTarget<T>`, `AddTargetWithConfiguration<T>`, `BuildLogger`, and
  `BuildLoggerFromConfigFile` all throw `InvalidOperationException` (shared message: *"This builder has
  already built a logger; a builder is single-use. Create a new NLogLoggerProviderBuilder to build another
  logger."*).

This removes the silent `AddTarget` no-op and the repeated-`BuildLogger` re-load in one coherent contract:
**add all targets, build once, then discard the builder** (the built `NLogLoggerHandle` owns the logger's
lifetime; PHASE01). Contract is documented via a class-level `<remarks>` and per-method `<exception>` XML
doc tags.

No signature changed — this is a behavioral tightening on the public surface (a previously silent path now
throws). The breaking version bump already landed in PHASE01, so the library stays **2.0.0**.

## Design note (matches, and slightly extends, the plan)

The plan named the fix on `BuildLogger`/`AddTarget` and explicitly allowed "a documented, tested reuse
contract." PHASE01–03 had added a second build entry point (`BuildLoggerFromConfigFile`) and a second add
entry point (`AddTargetWithConfiguration`), so the guard was applied to **all four** methods to keep the
single-use contract coherent, rather than only the two the finding text listed. The guard in
`AddTargetWithConfiguration` sits **before** `config.Invoke(target)`, so a sealed builder never runs the
caller's config callback (same self-guarding rationale as PHASE03).

## Files/modules touched

**Created**
- `tests/NLogLoggerBuilder.Tests/BuildOnceGuardTests.cs` — 5 tests: `AddTarget`, `AddTargetWithConfiguration`,
  an `Add*Target` extension (`AddConsoleTarget`, covering the delegation path), a second `BuildLogger`, and
  `BuildLoggerFromConfigFile` — each after a successful build asserts `InvalidOperationException`.

**Modified**
- `src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs`
  - Added `private bool _built;` and a shared `private const string AlreadyBuiltMessage`.
  - Added an `if (_built) throw new InvalidOperationException(AlreadyBuiltMessage);` guard to
    `BuildLogger`, `BuildLoggerFromConfigFile`, `AddTarget<T>`, and `AddTargetWithConfiguration<T>`; set
    `_built = true` after each build method's config load succeeds.
  - Added a class-level `<remarks>` documenting the single-use contract and `<exception>` XML doc tags for
    the new `InvalidOperationException` cases (extended `BuildLogger`'s existing tag).
- `docs/roadmap.md` — PHASE04 status `TODO → IN PROGRESS → DONE` (item CODE-REVIEW-001 stays `IN PROGRESS`;
  PHASE05/PHASE06 remain `TODO`).

## Deviations & follow-ups

- **Guard applied to all four methods, not just the two named** — see *Design note*. Deliberate; keeps the
  single-use contract coherent and closes the repeated-`BuildLogger` re-load the finding also called out.
- **`BuildLoggerFromConfigFile_AfterBuild` uses no real config file** — the `_built` guard fires before any
  file access, so the test needs no `nlog.config` on disk; it asserts the guard, not file loading.
- **Documentation is code-level only** (XML docs + `<remarks>`). README migration/usage coverage of the
  single-use contract is left to **PHASE06** (docs polish), per the plan's phase split.
- **Line endings (CRLF):** no action needed — touched files are LF; this dev introduced no CRLF↔LF churn.

## Build/test evidence

- `dotnet build -c Release` → **Build succeeded, 0 Warning(s), 0 Error(s)** across all 5 library TFMs
  (`netstandard2.0`, `netstandard2.1`, `net472`, `net8.0`, `net9.0`) under `TreatWarningsAsErrors`; package
  built as `NLogLoggerBuilder.2.0.0.nupkg`.
- `dotnet test -c Release --no-build` → **Passed! total: 35, failed: 0, skipped: 0** (30 pre-existing + 5
  new `BuildOnceGuardTests`).
