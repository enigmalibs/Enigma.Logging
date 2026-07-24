# FEATURE-001 — Serilog logger builder library

**Status:** DONE · **Type:** FEATURE (single-phase) · **Suggested branch:** `feature/feature-001-serilog-logger-builder`

## Objective

Greenfield .NET library `SerilogLoggerBuilder` that mirrors the sibling `NLogLoggerBuilder` (`/home/jo/Dev/JCL/NLogLoggerBuilder`) in purpose, house conventions, project scaffolding, and API shape — but backed by **Serilog** instead of NLog. It provides a fluent, code-first, single-use builder that configures Serilog sinks (with per-sink level range + logger-name filtering) and returns a disposable handle exposing `Microsoft.Extensions.Logging.ILogger` / `ILoggerFactory` / `ILogger<T>`.

## Context

The sibling wraps NLog behind `NLogLoggerProviderBuilder` → disposable `NLogLoggerHandle`. This project reproduces that model over Serilog, adapting only where Serilog's model diverges: sinks + `LoggerConfiguration` (per-sink *minimum* level only) instead of NLog targets + rules (min/max/name-pattern); output templates instead of layouts; `IConfiguration` instead of NLog XML config. Not a binary drop-in replacement — distinct package id and namespace.

## Public API (namespace `SerilogLoggerBuilder`, file-scoped)

### `SerilogLoggerProviderBuilder` (public, mutable, fluent, single-use)
- `static string DefaultOutputTemplate { get; }` — idiomatic Serilog template, e.g. `"{Timestamp:yyyy-MM-dd HH:mm:ss.fff} | {Level:u3} | {SourceContext} | {Message:lj}{NewLine}{Exception}"`; `Enrich.FromLogContext()` enabled. No thread-id/GC/callsite enrichers.
- Typed sink methods (Serilog-idiomatic **short** names), each applying `DefaultOutputTemplate` by default:
  - `AddConsole(…, LogLevel minLevel = Trace, LogLevel maxLevel = Critical, string loggerNamePattern = "*")`
  - `AddFile(…)`, `AddDebug(…)`
