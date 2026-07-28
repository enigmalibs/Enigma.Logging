# FEATURE-3C3D — Enigma.Logging.Serilog + Enigma.Logging.Serilog.UnitTests (DONE)

**Branch:** `feature/feature-3c3d-serilog-adapter` · **Plan:** `docs/plan/FEATURE-3C3D.md` · Single-phase

## Summary

Ported the reviewed `SerilogLoggerBuilder` 1.0.0 snapshot (`docs/reference/serilog/`) into
`src/Enigma.Logging.Serilog`, house-aligned per SPEC §4/§6.2/§11, wired to the shared
`Enigma.Logging.Abstractions` contract, and added the DI entry point `AddSerilogLoggerBuilder`
(SPEC §8). The test suite was ported into `tests/Enigma.Logging.Serilog.UnitTests` and extended with
the `ILoggerHandle`-contract and DI-helper tests (SPEC §9). Both projects were appended to
`Enigma.Logging.slnx`, completing the SPEC §3.4 five-project end-state.

The port is **rename-only** where the plan said it should be — verified mechanically (see
*Build/test evidence*): `SerilogLoggerProviderBuilder` → `LoggerProviderBuilder`,
`SerilogLoggerHandle` → `LoggerHandle`, `namespace SerilogLoggerBuilder` →
`namespace Enigma.Logging.Serilog`. The only substantive additions are the ones the plan specifies:
`LoggerHandle : ILoggerHandle` + the internal `Provider` accessor, `ServiceCollectionExtensions`, the
rebuilt csproj, and the packed README.

## Files/modules touched

**Created — `src/Enigma.Logging.Serilog/`**

| File | Origin |
|---|---|
| `Enigma.Logging.Serilog.csproj` | rebuilt to house standard (SPEC §11) — *not* copied from the snapshot |
| `LoggerProviderBuilder.cs` | port of `SerilogLoggerProviderBuilder.cs` — rename-only |
| `LoggerHandle.cs` | port of `SerilogLoggerHandle.cs` + `ILoggerHandle` + internal `Provider` |
| `LoggerProviderBuilder.Extensions.Console.cs` | port — rename-only (`ConsoleSinkExtensions.AddConsole`) |
| `LoggerProviderBuilder.Extensions.File.cs` | port — rename-only (`FileSinkExtensions.AddFile`) |
| `LoggerProviderBuilder.Extensions.Debug.cs` | port — rename-only (`DebugSinkExtensions.AddDebug`) |
| `ServiceCollectionExtensions.cs` | new — `AddSerilogLoggerBuilder` (SPEC §8) |
| `README.md` | adapted from the snapshot README (new names, badges, DI helper, TFM/MEL note) |

**Created — `tests/Enigma.Logging.Serilog.UnitTests/`**

- `Enigma.Logging.Serilog.UnitTests.csproj` — xUnit v3 / MTP-native, `net10.0`, `+ Microsoft.Extensions.Configuration`.
- Ported (rename-only): `AddSinkTests`, `ArgumentValidationTests`, `BuilderReflection`,
  `BuildLoggerFromConfigurationTests`, `BuildLoggerTests`, `BuildOnceGuardTests`, `CollectingSink`,
  `LevelMappingTests`, `LevelRangeTests`, `LoggerFactoryTests`, `LoggerLifetimeTests`,
  `LoggerNameScopingTests`.
- New: `LoggerHandleContractTests.cs` (3 tests), `ServiceCollectionExtensionsTests.cs` (7 tests).

**Modified**

- `Enigma.Logging.slnx` — appended the two `<Project>` rows (`/src/`, `/tests/`).
- `docs/roadmap.md`, `docs/plan/FEATURE-3C3D.md` — status `TODO` → `IN PROGRESS` → `DONE`.

## Acceptance criteria

| # | Criterion | Outcome |
|---|---|---|
| 1 | Zero-warning build across `netstandard2.0;net8.0;net10.0`, no NU16xx | ✅ Met — 0 warnings, 0 errors (Debug solution build + Release pack) |
| 2 | Green tests incl. config test, contract tests, DI tests (flush, no `ObjectDisposedException`) | ✅ Met — 51 Serilog tests, 103 solution-wide, 0 failed |
| 3 | Public API matches SPEC §6.2/§6.3/§8; reviewed behavior preserved | ✅ Met — verified against the generated XML doc member list; port proven rename-only by diff |
| 4 | Packaging & docs (SPEC §11 metadata, packed README + LICENSE, no `GeneratePackageOnBuild`), slnx rows | ✅ Met — nupkg + snupkg inspected |
| 5 | Workflow artifacts (statuses, this completion doc) | ✅ Met |
| + | SPEC §4 namespace-vs-global clash handled | ✅ Met — library compiles on short names (usings above the file-scoped namespace); `global::` applied in `ArgumentValidationTests` |

## Build/test evidence

- `dotnet build Enigma.Logging.slnx` → **Build succeeded, 0 Warning(s), 0 Error(s)** (5 projects; the
  Serilog library built for all three TFMs).
- `dotnet test --solution Enigma.Logging.slnx` → **Passed!** `total: 103, failed: 0, succeeded: 103`
  (Serilog project alone: `total: 51`).
