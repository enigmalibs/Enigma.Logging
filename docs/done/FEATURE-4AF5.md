# FEATURE-4AF5 — Enigma.Logging.NLog + Enigma.Logging.NLog.UnitTests — DONE

**Branch:** `feature/feature-4af5-nlog-adapter` (cut from `feature/feature-5c7b-abstractions` @ `f01e38f`)
**Plan:** `docs/plan/FEATURE-4AF5.md` · **Spec:** `docs/reference/SPEC.md` §1, §2, §4, §6.1/§6.3, §7, §8, §9, §10, §11

## Summary

Ported the reviewed `NLogLoggerBuilder` 2.0.0 snapshot (`docs/reference/nlog/`) into the house-aligned
package **`Enigma.Logging.NLog`**, renamed per SPEC §4 (`NLogLoggerProviderBuilder` →
`LoggerProviderBuilder`, `NLogLoggerHandle` → `LoggerHandle`, namespace `Enigma.Logging.NLog`), upgraded
to **NLog 6** with the transitive-MEL dependency strategy, wired to the shared
`IFlushableLoggerHandle` contract from FEATURE-5C7B, and added the `AddNLogLoggerBuilder` DI entry point.
Behavior is identical to the snapshot: single-use builder guard, full null-validation with the same
`ParamName`s, per-target level range, `loggerNamePattern` scoping, and the same flush/dispose
choreography — the `DefaultLayout` string and the MEL→NLog level map are byte-for-byte the snapshot's.

The test suite is the snapshot's nine files ported and renamed, plus the two new suites the plan calls
for (`LoggerHandleContractTests`, `ServiceCollectionExtensionsTests`): **52 tests, all green**.

All real-NLog references carry `global::NLog` — no `using NLog…;` directive exists in either project's
`.cs` files, so the SPEC §4 namespace clash (`NLog` binding to `Enigma.Logging.NLog`) cannot bite. The
one place a qualifier is not enough is documented below.

## Files/modules touched

**Created — library (`src/Enigma.Logging.NLog/`)**

| Path | What |
|---|---|
| `Enigma.Logging.NLog.csproj` | Three TFMs, SPEC §11 packaging metadata, version-less `NLog`/`NLog.Extensions.Logging`/`NLog.Database` refs + `ProjectReference` to Abstractions, README/LICENSE pack items. |
| `LoggerProviderBuilder.cs` | Ported builder: `DefaultLayout`, `BuildLogger`, `BuildLoggerFromConfigFile`, `AddTarget`, `AddTargetWithConfiguration`, private `ConvertToNLogLevel`. |
| `LoggerHandle.cs` | Ported handle, now `: IFlushableLoggerHandle`, plus the `internal ILoggerProvider Provider` accessor for the DI helper. |
| `LoggerProviderBuilder.Extensions.ConsoleTarget.cs` | `ConsoleTargetExtensions.AddConsoleTarget`. |
| `LoggerProviderBuilder.Extensions.ColoredConsoleTarget.cs` | `ColoredConsoleTargetExtensions.AddColoredConsoleTarget`. |
| `LoggerProviderBuilder.Extensions.FileTarget.cs` | `FileTargetExtensions.AddFileTarget`. |
| `LoggerProviderBuilder.Extensions.DatabaseTarget.cs` | `DatabaseTargetExtensions.AddDatabaseTarget`. |
| `LoggerProviderBuilder.Extensions.DebugSystemTarget.cs` | `DebugSystemTargetExtensions.AddDebugSystemTarget`. |
| `ServiceCollectionExtensions.cs` | `AddNLogLoggerBuilder(name, configure)` — SPEC §8 contract. |
| `README.md` | Packed package README (badges, quick start, target table, level/scoping semantics, flush/dispose, single-use, thread safety, DI helper, TFMs + MEL floors, license). |

**Created — tests (`tests/Enigma.Logging.NLog.UnitTests/`)**

| Path | What |
|---|---|
| `Enigma.Logging.NLog.UnitTests.csproj` | SPEC §9 MTP-native skeleton: `net10.0`, `Exe`, `xunit.v3` only. |
| `BuilderReflection.cs` · `AddTargetTests.cs` · `ArgumentValidationTests.cs` · `BuildLoggerTests.cs` · `BuildOnceGuardTests.cs` · `LevelMappingTests.cs` · `LoggerFactoryTests.cs` · `LoggerLifetimeTests.cs` · `LoggerNameScopingTests.cs` | The nine ported snapshot files (renamed types, `global::NLog.*` on inline references). |
| `LoggerHandleContractTests.cs` | **New** — `ILoggerHandle`/`IFlushableLoggerHandle` contract incl. post-dispose semantics. |
| `ServiceCollectionExtensionsTests.cs` | **New** — DI helper: null-args, chaining, `ILogger<T>` routing, resolvability, flush + handle disposal on container shutdown. |

