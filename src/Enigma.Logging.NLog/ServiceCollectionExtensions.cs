using Enigma.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;

namespace Enigma.Logging.NLog;

/// <summary>
/// <see cref="IServiceCollection"/> extension methods registering an NLog-backed logger built by
/// <see cref="LoggerProviderBuilder"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Build an NLog-backed logger with <see cref="LoggerProviderBuilder"/> and register it: the
    /// resulting <see cref="LoggerHandle"/> becomes a singleton <see cref="ILoggerHandle"/> (and
    /// <see cref="IFlushableLoggerHandle"/>) owned by the container, and its provider is added to the
    /// <c>Microsoft.Extensions.Logging</c> pipeline so injected <c>ILogger&lt;T&gt;</c> instances write
    /// through NLog. Disposing the container flushes and shuts the logger down.
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="name">Logger name of the handle's primary <see cref="ILoggerHandle.Logger"/></param>
    /// <param name="configure">Configuration method adding the targets to build with</param>
    /// <returns>The same <see cref="IServiceCollection"/>, for chaining</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/>, <paramref name="name"/> or
    /// <paramref name="configure"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="configure"/> added no target.</exception>
    public static IServiceCollection AddNLogLoggerBuilder(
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
        // disposes it, which flushes and shuts the owned LogFactory down.
        services.AddLogging();
        // Registered through a factory delegate, not as a pre-built instance: Microsoft DI only
        // disposes what it creates itself, so an instance registration would never be disposed and the
        // flush-on-shutdown guarantee (SPEC §8.3) would not hold.
        services.AddSingleton<ILoggerHandle>(_ => handle);
        services.AddSingleton<IFlushableLoggerHandle>(
            sp => (IFlushableLoggerHandle)sp.GetRequiredService<ILoggerHandle>());

        // MEL's default LoggerFactory consumes every registered ILoggerProvider singleton, so
        // ILogger<T> injection flows through the already-built NLog provider.
        services.AddSingleton<ILoggerProvider>(
            sp => ((LoggerHandle)sp.GetRequiredService<ILoggerHandle>()).Provider);

        return services;
    }
}
