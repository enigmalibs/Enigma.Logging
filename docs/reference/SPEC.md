# Enigma.Logging — Master Build Specification (SPEC)

> **Single source of truth** for building the `Enigma.Logging` solution from scratch.
> Every plan file in `docs/plan/` references sections of this document. This file plus the
> `docs/reference/` snapshots are **self-contained** — the original `NLogLoggerBuilder` /
> `SerilogLoggerBuilder` / `resources` directories are **not** needed to build the solution.
>
> Authoritative because it encodes the validated `/interview` outcome. Where a plan and this
> SPEC disagree, **this SPEC wins** — fix the plan.

Date planned: 2026-07-22 · Author: Josué Clément · Planned via `/interview` (Enigma.Logging).

---

## 0. Goal

Merge and modernize two existing libraries into one NuGet-ready solution of **three sibling
packages** under the `Enigma.Logging` umbrella:

| New package | Source library (latest reviewed state) | Old package id/version |
|---|---|---|
| `Enigma.Logging.Abstractions` | *(new)* shared `ILoggerHandle` contract | — |
| `Enigma.Logging.NLog` | `NLogLoggerBuilder` — `docs/reference/nlog/` | `NLogLoggerBuilder` 2.0.0 |
| `Enigma.Logging.Serilog` | `SerilogLoggerBuilder` — `docs/reference/serilog/` | `SerilogLoggerBuilder` 1.0.0 |

Both source libraries already went through a house-standard restructure **and** a code review;
the snapshots under `docs/reference/{nlog,serilog}/` are those final, reviewed states (their own
`docs/plan` + `docs/done` explain the rationale). This is **not** a one-to-one copy — it is a
rename + house-alignment + a shared abstraction + DI helpers (see below).

All three packages ship at **1.0.0**.

---

## 1. Repository structure (target)

```
Enigma.Logging/                     (git repo, default branch: main)
├─ Enigma.Logging.slnx
├─ Directory.Build.props
├─ Directory.Packages.props
├─ global.json
├─ .gitignore                       (from docs/reference/config/gitignore)
├─ .gitattributes                   (from docs/reference/config/gitattributes)
├─ .editorconfig                    (from docs/reference/config/editorconfig)
├─ README.md                        (root landing page — links all 3 packages)
├─ LICENSE.md                       (MIT — §12)
├─ RELEASENOTES.md                  (one file, a section per package — §11)
├─ CLAUDE.md                        (short; mirrors Enigma.Cryptography — §11)
├─ src/
│  ├─ Enigma.Logging.Abstractions/
│  │  ├─ Enigma.Logging.Abstractions.csproj
│  │  ├─ ILoggerHandle.cs
│  │  ├─ IFlushableLoggerHandle.cs
│  │  └─ README.md                  (packed into the package)
│  ├─ Enigma.Logging.NLog/
│  │  ├─ Enigma.Logging.NLog.csproj
│  │  ├─ LoggerProviderBuilder.cs
│  │  ├─ LoggerHandle.cs
│  │  ├─ LoggerProviderBuilder.Extensions.ConsoleTarget.cs
│  │  ├─ LoggerProviderBuilder.Extensions.ColoredConsoleTarget.cs
│  │  ├─ LoggerProviderBuilder.Extensions.FileTarget.cs
│  │  ├─ LoggerProviderBuilder.Extensions.DatabaseTarget.cs
│  │  ├─ LoggerProviderBuilder.Extensions.DebugSystemTarget.cs
│  │  ├─ ServiceCollectionExtensions.cs        (DI helper — §8)
│  │  └─ README.md
│  └─ Enigma.Logging.Serilog/
│     ├─ Enigma.Logging.Serilog.csproj
│     ├─ LoggerProviderBuilder.cs
│     ├─ LoggerHandle.cs
│     ├─ LoggerProviderBuilder.Extensions.Console.cs
│     ├─ LoggerProviderBuilder.Extensions.File.cs
│     ├─ LoggerProviderBuilder.Extensions.Debug.cs
│     ├─ ServiceCollectionExtensions.cs        (DI helper — §8)
│     └─ README.md
├─ tests/
│  ├─ Enigma.Logging.NLog.UnitTests/
│  └─ Enigma.Logging.Serilog.UnitTests/
└─ docs/
   ├─ roadmap.md
   ├─ plan/     (FEATURE-5A79 · FEATURE-5C7B · FEATURE-4AF5 · FEATURE-3C3D · FEATURE-0C65)
   ├─ done/     (populated by /build)
   └─ reference/  (this SPEC + source/config snapshots — NOT shipped, planning aid only)
```

`docs/reference/` is a **planning aid**; it is fine to keep it in the repo (it documents
provenance) but it is never packed into any NuGet package.

