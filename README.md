# Enigma.Logging

`Enigma.Logging` is one umbrella over three sibling packages that build
[`Microsoft.Extensions.Logging`](https://learn.microsoft.com/dotnet/core/extensions/logging) loggers
through a small, fluent builder. Each builder accumulates targets/sinks and produces a **disposable
handle** that owns the underlying provider's lifetime and exposes the familiar `ILogger` /
`ILoggerFactory` / `CreateLogger<T>()` surface. Disposing the handle flushes and shuts the provider
down deterministically. Pick the backend you prefer — NLog or Serilog — and code against the same
builder → handle shape.

## Packages

### Enigma.Logging.Abstractions

[![NuGet](https://img.shields.io/nuget/v/Enigma.Logging.Abstractions.svg)](https://www.nuget.org/packages/Enigma.Logging.Abstractions)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)

Shared abstractions (`ILoggerHandle`) for the Enigma.Logging provider builders.

### Enigma.Logging.NLog

[![NuGet](https://img.shields.io/nuget/v/Enigma.Logging.NLog.svg)](https://www.nuget.org/packages/Enigma.Logging.NLog)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)

Build NLog-backed Microsoft.Extensions.Logging loggers with a fluent target builder and a disposable handle.

### Enigma.Logging.Serilog

[![NuGet](https://img.shields.io/nuget/v/Enigma.Logging.Serilog.svg)](https://www.nuget.org/packages/Enigma.Logging.Serilog)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)

Build Serilog-backed Microsoft.Extensions.Logging loggers with a fluent sink builder and a disposable handle.

## When to use which

- **`Enigma.Logging.Abstractions`** — the contract you code against (`ILoggerHandle` /
  `IFlushableLoggerHandle`). Reference it when you want to depend on the handle shape without picking
  a backend; both adapters pull it in transitively, so you rarely need it directly.
- **`Enigma.Logging.NLog`** vs **`Enigma.Logging.Serilog`** — choose the logging backend you prefer.
  Both expose the same builder → handle shape and the same level-range / logger-name-pattern
  semantics, so the calling code looks the same either way. The NLog handle additionally implements
  `IFlushableLoggerHandle` (flush-without-close); Serilog has no such operation.

## Documentation

- [`Enigma.Logging.Abstractions`](src/Enigma.Logging.Abstractions/README.md)
- [`Enigma.Logging.NLog`](src/Enigma.Logging.NLog/README.md)
- [`Enigma.Logging.Serilog`](src/Enigma.Logging.Serilog/README.md)

## License

Licensed under the [MIT License](LICENSE.md).
