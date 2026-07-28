**Status:** DONE · Single-phase · Suggested build branch `feature/feature-4af5-nlog-adapter`

# FEATURE-4AF5 — Enigma.Logging.NLog + Enigma.Logging.NLog.UnitTests

## Objective

Port the reviewed `NLogLoggerBuilder` library (snapshot `docs/reference/nlog/`) into the house-aligned
package **`src/Enigma.Logging.NLog`**, renamed/namespaced per SPEC §4, upgraded to NLog 6 with the
transitive-MEL dependency strategy (SPEC §3.3/§7), wired to the shared `ILoggerHandle` /
`IFlushableLoggerHandle` contract (SPEC §5), and given a DI entry point (SPEC §8). Port and extend the
test suite into **`tests/Enigma.Logging.NLog.UnitTests`** (xUnit v3, MTP-native — SPEC §9), adding the
`ILoggerHandle`-contract and DI-helper tests. Behavior of the ported library must be **identical** to the
snapshot except for the renames, `global::NLog` qualifiers, the added `ILoggerHandle` implementation, and
the DI helper (SPEC §6, §10).

## Context

`NLogLoggerBuilder` 2.0.0 already went through a house restructure and CODE-REVIEW-001 (see the snapshot's
own `docs/done/`); the snapshot under `docs/reference/nlog/` is that final reviewed state and is the
**behavioral contract** (SPEC §10 last bullet). This work item is a rename + house-alignment + shared
abstraction + DI helper — not a one-to-one copy (SPEC §0). It is the third build item; it depends on the
solution scaffolding (FEATURE-5A79) and the Abstractions package (FEATURE-5C7B) already existing. See the
work-item map SPEC §14 and roadmap sequencing.

Source snapshot to port (exact paths):
`docs/reference/nlog/src/NLogLoggerBuilder/` (7 source files) and
`docs/reference/nlog/tests/NLogLoggerBuilder.Tests/` (9 `.cs` files = 8 test classes + the
`BuilderReflection` helper), plus `docs/reference/nlog/README.md`.

## Scope

### In scope
- Library project `src/Enigma.Logging.NLog/` — csproj (multi-TFM, packaging metadata, NLog 6 refs), the
  ported builder + handle + 5 target extensions, the DI helper, and the packed README.
- Test project `tests/Enigma.Logging.NLog.UnitTests/` — ported suite (renamed) plus new `ILoggerHandle`
  and DI-helper tests.
- Appending both `<Project>` rows to `Enigma.Logging.slnx` (SPEC §3.4).

### Out of scope
- The Abstractions package itself (FEATURE-5C7B) and any scaffolding/config files — `Directory.Build.props`,
  `Directory.Packages.props`, `global.json`, `LICENSE.md`, `.editorconfig`/`.gitignore`/`.gitattributes`,
  root `README.md`/`RELEASENOTES.md`/`CLAUDE.md` (FEATURE-5A79). Do **not** create or edit them here.
- The Serilog adapter (FEATURE-3C3D).
- `PackageReleaseNotes` on the csproj and NuGet pack/tag/push (FEATURE-0C65).
- The old `Tester` console project (dropped — SPEC §13).

## Design

Target layout (SPEC §1):

```
src/Enigma.Logging.NLog/
  Enigma.Logging.NLog.csproj
  LoggerProviderBuilder.cs
  LoggerHandle.cs
  LoggerProviderBuilder.Extensions.ConsoleTarget.cs
  LoggerProviderBuilder.Extensions.ColoredConsoleTarget.cs
  LoggerProviderBuilder.Extensions.FileTarget.cs
  LoggerProviderBuilder.Extensions.DatabaseTarget.cs
  LoggerProviderBuilder.Extensions.DebugSystemTarget.cs
  ServiceCollectionExtensions.cs
  README.md
tests/Enigma.Logging.NLog.UnitTests/
  Enigma.Logging.NLog.UnitTests.csproj
  (ported: AddTargetTests, ArgumentValidationTests, BuilderReflection, BuildLoggerTests,
   BuildOnceGuardTests, LevelMappingTests, LoggerFactoryTests, LoggerLifetimeTests, LoggerNameScopingTests)
  (new: LoggerHandleContractTests, ServiceCollectionExtensionsTests)
```

