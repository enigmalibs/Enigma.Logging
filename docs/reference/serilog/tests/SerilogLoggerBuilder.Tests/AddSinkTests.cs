using Serilog;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

/// <summary>
/// Each <c>AddSink</c> call registers exactly one sink (wired as one Serilog sub-logger). Sink
/// accounting is asserted white-box via <see cref="BuilderReflection.GetSinkCount"/> since the Serilog
/// configuration surface is write-only; the filtering behavior of that wiring is covered by
/// <see cref="LevelRangeTests"/> and <see cref="LoggerNameScopingTests"/>.
/// </summary>
public sealed class AddSinkTests
{
    [Fact]
    public void AddSink_Instance_AddsExactlyOneSink()
    {
        SerilogLoggerProviderBuilder builder = new();

        builder.AddSink(new CollectingSink());

        Assert.Equal(1, BuilderReflection.GetSinkCount(builder));
    }

    [Fact]
    public void AddSink_Delegate_AddsExactlyOneSink()
    {
        SerilogLoggerProviderBuilder builder = new();

        builder.AddSink(writeTo => writeTo.Sink(new CollectingSink()));

        Assert.Equal(1, BuilderReflection.GetSinkCount(builder));
    }

    [Fact]
    public void AddSink_CalledTwice_AddsTwoSinks()
    {
        SerilogLoggerProviderBuilder builder = new();

        builder
            .AddSink(new CollectingSink())
            .AddSink(new CollectingSink());

        Assert.Equal(2, BuilderReflection.GetSinkCount(builder));
    }
}