---

## 2. House conventions (authoritative defaults)

Applied from the house skills; do not re-litigate:

- **Solution**: `.slnx` (not `.sln`). Top-level `src/`, `tests/`, `docs/`.
- **Libraries** multi-target `netstandard2.0;net8.0;net10.0`. **Test projects** target `net10.0`
  only, live under `tests/`, named `<ProjectUnderTest>.UnitTests` (per the validated interview —
  differs from the generic `.Tests` skill default; this is intentional).
- **`ImplicitUsings` disabled everywhere**; explicit `using` per file. `Nullable` enabled.
  `LangVersion 14`. No unjustified `!` null-forgiveness.
- **Central Package Management**: every version pinned once in `Directory.Packages.props`;
  `<PackageReference>` carries **no** `Version`.
- **`Directory.Build.props`** holds shared metadata + `TreatWarningsAsErrors` +
  `EnforceCodeStyleInBuild`. Builds fail on **any** warning (including NU16xx and code-style).
- **Tests**: xUnit v3, **MTP-native** (see §9) — `xunit.v3` only, `<OutputType>Exe</OutputType>`,
  **no** `Microsoft.NET.Test.Sdk` / `xunit.runner.visualstudio` / `coverlet`. (Enigma.Cryptography
  used the older VSTest setup; this fresh solution follows the current `xunit-v3` skill default.)
- **Packaging** is explicit (`dotnet pack`), never `GeneratePackageOnBuild`.
- **Line endings**: LF via `.gitattributes`. Never a blocking concern here (fresh repo).

---

## 3. Exact root config file contents

### 3.1 `global.json`
```json
{
  "sdk": {
    "version": "10.0.100",
    "rollForward": "latestFeature"
  },
  "test": {
    "runner": "Microsoft.Testing.Platform"
  }
}
```

### 3.2 `Directory.Build.props`
```xml
<Project>

  <!-- Shared settings for every project in the solution. Package versions are
       centralized separately in Directory.Packages.props (Central Package Management). -->
  <PropertyGroup>
    <Authors>Josué Clément</Authors>
    <Copyright>Copyright © 2026 Josué Clément</Copyright>
    <LangVersion>14</LangVersion>
    <Nullable>enable</Nullable>
    <!-- Warnings are treated as errors across the whole solution (libraries + tests). -->
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <!-- Enforce the .editorconfig code-style rules (the warning-level subset) at build time. -->
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
  </PropertyGroup>

</Project>
```

### 3.3 `Directory.Packages.props` (verified pins — §7)
```xml
<Project>

  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>

  <!-- Abstractions (interfaces only) -->
  <ItemGroup>
    <PackageVersion Include="Microsoft.Extensions.Logging.Abstractions" Version="8.0.0" />
  </ItemGroup>

  <!-- NLog adapter -->
  <ItemGroup>
    <PackageVersion Include="NLog" Version="6.1.4" />
    <PackageVersion Include="NLog.Extensions.Logging" Version="6.1.4" />
    <PackageVersion Include="NLog.Database" Version="6.0.3" />
  </ItemGroup>

  <!-- Serilog adapter (integration + sinks aligned to Serilog 4.x) -->
  <ItemGroup>
    <PackageVersion Include="Serilog" Version="4.4.0" />
    <PackageVersion Include="Serilog.Extensions.Logging" Version="9.0.2" />
    <PackageVersion Include="Serilog.Settings.Configuration" Version="9.0.0" />
    <PackageVersion Include="Serilog.Sinks.Console" Version="6.1.1" />
    <PackageVersion Include="Serilog.Sinks.File" Version="7.0.0" />
    <PackageVersion Include="Serilog.Sinks.Debug" Version="3.0.0" />
  </ItemGroup>

  <!-- Tests -->
  <ItemGroup>
    <PackageVersion Include="xunit.v3" Version="3.2.2" />
    <!-- Serilog config test builds an in-memory IConfiguration (ConfigurationBuilder). -->
    <PackageVersion Include="Microsoft.Extensions.Configuration" Version="9.0.0" />
  </ItemGroup>

</Project>
```

> **Do NOT** add central `PackageVersion` entries (or direct `PackageReference`s) for
> `Microsoft.Extensions.Logging`, `Microsoft.Extensions.DependencyInjection.Abstractions`, or
> `Microsoft.Extensions.Configuration.Abstractions` in the **library** projects. They resolve
> **transitively** at the correct per-TFM floor from the provider integration packages (§7).
> A direct low pin (e.g. MEL 8.0.0) triggers **NU1605** package-downgrade errors on the
> `net10.0` (NLog) or MEL-9 (Serilog) resolutions, which are build-breaking under
> `TreatWarningsAsErrors`. If explicit references are ever wanted, pin them **TFM-conditionally**
> to the floors in §7.

