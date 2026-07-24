using Microsoft.Extensions.Logging;
using Xunit;

namespace NLogLoggerBuilder.Tests;

public sealed class LevelMappingTests
{
    public static TheoryData<LogLevel, NLog.LogLevel> Mappings() => new()
    {
        { LogLevel.Trace, NLog.LogLevel.Trace },
        { LogLevel.Debug, NLog.LogLevel.Debug },
        { LogLevel.Information, NLog.LogLevel.Info },
        { LogLevel.Warning, NLog.LogLevel.Warn },
        { LogLevel.Error, NLog.LogLevel.Error },
        { LogLevel.Critical, NLog.LogLevel.Fatal },
        { LogLevel.None, NLog.LogLevel.Off },
        // Out-of-range value exercises the switch's default arm.
        { (LogLevel)999, NLog.LogLevel.Off },
    };

    [Theory]
    [MemberData(nameof(Mappings))]
    public void ConvertToNLogLevel_MapsEveryLevel(LogLevel input, NLog.LogLevel expected)
        => Assert.Equal(expected, BuilderReflection.ConvertToNLogLevel(input));
}
