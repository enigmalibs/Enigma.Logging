# CODE-REVIEW-001-PHASE06 — [Low] L3: docs polish (DONE)

## Summary

The README was thin (no install step, no `BuildLoggerFromConfigFile` docs, no flush/dispose or
level-semantics guidance, no thread-safety note) and predated the 2.0 API reshape from PHASE01–05
(it still showed `BuildLogger` returning a bare `ILogger`). The package `Description` also had a
grammar error ("library that build NLog logger").

Rewrote `README.md` to match the actual 2.0 surface and cover every item the plan calls for, and
fixed the csproj `Description`. This is a **docs-only phase** — no library code changed, so no new
tests were added; the acceptance criteria are verified by inspection plus a clean build/test run
(the csproj edit touches package metadata, so both were run to confirm no regression).

The README documents:

- **Install** — `dotnet add package NLogLoggerBuilder`.
- **Quick start** — `new NLogLoggerProviderBuilder()` → add targets → `BuildLogger` returns a
  `using`-disposed `NLogLoggerHandle`; get the logger via `.Logger`.
- **Getting loggers** — `.Logger`, `.CreateLogger<T>()`, `.Factory.CreateLogger(name)`.
- **Available target extensions** — table of all five `Add*Target` methods + the generic
  `AddTarget` / `AddTargetWithConfiguration`; the SQLite database example is preserved.
- **`BuildLoggerFromConfigFile`** — building from an NLog XML config file (notes that in-code
  targets are ignored on that path).
- **Log level semantics** — `minLevel`/`maxLevel` bound the level range; full `LogLevel` → NLog
  level mapping table including `None` → `Off`.
- **Logger name scoping** — the `loggerNamePattern` parameter (PHASE05) with an example.
- **Flush & dispose** — `Dispose()` (flush + shutdown, idempotent) vs `Flush()` (checkpoint
  without teardown); dispose at shutdown so buffered targets are not lost.
- **Single-use builder** — build-once guard + `ArgumentNullException` on null args.
- **Thread safety** — loggers/`LogFactory` are thread-safe for logging; the builder is not (it is
  single-use, configure-then-build).
- **Using with DI** — register the builder transient; how it relates to `AddLogging`/`AddNLog`.
- **1.x → 2.0 migration** — return-type change, single-use builder, `ArgumentNullException`, plus
  the new additive APIs.

## Files/modules touched

**Modified**
- `README.md` — full rewrite (see summary); the packaged README (`PackageReadmeFile`).
- `src/NLogLoggerBuilder/NLogLoggerBuilder.csproj` — `Description` grammar fixed and expanded;
  `<Version>` confirmed at `2.0.0` (already set by PHASE01, left unchanged).
- `docs/roadmap.md`, `docs/plan/CODE-REVIEW-001.md` — PHASE06 `TODO → IN PROGRESS → DONE`; the
  CODE-REVIEW-001 item row flipped to `DONE` (final phase).

## Deviations & follow-ups

- **`<Version>` was already `2.0.0`.** PHASE01 carried the bump per the plan, so this phase only
  confirmed it rather than changing it. The plan's "Finalize `<Version>2.0.0</Version>`" criterion
  is met.
- **`Description` reworded, not just corrected.** Beyond fixing "build" → "builds" I expanded it to
  mention the fluent target builder, for a clearer NuGet listing. In scope for "docs polish".
- **No release-notes/changelog file added.** The plan asked for a "1.x → 2.0 migration section",
  which lives in the README; no separate `CHANGELOG.md` exists in the repo and none was requested,
  so none was created. Suggested follow-up (optional): add `<PackageReleaseNotes>` to the csproj
  for the 2.0 release.
- **Line endings (CRLF) — recommendation only, no action taken.** As noted in earlier phases, a
  `.gitattributes` with `* text=auto eol=lf` would prevent CRLF↔LF churn; out of scope per the
  house workflow.

## Build/test evidence

- `dotnet build NLogLoggerBuilder.slnx -c Release` → **Build succeeded, 0 Warning(s), 0 Error(s)**
  across all five library TFMs (`netstandard2.0`, `netstandard2.1`, `net472`, `net8.0`, `net9.0`)
  under `TreatWarningsAsErrors`; package built as `NLogLoggerBuilder.2.0.0.nupkg` (+ `.snupkg`).
- `dotnet test --solution NLogLoggerBuilder.slnx -c Release` → **Passed! total: 41, failed: 0**
  (no new tests — docs-only phase).
- Acceptance criteria verified by inspection: README covers install, `BuildLoggerFromConfigFile`,
  flush/dispose, min/max level semantics, thread-safety, and 1.x → 2.0 migration; package
  `Description` reads correctly ("...that builds..."); `<Version>` is `2.0.0`.