### 3.4 `Enigma.Logging.slnx`
```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj" />
    <Project Path="src/Enigma.Logging.NLog/Enigma.Logging.NLog.csproj" />
    <Project Path="src/Enigma.Logging.Serilog/Enigma.Logging.Serilog.csproj" />
  </Folder>
  <Folder Name="/tests/">
    <Project Path="tests/Enigma.Logging.NLog.UnitTests/Enigma.Logging.NLog.UnitTests.csproj" />
    <Project Path="tests/Enigma.Logging.Serilog.UnitTests/Enigma.Logging.Serilog.UnitTests.csproj" />
  </Folder>
</Solution>
```

### 3.5 `.gitignore` / `.gitattributes` / `.editorconfig`
Copy verbatim from the snapshots (they are the exact `resources/` files):
`docs/reference/config/gitignore` → `.gitignore`,
`docs/reference/config/gitattributes` → `.gitattributes`,
`docs/reference/config/editorconfig` → `.editorconfig`.

---

## 4. Naming & namespace rules

| Concept | Old (snapshots) | New |
|---|---|---|
| NLog namespace | `NLogLoggerBuilder` | `Enigma.Logging.NLog` |
| NLog builder type | `NLogLoggerProviderBuilder` | `LoggerProviderBuilder` |
| NLog handle type | `NLogLoggerHandle` | `LoggerHandle` (implements `ILoggerHandle`, `IFlushableLoggerHandle`) |
| Serilog namespace | `SerilogLoggerBuilder` | `Enigma.Logging.Serilog` |
| Serilog builder type | `SerilogLoggerProviderBuilder` | `LoggerProviderBuilder` |
| Serilog handle type | `SerilogLoggerHandle` | `LoggerHandle` (implements `ILoggerHandle`) |
| Abstractions ns | — | `Enigma.Logging.Abstractions` |

Extension **static classes** keep their descriptive names (`FileTargetExtensions`,
`ConsoleSinkExtensions`, …) and their public method names (`AddFileTarget`, `AddConsole`, …) — see
§6. The extension methods now extend the renamed `LoggerProviderBuilder`.

**Namespace-vs-global name clash** — inside `namespace Enigma.Logging.NLog`, an unqualified
`NLog` binds to the *current* namespace, not the global `NLog` root namespace. Resolve **every**
reference to the real NLog library with `global::NLog...` (or a file-scoped `using NLogLib = global::NLog;`
alias) — e.g. `global::NLog.LogFactory`, `global::NLog.Targets.FileTarget`,
`global::NLog.Config.LoggingConfiguration`, `global::NLog.LogLevel`,
`global::NLog.Extensions.Logging.NLogLoggerProvider`. The Serilog side has the analogous clash for
`Serilog` (`global::Serilog...`). This is mechanical but **mandatory** — omitting it produces
CS0234/CS0246 build errors.

---

## 5. Abstractions package — `Enigma.Logging.Abstractions`

Pure contract package (no provider dependency). Direct dep: `Microsoft.Extensions.Logging.Abstractions 8.0.0`.

```csharp
using System;
using Microsoft.Extensions.Logging;

namespace Enigma.Logging.Abstractions;

/// <summary>
/// Owns the lifetime of a logger built by one of the Enigma.Logging provider builders
/// (NLog or Serilog). Exposes the built <see cref="ILogger"/>, the backing
/// <see cref="ILoggerFactory"/>, and a typed <see cref="CreateLogger{T}"/> — the same
/// abstractions the DI AddLogging pipeline exposes — plus deterministic disposal that
/// flushes and shuts the underlying provider down.
/// </summary>
public interface ILoggerHandle : IDisposable
{
    /// <summary>The built (primary) logger.</summary>
    ILogger Logger { get; }

    /// <summary>The factory backing the owned provider; create additional categorized loggers with it.</summary>
    ILoggerFactory Factory { get; }

    /// <summary>Create a categorized logger whose category is the full name of <typeparamref name="T"/>.</summary>
    ILogger<T> CreateLogger<T>();
}

/// <summary>
/// An <see cref="ILoggerHandle"/> that can flush buffered log entries to its targets
/// without tearing the logger down. Implemented where the provider supports flush-without-close
/// (NLog). Serilog has no flush-without-close operation, so its handle does not implement this.
/// </summary>
public interface IFlushableLoggerHandle : ILoggerHandle
{
    /// <summary>Flush buffered log entries to their targets without disposing the logger.</summary>
    void Flush();
}
```

