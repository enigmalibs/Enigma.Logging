using ILogger = Microsoft.Extensions.Logging.ILogger;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;
using NLog.Config;
using NLog.Extensions.Logging;
using NLog.Targets;
using NLog;
using System.Linq;
using System;

namespace NLogLoggerBuilder;

/// <summary>
/// Builder class that creates loggers of type <see cref="ILogger"/> with NLog
/// </summary>
/// <remarks>
/// A builder is <b>single-use</b>: add every target first, then call one of the <c>Build*</c> methods
/// exactly once. Once a logger has been built the builder is sealed — any further <c>AddTarget</c>/
/// <c>AddTargetWithConfiguration</c> call or a second <c>Build*</c> call throws
/// <see cref="InvalidOperationException"/> rather than silently no-oping or re-loading configuration onto
/// the already-built factory. To build another logger, create a new <see cref="NLogLoggerProviderBuilder"/>.
/// </remarks>
public class NLogLoggerProviderBuilder
{
    private readonly LogFactory _logFactory = new();
    private readonly LoggingConfiguration _loggingConfiguration = new();
    private bool _built;

    /// <summary>
    /// Gets the default layout
    /// </summary>
    public static string DefaultLayout => "${longdate} | ${level:uppercase=true} | ${message} | ThreadId=${threadid} | ${callsite:className=false:fileName=true:includeSourcePath=false:methodName=true} | GCTotalMemory=${gc:property=TotalMemory}${onexception:inner= | ${exception:format=ToString}}";

    /// <summary>
    /// Build a disposable <see cref="NLogLoggerHandle"/> with added targets. Dispose the handle to
    /// flush buffered targets and shut the logger down.
    /// </summary>
    /// <param name="name">Logger name</param>
    /// <returns><see cref="NLogLoggerHandle"/> owning the built logger's lifetime</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">No target has been added, or this builder has already
    /// built a logger (a builder is single-use).</exception>
    public NLogLoggerHandle BuildLogger(string name)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        if (!_loggingConfiguration.AllTargets.Any())
            throw new InvalidOperationException("No target has been added");

        _logFactory.Setup().LoadConfiguration(_loggingConfiguration);
        _built = true;
        var provider = new NLogLoggerProvider(new NLogProviderOptions(), _logFactory);
        return new NLogLoggerHandle(_logFactory, provider, name);
    }

    /// <summary>
    /// Build a disposable <see cref="NLogLoggerHandle"/> from an NLog configuration file. Dispose the
    /// handle to flush buffered targets and shut the logger down.
    /// </summary>
    /// <param name="name">Logger name</param>
    /// <param name="configFilePath">NLog configuration file path</param>
    /// <returns><see cref="NLogLoggerHandle"/> owning the built logger's lifetime</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="configFilePath"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">This builder has already built a logger (a builder is
    /// single-use).</exception>
    public NLogLoggerHandle BuildLoggerFromConfigFile(string name, string configFilePath)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (configFilePath is null)
            throw new ArgumentNullException(nameof(configFilePath));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        _logFactory.Setup().LoadConfigurationFromFile(configFilePath);
        _built = true;
        var provider = new NLogLoggerProvider(new NLogProviderOptions(), _logFactory);
        return new NLogLoggerHandle(_logFactory, provider, name);
    }

    /// <summary>
    /// Add a target and create a rule for it
    /// </summary>
    /// <param name="target">Target to register</param>
    /// <param name="minLevel">Minimum log level</param>
    /// <param name="maxLevel">Maximum log level</param>
    /// <param name="loggerNamePattern">Logger name pattern the rule matches; defaults to <c>"*"</c>
    /// (all logger names). Uses NLog wildcard syntax (e.g. <c>"MyApp.*"</c>).</param>
    /// <typeparam name="T">Target type</typeparam>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> or <paramref name="loggerNamePattern"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">This builder has already built a logger (a builder is
    /// single-use); no further targets can be added.</exception>
    public NLogLoggerProviderBuilder AddTarget<T>(
        T target,
        LogLevel minLevel = LogLevel.Trace,
        LogLevel maxLevel = LogLevel.Critical,
        string loggerNamePattern = "*")
        where T : Target
    {
        if (target is null)
            throw new ArgumentNullException(nameof(target));
        if (loggerNamePattern is null)
            throw new ArgumentNullException(nameof(loggerNamePattern));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        _loggingConfiguration.AddTarget(target);

        var rule = new LoggingRule(
            loggerNamePattern,
            ConvertToNLogLevel(minLevel),
            ConvertToNLogLevel(maxLevel),
            target);

        _loggingConfiguration.AddRule(rule);

        return this;
    }

    /// <summary>
    /// Configure a target, add it and create a rule for it
    /// </summary>
    /// <param name="target">Target to register</param>
    /// <param name="config">Target's configuration method</param>
    /// <param name="minLevel">Minimum log level</param>
    /// <param name="maxLevel">Maximum log level</param>
    /// <param name="loggerNamePattern">Logger name pattern the rule matches; defaults to <c>"*"</c>
    /// (all logger names). Uses NLog wildcard syntax (e.g. <c>"MyApp.*"</c>).</param>
    /// <typeparam name="T">Target type</typeparam>
    /// <exception cref="ArgumentNullException"><paramref name="target"/>, <paramref name="config"/> or <paramref name="loggerNamePattern"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">This builder has already built a logger (a builder is
    /// single-use); no further targets can be added.</exception>
    public NLogLoggerProviderBuilder AddTargetWithConfiguration<T>(
        T target,
        Action<T> config,
        LogLevel minLevel = LogLevel.Trace,
        LogLevel maxLevel = LogLevel.Critical,
        string loggerNamePattern = "*")
        where T : Target
    {
        if (target is null)
            throw new ArgumentNullException(nameof(target));
        if (config is null)
            throw new ArgumentNullException(nameof(config));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        config.Invoke(target);
        return AddTarget(target, minLevel, maxLevel, loggerNamePattern);
    }

    private const string AlreadyBuiltMessage =
        "This builder has already built a logger; a builder is single-use. " +
        "Create a new NLogLoggerProviderBuilder to build another logger.";

    private static NLog.LogLevel ConvertToNLogLevel(LogLevel logLevel) => logLevel switch
    {
        LogLevel.Trace => NLog.LogLevel.Trace,
        LogLevel.Debug => NLog.LogLevel.Debug,
        LogLevel.Information => NLog.LogLevel.Info,
        LogLevel.Warning => NLog.LogLevel.Warn,
        LogLevel.Error => NLog.LogLevel.Error,
        LogLevel.Critical => NLog.LogLevel.Fatal,
        LogLevel.None => NLog.LogLevel.Off,
        _ => NLog.LogLevel.Off
    };
}