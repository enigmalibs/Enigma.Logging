# Enigma.Logging — Release Notes

All three packages ship together at **1.0.0**.

## Enigma.Logging.Abstractions v1.0.0 Release Notes

Initial release of the shared contract package — a new package identity with no predecessor. It is
the provider-agnostic layer both `Enigma.Logging` adapters implement, so consuming code can accept or
return a logger handle without depending on NLog or Serilog.

### Public surface

| Type | Members |
|---|---|
| `ILoggerHandle : IDisposable` | `ILogger Logger`, `ILoggerFactory Factory`, `ILogger<T> CreateLogger<T>()`, `Dispose()` |
| `IFlushableLoggerHandle : ILoggerHandle` | adds `void Flush()` — flush without closing |

`Dispose()` flushes and shuts the owned provider down deterministically and idempotently. After
disposal `Factory`, `CreateLogger<T>()`, and `Flush()` throw `ObjectDisposedException`; `Logger`
returns its cached reference and does not throw.

### Compatibility

Target frameworks: `netstandard2.0`, `net8.0`, `net10.0`. The single direct dependency is
`Microsoft.Extensions.Logging.Abstractions` 8.0.0 — no NLog, no Serilog, no provider reference.

### Version

1.0.0.

## Enigma.Logging.NLog v1.0.0 Release Notes

Initial release. It is the renamed, house-aligned, NLog 5 → 6 modernized successor to the retired
`NLogLoggerBuilder` package.

### Public surface

- **`LoggerProviderBuilder`** — fluent, single-use. Generic `AddTarget` /
  `AddTargetWithConfiguration` for any NLog target, plus the typed extensions `AddConsoleTarget`,
  `AddColoredConsoleTarget`, `AddFileTarget`, `AddDatabaseTarget`, and `AddDebugSystemTarget`. Every
  target takes an optional level range (`minLevel`..`maxLevel`) and a logger-name pattern
  (default `"*"`).
- **`BuildLogger`** / **`BuildLoggerFromConfigFile`** → a `LoggerHandle` that owns the underlying
  `LogFactory` and implements both `ILoggerHandle` **and** `IFlushableLoggerHandle`.
- **`ServiceCollectionExtensions.AddNLogLoggerBuilder`** — DI helper that builds the handle,
  registers it as a singleton (so container shutdown flushes it), and routes `ILogger<T>` through
  the handle's provider.

### Supersedes `NLogLoggerBuilder` 2.0.0

New package identity (`Enigma.Logging.NLog`) and new root namespace, so there is **no in-place
upgrade path** — change the `PackageReference` id and the `using` directive.

### Compatibility

Target frameworks: `netstandard2.0`, `net8.0`, `net10.0`.

The effective `Microsoft.Extensions.Logging` floor is **8.0.0 on `netstandard2.0` and `net8.0`**, and
**10.0.0 on `net10.0`**. MEL is resolved transitively from `NLog.Extensions.Logging` rather than
pinned directly, so each target framework picks up the floor that matches it.

Providers: NLog 6.1.4, NLog.Extensions.Logging 6.1.4, NLog.Database 6.0.3. `DatabaseTarget` moved out
of NLog core in NLog 6, so `NLog.Database` is referenced for you — no extra install needed.

### Version

1.0.0.

## Enigma.Logging.Serilog v1.0.0 Release Notes

Initial release. It is the renamed, house-aligned, Serilog 3 → 4 modernized successor to the retired
`SerilogLoggerBuilder` package.

### Public surface

- **`LoggerProviderBuilder`** — fluent, single-use. Generic `AddSink(ILogEventSink)` and
  `AddSink(delegate)` for any Serilog sink, plus the typed extensions `AddConsole`, `AddFile`, and
  `AddDebug`. Every sink takes an optional level range (`minLevel`..`maxLevel`) and a logger-name
  pattern (default `"*"`, matched against `SourceContext`).
- **`BuildLogger`** / **`BuildLoggerFromConfiguration`** → a `LoggerHandle` that owns the underlying
  Serilog logger and implements `ILoggerHandle`. There is no `Flush` — Serilog cannot flush without
  closing, so the handle deliberately does not implement `IFlushableLoggerHandle`.
- **`ServiceCollectionExtensions.AddSerilogLoggerBuilder`** — DI helper that builds the handle,
  registers it as a singleton (so container shutdown flushes and closes the sinks), and routes
  `ILogger<T>` through the handle's provider.

### Supersedes `SerilogLoggerBuilder` 1.0.0

New package identity (`Enigma.Logging.Serilog`) and new root namespace, so there is **no in-place
upgrade path** — change the `PackageReference` id and the `using` directive.

### Compatibility

Target frameworks: `netstandard2.0`, `net8.0`, `net10.0`.

The effective `Microsoft.Extensions.Logging` floor is **9.0.0 uniformly across all three target
frameworks** — a deliberate deviation from the MEL-8 baseline the NLog adapter keeps.
`Serilog.Extensions.Logging` 9.0.2 ships no `net10` asset, so every target framework resolves its
net9/net8 (MEL-9) asset; the MEL-8 integration (8.0.0) would drag in Serilog 3.1.1, which is unsafe
against Serilog core 4.4.0. MEL 9 is therefore floored intentionally so the package can ship current
Serilog 4.x safely.

Providers: Serilog 4.4.0, Serilog.Extensions.Logging 9.0.2, Serilog.Settings.Configuration 9.0.0,
Serilog.Sinks.Console 6.1.1, Serilog.Sinks.File 7.0.0, Serilog.Sinks.Debug 3.0.0.

### Version

1.0.0.
