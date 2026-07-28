using LogLevel = Microsoft.Extensions.Logging.LogLevel;
using System;

namespace Enigma.Logging.NLog;

/// <summary>
/// DebugSystem extension methods
/// </summary>
public static class DebugSystemTargetExtensions
{
    /// <summary>
    /// Add a debug system target
    /// </summary>
    /// <param name="builder">Builder</param>
    /// <param name="name">Target's name</param>
    /// <param name="config">Target's configuration method</param>
    /// <param name="minLevel">Minimum log level</param>
    /// <param name="maxLevel">Maximum log level</param>
    /// <param name="loggerNamePattern">Logger name pattern the rule matches; defaults to <c>"*"</c>
    /// (all logger names). Uses NLog wildcard syntax (e.g. <c>"MyApp.*"</c>).</param>
    /// <returns><see cref="LoggerProviderBuilder"/></returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/>, <paramref name="name"/>, <paramref name="config"/> or <paramref name="loggerNamePattern"/> is <c>null</c>.</exception>
    public static LoggerProviderBuilder AddDebugSystemTarget(
        this LoggerProviderBuilder builder,
        string name,
        Action<global::NLog.Targets.DebugSystemTarget> config,
        LogLevel minLevel = LogLevel.Trace,
        LogLevel maxLevel = LogLevel.Critical,
        string loggerNamePattern = "*")
    {
        if (builder is null)
            throw new ArgumentNullException(nameof(builder));
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (config is null)
            throw new ArgumentNullException(nameof(config));

        return builder.AddTargetWithConfiguration(
            new global::NLog.Targets.DebugSystemTarget(name), config, minLevel, maxLevel, loggerNamePattern);
    }
}
