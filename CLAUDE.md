# CLAUDE.md

Guidance for working in the `Enigma.Logging` solution.

## Commands

- **Build:** `dotnet build Enigma.Logging.slnx`
- **Test:** `dotnet test --solution Enigma.Logging.slnx` (the MTP runner requires `--solution`)
- **Pack:** `dotnet pack src/<Project>/<Project>.csproj -c Release` (all three libraries publish
  together at one version — follow `docs/RELEASE.md` for a real release; never tag or push yourself)

Builds are **zero-warning** — `TreatWarningsAsErrors` is on solution-wide (`Directory.Build.props`),
so any warning (including code-style and NU16xx) fails the build. Tests use the **MTP-native**
xUnit v3 runner (`global.json` sets `test.runner: Microsoft.Testing.Platform`); test projects are
`<OutputType>Exe</OutputType>` with `xunit.v3` only — no `Microsoft.NET.Test.Sdk` /
`xunit.runner.visualstudio` / `coverlet`.

## Architecture — Builder / Handle

Each adapter exposes a fluent, **single-use** `LoggerProviderBuilder` that accumulates
targets (NLog) or sinks (Serilog) — each with a level range (`minLevel`..`maxLevel`) and a
logger-name pattern (default `"*"`) — and then builds a `LoggerHandle`. The handle **owns the
underlying provider's lifetime** and exposes `ILogger` / `ILoggerFactory` / `CreateLogger<T>()`;
disposing it flushes and shuts the provider down deterministically (idempotent).

The `ILoggerHandle` / `IFlushableLoggerHandle` contract lives in `Enigma.Logging.Abstractions`.
The NLog handle implements `IFlushableLoggerHandle` (it supports flush-without-close); the Serilog
handle implements `ILoggerHandle` only (Serilog cannot flush without closing).

Optional DI entry points — `AddNLogLoggerBuilder` / `AddSerilogLoggerBuilder` on `IServiceCollection`
— build a handle, register it as a singleton `ILoggerHandle` (so container shutdown flushes it), and
route `ILogger<T>` through the handle's provider.

## Package map

- **`Enigma.Logging.Abstractions`** — shared `ILoggerHandle` contract (no provider dependency).
  - **`Enigma.Logging.NLog`** — NLog adapter; depends on and implements the abstractions.
  - **`Enigma.Logging.Serilog`** — Serilog adapter; depends on and implements the abstractions.

All three ship at 1.0.0. Multi-target `netstandard2.0;net8.0;net10.0` (libraries); test projects
target `net10.0`. Full build spec: `docs/reference/SPEC.md`; work tracked in `docs/roadmap.md`;
release runbook: `docs/RELEASE.md`.
