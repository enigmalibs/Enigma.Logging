using System;
using System.IO;
using Microsoft.Extensions.Logging;
using Xunit;

namespace NLogLoggerBuilder.Tests;

// A sample top-level type used only to exercise categorized ILogger<T> creation; its full name
// becomes the logger category and must reach the NLog target's ${logger} layout. Kept top-level (not
// nested) so its FullName matches the category M.E.L derives (which uses '.' as the nested delimiter).
internal sealed class SampleService { }

public sealed class LoggerFactoryTests
{
    // Buffered file target (KeepFileOpen + no AutoFlush) with the logger name in the layout, so tests
    // can assert both the message and the category that reached the target after a flush/dispose.
    private static NLogLoggerHandle BuildBufferedFileLogger(string path) =>
        new NLogLoggerProviderBuilder()
            .AddFileTarget("file", t =>
            {
                t.FileName = path;
                t.KeepFileOpen = true;
                t.AutoFlush = false;
                t.Layout = "${logger}|${message}";
            })
            .BuildLogger("root");

    [Fact]
    public void CreateLoggerOfT_WritesCategorizedTraceEntryToTarget()
    {
        string path = Path.Combine(Path.GetTempPath(), $"nlogbuilder-{Guid.NewGuid():N}.log");
        try
        {
            using (NLogLoggerHandle handle = BuildBufferedFileLogger(path))
            {
                ILogger<SampleService> logger = handle.CreateLogger<SampleService>();
                // Trace is the lowest level: proves the M.E.L factory layer does not filter it out
                // before NLog's (Trace..Critical) rule decides.
                logger.LogTrace("categorized");
            } // dispose flushes and closes the file target

            string content = File.ReadAllText(path);
            Assert.Contains("categorized", content);
            Assert.Contains(typeof(SampleService).FullName!, content); // category == type full name
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void Factory_CreatesUsableNamedLogger()
    {
        string path = Path.Combine(Path.GetTempPath(), $"nlogbuilder-{Guid.NewGuid():N}.log");
        try
        {
            using (NLogLoggerHandle handle = BuildBufferedFileLogger(path))
            {
                Assert.NotNull(handle.Factory);

                ILogger logger = handle.Factory.CreateLogger("Custom.Category");
                logger.LogInformation("via-factory");
            }

            string content = File.ReadAllText(path);
            Assert.Contains("via-factory", content);
            Assert.Contains("Custom.Category", content);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void CreateLoggerOfT_AfterDispose_Throws()
    {
        NLogLoggerHandle handle = new NLogLoggerProviderBuilder()
            .AddFileTarget("file", t => t.FileName = Path.Combine(Path.GetTempPath(), "unused.log"))
            .BuildLogger("root");

        handle.Dispose();

        Assert.Throws<ObjectDisposedException>(() => handle.CreateLogger<SampleService>());
    }

    [Fact]
    public void Factory_AfterDispose_Throws()
    {
        NLogLoggerHandle handle = new NLogLoggerProviderBuilder()
            .AddFileTarget("file", t => t.FileName = Path.Combine(Path.GetTempPath(), "unused.log"))
            .BuildLogger("root");

        handle.Dispose();

        Assert.Throws<ObjectDisposedException>(() => handle.Factory);
    }
}