- `Enigma.Logging.NLog.LoggerHandle` implements **`IFlushableLoggerHandle`** (it has `Flush()`).
- `Enigma.Logging.Serilog.LoggerHandle` implements **`ILoggerHandle`** only (no `Flush` — Serilog
  cannot flush without closing; document this on the type).
- After `Dispose`, `Factory`/`CreateLogger<T>` — and NLog's `Flush()` — throw
  `ObjectDisposedException` (as in the reviewed snapshots). The `Logger` property returns its **cached
  reference** and does **not** throw post-dispose; preserve that snapshot behavior (do not add a
  disposed guard to `Logger`). This is the authoritative post-dispose contract (§6.3 anchors both
  handles to their reviewed snapshots, whose `Logger` getter is an unguarded auto-property).
- Ships a `README.md` (packed).

---

## 6. Adapter public API (ported, renamed, behavior preserved)

Port the snapshot source **behaviorally unchanged** except for the renames in §4, the
`global::` qualifiers, and the added `ILoggerHandle` implementation + DI helper. The reviewed
semantics — **single-use builder** (`InvalidOperationException` after build / on second build),
**null-argument validation** (`ArgumentNullException` on every public input), **per-target/sink
level range** (`minLevel`..`maxLevel`), **logger-name pattern scoping** (default `"*"`),
deterministic **flush/dispose** — are all retained.

### 6.1 `Enigma.Logging.NLog.LoggerProviderBuilder`
- `static string DefaultLayout` — verbatim:
  `"${longdate} | ${level:uppercase=true} | ${message} | ThreadId=${threadid} | ${callsite:className=false:fileName=true:includeSourcePath=false:methodName=true} | GCTotalMemory=${gc:property=TotalMemory}${onexception:inner= | ${exception:format=ToString}}"`
- `LoggerHandle BuildLogger(string name)` — throws if no target added / already built.
- `LoggerHandle BuildLoggerFromConfigFile(string name, string configFilePath)`.
- `LoggerProviderBuilder AddTarget<T>(T target, LogLevel minLevel = Trace, LogLevel maxLevel = Critical, string loggerNamePattern = "*") where T : global::NLog.Targets.Target`.
- `LoggerProviderBuilder AddTargetWithConfiguration<T>(T target, Action<T> config, LogLevel minLevel = Trace, LogLevel maxLevel = Critical, string loggerNamePattern = "*") where T : Target`.
- Private MEL→NLog level map (§7 table).
- `LogLevel` = `Microsoft.Extensions.Logging.LogLevel` (aliased).

Target extension methods (each in its own `LoggerProviderBuilder.Extensions.*Target.cs`, static class
name preserved) — all with signature `(this LoggerProviderBuilder builder, string name, Action<TTarget> config, LogLevel minLevel = Trace, LogLevel maxLevel = Critical, string loggerNamePattern = "*")`, full null-validation:

| Method | Static class | Target type |
|---|---|---|
| `AddConsoleTarget` | `ConsoleTargetExtensions` | `global::NLog.Targets.ConsoleTarget` |
| `AddColoredConsoleTarget` | `ColoredConsoleTargetExtensions` | `ColoredConsoleTarget` |
| `AddFileTarget` | `FileTargetExtensions` | `FileTarget` |
| `AddDatabaseTarget` | `DatabaseTargetExtensions` | `global::NLog.Targets.DatabaseTarget` (from **NLog.Database** package in NLog 6 — see §10) |
| `AddDebugSystemTarget` | `DebugSystemTargetExtensions` | `DebugSystemTarget` |

### 6.2 `Enigma.Logging.Serilog.LoggerProviderBuilder`
- Constructor pins the root config to `Verbose` + `Enrich.FromLogContext()` (so per-sink filters are the sole gate).
- `static string DefaultOutputTemplate` — verbatim:
  `"{Timestamp:yyyy-MM-dd HH:mm:ss.fff} | {Level:u3} | {SourceContext} | {Message:lj}{NewLine}{Exception}"`
- `LoggerHandle BuildLogger(string name)` — throws if no sink added / already built.
- `LoggerHandle BuildLoggerFromConfiguration(string name, IConfiguration configuration)` — reads
  the `Serilog` section via `Serilog.Settings.Configuration`; sinks added in code are ignored on
  this path (documented).
