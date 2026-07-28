using ILogger = Microsoft.Extensions.Logging.ILogger;
using Enigma.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using System;

namespace Enigma.Logging.NLog;

/// <summary>
/// Owns the lifetime of the loggers built by <see cref="LoggerProviderBuilder"/>.
/// Holds the underlying <see cref="global::NLog.LogFactory"/> and a <see cref="ILoggerFactory"/> wrapping
/// the <see cref="global::NLog.Extensions.Logging.NLogLoggerProvider"/>, exposes the built
/// <see cref="ILogger"/> plus the <see cref="Factory"/> and <see cref="CreateLogger{T}"/> for obtaining
/// additional (categorized) loggers, and gives the caller deterministic <see cref="Flush"/> and
/// <see cref="Dispose"/> control. Dispose flushes buffered targets (async/file/database) and shuts the
/// factory down so nothing is left running.
/// </summary>
/// <remarks>
/// This handle is the standalone counterpart to the DI-based pipeline
/// (<c>services.AddLogging(b =&gt; b.AddNLog())</c>): loggers obtained here route through the same
/// <see cref="global::NLog.Extensions.Logging.NLogLoggerProvider"/> that <c>AddNLog</c> registers, but
/// their lifetime is owned by this handle rather than the service provider. The instance owns the
/// <see cref="global::NLog.LogFactory"/>; dispose it (e.g. with a <c>using</c> statement) when the
/// application shuts down so buffered log entries are not lost. To have the container own it instead,
/// use <see cref="ServiceCollectionExtensions.AddNLogLoggerBuilder"/>.
/// </remarks>
public sealed class LoggerHandle : IFlushableLoggerHandle
{
    private readonly global::NLog.LogFactory _logFactory;
    private readonly ILoggerProvider _provider;
    private readonly ILoggerFactory _loggerFactory;
    private bool _disposed;

    internal LoggerHandle(
        global::NLog.LogFactory logFactory,
        global::NLog.Extensions.Logging.NLogLoggerProvider provider,
        string name)
    {
        _logFactory = logFactory;
        _provider = provider;
        _loggerFactory = new LoggerFactory(new ILoggerProvider[] { provider });
        Logger = _loggerFactory.CreateLogger(name);
    }

    /// <summary>
    /// Gets the built <see cref="ILogger"/>.
    /// </summary>
    public ILogger Logger { get; }

    /// <summary>
    /// Gets the <see cref="ILoggerFactory"/> backed by the owned
    /// <see cref="global::NLog.Extensions.Logging.NLogLoggerProvider"/>. Use it to obtain additional
    /// loggers by category name or type, e.g. <c>Factory.CreateLogger("Custom.Category")</c>. This is the
    /// same factory abstraction the DI <c>AddLogging</c>/<c>AddNLog</c> pipeline exposes.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The handle has already been disposed.</exception>
    public ILoggerFactory Factory
    {
        get
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(LoggerHandle));

            return _loggerFactory;
        }
    }

    /// <summary>
    /// Create a categorized <see cref="ILogger{T}"/> whose category is the full name of
    /// <typeparamref name="T"/>, routed through the owned
    /// <see cref="global::NLog.Extensions.Logging.NLogLoggerProvider"/>. Equivalent to what
    /// <c>ILogger&lt;T&gt;</c> injection yields in the DI <c>AddLogging</c>/<c>AddNLog</c> pipeline.
    /// </summary>
    /// <typeparam name="T">Type whose full name is used as the logger category.</typeparam>
    /// <returns>A categorized <see cref="ILogger{T}"/>.</returns>
    /// <exception cref="ObjectDisposedException">The handle has already been disposed.</exception>
    public ILogger<T> CreateLogger<T>()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(LoggerHandle));

        return _loggerFactory.CreateLogger<T>();
    }

    /// <summary>
    /// Flush any buffered log entries to their targets without tearing the logger down.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The handle has already been disposed.</exception>
    public void Flush()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(LoggerHandle));

        _logFactory.Flush();
    }

    /// <summary>
    /// Flush buffered log entries and shut the owned <see cref="global::NLog.LogFactory"/> down,
    /// releasing its targets. Safe to call more than once.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        // Flush first so buffered targets are not lost, then dispose the logger factory (which disposes
        // the owned provider) and close/release the NLog factory.
        _logFactory.Flush();
        _loggerFactory.Dispose();
        _logFactory.Shutdown();
        _logFactory.Dispose();
    }

    /// <summary>
    /// The already-built NLog provider, so the same-assembly DI extension can register it into the
    /// application's logging pipeline without rebuilding it.
    /// </summary>
    internal ILoggerProvider Provider => _provider;
}
