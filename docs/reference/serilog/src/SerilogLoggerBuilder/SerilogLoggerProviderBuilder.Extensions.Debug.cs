using System;
using Serilog;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace SerilogLoggerBuilder;

/// <summary>
/// Debug sink extension methods.
/// </summary>
public static class DebugSinkExtensions
{
    /// <summary>
    /// Add a debug output sink (<c>Serilog.Sinks.Debug</c>), which writes through
    /// <see cref="System.Diagnostics.Debug"/>.
    /// </summary>
    /// <param name="builder">Builder</param>
    /// <param name="outputTemplate">Output template; defaults to
    /// <see cref="SerilogLoggerProviderBuilder.DefaultOutputTemplate"/> when <c>null</c>.</param>
    /// <param name="minLevel">Minimum log level</param>
    /// <param name="maxLevel">Maximum log level</param>
    /// <param name="loggerNamePattern">Logger name pattern the sink matches; defaults to <c>"*"</c>
    /// (all logger names). Uses NLog-style wildcard syntax (<c>*</c>/<c>?</c>) matched against the
    /// event's <c>SourceContext</c>.</param>
    /// <returns><see cref="SerilogLoggerProviderBuilder"/></returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="loggerNamePattern"/> is <c>null</c>.</exception>
    public static SerilogLoggerProviderBuilder AddDebug(
        this SerilogLoggerProviderBuilder builder,
        string? outputTemplate = null,
        LogLevel minLevel = LogLevel.Trace,
        LogLevel maxLevel = LogLevel.Critical,
        string loggerNamePattern = "*")
    {
        if (builder is null)
            throw new ArgumentNullException(nameof(builder));

        string template = outputTemplate ?? SerilogLoggerProviderBuilder.DefaultOutputTemplate;

        return builder.AddSink(
            writeTo => writeTo.Debug(outputTemplate: template),
            minLevel,
            maxLevel,
            loggerNamePattern);
    }
}
