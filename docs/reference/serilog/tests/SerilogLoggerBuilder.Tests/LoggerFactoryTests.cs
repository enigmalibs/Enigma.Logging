using System;
using Microsoft.Extensions.Logging;
using Serilog.Events;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

// A sample top-level type used only to exercise categorized ILogger<T> creation; its full name becomes
// the logger category and must reach the sink as the event's SourceContext. Kept top-level (not nested)
// so its FullName matches the category M.E.L derives (which uses '.' as the nested delimiter).
internal sealed class SampleService { }

public sealed class LoggerFactoryTests
{
    [Fact]
    public void CreateLoggerOfT_WritesCategorizedTraceEntryToSink()
    {
        CollectingSink sink = new();

        using (SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
                   .AddSink(sink)
                   .BuildLogger("root"))
        {
            // Trace is the lowest level: proves the M.E.L factory layer does not filter it out before
            // the sink's (Trace..Critical) range decides.
            handle.CreateLogger<SampleService>().LogTrace("categorized");
        }

        LogEvent logEvent = Assert.Single(sink.Events);
        Assert.Equal("categorized", logEvent.RenderMessage());
        Assert.Equal(typeof(SampleService).FullName, SourceContextOf(logEvent)); // category == type full name
    }

    [Fact]
    public void Factory_CreatesUsableNamedLogger()
    {
        CollectingSink sink = new();

        using (SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
                   .AddSink(sink)
                   .BuildLogger("root"))
        {
            Assert.NotNull(handle.Factory);
            handle.Factory.CreateLogger("Custom.Category").LogInformation("via-factory");
        }

        LogEvent logEvent = Assert.Single(sink.Events);
        Assert.Equal("via-factory", logEvent.RenderMessage());
        Assert.Equal("Custom.Category", SourceContextOf(logEvent));
    }

    [Fact]
    public void CreateLoggerOfT_AfterDispose_Throws()
    {
        SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
            .AddSink(new CollectingSink())
            .BuildLogger("root");

        handle.Dispose();

        Assert.Throws<ObjectDisposedException>(() => handle.CreateLogger<SampleService>());
    }

    [Fact]
    public void Factory_AfterDispose_Throws()
    {
        SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
            .AddSink(new CollectingSink())
            .BuildLogger("root");

        handle.Dispose();

        Assert.Throws<ObjectDisposedException>(() => handle.Factory);
    }

    private static string? SourceContextOf(LogEvent logEvent)
        => logEvent.Properties.TryGetValue("SourceContext", out LogEventPropertyValue? value)
            && value is ScalarValue { Value: string sourceContext }
            ? sourceContext
            : null;
}