- `LoggerProviderBuilder AddSink(ILogEventSink sink, LogLevel minLevel = Trace, LogLevel maxLevel = Critical, string loggerNamePattern = "*")`.
- `LoggerProviderBuilder AddSink(Action<LoggerSinkConfiguration> configureSink, LogLevel minLevel = Trace, LogLevel maxLevel = Critical, string loggerNamePattern = "*")` — generic escape hatch; wires the sink as a Verbose sub-logger with an inclusion filter enforcing `[min,max]` + the compiled NLog-style wildcard matcher on `SourceContext`.
- Private helpers: `BuildLoggerNameMatcher` (compiled regex, `*`→`.*`, `?`→`.`, anchored, IgnoreCase+CultureInvariant), `GetSourceContext`, MEL→Serilog level map (§7). `LogLevel.None`/out-of-range → `null` bound → sink disabled (Serilog has no "Off").

Sink extension methods (each in its own file, static class name preserved):

| Method | Static class | Sink |
|---|---|---|
| `AddConsole` | `ConsoleSinkExtensions` | `writeTo.Console(outputTemplate:)` — `Serilog.Sinks.Console` |
| `AddFile` | `FileSinkExtensions` | `writeTo.File(path, outputTemplate:)` — `Serilog.Sinks.File` |
| `AddDebug` | `DebugSinkExtensions` | `writeTo.Debug(outputTemplate:)` — `Serilog.Sinks.Debug` |

Each typed sink takes `string? outputTemplate = null` (defaults to `DefaultOutputTemplate`) plus the
level range + `loggerNamePattern`.

### 6.3 Handles
- **NLog** `LoggerHandle : IFlushableLoggerHandle` — owns `global::NLog.LogFactory` + an
  `ILoggerFactory` wrapping `NLogLoggerProvider`; exposes `Logger`, `Factory`, `CreateLogger<T>`,
  `Flush()`, `Dispose()`. `Dispose` = flush → dispose loggerFactory → `logFactory.Shutdown()` →
  `logFactory.Dispose()`, idempotent. (Behaviorally identical to `docs/reference/nlog/src/NLogLoggerBuilder/NLogLoggerHandle.cs`.)
- **Serilog** `LoggerHandle : ILoggerHandle` — owns the Serilog `Logger` + an `ILoggerFactory`
  wrapping `SerilogLoggerProvider(logger, dispose:false)`; exposes `Logger`, `Factory`,
  `CreateLogger<T>`, `Dispose()`. `Dispose` = dispose loggerFactory → dispose the Serilog logger
  last, idempotent. (Behaviorally identical to `docs/reference/serilog/.../SerilogLoggerHandle.cs`.)
- Both need an **`internal ILoggerProvider Provider { get; }`** (or equivalent internal accessor)
  so the same-assembly DI extension (§8) can register the provider into the app's logging
  pipeline without rebuilding it.

---

## 7. Dependencies & MEL floor analysis (verified 2026-07-22 against nuget.org)

Effective `Microsoft.Extensions.Logging` (MEL) floor **per package/TFM** — this is the whole point
of the transitive strategy in §3.3:

| Package | netstandard2.0 | net8.0 | net10.0 | Driver |
|---|---|---|---|---|
| Abstractions | MEL.Abstractions 8.0.0 | 8.0.0 | 8.0.0 | direct pin |
| **NLog** | **MEL 8.0.0** | **MEL 8.0.0** | **MEL 10.0.0** | `NLog.Extensions.Logging 6.1.4` nuspec groups |
| **Serilog** | **MEL 9.0.0** | **MEL 9.0.0** | **MEL 9.0.0** | `Serilog.Extensions.Logging 9.0.2` (no net10 asset → net9/net8 asset, MEL 9) |

Verified nuspec floors used to derive the above:
- `NLog.Extensions.Logging 6.1.4`: ns2.0/net8.0 → MEL **8.0.0** + Config.Abstractions 8.0.0 + NLog 6.1.4; net10.0 → MEL **10.0.0**.
- `NLog.Database 6.0.3` → NLog 6.0.3 (satisfied by 6.1.4).
- `Serilog.Extensions.Logging 9.0.2` → MEL **9.0.0** + Serilog 4.2.0. (8.0.0 → Serilog **3.1.1**, rejected — unsafe with core 4.4.0.)
- `Serilog.Settings.Configuration 9.0.0` → Serilog 4.2.0 (+ transitive Config.Binder/DependencyModel).
- `Serilog.Sinks.Console 6.1.1` → Serilog 4.0.0; `Serilog.Sinks.File 7.0.0` → Serilog 4.2.0; `Serilog.Sinks.Debug 3.0.0` → Serilog 4.0.0. (All satisfied by Serilog 4.4.0.)

Consequence to document in release notes (§11): **NLog package** keeps the MEL-8 baseline for
`net8.0`/`netstandard2.0` consumers; **Serilog package** floors MEL at 9.0.0 (deliberate, to ship
current Serilog 4.x safely).