**Namespace/type renames (SPEC §4):** namespace `NLogLoggerBuilder` → `Enigma.Logging.NLog`; type
`NLogLoggerProviderBuilder` → `LoggerProviderBuilder`; type `NLogLoggerHandle` → `LoggerHandle`. The five
extension **static classes keep their names** (`ConsoleTargetExtensions`, `ColoredConsoleTargetExtensions`,
`FileTargetExtensions`, `DatabaseTargetExtensions`, `DebugSystemTargetExtensions`) and **method names**
(`AddConsoleTarget`, `AddColoredConsoleTarget`, `AddFileTarget`, `AddDatabaseTarget`,
`AddDebugSystemTarget`) — SPEC §4/§6.1.

**`global::NLog` qualifiers are mandatory everywhere (SPEC §4).** Inside `namespace Enigma.Logging.NLog`,
an unqualified `NLog` binds to `Enigma.Logging.NLog` (the current namespace), **not** the real NLog root —
omitting `global::` produces CS0234/CS0246. Every reference to a real NLog type must be `global::NLog...`
(`global::NLog.LogFactory`, `global::NLog.Config.LoggingConfiguration`, `global::NLog.Config.LoggingRule`,
`global::NLog.Targets.Target`, `global::NLog.LogLevel`,
`global::NLog.Extensions.Logging.NLogLoggerProvider`,
`global::NLog.Extensions.Logging.NLogProviderOptions`). A file-scoped
`using NLogLib = global::NLog;` alias per file is an acceptable equivalent, but the plan assumes explicit
`global::NLog.*`. `using LogLevel = Microsoft.Extensions.Logging.LogLevel;` and
`using ILogger = Microsoft.Extensions.Logging.ILogger;` aliases (as in the snapshot) are retained.

---

### 1. `Enigma.Logging.NLog.csproj`

Multi-TFM library with packaging metadata (SPEC §2, §11) and NLog 6 references **without versions** (CPM
supplies them from `Directory.Packages.props` — SPEC §3.3). Sketch:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Library</OutputType>
    <TargetFrameworks>netstandard2.0;net8.0;net10.0</TargetFrameworks>
    <ImplicitUsings>disable</ImplicitUsings>            <!-- SPEC §2 -->
    <PackageId>Enigma.Logging.NLog</PackageId>
    <Title>Enigma.Logging NLog adapter</Title>
    <Version>1.0.0</Version>
    <Description>Build NLog-backed Microsoft.Extensions.Logging loggers with a fluent target builder and a disposable handle.</Description>
    <PackageTags>enigma logging nlog microsoft-extensions-logging ilogger fluent builder dotnet open-source</PackageTags>
    <PackageReadmeFile>README.md</PackageReadmeFile>
    <PackageLicenseFile>LICENSE.md</PackageLicenseFile>
    <RepositoryUrl>https://github.com/josueclement/Enigma.Logging</RepositoryUrl>
    <PackageProjectUrl>https://github.com/josueclement/Enigma.Logging</PackageProjectUrl>
    <RepositoryType>git</RepositoryType>
    <IncludeSymbols>true</IncludeSymbols>
    <SymbolPackageFormat>snupkg</SymbolPackageFormat>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="NLog" />
    <PackageReference Include="NLog.Extensions.Logging" />
    <PackageReference Include="NLog.Database" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Enigma.Logging.Abstractions\Enigma.Logging.Abstractions.csproj" />
  </ItemGroup>
  <ItemGroup>
    <None Include="README.md" Pack="true" PackagePath="\" />
    <None Include="..\..\LICENSE.md" Pack="true" PackagePath="\" />
  </ItemGroup>
