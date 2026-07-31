using Microsoft.Extensions.Logging;
using Serilog.Events;
using Xunit;

namespace Enigma.Logging.Serilog.UnitTests;

public sealed class LevelMappingTests
{
    public static TheoryData<LogLevel, LogEventLevel?> Mappings() => new()
    {
        { LogLevel.Trace, LogEventLevel.Verbose },
        { LogLevel.Debug, LogEventLevel.Debug },
        { LogLevel.Information, LogEventLevel.Information },
        { LogLevel.Warning, LogEventLevel.Warning },
        { LogLevel.Error, LogEventLevel.Error },
        { LogLevel.Critical, LogEventLevel.Fatal },
        // Serilog has no "Off" level: None and out-of-range values map to null (sink disabled).
        { LogLevel.None, null },
        { (LogLevel)999, null },
    };

    [Theory]
    [MemberData(nameof(Mappings))]
    public void ConvertToSerilogLevel_MapsEveryLevel(LogLevel input, LogEventLevel? expected)
        => Assert.Equal(expected, BuilderReflection.ConvertToSerilogLevel(input));
}