**Library `.csproj` package references (no versions — CPM supplies them):**
- Abstractions: `Microsoft.Extensions.Logging.Abstractions`.
- NLog: `NLog`, `NLog.Extensions.Logging`, `NLog.Database` + `<ProjectReference>` Abstractions.
- Serilog: `Serilog`, `Serilog.Extensions.Logging`, `Serilog.Settings.Configuration`,
  `Serilog.Sinks.Console`, `Serilog.Sinks.File`, `Serilog.Sinks.Debug` + `<ProjectReference>` Abstractions.

**Verification gate (all projects):** `dotnet restore` / `dotnet build` must complete with **zero**
NU16xx warnings (NU1605 downgrade, NU1608 version conflict) — enforced automatically by
`TreatWarningsAsErrors`. If any appear, the transitive strategy in §3.3 has been violated (a direct
low pin was added) — remove the pin or make it TFM-conditional.

### 7.1 MEL→provider level maps
**MEL → NLog** (`Microsoft.Extensions.Logging.LogLevel` → `global::NLog.LogLevel`):
`Trace→Trace, Debug→Debug, Information→Info, Warning→Warn, Error→Error, Critical→Fatal, None→Off, default→Off`.

**MEL → Serilog** (`LogLevel` → `LogEventLevel?`):
`Trace→Verbose, Debug→Debug, Information→Information, Warning→Warning, Error→Error, Critical→Fatal, None→null, default→null` (a `null` bound disables the sink).

---

## 8. DI helpers (validated: IServiceCollection entry point + `ILoggerHandle` registered)