</Project>
```

- **No `GeneratePackageOnBuild`** (pack explicitly — SPEC §2/§11); the snapshot's `GeneratePackageOnBuild`
  and old TFMs (`netstandard2.1;net9.0;net472`) are **dropped**.
- `LangVersion 14` / `Nullable enable` / `TreatWarningsAsErrors` / `EnforceCodeStyleInBuild` inherit from
  `Directory.Build.props` — do not restate them (SPEC §3.2).
- **Do NOT add any direct `Microsoft.Extensions.*` reference or central pin** (no
  `Microsoft.Extensions.Logging`, no DI/Config abstractions). They resolve transitively at the correct
  per-TFM MEL floor (ns2.0/net8.0 → MEL 8.0.0; net10.0 → MEL 10.0.0) from `NLog.Extensions.Logging`
  (SPEC §7). A direct low pin triggers **NU1605** on net10 → build-breaking under
  `TreatWarningsAsErrors` (SPEC §3.3). `IServiceCollection`/`AddSingleton`/`AddLogging`/`ILoggerProvider`
  used by the DI helper are all reachable transitively.
- CPM pins (already in `Directory.Packages.props` from FEATURE-5A79 — SPEC §3.3): `NLog` 6.1.4,
  `NLog.Extensions.Logging` 6.1.4, `NLog.Database` 6.0.3.

### 2. `LoggerProviderBuilder.cs`

Port `docs/reference/nlog/src/NLogLoggerBuilder/NLogLoggerProviderBuilder.cs` **behaviorally unchanged**
(SPEC §6.1). Apply the renames and `global::NLog` qualifiers. Preserve exactly:

- `private readonly global::NLog.LogFactory _logFactory = new();`
- `private readonly global::NLog.Config.LoggingConfiguration _loggingConfiguration = new();`
- `private bool _built;` (single-use guard).
- **`public static string DefaultLayout`** — the string **verbatim** (SPEC §6.1):
  `"${longdate} | ${level:uppercase=true} | ${message} | ThreadId=${threadid} | ${callsite:className=false:fileName=true:includeSourcePath=false:methodName=true} | GCTotalMemory=${gc:property=TotalMemory}${onexception:inner= | ${exception:format=ToString}}"`
- `public LoggerHandle BuildLogger(string name)` — null-checks `name`; throws
  `InvalidOperationException` if `_built` or if `!_loggingConfiguration.AllTargets.Any()` ("No target has
  been added"); then `_logFactory.Setup().LoadConfiguration(_loggingConfiguration)`, set `_built = true`,
  `var provider = new global::NLog.Extensions.Logging.NLogLoggerProvider(new global::NLog.Extensions.Logging.NLogProviderOptions(), _logFactory);`,
  `return new LoggerHandle(_logFactory, provider, name);`.
- `public LoggerHandle BuildLoggerFromConfigFile(string name, string configFilePath)` — null-checks both;
  `InvalidOperationException` if `_built`; `_logFactory.Setup().LoadConfigurationFromFile(configFilePath)`;
  same provider/handle construction.
- `public LoggerProviderBuilder AddTarget<T>(T target, LogLevel minLevel = LogLevel.Trace, LogLevel maxLevel = LogLevel.Critical, string loggerNamePattern = "*") where T : global::NLog.Targets.Target`
  — null-checks `target`+`loggerNamePattern`; `InvalidOperationException` if `_built`;
  `_loggingConfiguration.AddTarget(target)`; build a
  `new global::NLog.Config.LoggingRule(loggerNamePattern, ConvertToNLogLevel(minLevel), ConvertToNLogLevel(maxLevel), target)`;
  `_loggingConfiguration.AddRule(rule)`; `return this`.
- `public LoggerProviderBuilder AddTargetWithConfiguration<T>(T target, Action<T> config, ... ) where T : global::NLog.Targets.Target`
  — null-checks `target`+`config`; `InvalidOperationException` if `_built`; `config.Invoke(target)`; then
  delegates to `AddTarget(...)`.
- `private const string AlreadyBuiltMessage` — keep the message; update the type name it references to
  "Create a new `LoggerProviderBuilder` to build another logger." (it names the builder type).
- **`private static global::NLog.LogLevel ConvertToNLogLevel(LogLevel logLevel)`** — the MEL→NLog switch,
  exactly the SPEC §7.1 map: `Trace→Trace, Debug→Debug, Information→Info, Warning→Warn, Error→Error,
  Critical→Fatal, None→Off, _→Off`, all `global::NLog.LogLevel.*`. **Keep the method name and signature
  shape** — the ported `BuilderReflection` test reaches it by name via reflection.

Keep the field name `_loggingConfiguration` and the method name `ConvertToNLogLevel` **unchanged** — the
reflection test helper depends on both string names (see test §10 below).

### 3. `LoggerHandle.cs`

Port `docs/reference/nlog/src/NLogLoggerBuilder/NLogLoggerHandle.cs` (SPEC §6.3), renamed to `LoggerHandle`,
now **implementing the global contract**:

```csharp
public sealed class LoggerHandle : Enigma.Logging.Abstractions.IFlushableLoggerHandle
```

(`IFlushableLoggerHandle : ILoggerHandle : IDisposable`, so all three surfaces are satisfied — SPEC §5.)
Preserve behavior exactly:

- Fields: `private readonly global::NLog.LogFactory _logFactory;`,
  `private readonly ILoggerProvider _provider;` (**new — retained reference, see below**),
  `private readonly ILoggerFactory _loggerFactory;`, `private bool _disposed;`.
- `internal LoggerHandle(global::NLog.LogFactory logFactory, global::NLog.Extensions.Logging.NLogLoggerProvider provider, string name)`
  — `_logFactory = logFactory; _provider = provider; _loggerFactory = new LoggerFactory(new ILoggerProvider[] { provider }); Logger = _loggerFactory.CreateLogger(name);`.
- `public ILogger Logger { get; }` — plain getter, **no disposed check** (snapshot behavior; see risk note).
- `public ILoggerFactory Factory { get; }` — throws `ObjectDisposedException(nameof(LoggerHandle))` if
  `_disposed`, else returns `_loggerFactory`.
- `public ILogger<T> CreateLogger<T>()` — throws `ObjectDisposedException` if disposed, else
  `_loggerFactory.CreateLogger<T>()`.
- `public void Flush()` — throws `ObjectDisposedException` if disposed, else `_logFactory.Flush()`.
- `public void Dispose()` — idempotent guard on `_disposed`; then, in order (SPEC §6.3):
  `_logFactory.Flush(); _loggerFactory.Dispose(); _logFactory.Shutdown(); _logFactory.Dispose();`.
- **New internal accessor (SPEC §6.3 / §8.4):** `internal ILoggerProvider Provider => _provider;` — lets
  the same-assembly `ServiceCollectionExtensions` register the already-built provider into the app's
  logging pipeline without rebuilding it. (Return the stored `NLogLoggerProvider`; no disposed check
  needed — it is read at container build time.)

`ILogger`/`ILoggerFactory`/`ILoggerProvider` come from `using Microsoft.Extensions.Logging;`;
`ILogger = Microsoft.Extensions.Logging.ILogger` alias as in the snapshot.

### 4-8. Target extension files (5) — `LoggerProviderBuilder.Extensions.<Name>Target.cs`

Port the five snapshot files one-to-one (SPEC §6.1 table). Each is a `static class <Name>TargetExtensions`
with a single `public static LoggerProviderBuilder Add<Name>Target(this LoggerProviderBuilder builder,
string name, Action<TTarget> config, LogLevel minLevel = LogLevel.Trace, LogLevel maxLevel =
LogLevel.Critical, string loggerNamePattern = "*")`, full null-validation on `builder`/`name`/`config`
(exact snapshot order and `ParamName`s), delegating to
`builder.AddTargetWithConfiguration(new TTarget(name), config, minLevel, maxLevel, loggerNamePattern)`.
Apply `global::NLog` qualifiers to every target type:

| File | Static class | `TTarget` (verify namespace — SPEC §10) |
|---|---|---|
| `...Extensions.ConsoleTarget.cs` | `ConsoleTargetExtensions` | `global::NLog.Targets.ConsoleTarget` |
| `...Extensions.ColoredConsoleTarget.cs` | `ColoredConsoleTargetExtensions` | `global::NLog.Targets.ColoredConsoleTarget` |
| `...Extensions.FileTarget.cs` | `FileTargetExtensions` | `global::NLog.Targets.FileTarget` |
| `...Extensions.DatabaseTarget.cs` | `DatabaseTargetExtensions` | `global::NLog.Targets.DatabaseTarget` (from **NLog.Database** — SPEC §10) |
| `...Extensions.DebugSystemTarget.cs` | `DebugSystemTargetExtensions` | `global::NLog.Targets.DebugSystemTarget` |

Snapshot sources to port respectively:
`NLogLoggerProviderBuilder.Extensions.ConsoleTarget.cs`, `...ColoredConsoleTarget.cs`, `...FileTarget.cs`,
`...DatabaseTarget.cs`, `...DebugSystemTarget.cs`. Keep the `using LogLevel = Microsoft.Extensions.Logging.LogLevel;`
alias; drop the snapshot's blanket `using NLog.Targets;` in favor of `global::NLog.Targets.*` qualifiers.

### 9. `ServiceCollectionExtensions.cs` (DI helper — SPEC §8)

New file. `static class ServiceCollectionExtensions` in `namespace Enigma.Logging.NLog`:

```csharp
public static IServiceCollection AddNLogLoggerBuilder(
    this IServiceCollection services,
    string name,
    Action<LoggerProviderBuilder> configure)
