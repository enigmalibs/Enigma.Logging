using System;
using Xunit;

namespace NLogLoggerBuilder.Tests;

public sealed class BuildLoggerTests
{
    [Fact]
    public void BuildLogger_WithNoTargetAdded_Throws()
    {
        NLogLoggerProviderBuilder builder = new();

        Assert.Throws<InvalidOperationException>(() => builder.BuildLogger("test"));
    }
}
