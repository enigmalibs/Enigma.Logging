using System;
using System.IO;
using Enigma.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Logging.NLog.UnitTests;

/// <summary>
/// The NLog <see cref="LoggerHandle"/> honours the shared <see cref="ILoggerHandle"/> /
/// <see cref="IFlushableLoggerHandle"/> contract (SPEC §5): every member is usable through the interface
/// references pre-dispose, and post-dispose <c>Factory</c>, <c>CreateLogger&lt;T&gt;</c> and
/// <c>Flush</c> throw <see cref="ObjectDisposedException"/> while <c>Logger</c> stays a usable cached
/// reference.
/// </summary>
public sealed class LoggerHandleContractTests
{
    // Buffered file target (KeepFileOpen + no AutoFlush), so nothing reaches disk until Flush/Dispose.
    private static LoggerHandle BuildBufferedFileLogger(string path) =>
        new LoggerProviderBuilder()
            .AddFileTarget("file", t =>
            {
                t.FileName = path;
                t.KeepFileOpen = true;
                t.AutoFlush = false;
                t.Layout = "${message}";
            })
            .BuildLogger("root");

    private static string ReadShared(string path)
    {
        using FileStream fs = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using StreamReader reader = new(fs);
        return reader.ReadToEnd();
    }

    [Fact]
    public void BuiltHandle_ImplementsBothContracts()
    {
        string path = Path.Combine(Path.GetTempPath(), $"enigma-nlog-{Guid.NewGuid():N}.log");
        try
        {
            using LoggerHandle handle = BuildBufferedFileLogger(path);

            Assert.IsAssignableFrom<ILoggerHandle>(handle);
            Assert.IsAssignableFrom<IFlushableLoggerHandle>(handle);
            Assert.IsAssignableFrom<IDisposable>(handle);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void ThroughILoggerHandle_MembersAreUsableBeforeDispose()
    {
        string path = Path.Combine(Path.GetTempPath(), $"enigma-nlog-{Guid.NewGuid():N}.log");
        try
        {
            using ILoggerHandle handle = BuildBufferedFileLogger(path);

            Assert.NotNull(handle.Logger);
            Assert.NotNull(handle.Factory);
            Assert.NotNull(handle.Factory.CreateLogger("Contract.Category"));

            ILogger<SampleService> typed = handle.CreateLogger<SampleService>();
            Assert.NotNull(typed);

            handle.Logger.LogInformation("through-contract");
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void ThroughIFlushableLoggerHandle_FlushWritesBufferedContentBeforeDispose()
    {
        string path = Path.Combine(Path.GetTempPath(), $"enigma-nlog-{Guid.NewGuid():N}.log");
        try
        {
            using IFlushableLoggerHandle handle = BuildBufferedFileLogger(path);

            handle.Logger.LogInformation("contract-flush");
            handle.Flush();

            Assert.Contains("contract-flush", ReadShared(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void AfterDispose_FactoryCreateLoggerAndFlushThrow_ButLoggerStaysAccessible()
    {
        string path = Path.Combine(Path.GetTempPath(), $"enigma-nlog-{Guid.NewGuid():N}.log");
        try
        {
            IFlushableLoggerHandle handle = BuildBufferedFileLogger(path);
            ILogger cached = handle.Logger;

            handle.Dispose();

            Assert.Throws<ObjectDisposedException>(() => handle.Factory);
            Assert.Throws<ObjectDisposedException>(() => handle.CreateLogger<SampleService>());
            Assert.Throws<ObjectDisposedException>(() => handle.Flush());

            // Logger is an unguarded cached reference by design (SPEC §5) — it must not throw.
            Assert.Same(cached, handle.Logger);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
