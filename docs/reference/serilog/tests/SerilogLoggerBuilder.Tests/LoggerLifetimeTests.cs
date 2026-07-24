using System;
using System.IO;
using Microsoft.Extensions.Logging;
using Serilog;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

public sealed class LoggerLifetimeTests
{
    // A buffered file sink holds entries in memory until the sink is flushed and closed, so content only
    // reaches disk when the handle is disposed. This lets the test prove that disposing the handle is
    // what pushes buffered entries out.
    private static SerilogLoggerHandle BuildBufferedFileLogger(string path) =>
        new SerilogLoggerProviderBuilder()
            .AddSink(writeTo => writeTo.File(path, outputTemplate: "{Message:lj}{NewLine}", buffered: true))
            .BuildLogger("test");

    [Fact]
    public void Dispose_FlushesBufferedFileSinkToDisk()
    {
        string path = Path.Combine(Path.GetTempPath(), $"serilogbuilder-{Guid.NewGuid():N}.log");
        try
        {
            using (SerilogLoggerHandle handle = BuildBufferedFileLogger(path))
            {
                handle.Logger.LogInformation("flushed-on-dispose");
            } // dispose must flush and close the buffered file sink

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
    public void Dispose_IsIdempotent()
    {
        SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
            .AddSink(new CollectingSink())
            .BuildLogger("test");

        handle.Dispose();

        Exception? ex = Record.Exception(() => handle.Dispose());
        Assert.Null(ex);
    }
}