**Created — docs:** `docs/done/FEATURE-4AF5.md` (this file).

**Modified**

| Path | What |
|---|---|
| `Enigma.Logging.slnx` | Appended the library row under `/src/` and the test row under `/tests/` (that folder element was self-closing; expanded to hold the row). |
| `docs/roadmap.md` | FEATURE-4AF5 row `TODO → IN PROGRESS → DONE`. |
| `docs/plan/FEATURE-4AF5.md` | Header status `TODO → IN PROGRESS → DONE`. |

**Deleted** — none.

## Acceptance criteria

| # | Criterion | Result |
|---|---|---|
| 1 | Zero-warning build, all three TFMs, no NU1605/NU1608 | ✅ Met — Debug **and** Release: 0 Warning(s), 0 Error(s) |
| 2 | Green `dotnet test` (MTP), ported + new tests | ✅ Met — 52/52 passed |
| 3 | New tests present & meaningful (`LoggerHandleContractTests`, `ServiceCollectionExtensionsTests`) | ✅ Met — 10 new tests; the DI flush/ownership test found a real defect (see Deviations) |
| 4 | Public API matches SPEC §6.1/§6.3/§8; behavior identical to snapshot | ✅ Met — verified against the generated XML doc member list |
| 5 | Docs & tracking (packed README, slnx rows, statuses, completion doc) | ✅ Met |
| + | All real-NLog references `global::`-qualified | ✅ Met — clean compile under `namespace Enigma.Logging.NLog` |

## Build/test evidence

**Restore** — clean, **no NU16xx**. The nupkg's dependency groups prove the transitive-MEL strategy held:
each of the three TFM groups carries exactly four dependencies — `Enigma.Logging.Abstractions 1.0.0`,
`NLog 6.1.4`, `NLog.Database 6.0.3`, `NLog.Extensions.Logging 6.1.4` — and **no
`Microsoft.Extensions.*` entry** (SPEC §3.3/§7).

**Build (DoD 1)**

```
dotnet build Enigma.Logging.slnx            → Build succeeded.  0 Warning(s)  0 Error(s)
dotnet build Enigma.Logging.slnx -c Release → Build succeeded.  0 Warning(s)  0 Error(s)
    Enigma.Logging.NLog -> bin/Release/{netstandard2.0,net8.0,net10.0}/Enigma.Logging.NLog.dll
```

No CS1591/CS1574 with `GenerateDocumentationFile` + `TreatWarningsAsErrors` + `EnforceCodeStyleInBuild`
active — every `<see cref="global::NLog…"/>` resolved (`global::` **is** valid in a cref).

**Tests (DoD 2)** — `dotnet test --solution Enigma.Logging.slnx`:

```
Test run summary: Passed!
  total: 52   failed: 0   succeeded: 52   skipped: 0   duration: 699ms
```

Note the invocation: the MTP-native runner requires `--solution` (plain `dotnet test <slnx>` is
rejected). This dev's documentation freshness sweep **fixed** that command in `CLAUDE.md` — the
follow-up left open by FEATURE-5C7B, now reachable since this is the solution's first test project.

