using System;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Configuration;
using Serilog.Core;
using Serilog.Events;
using Serilog.Extensions.Logging;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace SerilogLoggerBuilder;

/// <summary>
/// Builder class that creates loggers of type <see cref="Microsoft.Extensions.Logging.ILogger"/> with Serilog.
/// </summary>
/// <remarks>
/// A builder is <b>single-use</b>: add every sink first, then call one of the <c>Build*</c> methods
/// exactly once. Once a logger has been built the builder is sealed — any further <c>AddSink</c>
/// call or a second <c>Build*</c> call throws <see cref="InvalidOperationException"/> rather than
/// silently no-oping or re-reading configuration onto the already-built logger. To build another
/// logger, create a new <see cref="SerilogLoggerProviderBuilder"/>.
/// <para>
/// Each sink is wired as a Serilog sub-logger whose inclusion filter enforces the sink's log-level
/// range (<c>minLevel</c>..<c>maxLevel</c>) and logger-name pattern. The root logger runs at
/// <see cref="LogEventLevel.Verbose"/> so every event reaches the sub-loggers; the per-sink filter is
/// the sole gate for what each sink writes.
/// </para>
/// </remarks>
public class SerilogLoggerProviderBuilder
{
    private readonly LoggerConfiguration _loggerConfiguration;
    private int _sinkCount;
    private bool _built;

    /// <summary>
    /// Create a new, empty <see cref="SerilogLoggerProviderBuilder"/>. The underlying configuration
    /// runs at <see cref="LogEventLevel.Verbose"/> and enriches events from the ambient
    /// <c>LogContext</c>; add one or more sinks, then build a logger.
    /// </summary>
    public SerilogLoggerProviderBuilder()
    {
        _loggerConfiguration = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .Enrich.FromLogContext();
    }