```

Contract (SPEC §8, all six points):
1. `ArgumentNullException` on null `services` / `name` / `configure` (correct `ParamName`s).
2. `var builder = new LoggerProviderBuilder(); configure(builder); LoggerHandle handle = builder.BuildLogger(name);`.
3. Ensure the MEL pipeline exists and register the handle as the disposable owner:
   ```csharp
   services.AddLogging();                                        // idempotent; registers ILoggerFactory + ILogger<>
   services.AddSingleton<ILoggerHandle>(handle);                 // container disposes it on shutdown → final flush
   services.AddSingleton<IFlushableLoggerHandle>(
       sp => (IFlushableLoggerHandle)sp.GetRequiredService<ILoggerHandle>());
   ```
4. Route `ILogger<T>` through the built provider using the internal accessor (§3):
   ```csharp
   services.AddSingleton<ILoggerProvider>(
       sp => ((LoggerHandle)sp.GetRequiredService<ILoggerHandle>()).Provider);
   ```
   MEL's default `LoggerFactory` consumes all registered `ILoggerProvider` singletons, so `ILogger<T>`
   injection flows through NLog.
5. **Single ownership of disposal (SPEC §8.5).** The `ILoggerHandle` singleton is the disposable owner; its
   `Dispose` is idempotent (§3). Registering the same `NLogLoggerProvider` as an `ILoggerProvider` means it
   may be disposed twice (once by the handle's inner `LoggerFactory`, once by MEL's factory). The §9
   flush-on-`ServiceProvider`-dispose test **is the contract**: build → log → dispose must flush once with
   **no `ObjectDisposedException`**. If double-dispose is observed at build time, register the provider via
   a **non-owning `ILoggerProvider` wrapper** that forwards `CreateLogger` but no-ops `Dispose`, leaving
   disposal to the handle (add a small internal `sealed class NonOwningLoggerProvider : ILoggerProvider`).
   Prefer the direct registration; fall back to the wrapper only if the test fails.
6. `return services;` (chainable).

`using` set: `System;`, `Microsoft.Extensions.DependencyInjection;` (for `IServiceCollection`,
`AddSingleton`, `AddLogging`), `Microsoft.Extensions.Logging;` (for `ILoggerProvider`),
`Enigma.Logging.Abstractions;`.

### 10. Tests — `tests/Enigma.Logging.NLog.UnitTests/`

**csproj** — the SPEC §9 MTP-native skeleton:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>disable</ImplicitUsings>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="xunit.v3" />                      <!-- no version — CPM (3.2.2) -->
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Enigma.Logging.NLog\Enigma.Logging.NLog.csproj" />
  </ItemGroup>
</Project>
```

