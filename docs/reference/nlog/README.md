# NLogLoggerBuilder

NLogLoggerBuilder is a .NET library that builds [NLog](https://nlog-project.org/)-backed
[`Microsoft.Extensions.Logging`](https://learn.microsoft.com/dotnet/core/extensions/logging)
loggers through a small fluent builder. You add one or more NLog targets, then build a
disposable handle that owns the underlying `LogFactory` and hands you a ready-to-use
`ILogger`.

Target frameworks: `netstandard2.0`, `netstandard2.1`, `net472`, `net8.0`, `net9.0`.

## Install

```shell
dotnet add package NLogLoggerBuilder
```

## Quick start

Add targets, then build a logger. The `Build*` methods return an
`NLogLoggerHandle` — **dispose it at application shutdown** so buffered targets are flushed
(see [Flush & dispose](#flush--dispose)).

```csharp
using NLogLoggerBuilder;

using var handle = new NLogLoggerProviderBuilder()
    .AddColoredConsoleTarget("console",
        config => config.Layout = NLogLoggerProviderBuilder.DefaultLayout)
    .AddFileTarget("file",
        config =>
        {
            config.Layout = NLogLoggerProviderBuilder.DefaultLayout;
            config.FileName = "Logs/app.log";
        })
    .BuildLogger("myLogger");

ILogger logger = handle.Logger;
logger.LogInformation("Hello from NLogLoggerBuilder");
```

`NLogLoggerProviderBuilder.DefaultLayout` is a ready-made layout including timestamp, level,
message, thread id, call site, GC memory, and exception details.

## Getting loggers from the handle

`NLogLoggerHandle` gives you three ways to obtain loggers, all routed through the same owned
`NLogLoggerProvider`:

```csharp
// The logger built with the name passed to BuildLogger(...)
ILogger logger = handle.Logger;

// A categorized logger by type — category is typeof(T).FullName
ILogger<MyService> typed = handle.CreateLogger<MyService>();

// The underlying ILoggerFactory, e.g. for a category name
ILogger byName = handle.Factory.CreateLogger("Custom.Category");
```

`Factory`, `CreateLogger<T>`, and `Flush` throw `ObjectDisposedException` once the handle has
been disposed.

## Available target extensions

Each extension takes a target `name`, a `config` delegate for the NLog target, and the
optional `minLevel` / `maxLevel` / `loggerNamePattern` parameters described below:

| Method                     | NLog target             |
|----------------------------|-------------------------|
| `AddConsoleTarget`         | `ConsoleTarget`         |
| `AddColoredConsoleTarget`  | `ColoredConsoleTarget`  |
| `AddFileTarget`            | `FileTarget`            |
| `AddDatabaseTarget`        | `DatabaseTarget`        |
| `AddDebugSystemTarget`     | `DebugSystemTarget`     |

For any other NLog target type, use the generic methods directly:

```csharp
builder.AddTarget(myTarget, minLevel, maxLevel, loggerNamePattern);
builder.AddTargetWithConfiguration(myTarget, config, minLevel, maxLevel, loggerNamePattern);
```

### Database target example

```csharp
using var handle = new NLogLoggerProviderBuilder()
    .AddDatabaseTarget("db",
        config =>
        {
            // Table structure for SQLite:
            // CREATE TABLE "LOGS" (
            //     "Id"            INTEGER,
            //     "Timestamp"     TEXT,
            //     "Level"         TEXT,
            //     "Message"       TEXT,
            //     "ThreadId"      INTEGER,
            //     "Callsite"      TEXT,
            //     "GCTotalMemory" INTEGER,
            //     "Exception"     TEXT,
            //     PRIMARY KEY("Id" AUTOINCREMENT)
            // );
            config.KeepConnection = false;
            config.DBProvider = "System.Data.SQLite.SQLiteConnection, System.Data.SQLite";
            config.ConnectionString = "Data Source=C:\\Temp\\logs.db;Version=3;";
            config.CommandText = "INSERT INTO LOGS (Timestamp, Level, Message, ThreadId, Callsite, GCTotalMemory, Exception) VALUES (@Timestamp, @Level, @Message, @ThreadId, @Callsite, @GCTotalMemory, @Exception)";
            config.Parameters.Add(new DatabaseParameterInfo { Name = "@Timestamp", Layout = "${longdate}" });
            config.Parameters.Add(new DatabaseParameterInfo { Name = "@Level", Layout = "${level:uppercase=true}" });
            config.Parameters.Add(new DatabaseParameterInfo { Name = "@Message", Layout = "${message}" });
            config.Parameters.Add(new DatabaseParameterInfo { Name = "@ThreadId", Layout = "${threadid}" });
            config.Parameters.Add(new DatabaseParameterInfo { Name = "@Callsite", Layout = "${callsite:className=false:fileName=true:includeSourcePath=false:methodName=true}" });
            config.Parameters.Add(new DatabaseParameterInfo { Name = "@GCTotalMemory", Layout = "${gc:property=TotalMemory}" });
            config.Parameters.Add(new DatabaseParameterInfo { Name = "@Exception", Layout = "${exception:format=ToString}" });
        })
    .BuildLogger("myLogger");
```

## Building from an NLog config file

To build from an existing NLog XML configuration instead of adding targets in code, use
`BuildLoggerFromConfigFile`. It loads the file into the handle's own factory (targets added
in code are ignored on this path):

```csharp
using var handle = new NLogLoggerProviderBuilder()
    .BuildLoggerFromConfigFile("myLogger", "nlog.config");

handle.Logger.LogInformation("Configured from file");
```

## Log level semantics

`minLevel` (default `Trace`) and `maxLevel` (default `Critical`) bound the
`Microsoft.Extensions.Logging.LogLevel` range a target receives — they map to an NLog level
range on the target's rule. So `minLevel: LogLevel.Warning, maxLevel: LogLevel.Error` sends a
target only `Warning` and `Error` entries. The mapping is:

| `LogLevel`      | NLog level |
|-----------------|------------|
| `Trace`         | `Trace`    |
| `Debug`         | `Debug`    |
| `Information`   | `Info`     |
| `Warning`       | `Warn`     |
| `Error`         | `Error`    |
| `Critical`      | `Fatal`    |
| `None`          | `Off`      |

Passing `LogLevel.None` maps to NLog's `Off`; using it as a bound effectively disables the
target's rule.

## Logger name scoping

By default a target's rule matches every logger name (`"*"`). Pass `loggerNamePattern` to
scope a target to specific logger names using [NLog wildcard
syntax](https://github.com/NLog/NLog/wiki/Configuration-file#rules):

```csharp
new NLogLoggerProviderBuilder()
    // Only loggers whose name starts with "MyApp.Payments" write to this target
    .AddFileTarget("payments", config => config.FileName = "Logs/payments.log",
        loggerNamePattern: "MyApp.Payments.*")
    .BuildLogger("MyApp.Payments.Processor");
```

## Flush & dispose

`NLogLoggerHandle` owns the underlying NLog `LogFactory`. Buffered targets
(async/file/database) may hold entries in memory, so you must release the handle to avoid
losing logs:

- **`Dispose()`** — flushes buffered entries, then shuts the factory down and releases its
  targets. Idempotent (safe to call more than once). Prefer a `using` statement, or dispose
  it explicitly at application shutdown.
- **`Flush()`** — pushes buffered entries to their targets *without* tearing the logger down,
  for when you want a checkpoint but keep logging afterwards.

```csharp
using var handle = new NLogLoggerProviderBuilder()
    .AddFileTarget("file", config => config.FileName = "Logs/app.log")
    .BuildLogger("myLogger");

handle.Logger.LogInformation("buffered entry");
handle.Flush();   // optional: force it out now
// handle disposed here → final flush + shutdown
```

## Single-use builder

A builder is **single-use**: add every target first, then call one `Build*` method exactly
once. After a logger is built the builder is sealed — any further `AddTarget` /
`AddTargetWithConfiguration` call, or a second `Build*` call, throws
`InvalidOperationException`. Calling `BuildLogger` with no targets added also throws
`InvalidOperationException`. To build another logger, create a new
`NLogLoggerProviderBuilder`.

All public methods throw `ArgumentNullException` for null arguments (`name`, `target`,
`config`, `configFilePath`, `loggerNamePattern`).

## Thread safety

The built `ILogger` and the NLog `LogFactory` behind the handle are thread-safe for logging —
share the handle's loggers freely across threads. The `NLogLoggerProviderBuilder` itself is
**not** designed for concurrent use: it is a single-use, add-then-build object, so configure
and build it on one thread before sharing the resulting loggers.

## Using with Microsoft.Extensions.DependencyInjection

The builder needs no dependencies, so you can register it and resolve a fresh (single-use)
instance where you need one. Register it as **transient** so each resolution yields a new
builder:

```csharp
services.AddTransient<NLogLoggerProviderBuilder>();
```

The resulting `NLogLoggerHandle` is standalone — its loggers route through NLog independently
of the DI logging pipeline, and the handle (not the container) owns their lifetime, so dispose
it yourself at shutdown. If instead you want NLog to back the standard `ILogger<T>` injection
pipeline directly, use `NLog.Extensions.Logging`'s `AddNLog` rather than this builder:

```csharp
services.AddLogging(builder =>
{
    builder.ClearProviders();
    builder.AddNLog();
});
```

## Migrating from 1.x to 2.0

Version 2.0 is a breaking release. Changes you must account for:

- **`BuildLogger` / `BuildLoggerFromConfigFile` now return `NLogLoggerHandle`, not `ILogger`.**
  Get the logger via `handle.Logger`, and dispose the handle at shutdown to flush buffered
  targets.

  ```csharp
  // 1.x
  ILogger logger = builder.AddFileTarget(...).BuildLogger("myLogger");

  // 2.0
  using var handle = builder.AddFileTarget(...).BuildLogger("myLogger");
  ILogger logger = handle.Logger;
  ```

- **The builder is now single-use.** In 1.x, adding a target after building silently no-oped
  and building twice re-loaded config onto the same factory. In 2.0 both throw
  `InvalidOperationException`; create a new builder per logger.

- **Null arguments now throw `ArgumentNullException`** (with the parameter name) instead of a
  `NullReferenceException`.

New in 2.0 (no migration required, but available):

- `NLogLoggerHandle.Factory` and `CreateLogger<T>()` for obtaining categorized loggers.
- `NLogLoggerHandle.Flush()` for flushing without shutting down.
- An optional `loggerNamePattern` parameter on `AddTarget` /
  `AddTargetWithConfiguration` and all five `Add*Target` extensions.

## License

See [LICENSE.md](LICENSE.md).
