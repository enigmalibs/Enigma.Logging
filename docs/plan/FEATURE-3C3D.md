**Status:** DONE · Single-phase · Built on branch `feature/feature-3c3d-serilog-adapter` ·
Completion record: `docs/done/FEATURE-3C3D.md`

# FEATURE-3C3D — Enigma.Logging.Serilog + Enigma.Logging.Serilog.UnitTests

## Objective

Port the reviewed `SerilogLoggerBuilder` library (snapshot `docs/reference/serilog/`) into
`src/Enigma.Logging.Serilog`, renamed and house-aligned per SPEC §4/§6.2, wire it into the shared
`ILoggerHandle` abstraction, add the DI helper (`AddSerilogLoggerBuilder`, SPEC §8), and port + extend the
test suite into `tests/Enigma.Logging.Serilog.UnitTests`. Behavior of the reviewed source is preserved
exactly (SPEC §6, §10); the only changes are the renames, `global::Serilog` qualification where the
namespace clash bites, the `ILoggerHandle` implementation + internal `Provider` accessor, and the DI helper.

## Context

Third of five work items (SPEC §14). This is the Serilog sibling of FEATURE-4AF5 (NLog). The snapshot under
`docs/reference/serilog/` is the final, reviewed state of the old `SerilogLoggerBuilder` 1.0.0 package; its
own `docs/plan`/`docs/done` explain the rationale and it is the **behavioral contract** (SPEC §10 last
bullet). This feature is a rename + house-alignment + shared abstraction + DI helper — not a rewrite.

Key SPEC anchors: package/type naming SPEC §4; public API SPEC §6.2/§6.3; DI contract SPEC §8; dependency
pins and the MEL-floor/transitive strategy SPEC §3.3/§7; testing model SPEC §9; porting risks SPEC §10;
packaging metadata SPEC §11. All package versions are supplied centrally by FEATURE-5A79's
`Directory.Packages.props` (SPEC §3.3) — this project's `<PackageReference>`s carry **no** `Version`.

## Scope

### In scope
- New library project `src/Enigma.Logging.Serilog` (multi-TFM `netstandard2.0;net8.0;net10.0`), ported from
  the snapshot, renamed, `ILoggerHandle`-enabled, with the DI helper and a packed `README.md`.
- New test project `tests/Enigma.Logging.Serilog.UnitTests` (xUnit v3, MTP-native, `net10.0`) — the ported
  suite plus the new `ILoggerHandle`-contract and DI-helper tests.
- Appending both `<Project>` entries to `Enigma.Logging.slnx` (under `/src/` and `/tests/`) if not already
  present (SPEC §3.4).

### Out of scope
- Root config files, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `LICENSE.md`,
  `global.json`, root `README.md`, `slnx` creation — all owned by FEATURE-5A79.
- The `Enigma.Logging.Abstractions` package (`ILoggerHandle`/`IFlushableLoggerHandle`) — owned by
  FEATURE-5C7B; consumed here.
- The NLog adapter (FEATURE-4AF5).
- `<PackageReleaseNotes>`, `RELEASENOTES.md`, root landing docs, release runbook — owned by FEATURE-0C65.
- Do **not** modify the SPEC, the roadmap, sibling plans, or the `docs/reference/` snapshots.

## Design

Target namespace **`Enigma.Logging.Serilog`** for every library file; test namespace
**`Enigma.Logging.Serilog.UnitTests`**. Rename map (SPEC §4): `SerilogLoggerProviderBuilder` →
`LoggerProviderBuilder`, `SerilogLoggerHandle` → `LoggerHandle`. Extension static classes keep their names
(`ConsoleSinkExtensions`, `FileSinkExtensions`, `DebugSinkExtensions`) and public method names
(`AddConsole`, `AddFile`, `AddDebug`) per SPEC §4/§6.2.

**Namespace-vs-global clash (SPEC §4) — mandatory.** Because the enclosing namespace's last segment is
`Serilog`, an unqualified `Serilog`-rooted reference written *inside the namespace body* binds to
`Enigma.Logging.Serilog` (via `Enigma.Logging`) and fails with CS0234/CS0246. Rules:
- Keep every `using Serilog...;` directive **above** the file-scoped `namespace Enigma.Logging.Serilog;`
  line (compilation-unit scope), so the using resolves against the global namespace → the real Serilog.
  Short names imported that way (`LoggerConfiguration`, `LogEventLevel`, `ILogEventSink`, `Logger`,
  `LoggerSinkConfiguration`, `LogEvent`, `ScalarValue`, `SerilogLoggerProvider`, …) then resolve fine.
