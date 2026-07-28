using System;
using Enigma.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using Serilog.Events;
using Xunit;

namespace Enigma.Logging.Serilog.UnitTests;

/// <summary>
/// The Serilog <see cref="LoggerHandle"/> honours the shared <see cref="ILoggerHandle"/> contract
/// (SPEC §5): every member is usable through the interface reference pre-dispose, and post-dispose
/// <c>Factory</c> and <c>CreateLogger&lt;T&gt;</c> throw <see cref="ObjectDisposedException"/> while
/// <c>Logger</c> stays a usable cached reference. It is deliberately <b>not</b> an
/// <see cref="IFlushableLoggerHandle"/> — Serilog has no flush-without-close operation.
/// </summary>
public sealed class LoggerHandleContractTests
{
    private static LoggerHandle BuildLogger(CollectingSink sink) =>
        new LoggerProviderBuilder()
            .AddSink(sink)
            .BuildLogger("root");

    [Fact]
    public void BuiltHandle_ImplementsILoggerHandle_ButNotFlushable()
    {
        using LoggerHandle handle = BuildLogger(new CollectingSink());

        Assert.IsAssignableFrom<ILoggerHandle>(handle);
        Assert.IsAssignableFrom<IDisposable>(handle);

        // Serilog cannot flush without closing the logger, so the flushable contract must be absent.
        Assert.IsNotAssignableFrom<IFlushableLoggerHandle>(handle);
    }

    [Fact]
    public void ThroughILoggerHandle_MembersAreUsableBeforeDispose()
    {
        CollectingSink sink = new();

        using (ILoggerHandle handle = BuildLogger(sink))
        {
            Assert.NotNull(handle.Logger);
            Assert.NotNull(handle.Factory);
            Assert.NotNull(handle.Factory.CreateLogger("Contract.Category"));

            ILogger<SampleService> typed = handle.CreateLogger<SampleService>();
            Assert.NotNull(typed);

            handle.Logger.LogInformation("through-contract");
        }

        LogEvent logEvent = Assert.Single(sink.Events);
        Assert.Equal("through-contract", logEvent.RenderMessage());
    }

    [Fact]
    public void AfterDispose_FactoryAndCreateLoggerThrow_ButLoggerStaysAccessible()
    {
        ILoggerHandle handle = BuildLogger(new CollectingSink());
        ILogger cached = handle.Logger;

        handle.Dispose();

        Assert.Throws<ObjectDisposedException>(() => handle.Factory);
        Assert.Throws<ObjectDisposedException>(() => handle.CreateLogger<SampleService>());

        // Logger is an unguarded cached reference by design (SPEC §5) — it must not throw.
        Assert.Same(cached, handle.Logger);
    }
}
