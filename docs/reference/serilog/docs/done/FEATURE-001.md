# FEATURE-001 — Serilog logger builder library (completion record)

**Status:** DONE · **Branch:** `feature/feature-001-serilog-logger-builder`

## Summary

Greenfield .NET library `SerilogLoggerBuilder` mirroring the sibling `NLogLoggerBuilder` in purpose,
house conventions, scaffolding and API shape, but backed by **Serilog**. Provides a fluent, code-first,
single-use `SerilogLoggerProviderBuilder` that configures Serilog sinks (each with a per-sink level
range + logger-name pattern) and returns a disposable `SerilogLoggerHandle` exposing
`Microsoft.Extensions.Logging.ILogger` / `ILoggerFactory` / `ILogger<T>`.

Full-fidelity level/name model: each sink is wired as a Serilog **sub-logger** whose
`Filter.ByIncludingOnly` predicate enforces the `[minLevel, maxLevel]` range and the (NLog-style
wildcard) logger-name pattern matched against the event's `SourceContext`. Root and each sub-logger run
at `Verbose` so the filter is the sole gate. Bridged to M.E.L via `SerilogLoggerProvider` +
`LoggerFactory`.

## Files / modules touched

**Created — root scaffolding**
- `Directory.Build.props` — LangVersion 14, Nullable enable, TreatWarningsAsErrors true, ImplicitUsings disable.
- `global.json` — Microsoft.Testing.Platform runner.
- `SerilogLoggerBuilder.slnx` — XML solution listing both projects.
- `LICENSE.md` — MIT, © 2026 Josué Clément.
- `.gitignore` — standard VS ignore (copied from sibling).
- `README.md` — Serilog-adapted usage docs (no badges), mirroring sibling structure.

**Created — library `src/SerilogLoggerBuilder/`**
- `SerilogLoggerBuilder.csproj` — TFMs `netstandard2.0;net8.0;net9.0`; packaging (PackageId `SerilogLoggerBuilder`, v1.0.0, snupkg, `GeneratePackageOnBuild`, `GenerateDocumentationFile`); dependencies pinned (see below).
- `SerilogLoggerProviderBuilder.cs` — builder: `DefaultOutputTemplate`, `BuildLogger`, `BuildLoggerFromConfiguration`, `AddSink` (instance + delegate overloads), single-use/no-sink guards, private `ConvertToSerilogLevel`, wildcard name matcher, sub-logger wiring.
- `SerilogLoggerHandle.cs` — sealed disposable handle: `Logger`, `Factory`, `CreateLogger<T>`, `Dispose` (flush+close, idempotent, use-after-dispose throws). **No `Flush()`** (Serilog has no flush-without-close).
- `SerilogLoggerProviderBuilder.Extensions.Console.cs` — `AddConsole` (themed).
- `SerilogLoggerProviderBuilder.Extensions.File.cs` — `AddFile(path, …)`.
- `SerilogLoggerProviderBuilder.Extensions.Debug.cs` — `AddDebug`.

**Created — tests `tests/SerilogLoggerBuilder.Tests/`** (xUnit v3 3.2.2, MTP, `net10.0`, 40 tests)
- `SerilogLoggerBuilder.Tests.csproj`, `CollectingSink.cs` (in-memory `ILogEventSink`), `BuilderReflection.cs`.
- `LevelMappingTests.cs`, `AddSinkTests.cs`, `ArgumentValidationTests.cs`, `BuildLoggerTests.cs`, `BuildOnceGuardTests.cs`, `LoggerFactoryTests.cs`, `LoggerLifetimeTests.cs`, `LevelRangeTests.cs`, `LoggerNameScopingTests.cs`, `BuildLoggerFromConfigurationTests.cs`.

**Modified**
- `docs/roadmap.md`, `docs/plan/FEATURE-001.md` — status → IN PROGRESS → DONE.

## Dependency versions (pinned)

- `Serilog` 4.3.0; `Serilog.Extensions.Logging` 8.0.0; `Serilog.Settings.Configuration` 8.0.0.
- `Serilog.Sinks.Console` 6.1.1; `Serilog.Sinks.File` 7.0.0; `Serilog.Sinks.Debug` 3.0.0.
- `Microsoft.Extensions.Logging` 8.0.0; `Microsoft.Extensions.Configuration.Abstractions` 8.0.0.
- Test project adds `Microsoft.Extensions.Configuration` 8.0.0 (for `ConfigurationBuilder`/`AddInMemoryCollection`).

The M.E.L floor was kept at 8.0.0 (plan intent + best library practice) by pairing the 8.0-era Serilog
integration packages with Serilog 4.3.0; runtime compatibility of that pairing is proven green by the
full test suite.

## Deviations & follow-ups

Faithful to the plan; the following are adaptations where Serilog's model diverges from the plan's
literal wording, none of which change the specified behavior:

1. **Handle disposal uses `SerilogLoggerProvider(logger, dispose: false)` + explicit
   `_serilogLogger.Dispose()`** rather than the plan's literal `dispose: true`. This gives the handle
   sole, single ownership of the Serilog logger's lifetime and avoids disposing the logger twice, while
   still flushing+closing sinks on dispose (verified by the buffered-file test and smoke).
2. **Each sub-logger is pinned to `MinimumLevel.Verbose()`** (not called out in the plan). A fresh nested
   `LoggerConfiguration` defaults to `Information` and would silently drop Trace/Debug before the
   inclusion filter runs; pinning it Verbose makes the filter the sole gate. Confirmed by the Trace-level
   `CreateLogger<T>` test and the default-range test.
3. **`ConvertToSerilogLevel` returns `LogEventLevel?`** — `LogLevel.None` / out-of-range map to `null`
   (sink disabled), since Serilog has no `Off` level. A null bound makes the sink's filter reject all
   events (tested behaviorally + white-box).
4. **Typed sink extensions take `string? outputTemplate = null`** and resolve to `DefaultOutputTemplate`
   when null, because `DefaultOutputTemplate` is a property and cannot be a compile-time default
   parameter value. `AddFile` additionally requires a `path` (Serilog's file sink needs one).
5. **Extension class names use Serilog "sink" terminology** (`ConsoleSinkExtensions`, `FileSinkExtensions`,
   `DebugSinkExtensions`) vs the sibling's "target".

Follow-ups (out of scope, not acted on):
- **Line endings (recommendation only):** no `.gitattributes` present. Consider adding
  `* text=auto eol=lf` to normalize line endings on this new repo. No action taken (per house policy,
  line-ending changes are the user's call).
- Optional extra sinks later (rolling file, async wrapper, DB sink) — the generic `AddSink` already
  covers them.
- No CI (`.github/`) and no `.editorconfig` (mirrors sibling) — could add later.

## Build / test evidence

- `dotnet build SerilogLoggerBuilder.slnx -warnaserror` → **Build succeeded, 0 Warning(s), 0 Error(s)**
  across `netstandard2.0`, `net8.0`, `net9.0`; NuGet package + symbols generated
  (`SerilogLoggerBuilder.1.0.0.nupkg` / `.snupkg`).
- `dotnet test --solution SerilogLoggerBuilder.slnx` → **Passed! total: 40, failed: 0, skipped: 0**
  (Microsoft.Testing.Platform, net10.0).
- Manual end-to-end smoke (console + file, level + name filtering, flush-on-dispose, `IConfiguration`
  path) ran green in a throwaway app and was then discarded: file sink correctly included the in-range,
  name-matching Warning and excluded both the below-min Information and the non-matching `Other.*` Error;
  the config path wrote its entry.
