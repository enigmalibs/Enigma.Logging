using System.Reflection;
using Microsoft.Extensions.Logging;
using Serilog.Events;
using Xunit;

namespace SerilogLoggerBuilder.Tests;

/// <summary>
/// Test-only access to private members of the builder. These helpers reach the private
/// <c>ConvertToSerilogLevel</c> method and the <c>_sinkCount</c> field via reflection — the level map
/// and sink accounting are not observable through the (write-only) Serilog configuration surface, so
/// they are asserted white-box here while everything else is tested behaviorally.
/// </summary>
internal static class BuilderReflection
{
    internal static LogEventLevel? ConvertToSerilogLevel(LogLevel level)
    {
        MethodInfo? method = typeof(SerilogLoggerProviderBuilder).GetMethod(
            "ConvertToSerilogLevel",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        // Result is deliberately nullable: LogLevel.None / out-of-range map to null (sink disabled).
        return (LogEventLevel?)method.Invoke(null, [level]);
    }

    internal static int GetSinkCount(SerilogLoggerProviderBuilder builder)
    {
        FieldInfo? field = typeof(SerilogLoggerProviderBuilder).GetField(
            "_sinkCount",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(field);

        object? value = field.GetValue(builder);
        Assert.NotNull(value);
        return (int)value;
    }
}
