using System;
using System.IO;
using Enigma.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Logging.NLog.UnitTests;

/// <summary>
/// The DI entry point (SPEC §8): it validates its arguments, registers the built handle as the
/// container-owned <see cref="ILoggerHandle"/>/<see cref="IFlushableLoggerHandle"/> singleton, and routes
/// injected <c>ILogger&lt;T&gt;</c> through the already-built NLog provider. Disposing the
/// <see cref="ServiceProvider"/> must flush buffered output exactly once, without throwing (SPEC §8.5).
/// </summary>
public sealed class ServiceCollectionExtensionsTests
{
    private static string TempLogPath() =>
        Path.Combine(Path.GetTempPath(), $"enigma-nlog-{Guid.NewGuid():N}.log");

    // Buffered file target (KeepFileOpen + no AutoFlush): content only reaches disk on flush/shutdown,
    // so the file proves that container disposal flushed.
    private static Action<LoggerProviderBuilder> BufferedFileTarget(string path) =>
        builder => builder.AddFileTarget("file", t =>
        {
            t.FileName = path;
            t.KeepFileOpen = true;
            t.AutoFlush = false;
            t.Layout = "${logger}|${message}";
        });

    [Fact]
    public void AddNLogLoggerBuilder_NullServices_ThrowsArgumentNullException()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => ((IServiceCollection)null!).AddNLogLoggerBuilder("Cat", _ => { }));
        Assert.Equal("services", ex.ParamName);
    }

    [Fact]
    public void AddNLogLoggerBuilder_NullName_ThrowsArgumentNullException()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => new ServiceCollection().AddNLogLoggerBuilder(null!, _ => { }));
        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void AddNLogLoggerBuilder_NullConfigure_ThrowsArgumentNullException()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => new ServiceCollection().AddNLogLoggerBuilder("Cat", null!));
        Assert.Equal("configure", ex.ParamName);
    }

    [Fact]
    public void AddNLogLoggerBuilder_ReturnsSameCollectionForChaining()
    {
        string path = TempLogPath();
        try
        {
            ServiceCollection services = new();

            IServiceCollection returned = services.AddNLogLoggerBuilder("Cat", BufferedFileTarget(path));

            Assert.Same(services, returned);

            // Resolve and dispose so the handle built above does not outlive the test.
            using ServiceProvider provider = services.BuildServiceProvider();
            Assert.NotNull(provider.GetRequiredService<ILoggerHandle>());
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void InjectedILoggerOfT_RoutesThroughProvider_AndContainerDisposeFlushes()
    {
        string path = TempLogPath();
        try
        {
            ServiceCollection services = new();
            services.AddNLogLoggerBuilder("Cat", BufferedFileTarget(path));

            ServiceProvider provider = services.BuildServiceProvider();
            ILogger<SampleService> logger = provider.GetRequiredService<ILogger<SampleService>>();
            logger.LogInformation("routed");

            // The buffered target still holds the entry; container disposal is what must flush it —
            // and it must not surface an ObjectDisposedException from a double-disposed provider.
            Exception? ex = Record.Exception(provider.Dispose);
            Assert.Null(ex);

            string content = File.ReadAllText(path);
            Assert.Contains("routed", content);                          // reached the NLog target
            Assert.Contains(typeof(SampleService).FullName!, content);   // category == ILogger<T> type
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void HandleIsResolvableUnderBothContracts_AsTheSameInstance()
    {
        string path = TempLogPath();
        try
        {
            ServiceCollection services = new();
            services.AddNLogLoggerBuilder("Cat", BufferedFileTarget(path));

            using ServiceProvider provider = services.BuildServiceProvider();

            ILoggerHandle? handle = provider.GetService<ILoggerHandle>();
            IFlushableLoggerHandle? flushable = provider.GetService<IFlushableLoggerHandle>();

            Assert.NotNull(handle);
            Assert.NotNull(flushable);
            Assert.Same(handle, flushable);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void DisposingContainer_DisposesTheOwnedHandle()
    {
        string path = TempLogPath();
        try
        {
            ServiceCollection services = new();
            services.AddNLogLoggerBuilder("Cat", BufferedFileTarget(path));

            ServiceProvider provider = services.BuildServiceProvider();
            // Resolved through ILoggerHandle only — the container must own this registration's
            // disposal, which is what makes the final flush on shutdown a guarantee (SPEC §8.3).
            ILoggerHandle handle = provider.GetRequiredService<ILoggerHandle>();

            provider.Dispose();

            Assert.Throws<ObjectDisposedException>(() => handle.Factory);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
