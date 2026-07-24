using System.Linq;
using Microsoft.Extensions.Logging;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

/// <summary>
/// The <c>loggerNamePattern</c> argument scopes a sink by logger name: it is matched (NLog-style
/// wildcards) against the event's <c>SourceContext</c>, which is the M.E.L category name. The default
/// <c>"*"</c> matches every logger name.
/// </summary>
public sealed class LoggerNameScopingTests
{
    [Fact]
    public void AddSink_CustomPattern_ReceivesOnlyMatchingSourceContexts()
    {
        CollectingSink sink = new();

        using (SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
                   .AddSink(sink, loggerNamePattern: "MyApp.*")
                   .BuildLogger("root"))
        {
            handle.Factory.CreateLogger("MyApp.Service").LogInformation("included");
            handle.Factory.CreateLogger("OtherApp.Service").LogInformation("excluded");
        }

        var messages = sink.Events.Select(e => e.RenderMessage()).ToList();
        Assert.Contains("included", messages);
        Assert.DoesNotContain("excluded", messages);
    }

    [Fact]
    public void AddSink_DefaultPattern_MatchesEverySourceContext()
    {
        CollectingSink sink = new();

        using (SerilogLoggerHandle handle = new SerilogLoggerProviderBuilder()
                   .AddSink(sink)
                   .BuildLogger("root"))
        {
            handle.Factory.CreateLogger("Anything.At.All").LogInformation("matched");
            handle.Factory.CreateLogger("Totally.Different").LogInformation("also-matched");
        }

        var messages = sink.Events.Select(e => e.RenderMessage()).ToList();
        Assert.Contains("matched", messages);
        Assert.Contains("also-matched", messages);
    }
}
