using System;
using System.IO;
using Enigma.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Xunit;

namespace Enigma.Logging.Serilog.UnitTests;

/// <summary>
/// The DI entry point (SPEC §8): it validates its arguments, registers the built handle as the
/// container-owned <see cref="ILoggerHandle"/> singleton (and <b>not</b> as an
/// <see cref="IFlushableLoggerHandle"/>), and routes injected <c>ILogger&lt;T&gt;</c> through the
/// already-built Serilog provider. Disposing the <see cref="ServiceProvider"/> must flush buffered
/// output exactly once, without throwing (SPEC §8.5).
/// </summary>
public sealed class ServiceCollectionExtensionsTests
{
    private static string TempLogPath() =>
        Path.Combine(Path.GetTempPath(), $"enigma-serilog-{Guid.NewGuid():N}.log");

    // Buffered file sink: content only reaches disk when the sink is flushed/closed, so the file proves
    // that container disposal closed the Serilog logger.
    private static Action<LoggerProviderBuilder> BufferedFileSink(string path) =>
        builder => builder.AddSink(
            writeTo => writeTo.File(path, outputTemplate: "{SourceContext}|{Message:lj}{NewLine}", buffered: true));

    [Fact]
    public void AddSerilogLoggerBuilder_NullServices_ThrowsArgumentNullException()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => ((IServiceCollection)null!).AddSerilogLoggerBuilder("Cat", _ => { }));
        Assert.Equal("services", ex.ParamName);
    }

    [Fact]
    public void AddSerilogLoggerBuilder_NullName_ThrowsArgumentNullException()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => new ServiceCollection().AddSerilogLoggerBuilder(null!, _ => { }));
        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void AddSerilogLoggerBuilder_NullConfigure_ThrowsArgumentNullException()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => new ServiceCollection().AddSerilogLoggerBuilder("Cat", null!));
        Assert.Equal("configure", ex.ParamName);
    }

    [Fact]
    public void AddSerilogLoggerBuilder_ReturnsSameCollectionForChaining()
    {
        CollectingSink sink = new();
        ServiceCollection services = new();

        IServiceCollection returned = services.AddSerilogLoggerBuilder("Cat", b => b.AddSink(sink));

        Assert.Same(services, returned);

        // Resolve and dispose so the handle built above does not outlive the test.
        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetRequiredService<ILoggerHandle>());
    }

    [Fact]
    public void InjectedILoggerOfT_RoutesThroughTheSerilogProvider()
    {
        CollectingSink sink = new();
        ServiceCollection services = new();
        services.AddSerilogLoggerBuilder("Cat", b => b.AddSink(sink));

        using (ServiceProvider provider = services.BuildServiceProvider())
        {
            ILogger<SampleService> logger = provider.GetRequiredService<ILogger<SampleService>>();
            logger.LogInformation("routed");
        }

        LogEvent logEvent = Assert.Single(sink.Events);
        Assert.Equal("routed", logEvent.RenderMessage());
        // Category of ILogger<T> == typeof(T).FullName, carried as Serilog's SourceContext.
        Assert.Equal(typeof(SampleService).FullName, SourceContextOf(logEvent));
    }

    [Fact]
    public void HandleIsResolvableAsILoggerHandle_ButNotAsIFlushableLoggerHandle()
    {
        CollectingSink sink = new();
        ServiceCollection services = new();
        services.AddSerilogLoggerBuilder("Cat", b => b.AddSink(sink));

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetService<ILoggerHandle>());
        // The Serilog handle does not implement the flushable contract, so it is not registered as one.
        Assert.Null(provider.GetService<IFlushableLoggerHandle>());
    }

    [Fact]
    public void DisposingContainer_FlushesBufferedOutput_WithoutThrowing()
    {
        string path = TempLogPath();
        try
        {
            ServiceCollection services = new();
            services.AddSerilogLoggerBuilder("Cat", BufferedFileSink(path));

            ServiceProvider provider = services.BuildServiceProvider();
            ILogger<SampleService> logger = provider.GetRequiredService<ILogger<SampleService>>();
            logger.LogInformation("flushed");

            // The buffered sink still holds the entry; container disposal is what must flush it — and it
            // must not surface an ObjectDisposedException from a double-disposed provider (SPEC §8.5).
            Exception? ex = Record.Exception(provider.Dispose);
            Assert.Null(ex);

            Assert.True(File.Exists(path));
            string content = File.ReadAllText(path);
            Assert.Contains("flushed", content);                         // reached the Serilog sink
            Assert.Contains(typeof(SampleService).FullName!, content);    // category == ILogger<T> type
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
        CollectingSink sink = new();
        ServiceCollection services = new();
        services.AddSerilogLoggerBuilder("Cat", b => b.AddSink(sink));

        ServiceProvider provider = services.BuildServiceProvider();
        // Resolved through ILoggerHandle only — the container must own this registration's disposal,
        // which is what makes the final flush on shutdown a guarantee (SPEC §8.3).
        ILoggerHandle handle = provider.GetRequiredService<ILoggerHandle>();

        provider.Dispose();

        Assert.Throws<ObjectDisposedException>(() => handle.Factory);
    }

    private static string? SourceContextOf(LogEvent logEvent)
        => logEvent.Properties.TryGetValue("SourceContext", out LogEventPropertyValue? value)
            && value is ScalarValue { Value: string sourceContext }
            ? sourceContext
            : null;
}
