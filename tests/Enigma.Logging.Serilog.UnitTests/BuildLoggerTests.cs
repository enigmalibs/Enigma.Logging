using System;
using Xunit;

namespace Enigma.Logging.Serilog.UnitTests;

public sealed class BuildLoggerTests
{
    [Fact]
    public void BuildLogger_WithNoSinkAdded_Throws()
    {
        LoggerProviderBuilder builder = new();

        Assert.Throws<InvalidOperationException>(() => builder.BuildLogger("test"));
    }
}