- `dotnet pack src/Enigma.Logging.Serilog -c Release` → `Enigma.Logging.Serilog.1.0.0.nupkg` +
  `.snupkg`, 0 warnings. Package contains `lib/{netstandard2.0,net8.0,net10.0}/…{dll,xml}`,
  `README.md`, `LICENSE.md`; nuspec carries the SPEC §11 metadata and **no** direct
  `Microsoft.Extensions.*` dependency.
- **Rename-only proof.** Each ported file was diffed against the snapshot passed through the rename
  substitutions; `LoggerProviderBuilder.cs`, the three sink extensions, and all 12 ported test files
  are byte-identical to their renamed originals. `LoggerHandle.cs` differs only by the three planned
  additions (`using Enigma.Logging.Abstractions;`, `: ILoggerHandle`, `_provider` + `internal
  ILoggerProvider Provider`, and the extended `<remarks>`).
- **SPEC §10 Serilog 3→4 API check (snapshot built against 4.3.0, solution pins 4.4.0 +
  `Serilog.Extensions.Logging` 9.0.2): no removed-API usage.** `LoggerConfiguration`,
  `MinimumLevel.Verbose()`, `Enrich.FromLogContext()`, `WriteTo.Logger(subLogger => …)`,
  `Filter.ByIncludingOnly(...)`, `LoggerSinkConfiguration`, `ReadFrom.Configuration(...)`,
  `new SerilogLoggerProvider(logger, dispose: false)`, `writeTo.Console/File/Debug(outputTemplate:)`,
  `LogEvent`/`ScalarValue`/`LogEventPropertyValue`/`LogEventLevel` all compiled clean with zero
  warnings, and the behavioral suite (level ranges, name scoping, config path, lifetime) passes
  unchanged.
- **MEL floor verified (SPEC §7).** Restore graph resolves `Microsoft.Extensions.Logging` **9.0.0** on
  all three TFMs (`netstandard2.0`, `net8.0`, `net10.0`) via `Serilog.Extensions.Logging` 9.0.2 — as
  predicted, and with no NU1605/NU1608. The snapshot's direct MEL 8.0.0 /
  `Microsoft.Extensions.Configuration.Abstractions` 8.0.0 pins were dropped, as the plan required.

## Deviations & follow-ups

1. **DI helper: the handle is registered via a factory delegate, not as a pre-built instance.** The plan
   (§`ServiceCollectionExtensions` step 3) and SPEC §8.3 both write
   `services.AddSingleton<ILoggerHandle>(handle);`. Implemented as
   `services.AddSingleton<ILoggerHandle>(_ => handle);` — same instance and lifetime, but the container
   owns disposal, which is what SPEC §8.3's "container disposes the singleton `ILoggerHandle` on
   shutdown → guaranteed final flush" actually requires (Microsoft DI disposes only the singletons it
   creates itself). This is the identical correction already made and documented in FEATURE-4AF5
   (NLog); the `DisposingContainer_DisposesTheOwnedHandle` test is the guard. **SPEC §8.3's snippet is
   still literally wrong for both adapters** — worth a one-line fix in a later dev.
2. **No non-owning `ILoggerProvider` wrapper needed.** The plan's fallback (§`ServiceCollectionExtensions`
   step 5) was not required: `DisposingContainer_FlushesBufferedOutput_WithoutThrowing` passes with no
   `ObjectDisposedException`, so the provider is registered directly via the internal `Provider`
   accessor. Why it is benign here: the provider is created `dispose: false`, the handle's inner
   `LoggerFactory` registers ctor-supplied providers non-owningly, and `SerilogLoggerProvider.Dispose`
   with `dispose: false` does not touch the Serilog logger — so only `handle.Dispose()` closes it, once.
3. **DI routing test asserts at `Information`, not `Trace`.** `AddLogging()`'s default MEL filter level
   gates below-`Information` events before they reach any provider, so the DI routing test logs
   `LogInformation` (matching the NLog suite). Verified empirically during the build with a throwaway
   probe test: a `LogTrace` through an injected `ILogger<T>` never reaches the sink, while the same
   call on the handle does. The `Trace`-through-the-full-range behavior is still
   covered directly on the handle by `LoggerFactoryTests.CreateLoggerOfT_WritesCategorizedTraceEntryToSink`.
4. **`Logger` post-dispose left unguarded** (SPEC §5, settled in the plan): `LoggerHandle.Logger` returns
   its cached reference after `Dispose`; only `Factory`/`CreateLogger<T>` throw. Asserted as such in
   `LoggerHandleContractTests.AfterDispose_FactoryAndCreateLoggerThrow_ButLoggerStaysAccessible`.
5. **Line endings:** no recommendation needed — every new file is LF, consistent with
   `.gitattributes` (`* text=auto eol=lf`); no CRLF churn appeared in the diff.
6. **The three typed sink extensions are covered for argument validation only** — a pre-existing
   property of the reviewed snapshot suite, carried over unchanged rather than widened here:
   `AddConsole`/`AddFile`/`AddDebug` are asserted for null-argument behavior (plus `AddConsole` in the
   single-use guard test), while emission behavior is asserted through `AddSink` + `CollectingSink`,
   which is the code path all three delegate to. Writing to the real console/debug output is not
   assertable in the test host. Widening this is optional follow-up, not a regression.