No `Microsoft.NET.Test.Sdk` / `xunit.runner.visualstudio` / `coverlet` (SPEC §2/§9). The NLog test project
needs **no** `Microsoft.Extensions.Configuration` (that pin is Serilog-only — SPEC §3.3/§9).

**Test namespace:** `Enigma.Logging.NLog.UnitTests`. **Namespace-clash caveat (same as SPEC §4):** inside
this namespace body an unqualified `NLog` binds to `Enigma.Logging.NLog`, so **inline** references to real
NLog types must be `global::NLog.*`. File-top `using NLog.Config;` / `using NLog.Targets;` directives
resolve against the global root and are fine (they need no change); only inline `NLog.Xxx` expressions
clash. Concretely this affects **LevelMappingTests** (`NLog.LogLevel` in the `TheoryData` and rows) and
**BuilderReflection** (`NLog.LogLevel` / `NLog.LogFactory` return types and casts) — qualify those with
`global::NLog.` (or add file-top aliases such as `using NLogLevel = global::NLog.LogLevel;`).

**Port + rename** the nine snapshot files from
`docs/reference/nlog/tests/NLogLoggerBuilder.Tests/` (SPEC §9). Mechanical changes in each: namespace →
`Enigma.Logging.NLog.UnitTests`; `NLogLoggerProviderBuilder` → `LoggerProviderBuilder`;
`NLogLoggerHandle` → `LoggerHandle`; inline `NLog.*` → `global::NLog.*`. Files and what they cover:

