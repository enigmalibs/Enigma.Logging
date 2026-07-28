# Enigma.Logging.Abstractions

[![NuGet](https://img.shields.io/nuget/v/Enigma.Logging.Abstractions.svg)](https://www.nuget.org/packages/Enigma.Logging.Abstractions)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)

Shared abstractions for the Enigma.Logging provider builders.

> **What's new in 1.0** — first release of the Enigma.Logging umbrella: the shared `ILoggerHandle`
> contract. See the
> [release notes](https://github.com/josueclement/Enigma.Logging/blob/main/RELEASENOTES.md).

## What this package is

The provider-agnostic contract layer of `Enigma.Logging`. It defines the handle interfaces that
`Enigma.Logging.NLog` and `Enigma.Logging.Serilog` implement, so you can code against the handle
shape without taking a dependency on either logging backend.

Its only dependency is
[`Microsoft.Extensions.Logging.Abstractions`](https://www.nuget.org/packages/Microsoft.Extensions.Logging.Abstractions)
— there is **no** NLog or Serilog reference here.

Both adapters reference this package, so you rarely need to install it directly; reference it when a
library of yours accepts or returns a handle but must stay backend-neutral.

## Install

```
dotnet add package Enigma.Logging.Abstractions
```

## The contract

### `ILoggerHandle : IDisposable`

Owns the lifetime of a logger built by one of the provider builders.

| Member | Description |
|---|---|
| `ILogger Logger { get; }` | The built (primary) logger. |
| `ILoggerFactory Factory { get; }` | The factory backing the owned provider; create additional categorized loggers with it. |
| `ILogger<T> CreateLogger<T>()` | A categorized logger whose category is the full name of `T`. |
| `Dispose()` | Flushes and shuts the underlying provider down, deterministically and idempotently. |

**After `Dispose`:** `Factory` and `CreateLogger<T>()` throw `ObjectDisposedException`. `Logger`
returns its cached reference and does **not** throw.

### `IFlushableLoggerHandle : ILoggerHandle`

Adds `void Flush()` — flush buffered log entries to their targets *without* disposing the logger.
Implemented only where the provider supports flush-without-close. It too throws
`ObjectDisposedException` after `Dispose`.

| Adapter | Handle implements |
|---|---|
| `Enigma.Logging.NLog` | `IFlushableLoggerHandle` — NLog supports flush-without-close. |
| `Enigma.Logging.Serilog` | `ILoggerHandle` only — Serilog cannot flush without closing. |

## Supported frameworks

`netstandard2.0` · `net8.0` · `net10.0`

## Related packages

- [`Enigma.Logging.NLog`](https://www.nuget.org/packages/Enigma.Logging.NLog) —
  [readme](https://github.com/josueclement/Enigma.Logging/blob/main/src/Enigma.Logging.NLog/README.md)
- [`Enigma.Logging.Serilog`](https://www.nuget.org/packages/Enigma.Logging.Serilog) —
  [readme](https://github.com/josueclement/Enigma.Logging/blob/main/src/Enigma.Logging.Serilog/README.md)
- [Enigma.Logging on GitHub](https://github.com/josueclement/Enigma.Logging) — the umbrella readme.

## License

Licensed under the [MIT License](LICENSE.md).
