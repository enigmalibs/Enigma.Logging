using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Logging.NLog.UnitTests;

public sealed class LevelMappingTests
{
    public static TheoryData<LogLevel, global::NLog.LogLevel> Mappings() => new()
    {
        { LogLevel.Trace, global::NLog.LogLevel.Trace },
        { LogLevel.Debug, global::NLog.LogLevel.Debug },
        { LogLevel.Information, global::NLog.LogLevel.Info },
        { LogLevel.Warning, global::NLog.LogLevel.Warn },
        { LogLevel.Error, global::NLog.LogLevel.Error },
        { LogLevel.Critical, global::NLog.LogLevel.Fatal },
        { LogLevel.None, global::NLog.LogLevel.Off },
        // Out-of-range value exercises the switch's default arm.
        { (LogLevel)999, global::NLog.LogLevel.Off },
    };

    [Theory]
    [MemberData(nameof(Mappings))]
    public void ConvertToNLogLevel_MapsEveryLevel(LogLevel input, global::NLog.LogLevel expected)
        => Assert.Equal(expected, BuilderReflection.ConvertToNLogLevel(input));
}
