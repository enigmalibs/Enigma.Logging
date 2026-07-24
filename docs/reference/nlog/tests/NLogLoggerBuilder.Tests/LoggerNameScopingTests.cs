using Microsoft.Extensions.Logging;
using NLog.Config;
using NLog.Targets;
using Xunit;

namespace NLogLoggerBuilder.Tests;

/// <summary>
/// The <c>loggerNamePattern</c> argument threads through to the created <see cref="LoggingRule"/>,
/// so targets can be scoped by logger name and not only by level range. The default is <c>"*"</c>
/// (all logger names), preserving the previous hardcoded behavior (CODE-REVIEW-001 finding L1).
/// </summary>
public sealed class LoggerNameScopingTests
{
    private static LoggingRule SingleRule(NLogLoggerProviderBuilder builder)
    {
        LoggingConfiguration configuration = BuilderReflection.GetLoggingConfiguration(builder);
        return Assert.Single(configuration.LoggingRules);
    }

    [Fact]
    public void AddTarget_DefaultLoggerNamePattern_IsStar()
    {
        NLogLoggerProviderBuilder builder = new();

        builder.AddTarget(new NullTarget("t"));

        LoggingRule rule = SingleRule(builder);
        Assert.Equal("*", rule.LoggerNamePattern);
        Assert.True(rule.NameMatches("Anything.At.All"));
    }

    [Fact]
    public void AddTarget_CustomLoggerNamePattern_ReachesRule()
    {
        NLogLoggerProviderBuilder builder = new();

        builder.AddTarget(new NullTarget("t"), loggerNamePattern: "MyApp.*");

        LoggingRule rule = SingleRule(builder);
        Assert.Equal("MyApp.*", rule.LoggerNamePattern);
        Assert.True(rule.NameMatches("MyApp.Service"));
        Assert.False(rule.NameMatches("OtherApp.Service"));
    }

    [Fact]
    public void AddTargetWithConfiguration_CustomLoggerNamePattern_ReachesRule()
    {
        NLogLoggerProviderBuilder builder = new();

        builder.AddTargetWithConfiguration(new NullTarget("t"), _ => { }, loggerNamePattern: "MyApp.*");

        LoggingRule rule = SingleRule(builder);
        Assert.Equal("MyApp.*", rule.LoggerNamePattern);
    }

    [Fact]
    public void AddConsoleTargetExtension_CustomLoggerNamePattern_ReachesRule()
    {
        // Proves the pattern flows through the extension → AddTargetWithConfiguration → AddTarget path.
        NLogLoggerProviderBuilder builder = new();

        builder.AddConsoleTarget("c", _ => { }, LogLevel.Trace, LogLevel.Critical, "MyApp.*");

        LoggingRule rule = SingleRule(builder);
        Assert.Equal("MyApp.*", rule.LoggerNamePattern);
    }
}
