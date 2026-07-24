# SerilogLoggerBuilder

SerilogLoggerBuilder is a .NET library that builds [Serilog](https://serilog.net/)-backed
[`Microsoft.Extensions.Logging`](https://learn.microsoft.com/dotnet/core/extensions/logging)
loggers through a small fluent builder. You add one or more Serilog sinks, then build a
disposable handle that owns the underlying Serilog logger and hands you a ready-to-use
`ILogger`.

Target frameworks: `netstandard2.0`, `net8.0`, `net9.0`.

## Install

```shell
dotnet add package SerilogLoggerBuilder
```

## Quick start

Add sinks, then build a logger. The `Build*` methods return a
`SerilogLoggerHandle` — **dispose it at application shutdown** so buffered sinks are flushed
and closed (see [Dispose](#dispose)).

```csharp
using SerilogLoggerBuilder;

using var handle = new SerilogLoggerProviderBuilder()
    .AddConsole()
    .AddFile("Logs/app.log")
    .BuildLogger("myLogger");

ILogger logger = handle.Logger;
logger.LogInformation("Hello from SerilogLoggerBuilder");
```

Each typed sink applies `SerilogLoggerProviderBuilder.DefaultOutputTemplate` by default — a
ready-made output template including timestamp, level, source context, message, and exception
details. Pass your own `outputTemplate` to override it.

## Getting loggers from the handle

`SerilogLoggerHandle` gives you three ways to obtain loggers, all routed through the same owned
`SerilogLoggerProvider`:

```csharp
// The logger built with the name passed to BuildLogger(...)
ILogger logger = handle.Logger;

// A categorized logger by type — category is typeof(T).FullName
ILogger<MyService> typed = handle.CreateLogger<MyService>();

// The underlying ILoggerFactory, e.g. for a category name
ILogger byName = handle.Factory.CreateLogger("Custom.Category");
```

The logger category name becomes Serilog's `SourceContext`, which drives
[logger name scoping](#logger-name-scoping). `Factory` and `CreateLogger<T>` throw
`ObjectDisposedException` once the handle has been disposed.

## Available sink extensions

Each extension takes an optional `outputTemplate` and the optional `minLevel` / `maxLevel` /
`loggerNamePattern` parameters described below:

| Method       | Serilog sink            | Package                  |
|--------------|-------------------------|--------------------------|
| `AddConsole` | themed console          | `Serilog.Sinks.Console`  |
| `AddFile`    | file (takes a `path`)   | `Serilog.Sinks.File`     |
| `AddDebug`   | debug output            | `Serilog.Sinks.Debug`    |

For any other Serilog sink, use the generic `AddSink` methods directly — the analog of
Serilog's own `WriteTo`:

```csharp
using Serilog.Core;               // ILogEventSink
using Serilog.Configuration;      // LoggerSinkConfiguration

// Configure any sink through a LoggerSinkConfiguration delegate:
builder.AddSink(writeTo => writeTo.File("Logs/buffered.log", buffered: true),
    minLevel, maxLevel, loggerNamePattern);

// Or register a sink instance you already have:
builder.AddSink(myLogEventSink, minLevel, maxLevel, loggerNamePattern);
```

## Building from configuration

To build from an `IConfiguration` instead of adding sinks in code, use
`BuildLoggerFromConfiguration`. It configures the logger entirely from the `Serilog` section via
[`Serilog.Settings.Configuration`](https://github.com/serilog/serilog-settings-configuration)
(sinks added in code are ignored on this path):

```csharp
using var handle = new SerilogLoggerProviderBuilder()
    .BuildLoggerFromConfiguration("myLogger", configuration);

handle.Logger.LogInformation("Configured from IConfiguration");
```

## Log level semantics

`minLevel` (default `Trace`) and `maxLevel` (default `Critical`) bound the
`Microsoft.Extensions.Logging.LogLevel` range a sink receives — they map to a Serilog
`LogEventLevel` range enforced by the sink's inclusion filter. So
`minLevel: LogLevel.Warning, maxLevel: LogLevel.Error` sends a sink only `Warning` and `Error`
entries. The mapping is:

| `LogLevel`      | `LogEventLevel` |
|-----------------|-----------------|
| `Trace`         | `Verbose`       |
| `Debug`         | `Debug`         |
| `Information`   | `Information`   |
| `Warning`       | `Warning`       |
| `Error`         | `Error`         |
| `Critical`      | `Fatal`         |
| `None`          | *(disabled)*    |

Serilog has no "Off" level, so `LogLevel.None` (or an out-of-range value) used as a bound
disables the sink — its filter rejects every event.

## Logger name scoping

By default a sink matches every logger name (`"*"`). Pass `loggerNamePattern` to scope a sink to
specific logger names. The pattern uses NLog-style wildcards (`*` = any run of characters,
`?` = one character) and is matched case-insensitively against the event's `SourceContext` (the
logger category name):

```csharp
using var handle = new SerilogLoggerProviderBuilder()
    // Only loggers whose name starts with "MyApp.Payments" write to this sink
    .AddFile("Logs/payments.log", loggerNamePattern: "MyApp.Payments.*")
    .BuildLogger("MyApp.Payments.Processor");
```

## Dispose

`SerilogLoggerHandle` owns the underlying Serilog logger. Buffered sinks (file/async) may hold
entries in memory, so you must dispose the handle to avoid losing logs:

- **`Dispose()`** — flushes and closes the Serilog sinks, then tears the logger factory down.
  Idempotent (safe to call more than once). Prefer a `using` statement, or dispose it explicitly
  at application shutdown.

Serilog has no flush-without-close operation, so — unlike a buffering target you might checkpoint
mid-run — the handle exposes `Dispose` only; there is no separate `Flush`.

```csharp
using var handle = new SerilogLoggerProviderBuilder()
    .AddFile("Logs/app.log")
    .BuildLogger("myLogger");

handle.Logger.LogInformation("buffered entry");
// handle disposed here → flush + close sinks
```

## Single-use builder

A builder is **single-use**: add every sink first, then call one `Build*` method exactly once.
After a logger is built the builder is sealed — any further `AddSink` call, or a second `Build*`
call, throws `InvalidOperationException`. Calling `BuildLogger` with no sinks added also throws
`InvalidOperationException`. To build another logger, create a new
`SerilogLoggerProviderBuilder`.

All public methods throw `ArgumentNullException` for null arguments (`name`, `configuration`,
`sink`, `configureSink`, `path`, `loggerNamePattern`).

## Thread safety

The built `ILogger` and the Serilog logger behind the handle are thread-safe for logging — share
the handle's loggers freely across threads. The `SerilogLoggerProviderBuilder` itself is **not**
designed for concurrent use: it is a single-use, add-then-build object, so configure and build it
on one thread before sharing the resulting loggers.

## Using with Microsoft.Extensions.DependencyInjection

The builder needs no dependencies, so you can register it and resolve a fresh (single-use)
instance where you need one. Register it as **transient** so each resolution yields a new builder:

```csharp
services.AddTransient<SerilogLoggerProviderBuilder>();
```

The resulting `SerilogLoggerHandle` is standalone — its loggers route through Serilog
independently of the DI logging pipeline, and the handle (not the container) owns their lifetime,
so dispose it yourself at shutdown. If instead you want Serilog to back the standard `ILogger<T>`
injection pipeline directly, use
[`Serilog.Extensions.Logging`](https://github.com/serilog/serilog-extensions-logging)'s
`AddSerilog` (or `UseSerilog` on the host builder) rather than this builder:

```csharp
services.AddLogging(builder =>
{
    builder.ClearProviders();
    builder.AddSerilog(dispose: true);
});
```

## License

See [LICENSE.md](LICENSE.md).
