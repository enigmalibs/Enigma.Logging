using System;
using Enigma.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using Serilog.Core;
using Serilog.Extensions.Logging;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace Enigma.Logging.Serilog;

/// <summary>
/// Owns the lifetime of the loggers built by <see cref="LoggerProviderBuilder"/>.
/// Holds the underlying Serilog <see cref="Logger"/> and an <see cref="ILoggerFactory"/> wrapping the
/// <see cref="SerilogLoggerProvider"/>, exposes the built <see cref="ILogger"/> plus the
/// <see cref="Factory"/> and <see cref="CreateLogger{T}"/> for obtaining additional (categorized)
/// loggers, and gives the caller deterministic <see cref="Dispose"/> control. Dispose flushes and
/// closes the Serilog sinks (file/buffered/async) so nothing buffered is lost.
/// </summary>
/// <remarks>
/// This handle is the standalone counterpart to the DI-based pipeline
/// (<c>services.AddLogging(b =&gt; b.AddSerilog())</c>): loggers obtained here route through the same
/// <see cref="SerilogLoggerProvider"/> that <c>AddSerilog</c> registers, but their lifetime is owned by
/// this handle rather than the service provider. The instance owns the Serilog <see cref="Logger"/>;
/// dispose it (e.g. with a <c>using</c> statement) when the application shuts down so buffered log
/// entries are not lost. Serilog has no flush-without-close operation, so the handle exposes
/// <see cref="Dispose"/> only — there is no separate <c>Flush</c>: it implements
/// <see cref="ILoggerHandle"/> but deliberately <b>not</b> <see cref="IFlushableLoggerHandle"/>,
/// because closing the Serilog logger is the only way to flush its sinks. To have the container own
/// the handle instead, use <see cref="ServiceCollectionExtensions.AddSerilogLoggerBuilder"/>.
/// </remarks>
public sealed class LoggerHandle : ILoggerHandle
{
    private readonly Logger _serilogLogger;
    private readonly ILoggerProvider _provider;
    private readonly ILoggerFactory _loggerFactory;
    private bool _disposed;

    internal LoggerHandle(Logger serilogLogger, SerilogLoggerProvider provider, string name)
    {
        _serilogLogger = serilogLogger;
        _provider = provider;
        _loggerFactory = new LoggerFactory(new ILoggerProvider[] { provider });
        Logger = _loggerFactory.CreateLogger(name);
    }

    /// <summary>
    /// Gets the built <see cref="ILogger"/>.
    /// </summary>
    public ILogger Logger { get; }

    /// <summary>
    /// Gets the <see cref="ILoggerFactory"/> backed by the owned <see cref="SerilogLoggerProvider"/>.
    /// Use it to obtain additional loggers by category name or type, e.g.
    /// <c>Factory.CreateLogger("Custom.Category")</c>. This is the same factory abstraction the DI
    /// <c>AddLogging</c>/<c>AddSerilog</c> pipeline exposes.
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
    /// <typeparamref name="T"/>, routed through the owned <see cref="SerilogLoggerProvider"/>. Equivalent
    /// to what <c>ILogger&lt;T&gt;</c> injection yields in the DI <c>AddLogging</c>/<c>AddSerilog</c>
    /// pipeline.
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
    /// Dispose the owned <see cref="ILoggerFactory"/> and flush/close the Serilog <see cref="Logger"/>,
    /// releasing its sinks. Safe to call more than once.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        // Tear down the M.E.L factory first (the provider was created with dispose:false, so it leaves
        // the Serilog logger alone), then dispose the Serilog logger last so its final buffered entries
        // are flushed and its sinks closed. This keeps disposal of the logger to exactly once.
        _loggerFactory.Dispose();
        _serilogLogger.Dispose();
    }

    /// <summary>
    /// The already-built Serilog provider, so the same-assembly DI extension can register it into the
    /// application's logging pipeline without rebuilding it.
    /// </summary>
    internal ILoggerProvider Provider => _provider;
}