- `AddTargetTests.cs` — one target/one rule via `BuilderReflection.GetLoggingConfiguration`.
- `ArgumentValidationTests.cs` — null-arg `ParamName`s for builder core methods + all five extensions.
- `BuilderReflection.cs` — reflection helper: `ConvertToNLogLevel(LogLevel)`,
  `GetLoggingConfiguration(LoggerProviderBuilder)` (private field `_loggingConfiguration`),
  `GetLogFactory(LoggerHandle)` (private field `_logFactory`). Update `typeof(...)` to the renamed types;
  the reflected member **names are preserved by §2/§3** so lookups still resolve.
- `BuildLoggerTests.cs` — `BuildLogger` with no target throws `InvalidOperationException`.
- `BuildOnceGuardTests.cs` — single-use guard (add-after-build, extension-after-build, build-twice,
  `BuildLoggerFromConfigFile`-after-build all throw).
- `LevelMappingTests.cs` — the MEL→NLog map incl. the out-of-range default arm.
- `LoggerFactoryTests.cs` — `CreateLogger<T>` writes categorized entry to a buffered file target;
  `Factory.CreateLogger("Custom.Category")` works; `CreateLogger<T>`/`Factory` after dispose throw
  `ObjectDisposedException`. (Keeps the top-level `internal sealed class SampleService {}`.)
- `LoggerLifetimeTests.cs` — dispose flushes buffered file target; `Flush` writes before dispose; dispose
  shuts down the owned `LogFactory` (`factory.Configuration` null after dispose); dispose idempotent;
  `Flush` after dispose throws.
- `LoggerNameScopingTests.cs` — `loggerNamePattern` threads to the `LoggingRule` (default `"*"`, custom
  pattern matching, extension path).

**Add new tests** (SPEC §9):

- **`LoggerHandleContractTests.cs`** — `ILoggerHandle`/`IFlushableLoggerHandle` contract:
  - A built handle **is** `ILoggerHandle` and `IFlushableLoggerHandle` (`Assert.IsAssignableFrom<...>`),
    obtained via a buffered file target so it can flush.
  - Through the `ILoggerHandle` reference: `Logger`, `Factory`, and `CreateLogger<T>()` are usable
    pre-dispose.
  - Through the `IFlushableLoggerHandle` reference: `Flush()` works pre-dispose (buffered content reaches
    disk after `Flush`).
  - Post-`Dispose`: `Factory`, `CreateLogger<T>()`, and `Flush()` throw `ObjectDisposedException`. (Do
    **not** assert `Logger` throws — the snapshot `Logger` getter does not; see risk note.)
- **`ServiceCollectionExtensionsTests.cs`** — DI helper (SPEC §8/§9):
  - Null-arg validation: `AddNLogLoggerBuilder` throws `ArgumentNullException` for null
    `services`/`name`/`configure` (assert `ParamName`).
  - Routing + flush-on-shutdown (single test proves both): `new ServiceCollection()`,
    `AddNLogLoggerBuilder("Cat", b => b.AddFileTarget("file", t => { t.FileName = path; t.KeepFileOpen =
    true; t.AutoFlush = false; t.Layout = "${logger}|${message}"; }))`, `BuildServiceProvider()`; resolve
    `ILogger<SampleService>` and `LogInformation("routed")`; **dispose the `ServiceProvider`**; then assert
    the file contains `"routed"` and `typeof(SampleService).FullName` (proves `ILogger<T>` routed through
    the NLog provider **and** that container dispose flushed the buffered target) — with **no** exception
    thrown by the dispose (`Record.Exception` is null).
  - Resolvability: after `BuildServiceProvider()`, `GetService<ILoggerHandle>()` and
    `GetService<IFlushableLoggerHandle>()` are both non-null and are the same instance.

  Reuse an `internal sealed class SampleService {}` (share the one from `LoggerFactoryTests` or add a local
  test type). Use a temp path (`Path.Combine(Path.GetTempPath(), $"enigma-nlog-{Guid.NewGuid():N}.log")`)
  with `try/finally` cleanup, mirroring the snapshot's file-target tests.