- Generic escape hatch: `AddSink(ILogEventSink sink, LogLevel minLevel = Trace, LogLevel maxLevel = Critical, string loggerNamePattern = "*")` plus an `Action<LoggerSinkConfiguration>` overload — analog of NLog's `AddTarget<T>`.
- `SerilogLoggerHandle BuildLogger(string name)`
- `SerilogLoggerHandle BuildLoggerFromConfiguration(string name, IConfiguration configuration)` — via `Serilog.Settings.Configuration`; in-code sinks ignored on this path (mirrors NLog's file-config semantics).
- **Contracts (mirror sibling):** single-use build-once guard (`_built` bool; post-build `Add*`/second `Build*` throw `InvalidOperationException` with an `AlreadyBuiltMessage` const); `BuildLogger` with zero sinks throws `InvalidOperationException`; every public method null-checks and throws `ArgumentNullException(nameof(...))`.

### `SerilogLoggerHandle : IDisposable` (sealed)
- `internal` constructor (only the builder creates it).
- `ILogger Logger { get; }`
- `ILoggerFactory Factory { get; }` — throws `ObjectDisposedException` after dispose.
- `ILogger<T> CreateLogger<T>()` — throws `ObjectDisposedException` after dispose.
- `void Dispose()` — `CloseAndFlush` the Serilog logger + dispose the `LoggerFactory`/provider; idempotent. **No `Flush()` method** (Serilog has no flush-without-close).

### Full-fidelity level/name model
- Each sink wired as a Serilog **sub-logger**: `WriteTo.Logger(lc => lc.Filter.ByIncludingOnly(evt => level in [min,max] && SourceContext matches pattern).WriteTo.<sink>(...))`. Root `MinimumLevel` set low enough (Verbose) that events reach sub-loggers; per-sink filter enforces the range + name pattern.
- Level map `Microsoft.Extensions.Logging.LogLevel` → `Serilog.Events.LogEventLevel`: Trace→Verbose, Debug→Debug, Information→Information, Warning→Warning, Error→Error, Critical→Fatal. `None`/out-of-range → sink disabled (filter rejects all) — Serilog has no `Off` level.
- `loggerNamePattern` NLog-style wildcard (`*`/`?`) matched against Serilog `SourceContext`; default `"*"` matches all.

### Bridge to Microsoft.Extensions.Logging
`new LoggerFactory(new[] { new SerilogLoggerProvider(serilogLogger, dispose: true) })`, then `CreateLogger(name)`.

## Scope decisions
- **No DI/hosting extensions** (mirror sibling); README points DI users to Serilog's own `AddSerilog`/`UseSerilog`.
- **Sinks shipped:** Console (`Serilog.Sinks.Console`, themed by default — also covers NLog's ColoredConsole), File (`Serilog.Sinks.File`), Debug (`Serilog.Sinks.Debug`). No DB sink — generic `AddSink` covers everything else.

## Project scaffolding (house conventions, mirror sibling)
- `SerilogLoggerBuilder.slnx` (XML solution) listing both projects.
- `Directory.Build.props`: `LangVersion 14`, `Nullable enable`, `TreatWarningsAsErrors true`, `ImplicitUsings disable` (explicit usings + `using X = …` aliases to disambiguate M.E.L `LogLevel`/`ILogger` vs Serilog `LogEventLevel`/`Serilog.ILogger`).
- `global.json`: `{ "test": { "runner": "Microsoft.Testing.Platform" } }`.
- **Library** `src/SerilogLoggerBuilder/SerilogLoggerBuilder.csproj`:
  - `TargetFrameworks`: `netstandard2.0;net8.0;net9.0`.
  - Packaging: `PackageId=SerilogLoggerBuilder`, `Version=1.0.0`, `Authors=Josué Clément`, `Copyright © 2026 Josué Clément`, Serilog-worded `Description`, `PackageTags=serilogloggerbuilder serilog logging open-source`, `Repository/ProjectUrl=github.com/josueclement/SerilogLoggerBuilder`, `PackageReadmeFile=README.md`, `PackageLicenseFile=LICENSE.md`, `IncludeSymbols=True` (snupkg), `GeneratePackageOnBuild=True`, `GenerateDocumentationFile=True`.
  - Deps: `Serilog` (latest stable 4.x), `Serilog.Extensions.Logging`, `Serilog.Settings.Configuration`, `Serilog.Sinks.Console`, `Serilog.Sinks.File`, `Serilog.Sinks.Debug`, `Microsoft.Extensions.Logging 8.0.0`, `Microsoft.Extensions.Configuration.Abstractions` (for the `IConfiguration` param type).
- **Tests** `tests/SerilogLoggerBuilder.Tests/SerilogLoggerBuilder.Tests.csproj`: `net10.0`, `OutputType=Exe`, `IsPackable=false`, only `xunit.v3` (3.2.2).
- `LICENSE.md` (MIT, © 2026 Josué Clément), `.gitignore` (VS standard), `README.md` (mirror sibling structure adapted to Serilog).
- One type per file; extension files `SerilogLoggerProviderBuilder.Extensions.<Sink>.cs`.

## Testing (xUnit v3, `Method_Scenario_ExpectedResult`, sealed classes)
Behavioral-first (Serilog is less introspectable than NLog's config object — write to a file/in-memory sink and assert output), plus a white-box level-map test via `InternalsVisibleTo`/reflection helper. Coverage areas mirror the sibling:
- Level mapping table (incl. `None`/out-of-range).
- One sink → one sub-logger wiring.
- Build with no sink throws; argument-null across all public entry points; build-once guard; use-after-dispose throws; idempotent Dispose.
- Logger-name scoping (`loggerNamePattern` filters by `SourceContext`; default `"*"` matches all) — behavioral.
- Level-range (min/max) filtering — behavioral.
- Dispose flushes a buffered file sink to disk.
- `BuildLoggerFromConfiguration` builds from an in-memory `IConfiguration` and logs.

## Acceptance criteria
1. Clean build, zero warnings, all TFMs (`TreatWarningsAsErrors` on).
2. `dotnet test --solution SerilogLoggerBuilder.slnx` green (Microsoft.Testing.Platform).
3. Full-fidelity `min/max/loggerNamePattern` behavior; short-name sink methods (`AddConsole`/`AddFile`/`AddDebug`) + `AddSink`; both `BuildLogger` paths work.
4. Single-use guard, null validation, no-sink guard, `ObjectDisposedException`, and the level map — all enforced and tested.
5. README + XML docs complete; NuGet package generated on build.
6. `docs/roadmap.md` + this plan updated; `docs/done/FEATURE-001.md` written at completion.

## Assumptions & defaults (low-impact, applied without asking)
- Serilog pinned to latest stable 4.x; `Microsoft.Extensions.Logging 8.0.0` + `xunit.v3 3.2.2` (mirror sibling).
- Package `Version 1.0.0` (fresh package); MIT license, © 2026; repo URL `github.com/josueclement/SerilogLoggerBuilder`; README without badges (mirror sibling).
- `BuildLoggerFromConfiguration` ignores in-code sinks (mirrors NLog's config-file path).
- `LogLevel.None`/out-of-range → sink disabled (Serilog has no `Off` level).

## Verification (at build time)
- `dotnet build SerilogLoggerBuilder.slnx -warnaserror` → 0 warnings across TFMs.
- `dotnet test --solution SerilogLoggerBuilder.slnx` → all green.
- Manual smoke: fluent-build a console+file logger, log at several levels, confirm level-range + name-pattern filtering and flush-on-dispose; build from an in-memory `IConfiguration` and confirm output.

## Follow-ups (out of scope — not acted on)
- No CI (`.github/`) and no `.editorconfig` in the sibling — could add later.
- `.gitattributes` `* text=auto eol=lf` recommendation (line-ending hygiene) — recommendation only.
- Optional extra sinks later (rolling file, async wrapper, a DB sink).
