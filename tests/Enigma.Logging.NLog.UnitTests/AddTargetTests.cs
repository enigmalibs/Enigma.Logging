using NLog.Config;
using NLog.Targets;
using Xunit;

namespace Enigma.Logging.NLog.UnitTests;

public sealed class AddTargetTests
{
    [Fact]
    public void AddTarget_AddsExactlyOneTargetAndOneRule()
    {
        LoggerProviderBuilder builder = new();

        builder.AddTarget(new NullTarget("test"));

        LoggingConfiguration configuration = BuilderReflection.GetLoggingConfiguration(builder);
        Assert.Single(configuration.AllTargets);
        Assert.Single(configuration.LoggingRules);
    }
}
