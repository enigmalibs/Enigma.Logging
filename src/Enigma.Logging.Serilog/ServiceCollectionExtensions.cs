using Enigma.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;

namespace Enigma.Logging.Serilog;

/// <summary>
/// <see cref="IServiceCollection"/> extension methods registering a Serilog-backed logger built by
/// <see cref="LoggerProviderBuilder"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Build a Serilog-backed logger with <see cref="LoggerProviderBuilder"/> and register it: the
    /// resulting <see cref="LoggerHandle"/> becomes a singleton <see cref="ILoggerHandle"/> owned by the
    /// container, and its provider is added to the <c>Microsoft.Extensions.Logging</c> pipeline so
    /// injected <c>ILogger&lt;T&gt;</c> instances write through Serilog. Disposing the container disposes
    /// the handle, which flushes and closes the Serilog sinks.
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="name">Logger name of the handle's primary <see cref="ILoggerHandle.Logger"/></param>
    /// <param name="configure">Configuration method adding the sinks to build with</param>
    /// <returns>The same <see cref="IServiceCollection"/>, for chaining</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/>, <paramref name="name"/> or
    /// <paramref name="configure"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="configure"/> added no sink.</exception>
    public static IServiceCollection AddSerilogLoggerBuilder(
        this IServiceCollection services,
        string name,
        Action<LoggerProviderBuilder> configure)
    {
        if (services is null)
            throw new ArgumentNullException(nameof(services));
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (configure is null)
            throw new ArgumentNullException(nameof(configure));

        var builder = new LoggerProviderBuilder();
        configure(builder);
        LoggerHandle handle = builder.BuildLogger(name);

        // Ensure the MEL pipeline exists (idempotent, TryAdd-based) so ILoggerFactory and ILogger<T>
        // resolve, then hand the handle to the container as the disposable owner: container shutdown
        // disposes it, which flushes and closes the owned Serilog logger.
        services.AddLogging();
        // Registered through a factory delegate, not as a pre-built instance: Microsoft DI only
        // disposes what it creates itself, so an instance registration would never be disposed and the
        // flush-on-shutdown guarantee (SPEC §8.3) would not hold. No IFlushableLoggerHandle
        // registration — Serilog cannot flush without closing, so the handle does not implement it.
        services.AddSingleton<ILoggerHandle>(_ => handle);

        // MEL's default LoggerFactory consumes every registered ILoggerProvider singleton, so
        // ILogger<T> injection flows through the already-built Serilog provider.
        services.AddSingleton<ILoggerProvider>(
            sp => ((LoggerHandle)sp.GetRequiredService<ILoggerHandle>()).Provider);

        return services;
    }
}
