using ILogger = Microsoft.Extensions.Logging.ILogger;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;
using System.Linq;
using System;

namespace Enigma.Logging.NLog;

/// <summary>
/// Builder class that creates loggers of type <see cref="ILogger"/> with NLog
/// </summary>
/// <remarks>
/// A builder is <b>single-use</b>: add every target first, then call one of the <c>Build*</c> methods
/// exactly once. Once a logger has been built the builder is sealed — any further <c>AddTarget</c>/
/// <c>AddTargetWithConfiguration</c> call or a second <c>Build*</c> call throws
/// <see cref="InvalidOperationException"/> rather than silently no-oping or re-loading configuration onto
/// the already-built factory. To build another logger, create a new <see cref="LoggerProviderBuilder"/>.
/// </remarks>
public class LoggerProviderBuilder
{
    private readonly global::NLog.LogFactory _logFactory = new();
    private readonly global::NLog.Config.LoggingConfiguration _loggingConfiguration = new();
    private bool _built;

    /// <summary>
    /// Gets the default layout
    /// </summary>
    public static string DefaultLayout => "${longdate} | ${level:uppercase=true} | ${message} | ThreadId=${threadid} | ${callsite:className=false:fileName=true:includeSourcePath=false:methodName=true} | GCTotalMemory=${gc:property=TotalMemory}${onexception:inner= | ${exception:format=ToString}}";

    /// <summary>
    /// Build a disposable <see cref="LoggerHandle"/> with added targets. Dispose the handle to
    /// flush buffered targets and shut the logger down.
    /// </summary>
    /// <param name="name">Logger name</param>
    /// <returns><see cref="LoggerHandle"/> owning the built logger's lifetime</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">No target has been added, or this builder has already
    /// built a logger (a builder is single-use).</exception>
    public LoggerHandle BuildLogger(string name)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        if (!_loggingConfiguration.AllTargets.Any())
            throw new InvalidOperationException("No target has been added");

        // Called in static form: LoadConfiguration is an extension method on ISetupBuilder, and an
        // extension method cannot be reached through a global:: qualifier — importing namespace NLog
        // here would clash with this namespace (SPEC §4).
        global::NLog.SetupBuilderExtensions.LoadConfiguration(_logFactory.Setup(), _loggingConfiguration);
        _built = true;
        var provider = new global::NLog.Extensions.Logging.NLogLoggerProvider(
            new global::NLog.Extensions.Logging.NLogProviderOptions(),
            _logFactory);
        return new LoggerHandle(_logFactory, provider, name);
    }

    /// <summary>
    /// Build a disposable <see cref="LoggerHandle"/> from an NLog configuration file. Dispose the
    /// handle to flush buffered targets and shut the logger down.
    /// </summary>
    /// <param name="name">Logger name</param>
    /// <param name="configFilePath">NLog configuration file path</param>
    /// <returns><see cref="LoggerHandle"/> owning the built logger's lifetime</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="configFilePath"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">This builder has already built a logger (a builder is
    /// single-use).</exception>
    public LoggerHandle BuildLoggerFromConfigFile(string name, string configFilePath)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (configFilePath is null)
            throw new ArgumentNullException(nameof(configFilePath));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        // Static form for the same reason as in BuildLogger above.
        global::NLog.SetupBuilderExtensions.LoadConfigurationFromFile(_logFactory.Setup(), configFilePath);
        _built = true;
        var provider = new global::NLog.Extensions.Logging.NLogLoggerProvider(
            new global::NLog.Extensions.Logging.NLogProviderOptions(),
            _logFactory);
        return new LoggerHandle(_logFactory, provider, name);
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
    public LoggerProviderBuilder AddTarget<T>(
        T target,
        LogLevel minLevel = LogLevel.Trace,
        LogLevel maxLevel = LogLevel.Critical,
        string loggerNamePattern = "*")
        where T : global::NLog.Targets.Target
    {
        if (target is null)
            throw new ArgumentNullException(nameof(target));
        if (loggerNamePattern is null)
            throw new ArgumentNullException(nameof(loggerNamePattern));

        if (_built)
            throw new InvalidOperationException(AlreadyBuiltMessage);

        _loggingConfiguration.AddTarget(target);

        var rule = new global::NLog.Config.LoggingRule(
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
    public LoggerProviderBuilder AddTargetWithConfiguration<T>(
        T target,
        Action<T> config,
        LogLevel minLevel = LogLevel.Trace,
        LogLevel maxLevel = LogLevel.Critical,
        string loggerNamePattern = "*")
        where T : global::NLog.Targets.Target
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
        "Create a new LoggerProviderBuilder to build another logger.";

    private static global::NLog.LogLevel ConvertToNLogLevel(LogLevel logLevel) => logLevel switch
    {
        LogLevel.Trace => global::NLog.LogLevel.Trace,
        LogLevel.Debug => global::NLog.LogLevel.Debug,
        LogLevel.Information => global::NLog.LogLevel.Info,
        LogLevel.Warning => global::NLog.LogLevel.Warn,
        LogLevel.Error => global::NLog.LogLevel.Error,
        LogLevel.Critical => global::NLog.LogLevel.Fatal,
        LogLevel.None => global::NLog.LogLevel.Off,
        _ => global::NLog.LogLevel.Off
    };
}