One static class per adapter (`ServiceCollectionExtensions` in the adapter's namespace). Requires
`IServiceCollection` (from `Microsoft.Extensions.DependencyInjection.Abstractions`, available
**transitively** — do not add a direct pin, per §3.3).

**NLog:**
```csharp
public static IServiceCollection AddNLogLoggerBuilder(
    this IServiceCollection services,
    string name,
    Action<LoggerProviderBuilder> configure)
```
**Serilog:**
```csharp
public static IServiceCollection AddSerilogLoggerBuilder(
    this IServiceCollection services,
    string name,
    Action<LoggerProviderBuilder> configure)
```

**Contract (both):**
1. `ArgumentNullException` on null `services` / `name` / `configure`.
2. Create a `LoggerProviderBuilder`, invoke `configure(builder)`, then `builder.BuildLogger(name)`
   to obtain the concrete `LoggerHandle`.
3. Register the handle so it is resolvable and disposed on container shutdown:
   `services.AddSingleton<ILoggerHandle>(handle);` (and, for NLog, also
   `services.AddSingleton<IFlushableLoggerHandle>(sp => (IFlushableLoggerHandle)sp.GetRequiredService<ILoggerHandle>());`).
   The container disposes the singleton `ILoggerHandle` on shutdown → **guaranteed final flush**.
4. Route `ILogger<T>` through the provider: register the handle's underlying provider into the
   logging pipeline — `services.AddSingleton<ILoggerProvider>(sp => ((LoggerHandle)sp.GetRequiredService<ILoggerHandle>()).Provider);`
   (uses the internal `Provider` accessor from §6.3). MEL's default `LoggerFactory` consumes all
   registered `ILoggerProvider` singletons, so `ILogger<T>` injection flows through NLog/Serilog.
5. **Single ownership of disposal.** The `ILoggerHandle` singleton is the disposable owner. Ensure
   the provider is **not** double-disposed destructively (both handle dispose and MEL factory
   dispose may run) — the snapshot `Dispose` methods are idempotent; verify with the
   flush-on-shutdown test (§9) that a `ServiceProvider` build → log → dispose flushes once with no
   `ObjectDisposedException`. If double-dispose is observed, register the provider via a non-owning
   wrapper (e.g. a lightweight `ILoggerProvider` adapter that forwards `CreateLogger` but no-ops
   `Dispose`, leaving disposal to the handle).
6. Return `services` (chainable).

Exact disposal choreography is a build decision; the **acceptance test in §9 is the contract**.

---

## 9. Testing (xUnit v3, MTP-native)

**Test `.csproj` skeleton** (both test projects):
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>disable</ImplicitUsings>
    <!-- LangVersion/Nullable/TreatWarningsAsErrors inherited from Directory.Build.props -->
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="xunit.v3" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="../../src/Enigma.Logging.NLog/Enigma.Logging.NLog.csproj" />
  </ItemGroup>
</Project>
```
(Serilog test project references the Serilog library and also
`<PackageReference Include="Microsoft.Extensions.Configuration" />` for the config test.)

**Port + rename** the existing suites (adjust namespaces/types per §4, keep xUnit v3):

- NLog suite — snapshot `docs/reference/nlog/tests/NLogLoggerBuilder.Tests/`: `AddTargetTests`,
  `ArgumentValidationTests`, `BuilderReflection`, `BuildLoggerTests`, `BuildOnceGuardTests`,
  `LevelMappingTests`, `LoggerFactoryTests`, `LoggerLifetimeTests`, `LoggerNameScopingTests`.
- Serilog suite — snapshot `docs/reference/serilog/tests/SerilogLoggerBuilder.Tests/`: `AddSinkTests`,
  `ArgumentValidationTests`, `BuilderReflection`, `BuildLoggerFromConfigurationTests`,
  `BuildLoggerTests`, `BuildOnceGuardTests`, `CollectingSink`, `LevelMappingTests`,
  `LevelRangeTests`, `LoggerFactoryTests`, `LoggerLifetimeTests`, `LoggerNameScopingTests`.

**Add new tests** (both adapters):
- `ILoggerHandle` contract: the built handle **is** an `ILoggerHandle`; `Logger`/`Factory`/
  `CreateLogger<T>` work pre-dispose; post-`Dispose` access to `Factory`/`CreateLogger<T>` (and NLog's
  `Flush`) throws `ObjectDisposedException`, while `Logger` remains a usable cached reference (not
  asserted to throw — §5). NLog handle is also `IFlushableLoggerHandle` (`Flush()` works pre-dispose).
- DI helper (§8): build a `ServiceCollection`, call `Add{Provider}LoggerBuilder("Cat", b => …file/target…)`,
  `BuildServiceProvider()`; assert (a) an injected `ILogger<SomeType>` writes through the provider
  (target/sink receives the entry), (b) `ILoggerHandle` (and NLog `IFlushableLoggerHandle`) is
  resolvable, (c) disposing the `ServiceProvider` **flushes** buffered output (e.g. file target has
  content) with no exception (the §8.5 contract).

Definition of Done per dev: zero-warning `dotnet build`; green `dotnet test`; new tests present.

---

## 10. Porting risks (NLog 5→6, Serilog 3→4) — call out in the adapter plans

- **`DatabaseTarget` moved to the `NLog.Database` package in NLog 6** (it left NLog core). Reference
  `NLog.Database`; verify the correct namespace of `DatabaseTarget` after the bump (`global::NLog.Targets.DatabaseTarget`
  vs a new namespace) and fix the `using`/qualifier accordingly.
- **`ColoredConsoleTarget`** still exists in NLog 6 but is effectively Windows-oriented; it must
  still compile and run cross-platform for tests (construction + rule wiring). Keep the extension;
  no behavior change required.
- **`DebugSystemTarget`, `ConsoleTarget`, `FileTarget`** — confirm namespaces under NLog 6.
- **`NLogLoggerProvider` / `NLogProviderOptions`** are in `NLog.Extensions.Logging` 6.x — confirm
  API parity (`new NLogLoggerProvider(new NLogProviderOptions(), logFactory)` and
  `logFactory.Setup().LoadConfiguration(...)` / `LoadConfigurationFromFile(...)`).
- **Serilog 4.x**: `SerilogLoggerProvider(logger, dispose:false)`, `ReadFrom.Configuration(...)`,
  `WriteTo.Logger(subLogger => …)`, `Filter.ByIncludingOnly(...)`, `LoggerSinkConfiguration` — all
  present in 4.4.0; the integration package **9.0.2** targets Serilog 4.x (that is why it is chosen
  over 8.0.0). Verify no removed-API usage from the snapshot (built against Serilog 4.3.0).
- The snapshots were reviewed and are the **behavioral contract**; a port that changes behavior is
  a bug unless this SPEC says otherwise.

---

## 11. Packaging metadata & docs

**Every packable library `.csproj`** carries:
```xml
<OutputType>Library</OutputType>
<TargetFrameworks>netstandard2.0;net8.0;net10.0</TargetFrameworks>
<PackageId>…</PackageId>                       <!-- = assembly/folder name -->
<Title>…</Title>
<Version>1.0.0</Version>
<Description>…</Description>
<PackageTags>…</PackageTags>
<PackageReadmeFile>README.md</PackageReadmeFile>
<PackageLicenseFile>LICENSE.md</PackageLicenseFile>
<RepositoryUrl>https://github.com/josueclement/Enigma.Logging</RepositoryUrl>
<PackageProjectUrl>https://github.com/josueclement/Enigma.Logging</PackageProjectUrl>
<RepositoryType>git</RepositoryType>
<IncludeSymbols>true</IncludeSymbols>
<SymbolPackageFormat>snupkg</SymbolPackageFormat>
<GenerateDocumentationFile>true</GenerateDocumentationFile>
<!-- GeneratePackageOnBuild NOT set (pack explicitly). PackageReleaseNotes added in FEATURE-0C65. -->
```
Pack the per-package README (project-local) and the shared root LICENSE:
```xml
<ItemGroup>
  <None Include="README.md" Pack="true" PackagePath="\" />
  <None Include="..\..\LICENSE.md" Pack="true" PackagePath="\" />
</ItemGroup>
```
No package icon (consistent with Enigma.Cryptography).

Suggested `Description` / `PackageId` / tags:
- `Enigma.Logging.Abstractions` — "Shared abstractions (`ILoggerHandle`) for the Enigma.Logging provider builders." Tags: `enigma logging abstractions ilogger microsoft-extensions-logging dotnet open-source`.
- `Enigma.Logging.NLog` — "Build NLog-backed Microsoft.Extensions.Logging loggers with a fluent target builder and a disposable handle." Tags: `enigma logging nlog microsoft-extensions-logging ilogger fluent builder dotnet open-source`.
- `Enigma.Logging.Serilog` — "Build Serilog-backed Microsoft.Extensions.Logging loggers with a fluent sink builder and a disposable handle." Tags: `enigma logging serilog microsoft-extensions-logging ilogger fluent builder dotnet open-source`.

**Docs:**
- **Per-package `README.md`** (packed): install (`dotnet add package …`), quick-start (builder →
  handle, DI helper), targets/sinks table, level-range + logger-name-pattern semantics,
  flush/dispose + single-use + thread-safety notes, supported TFMs, license. Adapt from the
  snapshot READMEs (`docs/reference/nlog/README.md`, `docs/reference/serilog/README.md`) — they are
  a strong base; update names/versions/DI.
- **Root `README.md`** — landing page: what Enigma.Logging is, the three packages (one-line each +
  NuGet badges), when to use which, links to per-package READMEs, license.
- **`RELEASENOTES.md`** — one file, a `## Enigma.Logging.<pkg> vX.Y.Z` section per package for the
  1.0.0 release, including the MEL-floor note from §7. Each csproj gets a matching
  `<PackageReleaseNotes>` in FEATURE-0C65.
- **`CLAUDE.md`** — short, mirrors Enigma.Cryptography's: build/test/pack commands + a
  Service/Builder/Handle architecture overview + the three-package map.
- **`docs/RELEASE.md`** — the `dotnet-release` runbook template (pack/tag/push), filled per package.

Badges (root + per-package README), per `dotnet-release`:
```markdown
[![NuGet](https://img.shields.io/nuget/v/<PackageId>.svg)](https://www.nuget.org/packages/<PackageId>)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)
```

---

## 12. `LICENSE.md` (MIT — exact text)

```
Copyright (c) 2026 Josué Clément

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and
associated documentation files (the "Software"), to deal in the Software without restriction,
including without limitation the rights to use, copy, modify, merge, publish, distribute,
sub license, and/or sell copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions: The above copyright notice and this
permission notice shall be included in all copies or substantial portions of the Software.

**THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT
NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM,
DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT
OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.**
```

---

## 13. Provenance / decisions (from the validated interview)

- Shared `Enigma.Logging.Abstractions` (`ILoggerHandle`); both adapters depend on & implement it.
- TFMs `netstandard2.0;net8.0;net10.0`. Simplified type names (`LoggerProviderBuilder`/`LoggerHandle`
  per namespace). All packages 1.0.0. Latest-stable providers, MEL floors per §7. Per-package READMEs
  + root landing + single RELEASENOTES. **DI helpers included** (§8). Test projects `*.UnitTests`
  under `tests/`. Fresh `git init -b main`, no history import. MIT. No package icon. Old `Tester`
  console project dropped. RepositoryUrl `github.com/josueclement/Enigma.Logging`.
- Abstractions has **no** separate test project (interface-only; covered via the adapter handle tests).

---

## 14. Work-item map

| ID | Title | File |
|---|---|---|
| FEATURE-5A79 | Solution scaffolding & shared config | `docs/plan/FEATURE-5A79.md` |
| FEATURE-5C7B | Enigma.Logging.Abstractions (ILoggerHandle) | `docs/plan/FEATURE-5C7B.md` |
| FEATURE-4AF5 | Enigma.Logging.NLog + UnitTests | `docs/plan/FEATURE-4AF5.md` |
| FEATURE-3C3D | Enigma.Logging.Serilog + UnitTests | `docs/plan/FEATURE-3C3D.md` |
| FEATURE-0C65 | Release prep & NuGet runbook (v1.0.0) | `docs/plan/FEATURE-0C65.md` |

Build order = table order. Each is a single-phase FEATURE; branch `feature/<id-lowercased>-<slug>`
cut from `HEAD` at `/build` time.