    /// <summary>
    /// Gets the default output template applied by the typed sink extensions (<c>AddConsole</c>,
    /// <c>AddFile</c>, <c>AddDebug</c>) when no explicit template is supplied. It renders the
    /// timestamp, level, source context, message, and exception.
    /// </summary>
    public static string DefaultOutputTemplate =>
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} | {Level:u3} | {SourceContext} | {Message:lj}{NewLine}{Exception}";

    /// <summary>
    /// Build a disposable <see cref="SerilogLoggerHandle"/> with the added sinks. Dispose the handle to
    /// flush and close the Serilog sinks and shut the logger down.
    /// </summary>
    /// <param name="name">Logger name</param>
    /// <returns><see cref="SerilogLoggerHandle"/> owning the built logger's lifetime</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">No sink has been added, or this builder has already
    /// built a logger (a builder is single-use).</exception>
    public SerilogLoggerHandle BuildLogger(string name)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        if (_sinkCount == 0)
            throw new InvalidOperationException("No sink has been added");

        Logger logger = _loggerConfiguration.CreateLogger();
        _built = true;
        return BuildHandle(logger, name);
    }

    /// <summary>
    /// Build a disposable <see cref="SerilogLoggerHandle"/> from an <see cref="IConfiguration"/> using
    /// <c>Serilog.Settings.Configuration</c>. Sinks added in code are ignored on this path — the logger
    /// is configured entirely from the <c>Serilog</c> section of the supplied configuration. Dispose the
    /// handle to flush and close the sinks and shut the logger down.
    /// </summary>
    /// <param name="name">Logger name</param>
    /// <param name="configuration">Configuration to read the Serilog setup from</param>
    /// <returns><see cref="SerilogLoggerHandle"/> owning the built logger's lifetime</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="configuration"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">This builder has already built a logger (a builder is
    /// single-use).</exception>
    public SerilogLoggerHandle BuildLoggerFromConfiguration(string name, IConfiguration configuration)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (configuration is null)
            throw new ArgumentNullException(nameof(configuration));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        Logger logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .CreateLogger();
        _built = true;
        return BuildHandle(logger, name);
    }

    /// <summary>
    /// Add an <see cref="ILogEventSink"/> instance, scoped to a log-level range and logger-name pattern.
    /// </summary>
    /// <param name="sink">Sink to register</param>
    /// <param name="minLevel">Minimum log level</param>
    /// <param name="maxLevel">Maximum log level</param>
    /// <param name="loggerNamePattern">Logger name pattern the sink matches; defaults to <c>"*"</c>
    /// (all logger names). Uses NLog-style wildcard syntax (<c>*</c> = any run of characters,
    /// <c>?</c> = one character) matched case-insensitively against the event's <c>SourceContext</c>.</param>
    /// <returns><see cref="SerilogLoggerProviderBuilder"/></returns>
    /// <exception cref="ArgumentNullException"><paramref name="sink"/> or <paramref name="loggerNamePattern"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">This builder has already built a logger (a builder is
    /// single-use); no further sinks can be added.</exception>
    public SerilogLoggerProviderBuilder AddSink(
        ILogEventSink sink,
        LogLevel minLevel = LogLevel.Trace,
        LogLevel maxLevel = LogLevel.Critical,
        string loggerNamePattern = "*")
    {
        if (sink is null)
            throw new ArgumentNullException(nameof(sink));

        return AddSink(writeTo => writeTo.Sink(sink), minLevel, maxLevel, loggerNamePattern);
    }

    /// <summary>
    /// Add a sink by configuring it through a <see cref="LoggerSinkConfiguration"/> delegate, scoped to a
    /// log-level range and logger-name pattern. This is the generic escape hatch for any Serilog sink not
    /// covered by a typed extension.
    /// </summary>
    /// <param name="configureSink">Delegate that registers the sink on the supplied
    /// <see cref="LoggerSinkConfiguration"/>, e.g. <c>writeTo =&gt; writeTo.Console()</c>.</param>
    /// <param name="minLevel">Minimum log level</param>
    /// <param name="maxLevel">Maximum log level</param>
    /// <param name="loggerNamePattern">Logger name pattern the sink matches; defaults to <c>"*"</c>
    /// (all logger names). Uses NLog-style wildcard syntax (<c>*</c> = any run of characters,
    /// <c>?</c> = one character) matched case-insensitively against the event's <c>SourceContext</c>.</param>
    /// <returns><see cref="SerilogLoggerProviderBuilder"/></returns>
    /// <exception cref="ArgumentNullException"><paramref name="configureSink"/> or <paramref name="loggerNamePattern"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">This builder has already built a logger (a builder is
    /// single-use); no further sinks can be added.</exception>
    public SerilogLoggerProviderBuilder AddSink(
        Action<LoggerSinkConfiguration> configureSink,
        LogLevel minLevel = LogLevel.Trace,
        LogLevel maxLevel = LogLevel.Critical,
        string loggerNamePattern = "*")
    {
        if (configureSink is null)
            throw new ArgumentNullException(nameof(configureSink));
        if (loggerNamePattern is null)
            throw new ArgumentNullException(nameof(loggerNamePattern));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        LogEventLevel? min = ConvertToSerilogLevel(minLevel);
        LogEventLevel? max = ConvertToSerilogLevel(maxLevel);
        Func<string, bool> nameMatches = BuildLoggerNameMatcher(loggerNamePattern);

        // Wire the sink as a Serilog sub-logger whose inclusion filter enforces the [min, max] level
        // range and the logger-name pattern. The sub-logger is pinned to Verbose so its filter is the
        // sole gate — a fresh LoggerConfiguration would otherwise default to Information and silently
        // drop Trace/Debug before the filter runs. A null bound (from LogLevel.None or an out-of-range
        // value) disables the sink, since Serilog has no "Off" level.
        _loggerConfiguration.WriteTo.Logger(subLogger =>
        {
            subLogger.MinimumLevel.Verbose();
            subLogger.Filter.ByIncludingOnly(logEvent =>
                min is not null && max is not null
                && logEvent.Level >= min.Value && logEvent.Level <= max.Value
                && nameMatches(GetSourceContext(logEvent)));
            configureSink(subLogger.WriteTo);
        });

        _sinkCount++;
        return this;
    }

    private const string AlreadyBuiltMessage =
        "This builder has already built a logger; a builder is single-use. " +
        "Create a new SerilogLoggerProviderBuilder to build another logger.";

    private static SerilogLoggerHandle BuildHandle(Logger logger, string name)
    {
        var provider = new SerilogLoggerProvider(logger, dispose: false);
        return new SerilogLoggerHandle(logger, provider, name);
    }

    private static string GetSourceContext(LogEvent logEvent)
    {
        if (logEvent.Properties.TryGetValue("SourceContext", out LogEventPropertyValue? value)
            && value is ScalarValue { Value: string sourceContext })
        {
            return sourceContext;
        }

        return string.Empty;
    }

    private static Func<string, bool> BuildLoggerNameMatcher(string pattern)
    {
        if (pattern == "*")
            return _ => true;

        // Translate the NLog-style wildcard (`*` = any run of characters, `?` = one character) into an
        // anchored, case-insensitive regex, compiled once here rather than per log event.
        var regex = new Regex(
            "^" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        return regex.IsMatch;
    }

    private static LogEventLevel? ConvertToSerilogLevel(LogLevel logLevel) => logLevel switch
    {
        LogLevel.Trace => LogEventLevel.Verbose,
        LogLevel.Debug => LogEventLevel.Debug,
        LogLevel.Information => LogEventLevel.Information,
        LogLevel.Warning => LogEventLevel.Warning,
        LogLevel.Error => LogEventLevel.Error,
        LogLevel.Critical => LogEventLevel.Fatal,
        LogLevel.None => null,
        _ => null
    };
}
