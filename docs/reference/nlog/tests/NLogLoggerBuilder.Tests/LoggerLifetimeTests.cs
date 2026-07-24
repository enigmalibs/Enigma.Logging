using System;
using System.IO;
using Microsoft.Extensions.Logging;
using NLog.Targets;
using Xunit;

namespace NLogLoggerBuilder.Tests;

public sealed class LoggerLifetimeTests
{
    // A file target that keeps its file open and does not auto-flush buffers writes in the target's
    // stream, so content only reaches disk when the logger is flushed or shut down. This lets the
    // tests prove that disposing/flushing the handle is what pushes buffered entries out.
    private static NLogLoggerHandle BuildBufferedFileLogger(string path) =>
        new NLogLoggerProviderBuilder()
            .AddFileTarget("file", t =>
            {
                t.FileName = path;
                t.KeepFileOpen = true;
                t.AutoFlush = false;
                t.Layout = "${message}";
            })
            .BuildLogger("test");

    private static string ReadShared(string path)
    {
        using FileStream fs = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using StreamReader reader = new(fs);
        return reader.ReadToEnd();
    }

    [Fact]
    public void Dispose_FlushesBufferedFileTargetToDisk()
    {
        string path = Path.Combine(Path.GetTempPath(), $"nlogbuilder-{Guid.NewGuid():N}.log");
        try
        {
            using (NLogLoggerHandle handle = BuildBufferedFileLogger(path))
            {
                handle.Logger.LogInformation("flushed-on-dispose");
            } // dispose must flush and close the file target

            Assert.True(File.Exists(path));
            Assert.Contains("flushed-on-dispose", File.ReadAllText(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void Flush_WritesBufferedContent_BeforeDispose()
    {
        string path = Path.Combine(Path.GetTempPath(), $"nlogbuilder-{Guid.NewGuid():N}.log");
        try
        {
            using NLogLoggerHandle handle = BuildBufferedFileLogger(path);

            handle.Logger.LogInformation("explicit-flush");
            handle.Flush();

            Assert.Contains("explicit-flush", ReadShared(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void Dispose_ShutsDownOwnedLogFactory()
    {
        NLogLoggerHandle handle = new NLogLoggerProviderBuilder()
            .AddTarget(new NullTarget("null"))
            .BuildLogger("test");

        var factory = BuilderReflection.GetLogFactory(handle);
        Assert.NotNull(factory.Configuration); // configured and alive before dispose

        handle.Dispose();

        Assert.Null(factory.Configuration); // shut down on dispose — nothing left running
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        NLogLoggerHandle handle = new NLogLoggerProviderBuilder()
            .AddTarget(new NullTarget("null"))
            .BuildLogger("test");

        handle.Dispose();

        Exception? ex = Record.Exception(() => handle.Dispose());
        Assert.Null(ex);
    }

    [Fact]
    public void Flush_AfterDispose_Throws()
    {
        NLogLoggerHandle handle = new NLogLoggerProviderBuilder()
            .AddTarget(new NullTarget("null"))
            .BuildLogger("test");

        handle.Dispose();

        Assert.Throws<ObjectDisposedException>(() => handle.Flush());
    }
}