- Any **fully/partly qualified** `Serilog.X` reference written in a body must be `global::Serilog.X`. In the
  library bodies the snapshot uses only short names, so qualification is mostly defensive there; the clash
  *does* bite in the ported test `ArgumentValidationTests` (see Tests) — apply `global::` there.

### `src/Enigma.Logging.Serilog/Enigma.Logging.Serilog.csproj`

`Microsoft.NET.Sdk`. Do **not** copy the snapshot csproj verbatim — rebuild it to house standard:
- `<OutputType>Library</OutputType>`, `<TargetFrameworks>netstandard2.0;net8.0;net10.0</TargetFrameworks>`
  (snapshot targeted `net9.0`; bump to `net10.0` per SPEC §2/§11).
- Packaging metadata per SPEC §11: `PackageId` **`Enigma.Logging.Serilog`**, `Title`, `Version` `1.0.0`,
  `Description` and `PackageTags` from SPEC §11 ("Build Serilog-backed Microsoft.Extensions.Logging loggers
  with a fluent sink builder and a disposable handle." / `enigma logging serilog microsoft-extensions-logging
  ilogger fluent builder dotnet open-source`), `PackageReadmeFile`, `PackageLicenseFile`, `RepositoryUrl`/
  `PackageProjectUrl` `https://github.com/josueclement/Enigma.Logging`, `RepositoryType` git,
  `IncludeSymbols`/`SymbolPackageFormat` snupkg, `GenerateDocumentationFile`. **Do not** set
  `GeneratePackageOnBuild` (drop the snapshot's `True`); pack explicitly. `LangVersion`/`Nullable`/
  `TreatWarningsAsErrors`/`EnforceCodeStyleInBuild` are inherited from `Directory.Build.props` — do not repeat.
- `<None Include>` pack items for `README.md` (project-local, `PackagePath="\"`) and `..\..\LICENSE.md` per
  SPEC §11.
- `<PackageReference>`s (**no Version** — CPM supplies them, SPEC §3.3): `Serilog`,
  `Serilog.Extensions.Logging`, `Serilog.Settings.Configuration`, `Serilog.Sinks.Console`,
  `Serilog.Sinks.File`, `Serilog.Sinks.Debug`.
- `<ProjectReference Include="..\Enigma.Logging.Abstractions\Enigma.Logging.Abstractions.csproj" />`.
- **Critical (SPEC §3.3/§7):** do **not** add direct `PackageReference`s for `Microsoft.Extensions.Logging`
  or `Microsoft.Extensions.Configuration(.Abstractions)` — the snapshot csproj pinned MEL 8.0.0 and
  Config.Abstractions 8.0.0; **drop both**. They resolve transitively at the correct floor (MEL 9.0.0 via
  `Serilog.Extensions.Logging` 9.0.2; `IConfiguration` via `Serilog.Settings.Configuration`). A direct low
  pin triggers NU1605 downgrade errors that are build-breaking under `TreatWarningsAsErrors`.

Serilog-4-aligned integration choice (cite in README/notes): `Serilog.Extensions.Logging` **9.0.2** (MEL
floor **9.0.0**, targets Serilog 4.x) is chosen over the rejected **8.0.0** (which pins Serilog **3.1.1**,
unsafe with core 4.4.0) — SPEC §7.

### `src/Enigma.Logging.Serilog/LoggerProviderBuilder.cs`

Port `docs/reference/serilog/src/SerilogLoggerBuilder/SerilogLoggerProviderBuilder.cs` unchanged except
namespace/type renames. Preserve **exactly** (SPEC §6.2, §10):
- Constructor pins the root config to `MinimumLevel.Verbose()` + `Enrich.FromLogContext()` so per-sink
  filters are the sole gate.
- `public static string DefaultOutputTemplate =>
  "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} | {Level:u3} | {SourceContext} | {Message:lj}{NewLine}{Exception}";`
  (verbatim — SPEC §6.2).
- `public LoggerHandle BuildLogger(string name)` — `ArgumentNullException` on null `name`;
  `InvalidOperationException` if already built (single-use) or if `_sinkCount == 0`.
- `public LoggerHandle BuildLoggerFromConfiguration(string name, IConfiguration configuration)` — null
  checks on both; single-use guard; builds via `new LoggerConfiguration().ReadFrom.Configuration(configuration)
  .CreateLogger()`. In-code sinks are ignored on this path (documented behavior).
- `public LoggerProviderBuilder AddSink(ILogEventSink sink, LogLevel minLevel = LogLevel.Trace,
  LogLevel maxLevel = LogLevel.Critical, string loggerNamePattern = "*")` — null-checks `sink`, delegates to
  the delegate overload via `writeTo => writeTo.Sink(sink)`.
- `public LoggerProviderBuilder AddSink(Action<LoggerSinkConfiguration> configureSink, …)` — the escape
  hatch; null-checks `configureSink` and `loggerNamePattern`; single-use guard; converts min/max via
  `ConvertToSerilogLevel`, builds the name matcher, and wires the sink as a Verbose sub-logger with
  `Filter.ByIncludingOnly(...)` enforcing `min is not null && max is not null && level in [min,max] &&
  nameMatches(GetSourceContext(logEvent))`; increments `_sinkCount`.
- Private members **kept with their exact names** (the ported `BuilderReflection` reflects on them):
  `_sinkCount` (instance field), `ConvertToSerilogLevel` (private static), plus `BuildLoggerNameMatcher`
  (compiled anchored regex: `*`→`.*`, `?`→`.`, `RegexOptions.IgnoreCase | RegexOptions.CultureInvariant`;
  `"*"` short-circuits to `_ => true`), `GetSourceContext`, `AlreadyBuiltMessage` (update the message text to
  name `LoggerProviderBuilder`).
- `LogLevel` alias = `Microsoft.Extensions.Logging.LogLevel` (`using LogLevel = Microsoft.Extensions.Logging.LogLevel;`).
- MEL→Serilog level map (SPEC §7.1): `Trace→Verbose, Debug→Debug, Information→Information, Warning→Warning,
  Error→Error, Critical→Fatal, None→null, default→null` (null bound disables the sink — Serilog has no "Off").
- `BuildHandle` constructs `new SerilogLoggerProvider(logger, dispose: false)` and returns
  `new LoggerHandle(logger, provider, name)`.

### `src/Enigma.Logging.Serilog/LoggerHandle.cs`

Port `SerilogLoggerHandle.cs`, renamed `LoggerHandle`, with two additions for the abstraction + DI:
- Implement **`Enigma.Logging.Abstractions.ILoggerHandle`** (SPEC §5/§6.3) — `ILoggerHandle` **only**. Add
  `using Enigma.Logging.Abstractions;`. The interface members (`ILogger Logger`, `ILoggerFactory Factory`,
  `ILogger<T> CreateLogger<T>()`, `IDisposable.Dispose`) are already present on the snapshot type; keep the
  `sealed` class. **Do not** implement `IFlushableLoggerHandle` — Serilog has no flush-without-close; keep/
  extend the existing XML-doc remark that documents *why* there is no `Flush` (SPEC §5/§6.3).
- Add the internal provider accessor required by SPEC §6.3/§8: store the provider passed to the constructor
  in a field and expose `internal ILoggerProvider Provider { get; }` (the snapshot discards the provider
  reference after wrapping it in the `LoggerFactory` — retain it). Example shape:
  ```csharp
  private readonly ILoggerProvider _provider;
  internal LoggerHandle(Logger serilogLogger, SerilogLoggerProvider provider, string name)
  {
      _serilogLogger = serilogLogger;
      _provider = provider;
      _loggerFactory = new LoggerFactory(new ILoggerProvider[] { provider });
      Logger = _loggerFactory.CreateLogger(name);
  }
  internal ILoggerProvider Provider => _provider;   // consumed by ServiceCollectionExtensions (same assembly)
  ```
- Preserve exactly (SPEC §6.3): `Logger` is a plain auto-property; `Factory` and `CreateLogger<T>()` throw
  `ObjectDisposedException` (of type name `LoggerHandle`) after dispose; `Dispose()` is idempotent and tears
  down `_loggerFactory` first, then disposes `_serilogLogger` last (single, deterministic close — the
  provider was created `dispose:false`, so only the handle closes the Serilog logger). Update the
  `nameof(SerilogLoggerHandle)` references in the `ObjectDisposedException`s to `nameof(LoggerHandle)`.
  > **`Logger` post-dispose (SPEC §5/§6.3):** `Logger` returns its cached reference and does **not** throw
  > after `Dispose` (only `Factory`/`CreateLogger<T>` do), matching the reviewed snapshot. Keep `Logger` an
  > unguarded auto-property; the contract test asserts throwing only on `Factory`/`CreateLogger<T>`.

### Sink extension files (one per file, static class names preserved — SPEC §6.2)

Port with only ns/type renames; behavior verbatim:
- `LoggerProviderBuilder.Extensions.Console.cs` ← `SerilogLoggerProviderBuilder.Extensions.Console.cs` —
  `ConsoleSinkExtensions.AddConsole(this LoggerProviderBuilder builder, string? outputTemplate = null,
  LogLevel minLevel = Trace, LogLevel maxLevel = Critical, string loggerNamePattern = "*")`; null-check
  `builder`; template defaults to `LoggerProviderBuilder.DefaultOutputTemplate`; delegates to
  `builder.AddSink(writeTo => writeTo.Console(outputTemplate: template), …)`.
- `LoggerProviderBuilder.Extensions.File.cs` ← `...Extensions.File.cs` — `FileSinkExtensions.AddFile(...,
  string path, string? outputTemplate = null, …)`; null-checks `builder` and `path`; delegates to
  `writeTo.File(path, outputTemplate: template)`.
- `LoggerProviderBuilder.Extensions.Debug.cs` ← `...Extensions.Debug.cs` — `DebugSinkExtensions.AddDebug(...)`;
  null-check `builder`; delegates to `writeTo.Debug(outputTemplate: template)`.

Update `<see cref="...">` doc references from `SerilogLoggerProviderBuilder` to `LoggerProviderBuilder`.

### `src/Enigma.Logging.Serilog/ServiceCollectionExtensions.cs` (new — SPEC §8)

`namespace Enigma.Logging.Serilog;` static class `ServiceCollectionExtensions`:
```csharp
public static IServiceCollection AddSerilogLoggerBuilder(
    this IServiceCollection services,
    string name,
    Action<LoggerProviderBuilder> configure)
```
Contract (SPEC §8; the §9 DI acceptance test is the binding contract):
1. `ArgumentNullException` on null `services` / `name` / `configure`.
2. `var builder = new LoggerProviderBuilder(); configure(builder); LoggerHandle handle = builder.BuildLogger(name);`.
3. `services.AddSingleton<ILoggerHandle>(handle);` — the container owns disposal of the singleton
   `ILoggerHandle` → guaranteed final flush/close on shutdown. **No** `IFlushableLoggerHandle` registration
   (Serilog handle does not implement it — SPEC §8/§6.3).
4. Ensure the MEL pipeline exists and route `ILogger<T>` through the provider:
   `services.AddLogging();` (idempotent, `TryAdd`-based — registers `ILoggerFactory`/`ILogger<>` so
   `ILogger<T>` injection resolves) then
   `services.AddSingleton<ILoggerProvider>(sp => ((LoggerHandle)sp.GetRequiredService<ILoggerHandle>()).Provider);`
   (uses the internal `Provider` accessor; MEL's `LoggerFactory` consumes all registered `ILoggerProvider`
   singletons). `AddLogging`, `ILoggerProvider`, `LoggerFactory` come from `Microsoft.Extensions.Logging`
   (transitive via `Serilog.Extensions.Logging`); `IServiceCollection`/`AddSingleton` from
   `Microsoft.Extensions.DependencyInjection.Abstractions` (transitive) — **no** new pins (SPEC §3.3).
5. Single ownership of disposal (SPEC §8.5): the provider is `dispose:false`, so provider `Dispose()` (which
   may run several times — via the handle's inner `LoggerFactory`, the app `LoggerFactory`, and the
   `ILoggerProvider` singleton) is harmless; only `handle.Dispose()` closes the Serilog logger, exactly once
   (idempotent). Verify with the §9 flush-on-shutdown test that a build → log → dispose flushes once with no
   `ObjectDisposedException`. If double-dispose is ever observed, fall back to registering the provider via a
   non-owning `ILoggerProvider` wrapper (forwards `CreateLogger`, no-ops `Dispose`).
6. `return services;` (chainable).

`ServiceCollectionExtensions` is in the same assembly as `LoggerHandle`, so it accesses the `internal
Provider` directly — no `InternalsVisibleTo` needed.

### `src/Enigma.Logging.Serilog/README.md` (packed — SPEC §11)

Adapt `docs/reference/serilog/README.md`. Changes:
- Retitle to **Enigma.Logging.Serilog**; add badges (SPEC §11): NuGet `Enigma.Logging.Serilog` + MIT license.
- Install: `dotnet add package Enigma.Logging.Serilog`. TFMs line → `netstandard2.0`, `net8.0`, `net10.0`.
- Rename all `SerilogLoggerProviderBuilder`→`LoggerProviderBuilder`, `SerilogLoggerHandle`→`LoggerHandle`,
  `using SerilogLoggerBuilder;`→`using Enigma.Logging.Serilog;` in code samples.
- Keep the sink table, level-range semantics + mapping table, logger-name-scoping, dispose (no-`Flush`),
  single-use, and thread-safety sections (adjust type names).
- Replace/extend the DI section with the new first-party helper (SPEC §8): show
  `services.AddSerilogLoggerBuilder("MyApp", b => b.AddConsole().AddFile("Logs/app.log"));` registering a
  singleton `ILoggerHandle` (owns disposal → final flush on container shutdown) and routing `ILogger<T>`
  through the Serilog provider. Note Serilog 4.x / MEL-9 floor per SPEC §7 (a one-line consumer note).
- Link `LICENSE.md`.

### `Enigma.Logging.slnx` (append — SPEC §3.4)

Per FEATURE-5A79's incremental-slnx contract (5A79 creates the slnx project-less; each feature appends its
own rows), **append** these under the matching folders — reaching the SPEC §3.4 five-project end-state.
Keep it idempotent (do not duplicate a row that is already present):
- `/src/`: `<Project Path="src/Enigma.Logging.Serilog/Enigma.Logging.Serilog.csproj" />`
- `/tests/`: `<Project Path="tests/Enigma.Logging.Serilog.UnitTests/Enigma.Logging.Serilog.UnitTests.csproj" />`

### `tests/Enigma.Logging.Serilog.UnitTests`

**csproj** (SPEC §9 skeleton): `Microsoft.NET.Sdk`, `<TargetFramework>net10.0</TargetFramework>`,
`<OutputType>Exe</OutputType>`, `<ImplicitUsings>disable</ImplicitUsings>`, `<IsPackable>false</IsPackable>`.
`<PackageReference Include="xunit.v3" />` and `<PackageReference Include="Microsoft.Extensions.Configuration" />`
(both **no Version** — CPM; the latter is needed by the config test's `ConfigurationBuilder`).
`<ProjectReference Include="..\..\src\Enigma.Logging.Serilog\Enigma.Logging.Serilog.csproj" />`. `ILoggerHandle`
(from `Enigma.Logging.Abstractions`) is available transitively through that project reference; Serilog test
types resolve through the library's transitive Serilog references.

**Port the existing suite** (`docs/reference/serilog/tests/SerilogLoggerBuilder.Tests/`), namespace →
`Enigma.Logging.Serilog.UnitTests`, types renamed per §4, xUnit v3 kept: `CollectingSink`,
`BuilderReflection` (reflects on private `_sinkCount` field and `ConvertToSerilogLevel` static method — those
names are preserved in the port, so no change beyond the `typeof(LoggerProviderBuilder)` target),
`AddSinkTests`, `ArgumentValidationTests`, `BuildLoggerTests`, `BuildLoggerFromConfigurationTests`,
`BuildOnceGuardTests`, `LevelMappingTests`, `LevelRangeTests`, `LoggerFactoryTests` (defines the top-level
`SampleService` helper — keep it), `LoggerLifetimeTests`, `LoggerNameScopingTests`.
- **`ArgumentValidationTests` — apply `global::` (SPEC §4 clash bites here):** the two qualified casts must
  become `(global::Serilog.Core.ILogEventSink)null!` and
  `(Action<global::Serilog.Configuration.LoggerSinkConfiguration>)null!`. Everything else uses short names.

**Add new tests** (SPEC §9):
- `LoggerHandleContractTests.cs` — the built handle **is** an `ILoggerHandle`
  (`Assert.IsAssignableFrom<ILoggerHandle>(handle)`); `Logger`/`Factory`/`CreateLogger<T>` are usable through
  the `ILoggerHandle` surface; post-`Dispose` access to `Factory` and `CreateLogger<T>()` throws
  `ObjectDisposedException`. (Do **not** assert `Logger` throws post-dispose — see the `LoggerHandle` note and
  Notes / risks.) Assert the handle is **not** an `IFlushableLoggerHandle`
  (`Assert.IsNotAssignableFrom<IFlushableLoggerHandle>(handle)` or `handle is not IFlushableLoggerHandle`) —
  Serilog has no flush-without-close.
- `ServiceCollectionExtensionsTests.cs` — DI helper (SPEC §8/§9):
  - **Routing (a):** `new ServiceCollection().AddSerilogLoggerBuilder("Cat", b => b.AddSink(collectingSink))`
    (capture a `CollectingSink` in the closure); `BuildServiceProvider()`; resolve `ILogger<SampleService>`;
    log; assert the sink received the event and its `SourceContext` equals `typeof(SampleService).FullName`.
  - **Resolvable (b):** `sp.GetRequiredService<ILoggerHandle>()` is non-null; assert
    `sp.GetService<IFlushableLoggerHandle>()` is `null` (Serilog handle isn't flushable).
  - **Flush on shutdown (c) — the §8.5 contract:** register a **buffered** file sink
    (`b => b.AddSink(writeTo => writeTo.File(path, outputTemplate: "{Message:lj}{NewLine}", buffered: true))`);
    resolve `ILogger<SampleService>`, log `"flushed"`; dispose the `ServiceProvider`; assert the file exists
    and contains `"flushed"`, and that disposal threw no exception (`Record.Exception(...)` is null). Clean up
    the temp file in a `finally`.
  - Argument validation: `AddSerilogLoggerBuilder` throws `ArgumentNullException` for null `services`/`name`/
    `configure` (assert `ParamName`).

## Dependencies & ordering

- **FEATURE-5A79 (Solution scaffolding & shared config)** must be built first: this project relies on
  `Directory.Build.props` (LangVersion/Nullable/TreatWarningsAsErrors — SPEC §3.2), `Directory.Packages.props`
  (all Serilog + xUnit + `Microsoft.Extensions.Configuration` pins and the transitive strategy — SPEC §3.3),
  `Enigma.Logging.slnx`, `LICENSE.md`, and `global.json` (MTP runner). Without the central pins the
  version-less `<PackageReference>`s do not resolve.
- **FEATURE-5C7B (Enigma.Logging.Abstractions)** must be built first: `LoggerHandle` implements its
  `ILoggerHandle`, and the DI helper + contract tests reference `ILoggerHandle`/`IFlushableLoggerHandle`.
- **Not dependent on FEATURE-4AF5 (NLog)** — sibling adapter, built earlier in roadmap order but no code
  dependency. Build after it per SPEC §14 table order.

## Acceptance criteria

Definition of Done (dev-workflow) + feature specifics:
1. **Zero-warning build.** `dotnet build` succeeds across all three TFMs (`netstandard2.0;net8.0;net10.0`)
   with **zero** warnings, including the SPEC §7 NU16xx gate (no NU1605 downgrade / NU1608 conflict) —
   enforced by `TreatWarningsAsErrors`. Confirms the transitive MEL/Config strategy holds (no direct
   `Microsoft.Extensions.*` pins were added).
2. **Green tests.** `dotnet test` passes: the full ported suite, the `BuildLoggerFromConfiguration` config
   test, the new `ILoggerHandle`-contract tests, and the new DI-helper tests (routing, resolvable, and the
   flush-on-shutdown test with no `ObjectDisposedException`).
3. **Public API matches SPEC.** `LoggerProviderBuilder` (SPEC §6.2: `DefaultOutputTemplate`, `BuildLogger`,
   `BuildLoggerFromConfiguration`, both `AddSink` overloads, the three sink extensions), `LoggerHandle :
   ILoggerHandle` with `internal ILoggerProvider Provider` and no `IFlushableLoggerHandle` (SPEC §6.3), and
   `AddSerilogLoggerBuilder` per SPEC §8. Reviewed behaviors preserved: single-use guard, null validation,
   `[min,max]` level range, `"*"` name-pattern scoping, Verbose root + `Enrich.FromLogContext`, per-sink
   `ByIncludingOnly` filter + compiled wildcard matcher, `DefaultOutputTemplate` verbatim, `None`/out-of-range
   → disabled sink.
4. **Packaging & docs.** csproj carries SPEC §11 metadata with `PackageId` `Enigma.Logging.Serilog`, packs
   `README.md` + `LICENSE.md`, no `GeneratePackageOnBuild`. README adapted (new names, Serilog 4/MEL-9 note,
   DI helper, badges). Both `<Project>` entries present in `Enigma.Logging.slnx` (SPEC §3.4).
5. **Workflow artifacts.** Roadmap row + this plan's status flipped to DONE; completion doc
   `docs/done/FEATURE-3C3D.md` written (summary, files touched, deviations/follow-ups incl. any build-time
   porting-check outcomes and the SPEC §5 `Logger` nuance, build/test evidence).

## Notes / risks

- **SPEC §10 Serilog 3→4 build-time checks.** The snapshot built against Serilog **4.3.0**; the solution
  pins **4.4.0** + `Serilog.Extensions.Logging` **9.0.2** (SPEC §3.3/§7). Verify no removed-API usage — the
  ported surface uses `LoggerConfiguration`, `MinimumLevel.Verbose()`, `Enrich.FromLogContext()`,
  `WriteTo.Logger(subLogger => …)`, `Filter.ByIncludingOnly(...)`, `LoggerSinkConfiguration`,
  `ReadFrom.Configuration(...)`, `new SerilogLoggerProvider(logger, dispose:false)`, `writeTo.Console/File/
  Debug(outputTemplate:)`, and `LogEvent`/`ScalarValue`/`LogEventPropertyValue`/`LogEventLevel` — all present
  in 4.4.0 / 9.0.2. Treat any surprise as a build-time flag, not a behavior change (SPEC §10 last bullet: the
  snapshot is the behavioral contract). Record the check outcome in `docs/done/FEATURE-3C3D.md`.
- **MEL floor 9.0.0 (SPEC §7).** `Serilog.Extensions.Logging` 9.0.2 has no `net10.0` asset, so `net10.0`
  consumers resolve the net8/net9 asset at MEL **9.0.0**; `netstandard2.0`/`net8.0` also floor at MEL 9.0.0.
  This is deliberate (ship current Serilog 4.x safely) and differs from the NLog package's MEL-8 baseline;
  the release-notes call-out lives in FEATURE-0C65. Do not "fix" it with a lower MEL pin.
- **Drop the snapshot's direct MEL/Config pins.** The single most likely build break is copying the snapshot
  csproj's `Microsoft.Extensions.Logging` 8.0.0 / `Microsoft.Extensions.Configuration.Abstractions` 8.0.0
  references — they cause NU1605 against the MEL-9 floor. Rebuild the csproj as specified; rely on transitive
  resolution (SPEC §3.3).
- **`Logger` post-dispose (settled — SPEC §5/§6.3).** `Logger` returns its cached reference and does **not**
  throw after `Dispose`; only `Factory`/`CreateLogger<T>` throw `ObjectDisposedException` (matching the
  reviewed snapshot). Keep `Logger` an unguarded auto-property; the contract test asserts throwing only on
  `Factory`/`CreateLogger<T>`. Do not add a disposed check to `Logger`.
- **DI `AddLogging()` requirement.** `ILogger<T>` injection only resolves if the MEL pipeline is registered;
  the helper calls `services.AddLogging()` (idempotent) before registering the provider. This is a build
  decision consistent with SPEC §8 step 4 ("MEL's default `LoggerFactory` consumes all registered
  `ILoggerProvider` singletons") — the §9 DI routing test is the binding check.
- **Line endings.** Fresh repo; author new files LF per `.gitattributes` (SPEC §2). Not a blocking concern —
  raise only as a one-line note if churn appears (dev-workflow line-endings rule).
