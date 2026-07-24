using ILogger = Microsoft.Extensions.Logging.ILogger;
using Microsoft.Extensions.Logging;
using NLog.Extensions.Logging;
using NLog;
using System;

namespace NLogLoggerBuilder;

/// <summary>
/// Owns the lifetime of the loggers built by <see cref="NLogLoggerProviderBuilder"/>.
/// Holds the underlying <see cref="LogFactory"/> and a <see cref="ILoggerFactory"/> wrapping the
/// <see cref="NLogLoggerProvider"/>, exposes the built <see cref="ILogger"/> plus the
/// <see cref="Factory"/> and <see cref="CreateLogger{T}"/> for obtaining additional (categorized)
/// loggers, and gives the caller deterministic <see cref="Flush"/> and <see cref="Dispose"/> control.
/// Dispose flushes buffered targets (async/file/database) and shuts the factory down so nothing is
/// left running.
/// </summary>
/// <remarks>
/// This handle is the standalone counterpart to the DI-based pipeline
/// (<c>services.AddLogging(b =&gt; b.AddNLog())</c>): loggers obtained here route through the same
/// <see cref="NLogLoggerProvider"/> that <c>AddNLog</c> registers, but their lifetime is owned by this
/// handle rather than the service provider. The instance owns the <see cref="LogFactory"/>; dispose it
/// (e.g. with a <c>using</c> statement) when the application shuts down so buffered log entries are
/// not lost.
/// </remarks>
public sealed class NLogLoggerHandle : IDisposable
{
    private readonly LogFactory _logFactory;
    private readonly ILoggerFactory _loggerFactory;
    private bool _disposed;

    internal NLogLoggerHandle(LogFactory logFactory, NLogLoggerProvider provider, string name)
    {
        _logFactory = logFactory;
        _loggerFactory = new LoggerFactory(new ILoggerProvider[] { provider });
        Logger = _loggerFactory.CreateLogger(name);
    }

    /// <summary>
    /// Gets the built <see cref="ILogger"/>.
    /// </summary>
    public ILogger Logger { get; }

    /// <summary>
    /// Gets the <see cref="ILoggerFactory"/> backed by the owned <see cref="NLogLoggerProvider"/>.
    /// Use it to obtain additional loggers by category name or type, e.g.
    /// <c>Factory.CreateLogger("Custom.Category")</c>. This is the same factory abstraction the DI
    /// <c>AddLogging</c>/<c>AddNLog</c> pipeline exposes.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The handle has already been disposed.</exception>
    public ILoggerFactory Factory
    {
        get
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(NLogLoggerHandle));

            return _loggerFactory;
        }
    }

    /// <summary>
    /// Create a categorized <see cref="ILogger{T}"/> whose category is the full name of
    /// <typeparamref name="T"/>, routed through the owned <see cref="NLogLoggerProvider"/>. Equivalent
    /// to what <c>ILogger&lt;T&gt;</c> injection yields in the DI <c>AddLogging</c>/<c>AddNLog</c>
    /// pipeline.
    /// </summary>
    /// <typeparam name="T">Type whose full name is used as the logger category.</typeparam>
    /// <returns>A categorized <see cref="ILogger{T}"/>.</returns>
    /// <exception cref="ObjectDisposedException">The handle has already been disposed.</exception>
    public ILogger<T> CreateLogger<T>()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(NLogLoggerHandle));

        return _loggerFactory.CreateLogger<T>();
    }

    /// <summary>
    /// Flush any buffered log entries to their targets without tearing the logger down.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The handle has already been disposed.</exception>
    public void Flush()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(NLogLoggerHandle));

        _logFactory.Flush();
    }

    /// <summary>
    /// Flush buffered log entries and shut the owned <see cref="LogFactory"/> down, releasing its
    /// targets. Safe to call more than once.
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
}