### 11. `README.md` (packed) — `src/Enigma.Logging.NLog/README.md`

Adapt `docs/reference/nlog/README.md` (SPEC §11): retitle to **Enigma.Logging.NLog**; namespace
`Enigma.Logging.NLog`; types `LoggerProviderBuilder` / `LoggerHandle`; TFMs
`netstandard2.0`, `net8.0`, `net10.0`; NLog 6; install `dotnet add package Enigma.Logging.NLog`; add the
NuGet + MIT badges (SPEC §11); add a **DI helper** quick-start section for `AddNLogLoggerBuilder(name,
configure)` (resolvable `ILoggerHandle`/`IFlushableLoggerHandle`, `ILogger<T>` routed through the provider,
flush on container dispose). Keep the reviewed sections (quick start, target table, level semantics, logger
name scoping, flush/dispose, single-use, thread-safety). Drop the "Migrating from 1.x to 2.0" section
(this is a fresh 1.0.0 package) and refresh the DI section to describe `AddNLogLoggerBuilder` rather than
`AddTransient<NLogLoggerProviderBuilder>`. Reference `LICENSE.md`.

### 12. slnx — append both `<Project>` rows (SPEC §3.4)

Add to `Enigma.Logging.slnx` (created by FEATURE-5A79): under `<Folder Name="/src/">` the row
`<Project Path="src/Enigma.Logging.NLog/Enigma.Logging.NLog.csproj" />`, and under `<Folder Name="/tests/">`
the row `<Project Path="tests/Enigma.Logging.NLog.UnitTests/Enigma.Logging.NLog.UnitTests.csproj" />`. Both
already appear in the SPEC §3.4 target slnx.

## Dependencies & ordering

- **FEATURE-5A79 (Solution scaffolding & shared config)** must be built first: it provides
  `Enigma.Logging.slnx`, `Directory.Build.props` (LangVersion/Nullable/TreatWarningsAsErrors/
  EnforceCodeStyleInBuild), `Directory.Packages.props` (the NLog 6 + xunit.v3 pins this item consumes with
  version-less `PackageReference`s — SPEC §3.3), `global.json` (SDK 10 + MTP runner — SPEC §3.1),
  `LICENSE.md` (packed by this csproj), and the `.editorconfig`/`.gitignore`/`.gitattributes`.
- **FEATURE-5C7B (Enigma.Logging.Abstractions)** must be built first: `LoggerHandle` implements
  `Enigma.Logging.Abstractions.IFlushableLoggerHandle`/`ILoggerHandle` and the csproj takes a
  `ProjectReference` to it; the DI helper registers `ILoggerHandle`/`IFlushableLoggerHandle` (SPEC §5/§8).
- Independent of **FEATURE-3C3D (Serilog)**; either adapter may be built first (roadmap sequencing puts
  NLog first). FEATURE-0C65 (release prep) comes after.

## Acceptance criteria

Definition of Done (dev-workflow criteria 1-5) plus the item-specific checks:

1. **Zero-warning build.** `dotnet build` of the solution (all TFMs `netstandard2.0;net8.0;net10.0`)
   succeeds with **zero** warnings — including **no NU1605/NU1608** (proves the transitive-MEL strategy
   held: no direct `Microsoft.Extensions.*` pin was added — SPEC §3.3/§7). Warnings are errors
   (`TreatWarningsAsErrors`), so a clean build is the gate.
2. **Green tests.** `dotnet test` (MTP runner) passes — all ported tests **and** the new
   `LoggerHandleContractTests` and `ServiceCollectionExtensionsTests`.
3. **New tests present & meaningful:** `LoggerHandleContractTests` (handle is `ILoggerHandle` +
   `IFlushableLoggerHandle`; members work pre-dispose; `Factory`/`CreateLogger<T>`/`Flush` throw
   `ObjectDisposedException` post-dispose); `ServiceCollectionExtensionsTests` (null-arg validation;
   `ILogger<T>` routes through the provider; `ILoggerHandle`/`IFlushableLoggerHandle` resolvable as the same
   instance; `ServiceProvider` dispose flushes buffered output with no `ObjectDisposedException` — the
   SPEC §8.5 contract).
