using System;
using Xunit;

namespace Enigma.Logging.NLog.UnitTests;

public sealed class BuildLoggerTests
{
    [Fact]
    public void BuildLogger_WithNoTargetAdded_Throws()
    {
        LoggerProviderBuilder builder = new();

        Assert.Throws<InvalidOperationException>(() => builder.BuildLogger("test"));
    }
}
