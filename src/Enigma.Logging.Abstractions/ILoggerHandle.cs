using System;
using Microsoft.Extensions.Logging;

namespace Enigma.Logging.Abstractions;

/// <summary>
/// Owns the lifetime of a logger built by one of the Enigma.Logging provider builders
/// (NLog or Serilog). Exposes the built <see cref="ILogger"/>, the backing
/// <see cref="ILoggerFactory"/>, and a typed <see cref="CreateLogger{T}"/> — the same
/// abstractions the DI AddLogging pipeline exposes — plus deterministic disposal that
/// flushes and shuts the underlying provider down.
/// </summary>
public interface ILoggerHandle : IDisposable
{
    /// <summary>The built (primary) logger.</summary>
    ILogger Logger { get; }

    /// <summary>The factory backing the owned provider; create additional categorized loggers with it.</summary>
    ILoggerFactory Factory { get; }

    /// <summary>Create a categorized logger whose category is the full name of <typeparamref name="T"/>.</summary>
    ILogger<T> CreateLogger<T>();
}
