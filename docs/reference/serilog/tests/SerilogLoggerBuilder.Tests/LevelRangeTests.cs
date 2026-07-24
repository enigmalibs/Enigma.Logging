using System.Linq;
using Microsoft.Extensions.Logging;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

/// <summary>
/// The <c>minLevel</c>/<c>maxLevel</c> bounds on a sink are enforced behaviorally by the sub-logger's
/// inclusion filter: only events whose level falls in <c>[minLevel, maxLevel]</c> reach the sink.
/// </summary>
public sealed class LevelRangeTests
{
    [Fact]
    public void AddSink_WarningToError_ReceivesOnlyWarningAndError()
    {
        CollectingSink sink = new();

        using (SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
                   .AddSink(sink, LogLevel.Warning, LogLevel.Error)
                   .BuildLogger("test"))
        {
            ILogger logger = handle.Logger;
            logger.LogInformation("info");  // below Warning → excluded
            logger.LogWarning("warn");       // in range
            logger.LogError("error");        // in range
            logger.LogCritical("crit");      // above Error → excluded
        }

        var messages = sink.Events.Select(e => e.RenderMessage()).ToList();
        Assert.Contains("warn", messages);
        Assert.Contains("error", messages);
        Assert.DoesNotContain("info", messages);
        Assert.DoesNotContain("crit", messages);
    }

    [Fact]
    public void AddSink_DefaultRange_ReceivesEveryLevelFromTraceToCritical()
    {
        CollectingSink sink = new();

        using (SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
                   .AddSink(sink)
                   .BuildLogger("test"))
        {
            ILogger logger = handle.Logger;
            logger.LogTrace("trace");
            logger.LogInformation("info");
            logger.LogCritical("crit");
        }

        var messages = sink.Events.Select(e => e.RenderMessage()).ToList();
        Assert.Contains("trace", messages);
        Assert.Contains("info", messages);
        Assert.Contains("crit", messages);
    }

    [Fact]
    public void AddSink_NoneAsMinLevel_DisablesSink()
    {
        CollectingSink sink = new();

        using (SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
                   .AddSink(sink, minLevel: LogLevel.None)
                   .BuildLogger("test"))
        {
            handle.Logger.LogError("nothing-should-pass");
        }

        Assert.Empty(sink.Events);
    }
}