**Pack (smoke check, full verification stays FEATURE-0C65's)**

```
dotnet pack src/Enigma.Logging.NLog/Enigma.Logging.NLog.csproj -c Release
  Successfully created package 'Enigma.Logging.NLog.1.0.0.nupkg'
  Successfully created package 'Enigma.Logging.NLog.1.0.0.snupkg'
```

Contents verified: `lib/{netstandard2.0,net8.0,net10.0}/` each with `.dll` **and** `.xml`; `README.md` +
`LICENSE.md` at the package root; symbols in the separate `.snupkg`; `PackageReleaseNotes` absent as
intended (FEATURE-0C65).

**NLog 5→6 porting risks (plan *Notes / risks*) — all verified against the restored packages**

| Risk | Finding |
|---|---|
| `DatabaseTarget` moved to `NLog.Database` | Confirmed present as `global::NLog.Targets.DatabaseTarget` in `NLog.Database` 6.0.3 — namespace unchanged, so the qualifier needed no fix. `DatabaseParameterInfo` (README example) likewise `NLog.Targets`. |
| `ColoredConsoleTarget` cross-platform | Constructs and wires a rule on Linux; `ArgumentValidationTests`/`BuildOnceGuard` exercise it. No behavior change. |
| `ConsoleTarget` / `FileTarget` / `DebugSystemTarget` | All still `global::NLog.Targets.*` in NLog 6.1.4. |
| `NLogLoggerProvider` / `NLogProviderOptions` API parity | `NLogLoggerProvider(NLogProviderOptions, LogFactory)` ctor intact; `Setup().LoadConfiguration(...)` / `LoadConfigurationFromFile(...)` intact (see the extension-method note below). |

## Deviations & follow-ups

1. **DI helper: the handle is registered via a factory delegate, not as a pre-built instance.** The plan
   (§9.3) and SPEC §8.3 both write `services.AddSingleton<ILoggerHandle>(handle);`. Implemented
   literally, the new `DisposingContainer_DisposesTheOwnedHandle` test **failed**: Microsoft DI disposes
   only the singletons *it* creates, so an `ImplementationInstance` registration is never disposed — and
   SPEC §8.3's "container disposes the singleton `ILoggerHandle` on shutdown → **guaranteed** final
   flush" would not have held. (The buffered file still got flushed, but by the container disposing the
   *provider* — i.e. NLog was torn down underneath a handle that never learned it was disposed, the
   inverse of the §8.5 ownership hazard.) Changed to `services.AddSingleton<ILoggerHandle>(_ => handle);`
   — same instance, same lifetime, but the container now owns disposal. This preserves the SPEC's stated
   intent rather than its literal line; **SPEC §8.3's code snippet should be corrected** in a later dev.
2. **No non-owning `ILoggerProvider` wrapper.** The plan's §9.5 fallback was not needed: with fix (1) in
   place the flush-on-shutdown contract test passes with **no `ObjectDisposedException`**, so the
   provider is registered directly (`sp => ((LoggerHandle)…).Provider`) as the plan preferred. Worth
   knowing why it is benign: the handle's inner `LoggerFactory` registers ctor-supplied providers with
   `dispose: false`, so the handle never disposes the `NLogLoggerProvider` itself — it shuts the
   `LogFactory` down directly. The only overlap is a second `LogFactory` teardown, which is idempotent.
3. **Two setup calls use static extension-method syntax.** `LoadConfiguration` /
   `LoadConfigurationFromFile` are *extension methods* on `ISetupBuilder` declared in namespace `NLog`,
   and an extension method cannot be reached through a `global::` qualifier — instance syntax fails with
   CS1061 unless namespace `NLog` is imported, which is exactly the clash SPEC §4 forbids. They are
   therefore called as `global::NLog.SetupBuilderExtensions.LoadConfiguration(_logFactory.Setup(), …)`,
   which compiles to identical IL. The plan's §2 sketch shows the instance form; this is the same call.
   **Note for FEATURE-3C3D:** the Serilog port will hit the same problem wherever it uses Serilog
   extension methods (e.g. `ReadFrom.Configuration`, `WriteTo.*`, `Enrich.*`) — plan for either the
   static form or a file-scoped `using SerilogLib = global::Serilog;` alias.
4. **Two tests beyond the plan's list**, both inside `ServiceCollectionExtensionsTests`:
   `AddNLogLoggerBuilder_ReturnsSameCollectionForChaining` (plan contract §9.6, otherwise untested) and
   `DisposingContainer_DisposesTheOwnedHandle` (the SPEC §8.3 ownership guarantee — the test that caught
   deviation 1). The plan's own list is otherwise covered one-for-one.
5. **Lazy-resolution caveat (not a defect, worth recording).** Because DI singletons are created on
   first resolution, an application that calls `AddNLogLoggerBuilder` but never resolves *anything*
   logging-related gets no flush at shutdown — nothing was ever created to dispose. Any app that
   actually logs resolves `ILogger<T>` → provider → handle, so this is theoretical; documenting it so
   nobody re-discovers it as a bug.
6. **`LoggerHandle.Logger` deliberately has no disposed guard** (SPEC §5/§6.3). The contract test
   asserts `Logger` still returns its cached reference post-dispose, and asserts throwing only on
   `Factory` / `CreateLogger<T>` / `Flush`.
7. **Line endings** — no CRLF/LF churn observed; every new file is LF and `.gitattributes` enforces it.
   Recommendation-only per the workflow, so no action taken.

## What this unblocks

**FEATURE-3C3D** (`Enigma.Logging.Serilog`) — independent of this item, but it now has a worked
reference for the same rename/`global::`/DI-helper pattern (see deviation 3's note). **FEATURE-0C65**
(release prep) still needs the Serilog package before it can finalize all three 1.0.0 packages; the
NLog pack path is verified green.
