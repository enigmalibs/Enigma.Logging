using System;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

public sealed class BuildLoggerTests
{
    [Fact]
    public void BuildLogger_WithNoSinkAdded_Throws()
    {
        SerilogLoggerProviderBuilder builder = new();

        Assert.Throws<InvalidOperationException>(() => builder.BuildLogger("test"));
    }
}