4. **Public API matches SPEC:** `LoggerProviderBuilder` surface = SPEC §6.1 (`DefaultLayout` verbatim,
   `BuildLogger`, `BuildLoggerFromConfigFile`, `AddTarget`, `AddTargetWithConfiguration`, five
   `Add*Target` extensions); `LoggerHandle : IFlushableLoggerHandle` with the internal `Provider` accessor
   (SPEC §6.3); `AddNLogLoggerBuilder` signature and contract per SPEC §8. Behavior identical to the
   snapshot (single-use guard, null-validation, level range, `loggerNamePattern`, flush/dispose).
5. **Docs & tracking:** packed `README.md` present and adapted (new names/namespace, NLog 6, DI helper,
   badges — SPEC §11); both `<Project>` rows appended to `Enigma.Logging.slnx`; roadmap + this plan status
   flipped to their build-flow values; completion doc `docs/done/FEATURE-4AF5.md` written.

Additional check: all real-NLog references carry `global::NLog` (or an equivalent alias) in both library
and tests — a build that compiles clean under `namespace Enigma.Logging.NLog` proves the qualifiers are
correct (SPEC §4).

## Notes / risks

- **NLog 5→6 porting risks (SPEC §10) — verify at build time:**
  - **`DatabaseTarget` moved to the `NLog.Database` package** in NLog 6 (it left NLog core). The
    `NLog.Database` reference is present; **verify `DatabaseTarget` (and `DatabaseParameterInfo`, used in
    the README example) still live under `global::NLog.Targets`** in 6.0.3 and fix the qualifier if the
    namespace changed.
  - **`ColoredConsoleTarget`** still exists in NLog 6 but is Windows-oriented; it must still **compile and
    construct + wire a rule cross-platform** (Linux CI). No behavior change; keep the extension.
  - **`ConsoleTarget` / `FileTarget` / `DebugSystemTarget`** — confirm each is `global::NLog.Targets.*` in
    NLog 6.
  - **`NLogLoggerProvider` / `NLogProviderOptions`** in `NLog.Extensions.Logging` 6.1.4 — confirm API parity
    for `new NLogLoggerProvider(new NLogProviderOptions(), logFactory)` and
    `logFactory.Setup().LoadConfiguration(...)` / `LoadConfigurationFromFile(...)`.
- **`Logger` post-dispose (settled — SPEC §5/§6.3).** Per SPEC §5 and §6.3, the `Logger` property returns
  its cached reference and does **not** throw after `Dispose`; only `Factory`/`CreateLogger<T>`/`Flush`
  throw `ObjectDisposedException` (matching the reviewed snapshot `NLogLoggerHandle.cs`). Keep `Logger` an
  unguarded auto-property; the contract test asserts throwing only on `Factory`/`CreateLogger<T>`/`Flush`.
  Do not add a disposed check to `Logger`.
- **Double-dispose of the provider (SPEC §8.5).** Registering the built `NLogLoggerProvider` both inside the
  handle and as a pipeline `ILoggerProvider` can dispose it twice on container shutdown. The handle's
  `Dispose` is idempotent so this is expected to be benign; the flush-on-shutdown test is the contract. If
  it surfaces `ObjectDisposedException`, switch to the non-owning `ILoggerProvider` wrapper described in
  design §9.5.
- **`AddLogging()` in the DI helper** is required so `ILogger<T>` and `ILoggerFactory` resolve; it is
  idempotent (`TryAdd`-based) and safe if the consumer already called it. It resolves from
  `Microsoft.Extensions.Logging` transitively (no direct pin — SPEC §3.3).
- **Reflection-coupled names:** `LoggerProviderBuilder._loggingConfiguration`,
  `LoggerProviderBuilder.ConvertToNLogLevel`, and `LoggerHandle._logFactory` must keep their exact names —
  the ported `BuilderReflection` helper binds to them by string. Renaming any breaks tests at runtime, not
  compile time.
- **Line endings:** do not normalize CRLF/LF as part of this dev; if churn is noticed, note it once in the
  completion doc only (dev-workflow line-endings rule).
