using System;
using Serilog;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace SerilogLoggerBuilder;

/// <summary>
/// File sink extension methods.
/// </summary>
public static class FileSinkExtensions
{
    /// <summary>
    /// Add a file sink (<c>Serilog.Sinks.File</c>).
    /// </summary>
    /// <param name="builder">Builder</param>
    /// <param name="path">Path of the log file to write to</param>
    /// <param name="outputTemplate">Output template; defaults to
    /// <see cref="SerilogLoggerProviderBuilder.DefaultOutputTemplate"/> when <c>null</c>.</param>
    /// <param name="minLevel">Minimum log level</param>
    /// <param name="maxLevel">Maximum log level</param>
    /// <param name="loggerNamePattern">Logger name pattern the sink matches; defaults to <c>"*"</c>
    /// (all logger names). Uses NLog-style wildcard syntax (<c>*</c>/<c>?</c>) matched against the
    /// event's <c>SourceContext</c>.</param>
    /// <returns><see cref="SerilogLoggerProviderBuilder"/></returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/>, <paramref name="path"/> or <paramref name="loggerNamePattern"/> is <c>null</c>.</exception>
    public static SerilogLoggerProviderBuilder AddFile(
        this SerilogLoggerProviderBuilder builder,
        string path,
        string? outputTemplate = null,
        LogLevel minLevel = LogLevel.Trace,
        LogLevel maxLevel = LogLevel.Critical,
        string loggerNamePattern = "*")
    {
        if (builder is null)
            throw new ArgumentNullException(nameof(builder));
        if (path is null)
            throw new ArgumentNullException(nameof(path));

        string template = outputTemplate ?? SerilogLoggerProviderBuilder.DefaultOutputTemplate;

        return builder.AddSink(
            writeTo => writeTo.File(path, outputTemplate: template),
            minLevel,
            maxLevel,
            loggerNamePattern);
    }
}
